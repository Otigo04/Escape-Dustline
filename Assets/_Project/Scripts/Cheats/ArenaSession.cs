using System;
using Dustline.BaseBuilding;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Cheats
{
    public enum ArenaEnemies
    {
        Scavengers,
        Raiders,
        Mixed,
        Bosses,
        Everything
    }

    // Settings of one arena session (combat sandbox for recording).
    [Serializable]
    public sealed class ArenaConfig
    {
        public string MapId = "valeria";
        public string Preset = "Rifle + AP";
        public ArenaEnemies Enemies = ArenaEnemies.Mixed;
        // enemies per wave (first wave), each later wave brings Growth more
        public int WaveSize = 4;
        public int Growth = 1;
        // 0 = endless
        public int Waves = 0;
        // keeps WaveSize enemies alive all the time instead of waiting for a cleared wave
        public bool Continuous = false;
        // leaves the map's own enemies in place
        public bool KeepMapEnemies = false;
        public bool GodMode = true;
        public bool Night = false;
    }

    // The arena runs on a copy of the save that is never written to disk: GameSession gets the copy without a
    // SaveService, so every save call is a no-op. Leaving the arena (or its raid scene ending) drops the copy and the
    // next access loads the real save from disk again. The real save file is never touched.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ArenaSession
    {
        static SaveData realSnapshot;

        public static bool Active { get; private set; }
        public static ArenaConfig Config { get; private set; } = new ArenaConfig();

        // Counts up with every Enter, so a raid scene left behind by a restart does not end the new session.
        public static int Generation { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Active = false;
            realSnapshot = null;
            Config = new ArenaConfig();
            Generation = 0;
        }

        // Switches GameSession to a throwaway copy of the current game with the preset worn. The real game is flushed
        // first (pending changes reach the disk), then left alone. Pure logic, no scene change (tested in EditMode).
        public static GameState Enter(ArenaConfig config, ItemCatalog items, PlaceableCatalog placeables = null, CosmeticCatalog cosmetics = null)
        {
            Config = config ?? new ArenaConfig();

            if (!Active)
            {
                GameSession.Flush();
                GameState real = GameSession.Current;
                realSnapshot = real != null ? real.ToSaveData() : null;
            }

            GameState copy = realSnapshot != null
                ? GameState.FromSaveData(Copy(realSnapshot), items, placeables, null, cosmetics)
                : GameState.CreateNew(placeables, items, cosmetics);

            if (!copy.TutorialDone)
                copy.FinishTutorial();
            LoadoutPresets.Apply(copy, items, LoadoutPresets.Get(Config.Preset));

            // no SaveService: nothing of the arena is ever written
            GameSession.Use(copy);
            Active = true;
            Generation++;
            return copy;
        }

        // Drops the copy. The next GameSession access loads the real save from disk.
        public static void Exit()
        {
            if (!Active)
                return;

            Active = false;
            realSnapshot = null;
            CheatFlags.GodMode = false;
            Time.timeScale = 1f;
            GameSession.Reset();
        }

        // Starts (or restarts) the arena on the chosen map.
        public static void Start(ArenaConfig config)
        {
            Coop.CoopSession.Leave();
            RaidMap map = RaidMaps.Get(config != null ? config.MapId : null);
            if (!map.Available)
                map = RaidMaps.All[0];

            Enter(config, Resources.Load<ItemCatalog>("ItemCatalog"), Resources.Load<PlaceableCatalog>("PlaceableCatalog"),
                Resources.Load<CosmeticCatalog>("CosmeticCatalog"));
            CheatFlags.GodMode = Config.GodMode;
            RaidTimeChoice.Current = Config.Night ? RaidTime.Night : RaidTime.Day;
            Dustline.UI.LoadingScreen.Load(map.Scene);
        }

        // Back to the camp with the real save. The raid scene ends the session when it goes (ArenaDirector), so
        // nothing that still runs in it can reach the real save.
        public static void Leave()
        {
            if (!Active)
                return;
            Time.timeScale = 1f;
            Dustline.UI.LoadingScreen.Load(Dustline.Core.SceneNames.Base);
        }

        static SaveData Copy(SaveData data) => JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
    }
}
