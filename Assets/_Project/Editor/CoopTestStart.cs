using System;
using System.Threading.Tasks;
using Dustline.Coop;
using Dustline.Loot;
using Dustline.Online;
using Dustline.Raid;
using Dustline.Save;
using Dustline.BaseBuilding;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Co-op with several copies of the editor (Multiplayer Play Mode) and tools/coop/relay.py, without accounts or invitations.
    // Only runs while the switch is set. The game state lives in memory: no save file is read or written.
    static class CoopTestStart
    {
        // "port,players": the raid starts when so many are there; "port,players,guest": a copy is the host
        // "server;device file of the host;device file of the guest;player code of the guest": over the real server, with an invitation.
        // Only for accounts made for testing. Nothing of a save goes up.
        public const string Switch = "Dustline.CoopTest";
        // level of the players; strongholds, camps and people at home come with it
        public const string LevelSwitch = "Dustline.CoopTestLevel";
        // the copies of the editor live in here
        static bool Copy => Application.dataPath.Replace('\\', '/').Contains("/Library/VP/");

        // The shaders of the pipeline are missing in a copy: every frame would write errors to its log, gigabytes in minutes.
        [InitializeOnLoadMethod]
        static void KeepQuiet()
        {
            if (!Copy)
                return;
            // the main editor sends its settings again before it plays
            EditorApplication.update -= KeepQuiet;
            EditorApplication.update += KeepQuiet;
            if (UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline == null && QualitySettings.renderPipeline == null)
                return;
            UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = null;
            QualitySettings.renderPipeline = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Run()
        {
            if (Dustline.Core.GameFolder.Test != null)
            {
                Camp(Dustline.Core.GameFolder.Test);
                return;
            }
            string set = EditorPrefs.GetString(Switch, "");
            if (set.Length == 0)
                return;
            Application.runInBackground = true;
            KeepQuiet();

            var items = Resources.Load<ItemCatalog>("ItemCatalog");
            GameState state = GameState.CreateNew(Resources.Load<PlaceableCatalog>("PlaceableCatalog"), items, Resources.Load<Profile.CosmeticCatalog>("CosmeticCatalog"));
            state.FinishTutorial();
            state.Profile.Rename(Copy ? "Guest" : "Host");
            for (int level = EditorPrefs.GetInt(LevelSwitch, 1); state.Profile.Level < level;)
                state.Profile.AddXp(100);
            GameSession.Use(state);
            if (set.StartsWith("server;"))
            {
                string[] files = set.Split(';');
                _ = Meet(System.IO.File.ReadAllText(files[Copy ? 2 : 1]).Trim(), Copy ? null : files[3]);
                return;
            }
            string[] parts = set.Split(',');
            _ = Play(int.Parse(parts[0]), int.Parse(parts[1]), Copy == (parts.Length > 2 && parts[2] == "guest"));
        }

        // The real game from its first screen on, with an account made for testing: the folder holds a file "device" with its id.
        // The first time a player is made who has the beginning behind them.
        static void Camp(string folder)
        {
            Application.runInBackground = true;
            KeepQuiet();
            var saves = new SaveService(folder);
            if (saves.Load(out _) == null)
            {
                GameState state = GameState.CreateNew(Resources.Load<PlaceableCatalog>("PlaceableCatalog"), Resources.Load<ItemCatalog>("ItemCatalog"), Resources.Load<Profile.CosmeticCatalog>("CosmeticCatalog"));
                state.FinishTutorial();
                state.MarkArrivalSeen();
                state.MarkSkillTipSeen();
                state.MarkNameAsked();
                state.SetCampStep((int)Hub.CampStep.Done);
                state.SetCampTold((int)Hub.CampStep.Done + 1);
                state.Profile.Rename(Copy ? "Guest" : "Host");
                for (int level = EditorPrefs.GetInt(LevelSwitch, 1); state.Profile.Level < level;)
                    state.Profile.AddXp(100);
                saves.Write(state.ToSaveData());
            }
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex != 0)
                UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }

        // guest: whom the host asks, null for the guest
        static async Task Meet(string device, string guest)
        {
            var config = Resources.Load<ServerConfig>("ServerConfig");
            var session = new OnlineSession(new HttpBackend(config.host, config.port, config.serverKey, Application.version), device, Application.version, "test");
            await session.Connect();
            var lobby = new CoopLobby(session, id => new NakamaLine(session.SocketAddress, id, Application.version),
                () => DateTimeOffset.UtcNow.ToUnixTimeSeconds(), Application.version);
            lobby.Said += words => Debug.Log("[Coop] test said: " + words);
            Debug.Log($"[Coop] test {session.State} as {session.Hello?.playerCode}");
            if (guest == null)
            {
                while (Application.isPlaying && !CoopSession.InGroup)
                {
                    await lobby.Load();
                    if (lobby.Invites.Count > 0)
                        Debug.Log($"[Coop] test join: {await lobby.Join(lobby.Invites[0].id) ?? "ok"}");
                    await Task.Delay(3000);
                }
                return;
            }
            var friends = new Friends(session);
            await friends.Load();
            Friend other = friends.List.friends.Find(f => f.code == guest);
            Debug.Log($"[Coop] test invite: {(other == null ? "no friend" : await lobby.Invite(other.userId) ?? "ok")}");
            await StartWith(2);
        }

        static async Task Play(int port, int players, bool host)
        {
            // who comes first takes the first seat
            await Task.Delay(host ? 1000 : 4000);
            string name = (host ? "host" : "guest") + System.Diagnostics.Process.GetCurrentProcess().Id;
            CoopSession.Enter(new NakamaLine(() => Task.FromResult($"ws://127.0.0.1:{port}/ws?token={name}"), "local", "test"));
            if (host)
                await StartWith(players);
        }

        static async Task StartWith(int players)
        {
            while (Application.isPlaying && CoopSession.InGroup && !CoopSession.InRaid)
            {
                await Task.Delay(300);
                CoopRoster seats = CoopSession.Roster;
                if (seats != null && seats.players.Count >= players && !UI.LoadingScreen.Showing)
                {
                    await Task.Delay(1500);
                    Debug.Log("[Coop] test raid: " + CoopSession.Begin(Array.Find(RaidMaps.All, m => m.Id == "valeria"), RaidTime.Day, GameSession.Current));
                    return;
                }
            }
        }
    }
}
