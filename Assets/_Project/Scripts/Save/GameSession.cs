using System;
using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Save
{
    // The one place that holds the running game state. Loads it on first use, saves it when it changes.
    // Saving is delayed a little so a burst of changes becomes one write. Pause and quit flush it right away.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GameSession
    {
        const float SaveDelaySeconds = 1f;

        static GameState current;
        static SaveService service;
        static bool dirty;
        static bool held;
        static float dirtySince;

        public static GameState Current
        {
            get
            {
                if (current == null)
                    LoadFromDisk();
                return current;
            }
        }

        public static bool IsDirty => dirty;

        // The save file was written (Online.OnlineService brings it to the server).
        public static event Action<SaveData> Written;

        // True once there is a game (asking does not load it).
        public static bool IsLoaded => current != null;

        // False during a raid and in sessions without a save file.
        public static bool CanSave => current != null && service != null && !held;

        // The save file belongs to a newer version of the game. There is a throwaway state so nothing breaks, but the game must
        // not start with it (BootLoader shows UpdateScreen instead).
        public static bool UpdateRequired { get; private set; }

        // While a raid runs nothing is written: quitting in the middle of it leaves the save as it was before the raid.
        public static void Hold(bool value) => held = value;

        // Uses the given state. Without a service nothing is written to disk (tests, throwaway sessions).
        public static void Use(GameState state, SaveService saveService = null)
        {
            Detach();
            current = state;
            service = saveService;
            dirty = false;

            if (current != null)
                current.Changed += MarkDirty;
        }

        public static void MarkDirty()
        {
            if (service == null || dirty)
                return;

            dirty = true;
            dirtySince = Time.unscaledTime;
        }

        // Writes now if there is something to write.
        public static void Flush()
        {
            if (!dirty || held || service == null || current == null)
                return;

            try
            {
                SaveData data = current.ToSaveData();
                service.Write(data);
                dirty = false;
                Written?.Invoke(data);
            }
            catch (Exception exception)
            {
                // Keep the flag, the next flush tries again.
                Debug.LogError($"Saving failed: {exception.Message}");
            }
        }

        // Writes right now. True only if the file is really written (bought crystals: the store is told after this).
        public static bool SaveNow()
        {
            if (!CanSave)
                return false;

            MarkDirty();
            Flush();
            return !dirty;
        }

        public static void FlushIfDue()
        {
            if (dirty && Time.unscaledTime - dirtySince >= SaveDelaySeconds)
                Flush();
        }

        // Without a domain reload (fast enter play mode) statics survive between play sessions, so start clean.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() => Reset();

        // Forgets everything. The next access loads from disk again.
        public static void Reset()
        {
            Detach();
            current = null;
            service = null;
            dirty = false;
            held = false;
            UpdateRequired = false;
        }

        static void Detach()
        {
            if (current != null)
                current.Changed -= MarkDirty;
        }

        static void LoadFromDisk()
        {
            var diskService = new SaveService(Application.persistentDataPath);
            var catalog = Resources.Load<ItemCatalog>("ItemCatalog");
            var placeables = Resources.Load<PlaceableCatalog>("PlaceableCatalog");
            var cosmetics = Resources.Load<Dustline.Profile.CosmeticCatalog>("CosmeticCatalog");
            SaveData data = diskService.Load(out string warning);

            if (warning != null)
                Debug.LogWarning(warning);

            if (diskService.NewerSave)
            {
                UpdateRequired = true;
                Use(GameState.CreateNew(placeables, catalog, cosmetics));
                return;
            }

            if (catalog == null || placeables == null)
            {
                // Without the catalogs every item or object would count as unknown and be lost on the next save.
                Debug.LogError("Resources/ItemCatalog or Resources/PlaceableCatalog is missing. The game runs without saving so the save file stays untouched.");
                GameState unsaved = data != null ? GameState.FromSaveData(data, catalog, placeables, null, cosmetics) : GameState.CreateNew(placeables, catalog, cosmetics);
                Dustline.Core.FreshStartSwitch.SkipTutorialIfAsked(unsaved);
                Use(unsaved);
                return;
            }

            var problems = new List<string>();
            GameState state = data != null ? GameState.FromSaveData(data, catalog, placeables, problems, cosmetics) : GameState.CreateNew(placeables, catalog, cosmetics);
            foreach (string problem in problems)
                Debug.LogWarning(problem);

            Dustline.Core.FreshStartSwitch.SkipTutorialIfAsked(state);
            // the app was closed in the middle of a raid: that raid counts as a death
            bool abandoned = state.ResolveAbandonedRaid(catalog);
            if (abandoned)
                Debug.Log("The last raid did not end (app closed or crashed). It counts as a death.");
            Use(state, diskService);

            // A new game gets its file right away, so a crash before the first change does not lose the start.
            if (data == null || abandoned || (state.TutorialDone && !data.tutorialDone))
                MarkDirty();
        }
    }
}
