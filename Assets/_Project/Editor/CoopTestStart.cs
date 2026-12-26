using System;
using System.Threading.Tasks;
using Dustline.Coop;
using Dustline.Loot;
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
        public const string Switch = "Dustline.CoopTest";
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
            string set = EditorPrefs.GetString(Switch, "");
            if (set.Length == 0)
                return;
            string[] parts = set.Split(',');
            Application.runInBackground = true;
            KeepQuiet();

            var items = Resources.Load<ItemCatalog>("ItemCatalog");
            GameState state = GameState.CreateNew(Resources.Load<PlaceableCatalog>("PlaceableCatalog"), items, Resources.Load<Profile.CosmeticCatalog>("CosmeticCatalog"));
            state.FinishTutorial();
            state.Profile.Rename(Copy ? "Guest" : "Host");
            GameSession.Use(state);
            _ = Play(int.Parse(parts[0]), int.Parse(parts[1]), Copy == (parts.Length > 2 && parts[2] == "guest"));
        }

        static async Task Play(int port, int players, bool host)
        {
            // who comes first takes the first seat
            await Task.Delay(host ? 1000 : 4000);
            string name = (host ? "host" : "guest") + System.Diagnostics.Process.GetCurrentProcess().Id;
            CoopSession.Enter(new NakamaLine(() => Task.FromResult($"ws://127.0.0.1:{port}/ws?token={name}"), "local", "test"));
            if (!host)
                return;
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
