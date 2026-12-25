using System;
using System.Threading.Tasks;
using Dustline.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Online
{
    // Ties the connection to the running game: signs in before the camp loads, brings saves up, tells the time of the server
    // and shows a screen when the line is gone. Without a server (ServerConfig) none of this exists and nothing changes.
    // A raid that has begun always goes on: the camp needs the line, the raid does not.
    public sealed class OnlineService : MonoBehaviour
    {
        // the camp waits this long before the screen covers it, a short gap goes unnoticed
        const float Patience = 6f;

        public static OnlineService Current { get; private set; }

        public OnlineSession Session { get; private set; }
        public CloudSave Cloud { get; private set; }
        public Friends Friends { get; private set; }

        ConnectScreen screen;
        Action ready;
        // the game has loaded its save, the server's side is settled
        bool playing, comparing;
        float offlineSince = -1f;

        // Calls ready once the game may start. Without a server at once.
        public static void Begin(Action ready)
        {
            IBackend backend = ServerConfig.Backend();
            if (backend == null || Current != null)
            {
                ready();
                return;
            }

            var go = new GameObject("Online");
            DontDestroyOnLoad(go);
            Current = go.AddComponent<OnlineService>();
            Current.Setup(backend, ready);
        }

        void Setup(IBackend backend, Action onReady)
        {
            ready = onReady;
            Session = new OnlineSession(backend, DeviceId.Get(), Application.version, Application.platform.ToString());
            Cloud = new CloudSave(Session, Application.persistentDataPath);
            Friends = new Friends(Session);
            Session.Greeted += OnGreeted;
            Cloud.Conflict += OnConflict;
            GameSession.Written += OnWritten;
            screen = ConnectScreen.Make(transform, () => _ = Session.Connect());
        }

        void OnDestroy()
        {
            GameSession.Written -= OnWritten;
            if (Current == this)
                Current = null;
        }

        // Fast enter play mode keeps statics.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() => Current = null;

        void Update()
        {
            float time = Time.realtimeSinceStartup;
            Session.Tick(time);
            Cloud.Tick(time);

            if (!playing)
            {
                if (Session.IsOnline && !comparing && !screen.Asking)
                    _ = Settle();
                screen.Show(Session);
                return;
            }

            if (Cloud.Due(time))
                _ = Upload();
            if (Session.IsOnline && time >= nextTell)
            {
                nextTell = time + 1f;
                _ = Tell();
                if (InCamp && time >= nextFriends)
                {
                    nextFriends = time + FriendsEvery;
                    _ = Friends.Load();
                }
            }
            offlineSince = Session.IsOnline ? -1f : offlineSince < 0f ? time : offlineSince;
            bool cover = InCamp && (Session.Closed || offlineSince >= 0f && time - offlineSince > Patience);
            if (!screen.Asking)
            {
                if (cover)
                    screen.Show(Session);
                else
                    screen.Hide();
            }
        }

        // requests of others show up in the camp without opening the window
        const float FriendsEvery = 60f;
        // the server takes a player for gone after 150 s of silence
        const float PlaceEvery = 60f;
        float nextTell, nextFriends, placeAgain;
        bool telling;
        string toldName, toldPlace;

        // The server learns the name of the player and where they are: each time it changes, the place also once a minute.
        async Task Tell()
        {
            if (telling || !GameSession.IsLoaded)
                return;
            telling = true;
            try
            {
                string name = GameSession.Current.Profile.Name;
                if (name != (toldName ?? Session.Hello.name))
                {
                    // a refused name is not sent again, friends keep seeing the last good one
                    RpcResult<NameOut> named = await Session.Send<NameIn, NameOut>(Rpc.SetName, new NameIn { name = name });
                    if (named.Code != Codes.NoConnection)
                        toldName = name;
                }
                Presence place = Place(SceneManager.GetActiveScene().name);
                string key = place.state + "/" + place.map;
                float time = Time.realtimeSinceStartup;
                if (place.state.Length > 0 && (key != toldPlace || time >= placeAgain) && (await Session.Send<Presence, Nothing>(Rpc.Presence, place)).Ok)
                {
                    toldPlace = key;
                    placeAgain = time + PlaceEvery;
                }
            }
            finally
            {
                telling = false;
            }
        }

        public static Presence Place(string scene)
        {
            if (scene == Core.SceneNames.Base)
                return new Presence { state = Presence.Camp };
            Raid.RaidMap map = Raid.RaidMaps.ForScene(scene);
            return map != null ? new Presence { state = Presence.Raid, map = map.Id } : new Presence();
        }

        // unix seconds of the server
        public long Now => serverTime + (long)(Time.realtimeSinceStartup - serverTimeAt);

        static bool InCamp => SceneManager.GetActiveScene().name == Core.SceneNames.Base;

        // Before the first look at the save: which side counts?
        async Task Settle()
        {
            comparing = true;
            try
            {
                SaveData local = new SaveService(Application.persistentDataPath).Load(out _);
                bool progress = local != null && (local.totalXp > 0 || local.stats != null && local.stats.raids > 0);
                CloudChoice? choice = await Cloud.Compare(local != null, progress, SaveData.CurrentVersion);
                switch (choice)
                {
                    case null:
                        return;
                    case CloudChoice.UpdateGame:
                        screen.UpdateNeeded();
                        return;
                    case CloudChoice.Ask:
                        AskPlayer(local);
                        return;
                    case CloudChoice.TakeServer:
                        Cloud.TakeServer();
                        break;
                    case CloudChoice.Upload:
                        await Cloud.Upload(JsonUtility.ToJson(local, true), SaveData.CurrentVersion);
                        if (Cloud.InConflict)
                        {
                            // refused after all: another device was faster, or this save holds far less than the server's
                            AskPlayer(local);
                            return;
                        }
                        break;
                }
                StartGame();
            }
            finally
            {
                comparing = false;
            }
        }

        async Task Chosen(bool mine, SaveData local)
        {
            if (mine)
            {
                if (!await Cloud.KeepLocal(JsonUtility.ToJson(local, true), SaveData.CurrentVersion))
                    // the line broke or the server moved on: ask again
                    return;
            }
            else
                Cloud.TakeServer();

            if (!playing)
            {
                StartGame();
                return;
            }
            // the camp runs already: load it again with the save that counts now
            GameSession.Reset();
            Greet(GameSession.Current);
            UI.LoadingScreen.Load(Core.SceneNames.Base);
        }

        void StartGame()
        {
            playing = true;
            screen.Hide();
            Greet(GameSession.Current);
            ready?.Invoke();
            ready = null;
        }

        long serverTime;
        float serverTimeAt;

        void OnGreeted(HelloOut hello, long time)
        {
            // a new session on the server knows no place
            toldPlace = null;
            serverTime = time;
            serverTimeAt = Time.realtimeSinceStartup;
            if (playing)
                Greet(GameSession.Current);
        }

        void Greet(GameState state)
        {
            if (state == null)
                return;
            state.CorrectClock(Now);
            state.SetPlayerCode(Session.Hello.playerCode);
        }

        void OnWritten(SaveData data)
        {
            if (playing)
                Cloud.Changed(Time.realtimeSinceStartup);
        }

        // What the file holds, not what the game holds: during a raid the save stays as it was before.
        Task<bool> Upload()
        {
            SaveData saved = new SaveService(Application.persistentDataPath).Load(out _);
            return saved == null ? Task.FromResult(false) : Cloud.Upload(JsonUtility.ToJson(saved, true), SaveData.CurrentVersion);
        }

        void OnConflict()
        {
            // settled at the start of the next camp when a raid runs
            if (playing)
                _ = AskAgain();
        }

        async Task AskAgain()
        {
            while (!InCamp)
                await Task.Yield();
            SaveData local = new SaveService(Application.persistentDataPath).Load(out _);
            if (local == null || await Cloud.Compare(true, true, SaveData.CurrentVersion) == null || Cloud.Server.rev <= 0)
                return;
            AskPlayer(local);
        }

        void AskPlayer(SaveData local) =>
            screen.Ask(local, JsonUtility.FromJson<SaveData>(Cloud.Server.json), Cloud.Server.savedAt, mine => _ = Chosen(mine, local));

        // Phones end apps in the background quickly: GameSessionRunner writes the file first, then it goes up.
        void OnApplicationPause(bool paused)
        {
            if (!playing || !Session.IsOnline)
                return;
            if (!paused)
                _ = Session.Greet();
            else if (GameSession.IsLoaded)
            {
                GameSession.Flush();
                if (Cloud.Mark.pending && !Cloud.InConflict)
                    _ = Upload();
            }
        }
    }

    // The id of this installation. Made once, not the id of the hardware.
    public static class DeviceId
    {
        const string Key = "Dustline.DeviceId";

        public static string Get()
        {
            string id = PlayerPrefs.GetString(Key, "");
            if (id.Length > 0)
                return id;
            id = Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(Key, id);
            PlayerPrefs.Save();
            return id;
        }
    }
}
