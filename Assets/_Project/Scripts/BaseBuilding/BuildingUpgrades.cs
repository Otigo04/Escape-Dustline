using System;
using System.Collections.Generic;

namespace Dustline.BaseBuilding
{
    // One building in the save file. A missing entry means level 1 and no upgrade running.
    [Serializable]
    public class SavedBuilding
    {
        public string id;
        public int level = 1;
        // Unix seconds of the running upgrade, 0 when nothing runs
        public long startAt;
        public long readyAt;
    }

    // Levels and running upgrades of the camp buildings. Plain C#, times are passed in, so tests run without waiting.
    // An upgrade finishes in Complete(now), also when the game was closed in the meantime (the times are real time).
    public class BuildingUpgrades
    {
        // Builders: how many upgrades may run at once (Orhan 2026-12-17: 2 at the start, more can come later).
        public const int StartBuilders = 2;

        readonly Dictionary<string, SavedBuilding> entries = new Dictionary<string, SavedBuilding>();

        public int Builders { get; private set; } = StartBuilders;

        public event Action Changed;
        // id and the level it reached
        public event Action<string, int> Finished;

        public int Level(string id) => entries.TryGetValue(id ?? string.Empty, out SavedBuilding e) ? Math.Max(1, e.level) : 1;

        public bool IsUpgrading(string id) => entries.TryGetValue(id ?? string.Empty, out SavedBuilding e) && e.readyAt > 0;

        public long StartAt(string id) => entries.TryGetValue(id ?? string.Empty, out SavedBuilding e) ? e.startAt : 0;
        public long ReadyAt(string id) => entries.TryGetValue(id ?? string.Empty, out SavedBuilding e) ? e.readyAt : 0;

        public long SecondsLeft(string id, long now) => IsUpgrading(id) ? Math.Max(0, ReadyAt(id) - now) : 0;

        public float Progress(string id, long now)
        {
            if (!IsUpgrading(id))
                return 0f;
            long start = StartAt(id), ready = ReadyAt(id);
            if (now >= ready || ready <= start)
                return 1f;
            return now <= start ? 0f : (now - start) / (float)(ready - start);
        }

        public int BusyBuilders
        {
            get
            {
                int n = 0;
                foreach (SavedBuilding e in entries.Values)
                    if (e.readyAt > 0)
                        n++;
                return n;
            }
        }

        public bool HasFreeBuilder => BusyBuilders < Builders;

        // Starts the timer. The checks and the payment are in BuildingService.
        public void Begin(string id, long now, long seconds)
        {
            SavedBuilding e = Get(id);
            e.startAt = now;
            e.readyAt = now + Math.Max(0, seconds);
            Changed?.Invoke();
        }

        // Finishes every upgrade whose time is up. Returns how many finished.
        public int Complete(long now)
        {
            List<SavedBuilding> done = null;
            foreach (SavedBuilding e in entries.Values)
                if (e.readyAt > 0 && now >= e.readyAt)
                    (done ??= new List<SavedBuilding>()).Add(e);

            if (done == null)
                return 0;

            foreach (SavedBuilding e in done)
            {
                e.level = Math.Min(BuildingLevels.MaxLevel, Math.Max(1, e.level) + 1);
                e.startAt = 0;
                e.readyAt = 0;
            }

            Changed?.Invoke();
            foreach (SavedBuilding e in done)
                Finished?.Invoke(e.id, e.level);
            return done.Count;
        }

        // Lets a running upgrade end now (crystals are paid by the caller).
        public void FinishNow(string id, long now)
        {
            if (!IsUpgrading(id))
                return;
            Get(id).readyAt = now;
            Complete(now);
        }

        public void SetBuilders(int count)
        {
            Builders = Math.Max(1, count);
            Changed?.Invoke();
        }

        // ----- Save -----

        public List<SavedBuilding> ToSave()
        {
            var list = new List<SavedBuilding>();
            foreach (SavedBuilding e in entries.Values)
                list.Add(new SavedBuilding { id = e.id, level = e.level, startAt = e.startAt, readyAt = e.readyAt });
            return list;
        }

        // Older files have no list: every building stays at level 1.
        public void Restore(List<SavedBuilding> saved, int builders)
        {
            entries.Clear();
            if (saved != null)
            {
                foreach (SavedBuilding s in saved)
                {
                    if (s == null || string.IsNullOrEmpty(s.id))
                        continue;
                    entries[s.id] = new SavedBuilding
                    {
                        id = s.id,
                        level = Math.Max(1, Math.Min(BuildingLevels.MaxLevel, s.level)),
                        startAt = s.readyAt > 0 ? s.startAt : 0,
                        readyAt = Math.Max(0, s.readyAt)
                    };
                }
            }

            Builders = builders > 0 ? builders : StartBuilders;
        }

        SavedBuilding Get(string id)
        {
            if (!entries.TryGetValue(id, out SavedBuilding e))
            {
                e = new SavedBuilding { id = id, level = 1 };
                entries[id] = e;
            }

            return e;
        }
    }
}
