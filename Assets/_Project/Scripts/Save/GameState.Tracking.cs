using System;
using System.Collections.Generic;
using Dustline.Loot;

namespace Dustline.Save
{
    // An item the player looks for, in the save file: how many are needed.
    [Serializable]
    public class SavedTracked
    {
        public string itemId;
        public int need;
    }

    public enum TrackResult { Ok, Full, Enough }

    // Tracked items: a few things the player needs for a trade, a recipe or a building. The raid HUD lists them (TrackedList)
    // and they carry a mark in crates. As soon as there are enough of one, it goes from the list by itself.
    public partial class GameState
    {
        public const int MaxTracked = 3;

        public sealed class TrackedItem
        {
            public ItemDefinition Item { get; }
            public int Need { get; internal set; }

            public TrackedItem(ItemDefinition item, int need)
            {
                Item = item;
                Need = need;
            }
        }

        readonly List<TrackedItem> tracked = new List<TrackedItem>();

        public IReadOnlyList<TrackedItem> Tracked => tracked;

        public bool IsTracked(ItemDefinition item) => FindTracked(item) != null;

        TrackedItem FindTracked(ItemDefinition item)
        {
            foreach (TrackedItem t in tracked)
                if (t.Item == item)
                    return t;
            return null;
        }

        // In the storage with its cases, the backpack and the safe container.
        public int OwnedAnywhere(ItemDefinition item) => CountOwned(item) + Backpack.CountOf(item) + SafeBox.CountOf(item);

        // Tracking it again for something else keeps the bigger number.
        public TrackResult Track(ItemDefinition item, int need)
        {
            need = Math.Max(1, need);
            if (item == null || OwnedAnywhere(item) >= need)
                return TrackResult.Enough;

            PruneTracked();
            TrackedItem known = FindTracked(item);
            if (known == null && tracked.Count >= MaxTracked)
                return TrackResult.Full;

            if (known == null)
                tracked.Add(new TrackedItem(item, need));
            else
                known.Need = Math.Max(known.Need, need);
            RaiseChanged();
            return TrackResult.Ok;
        }

        public void Untrack(ItemDefinition item)
        {
            if (tracked.RemoveAll(t => t.Item == item) > 0)
                RaiseChanged();
        }

        // Before every message that something changed. In a raid the saved things stay as they were at its start, so an entry
        // that is complete there stays on the screen until the loot is home.
        void PruneTracked()
        {
            for (int i = tracked.Count - 1; i >= 0; i--)
                if (OwnedAnywhere(tracked[i].Item) >= tracked[i].Need)
                    tracked.RemoveAt(i);
        }

        void SaveTracked(SaveData data)
        {
            foreach (TrackedItem t in tracked)
                data.tracked.Add(new SavedTracked { itemId = t.Item.Id, need = t.Need });
        }

        // Items that are gone from the game are left out. Runs after everything the player owns is there.
        void RestoreTracked(SaveData data, ItemCatalog items)
        {
            if (data.tracked == null || items == null)
                return;
            foreach (SavedTracked saved in data.tracked)
                if (saved != null && saved.need > 0 && tracked.Count < MaxTracked && !string.IsNullOrEmpty(saved.itemId)
                    && items.TryGet(saved.itemId, out ItemDefinition item) && !IsTracked(item))
                    tracked.Add(new TrackedItem(item, saved.need));
            PruneTracked();
        }
    }
}
