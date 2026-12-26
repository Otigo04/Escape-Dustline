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
        public Clans Clans { get; private set; }
        public Chat Chat { get; private set; }
        public CoopLobby Coop { get; private set; }
        public SocialNews News { get; private set; }
        public BugUpload Bugs { get; private set; }
        public AccountDeletion Deletion { get; private set; }

        // the studio speaks to everybody; in a fight it waits
        const float BannerQuiet = 5f;
        const string BannerClosed = "Dustline.BannerClosed";
        BannerBox banners;
        BannerLine bannerLine;

        ConnectScreen screen;
        Action ready;
        // the game has loaded its save, the server's side is settled
        bool playing, comparing;
        // the line was gone or the app away: another device may have played, or the server holds a save from the portal
        bool recheck;
        // the portal changed the save while the player stood in the camp: nothing worth asking for is lost
        bool byPortal;
        // a server that refuses to answer is not asked again at once
        const float ComparePause = 5f;
        float compareAt;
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
            Cloud = new CloudSave(Session, Core.GameFolder.Path);
            Trading.TraderShelves.Open(Core.GameFolder.Path, Resources.Load<Loot.ItemCatalog>("ItemCatalog"));
            Friends = new Friends(Session);
            Clans = new Clans(Session);
            Chat = new Chat(Session, () => PlayerPrefs.GetString(Core.GameFolder.Key(ChatSeen), ""), seen => PlayerPrefs.SetString(Core.GameFolder.Key(ChatSeen), seen));
            Clans.Changed += () => Chat.Enter(Clans.State.clan.id);
            Coop = new CoopLobby(Session, id => new Dustline.Coop.NakamaLine(Session.SocketAddress, id, Application.version), () => Now, Application.version);
            News = new SocialNews(Friends, Clans, Chat, Coop);
            Bugs = new BugUpload(Session, UI.BugReporter.Root);
            Deletion = new AccountDeletion(Session);
            banners = new BannerBox(PlayerPrefs.GetString(Core.GameFolder.Key(BannerClosed), ""), id => PlayerPrefs.SetString(Core.GameFolder.Key(BannerClosed), id));
            bannerLine = new BannerLine(transform, () => banners.Close());
            Session.Greeted += OnGreeted;
            Cloud.Conflict += OnConflict;
            GameSession.Written += OnWritten;
            screen = ConnectScreen.Make(transform, () => _ = Session.TakeBack());
        }

        void OnDestroy()
        {
            GameSession.Written -= OnWritten;
            Coop?.Close();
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
            Bugs.Tick(time);

            campSince = !InCamp || UI.LoadingScreen.Showing ? -1f : campSince < 0f ? time : campSince;

            if (!playing)
            {
                if (Session.IsOnline && !comparing && !screen.Asking && time >= compareAt)
                    _ = Settle();
                screen.Show(Session);
                return;
            }

            if (recheck && time >= compareAt && Session.IsOnline && InCamp && !comparing && !screen.Asking && !UI.LoadingScreen.Showing)
                _ = Recheck();
            if (!recheck && !comparing && Cloud.Due(time))
                _ = Upload();
            if (Session.IsOnline && time >= nextTell)
            {
                nextTell = time + 1f;
                _ = Tell();
                if (InCamp && time >= nextFriends)
                {
                    nextFriends = time + FriendsEvery;
                    _ = Friends.Load();
                    _ = Clans.Load();
                }
                // also on a visit: the button home says who waits
                if (SceneManager.GetActiveScene().name == Core.SceneNames.Base && time >= nextCoop && CoopLobby.Free && (Friends.List.friends.Count > 0 || Clans.InClan))
                {
                    nextCoop = time + CoopEvery;
                    _ = AskCoop();
                }
                if (InCamp && time >= nextMail)
                {
                    nextMail = time + MailEvery;
                    _ = FetchMail();
                }
                if (InCamp && Clans.InClan && ChatOn && time >= nextChat)
                {
                    nextChat = time + ChatEvery;
                    _ = Chat.Load();
                }
            }
            // a save loaded again (after a visit or the arena) knows neither the clock nor the code
            if (!recheck && !comparing && GameSession.IsLoaded && GameSession.Current != greeted)
                Greet(GameSession.Current);
            offlineSince = Session.IsOnline ? -1f : offlineSince < 0f ? time : offlineSince;
            bool cover = InCamp && (Session.Closed || offlineSince >= 0f && time - offlineSince > Patience);
            if (!screen.Asking)
            {
                if (cover)
                    screen.Show(Session);
                else
                    screen.Hide();
            }
            // an open window needs its whole page
            bool room = !cover && !screen.Asking && !UI.LoadingScreen.Showing && !UI.ModalHost.AnyOpen && !UI.AskCard.Showing && UI.FightPause.Quiet(Time.time, BannerQuiet)
                && Time.unscaledTime >= UI.HubScreen.GoalOpenUntil;
            bannerLine.Show(room ? banners.Text(Now) : null);
        }

        // requests of others show up in the camp without opening the window
        const float FriendsEvery = 20f, MailEvery = 30f;
        // the red dot for new messages; an open chat asks far more often
        const float ChatEvery = 20f;
        // somebody waits for the answer to an invitation; an old server does not know the question
        const float CoopEvery = 6f, CoopPause = 300f;
        float nextCoop;

        async Task AskCoop()
        {
            if (await Coop.Load() == Codes.Unknown)
                nextCoop = Time.realtimeSinceStartup + CoopPause;
        }

        const string ChatSeen = "Dustline.ChatSeen";
        float nextChat;
        // a player can switch the chat off for good
        public static bool ChatOn => GameSession.IsLoaded && GameSession.Current.Settings.clanChat;
        // the server takes a player for gone after 150 s of silence
        const float PlaceEvery = 60f, TellPause = 10f;
        // in the camp more often: the answer also tells whether somebody changed the save
        const float CampEvery = 20f;
        float nextTrade, nextTell, nextFriends, nextMail, placeAgain, nameAgain;
        bool telling;
        string toldPlace, notice;

        // Something the player should read, once. The camp shows it.
        public string TakeNotice()
        {
            string words = notice;
            notice = null;
            return words;
        }

        // The server learns the name of the player and where they are: each time it changes, the place also once a minute.
        async Task Tell()
        {
            if (telling || !GameSession.IsLoaded)
                return;
            telling = true;
            try
            {
                // not before it is clear which save counts, and only where the player sees what happens to the name
                if (InCamp && !recheck && !comparing && Time.realtimeSinceStartup >= nameAgain)
                {
                    (string words, bool retry) = await NameSync.Run(Session, Cloud, GameSession.Current.Profile);
                    if (retry)
                        nameAgain = Time.realtimeSinceStartup + PlaceEvery;
                    notice = words ?? notice;
                }
                Presence place = Place(SceneManager.GetActiveScene().name);
                string key = place.state + "/" + place.map;
                float time = Time.realtimeSinceStartup;
                if (place.state.Length == 0 || key == toldPlace && time < placeAgain)
                    return;
                RpcResult<PresenceOut> answer = await Session.Send<Presence, PresenceOut>(Rpc.Presence, place);
                // refused: not again every second
                if (!answer.Ok)
                    nextTell = time + TellPause;
                if (answer.Ok)
                {
                    banners.Take(answer.Data.banner);
                    toldPlace = key;
                    placeAgain = time + (InCamp ? CampEvery : PlaceEvery);
                    if (answer.Data.tradeRev > 0 && answer.Data.tradeRev != Trading.TraderShelves.Rev && time >= nextTrade)
                        await FetchTrade();
                    if (!recheck && !comparing && Cloud.Behind(answer.Data.saveRev))
                    {
                        recheck = true;
                        byPortal = AtHome;
                    }
                }
            }
            finally
            {
                telling = false;
            }
        }

        // What the traders have on their shelves, whenever the server says it is something new.
        async Task FetchTrade()
        {
            nextTrade = Time.realtimeSinceStartup + TellPause;
            RpcResult<Trading.TraderShelves.Answer> answer = await Session.Send<Nothing, Trading.TraderShelves.Answer>(Rpc.TradeGet, new Nothing());
            if (answer.Ok)
                Trading.TraderShelves.Take(answer.Data);
        }

        // Letters of the server. The mailbox keeps each id once and the save tells the server what arrived.
        async Task FetchMail()
        {
            if (recheck || comparing)
                return;
            RpcResult<Mail.MailFile> post = await Session.Send<Nothing, Mail.MailFile>(Rpc.MailList, new Nothing());
            // the save may have changed hands meanwhile, or a raid began: the letters come again in a minute
            if (!post.Ok || post.Data.mails == null || recheck || comparing || !InCamp)
                return;
            foreach (Mail.MailMessage letter in post.Data.mails)
                Mail.GameMail.Send(letter);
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

        // At home. In the camp of a friend the running save is a copy: no letter, no name and no other save may go in there.
        static bool InCamp => SceneManager.GetActiveScene().name == Core.SceneNames.Base && !VisitSession.Active;

        // Before the first look at the save: which side counts?
        async Task Settle()
        {
            comparing = true;
            try
            {
                SaveData local = new SaveService(Core.GameFolder.Path).Load(out _);
                bool progress = local != null && (local.totalXp > 0 || local.stats != null && local.stats.raids > 0);
                CloudChoice? choice = await Cloud.Compare(local != null, progress, SaveData.CurrentVersion);
                switch (choice)
                {
                    case null:
                        compareAt = Time.realtimeSinceStartup + ComparePause;
                        return;
                    case CloudChoice.UpdateGame:
                        screen.UpdateNeeded();
                        return;
                    case CloudChoice.Ask:
                        AskPlayer(local);
                        return;
                    case CloudChoice.TakeServer:
                        TakeServer(Cloud);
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
                {
                    // the line broke or the server moved on: ask again
                    recheck = playing;
                    return;
                }
            }
            else
                TakeServer(Cloud);

            if (!playing)
                StartGame();
            else if (mine)
                Greet(GameSession.Current);
            else
                LoadAgain();
        }

        // The save of the server counts from now on. Something may have loaded the old one long before (the settings do at the
        // very start): without forgetting it the game would go on with it and send it up over the new one.
        public static void TakeServer(CloudSave cloud)
        {
            cloud.TakeServer();
            GameSession.Reset();
        }

        // The camp runs already: start it again with the save that counts now.
        void LoadAgain()
        {
            GameSession.Reset();
            Greet(GameSession.Current);
            UI.LoadingScreen.Load(Core.SceneNames.Base);
        }

        // Which side counts, asked again while the game runs. Without own changes the save of the server is taken in silence.
        async Task Recheck()
        {
            comparing = true;
            try
            {
                // what the game holds and has not written yet counts as a change too
                GameSession.Flush();
                CloudChoice? choice = await Cloud.Compare(true, true, SaveData.CurrentVersion);
                if (choice == null)
                    compareAt = Time.realtimeSinceStartup + ComparePause;
                if (choice == null || !InCamp)
                    return;
                recheck = false;
                bool silent = byPortal && Cloud.Server.byAdmin && choice != CloudChoice.UpdateGame && choice != CloudChoice.KeepLocal;
                byPortal = false;
                if (silent)
                {
                    TakeServer(Cloud);
                    notice = "Your camp was updated by the studio";
                    LoadAgain();
                    return;
                }
                switch (choice)
                {
                    case CloudChoice.UpdateGame:
                        screen.UpdateNeeded();
                        return;
                    case CloudChoice.TakeServer when !GameSession.IsDirty && !Cloud.Mark.pending:
                        TakeServer(Cloud);
                        LoadAgain();
                        return;
                    // changed while the answer was on its way
                    case CloudChoice.TakeServer:
                    case CloudChoice.Ask:
                        GameSession.Flush();
                        AskPlayer(new SaveService(Core.GameFolder.Path).Load(out _));
                        return;
                    case CloudChoice.Upload:
                        await Upload();
                        if (Cloud.InConflict)
                        {
                            recheck = false;
                            AskPlayer(new SaveService(Core.GameFolder.Path).Load(out _));
                            return;
                        }
                        break;
                }
                Greet(GameSession.Current);
            }
            finally
            {
                comparing = false;
            }
        }

        void StartGame()
        {
            playing = true;
            screen.Hide();
            Greet(GameSession.Current);
            ready?.Invoke();
            ready = null;
        }

        GameState greeted;
        long serverTime;
        float serverTimeAt;

        void OnGreeted(HelloOut hello, long time)
        {
            // a new session on the server knows no place
            toldPlace = null;
            serverTime = time;
            serverTimeAt = Time.realtimeSinceStartup;
            // clock and code go in after the comparison: they change the save, and that would look like progress
            recheck = playing;
        }

        void Greet(GameState state)
        {
            if (state == null)
                return;
            greeted = state;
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
            SaveData saved = new SaveService(Core.GameFolder.Path).Load(out _);
            return saved == null ? Task.FromResult(false) : Cloud.Upload(JsonUtility.ToJson(saved, true), SaveData.CurrentVersion);
        }

        // settled in the camp, a raid goes on
        void OnConflict()
        {
            if (!recheck)
                byPortal = AtHome;
            recheck = playing;
        }

        // Long enough in the camp that the loot of the last raid has gone up. Before that a change in the portal is asked about.
        const float Unpacked = 45f;
        float campSince = -1f;
        bool AtHome => InCamp && campSince >= 0f && Time.realtimeSinceStartup - campSince >= Unpacked;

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
            if (Core.GameFolder.Test != null)
                return System.IO.File.ReadAllText(System.IO.Path.Combine(Core.GameFolder.Test, "device")).Trim();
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
