using System;
using System.Collections.Generic;

namespace Dustline.Loot
{
    // One key on the ring, as it is written into the save.
    [Serializable]
    public sealed class SavedKey
    {
        public string id = "";
        // how many doors it still opens
        public int uses;
    }

    // The keys of the player. A key that was brought home hangs here: it takes no cell anywhere, is with him in every raid and
    // is not lost when he dies. It wears out: every door it opens takes one use, the last one breaks it. A second key of the
    // same kind adds its uses. Keys this version does not know (a newer save) stay as they are.
    public sealed class KeyRing
    {
        readonly List<SavedKey> keys = new List<SavedKey>();

        public IReadOnlyList<SavedKey> Keys => keys;

        public event Action Changed;

        // How many doors a new key opens: the better the room, the fewer.
        public static int UsesOf(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Common:
                case Rarity.Uncommon: return 10;
                case Rarity.Rare: return 8;
                case Rarity.Epic: return 5;
                default: return 3;
            }
        }

        public static bool IsKey(ItemDefinition item) => item != null && item.Category == ItemCategory.Key;

        public int UsesLeft(string id)
        {
            SavedKey key = Find(id);
            return key != null ? key.uses : 0;
        }

        public bool Has(string id) => UsesLeft(id) > 0;

        public void Add(ItemDefinition item, int count = 1)
        {
            if (IsKey(item) && count > 0)
                Add(item.Id, UsesOf(item.Rarity) * count);
        }

        void Add(string id, int uses)
        {
            SavedKey key = Find(id);
            if (key == null)
                keys.Add(key = new SavedKey { id = id });
            // two huge numbers of an edited save must not turn into a debt
            key.uses = (int)Math.Min(int.MaxValue, (long)key.uses + uses);
            Changed?.Invoke();
        }

        // Turns the key once. False if it is not here.
        public bool Use(string id)
        {
            SavedKey key = Find(id);
            if (key == null || key.uses <= 0)
                return false;
            if (--key.uses == 0)
                keys.Remove(key);
            Changed?.Invoke();
            return true;
        }

        // Takes every key out of a grid and hangs it here. Returns how many.
        public int TakeFrom(GridInventory grid)
        {
            int taken = 0;
            if (grid == null)
                return taken;
            for (int i = grid.Entries.Count - 1; i >= 0; i--)
            {
                GridInventory.Entry e = grid.Entries[i];
                if (e.Hidden || !IsKey(e.Item))
                    continue;
                ItemDefinition item = e.Item;
                int count = grid.TakeFrom(e, e.Count);
                Add(item, count);
                taken += count;
            }
            return taken;
        }

        SavedKey Find(string id)
        {
            foreach (SavedKey key in keys)
                if (key.id == id)
                    return key;
            return null;
        }

        public List<SavedKey> ToSave()
        {
            var list = new List<SavedKey>();
            foreach (SavedKey key in keys)
                list.Add(new SavedKey { id = key.id, uses = key.uses });
            return list;
        }

        public void Restore(List<SavedKey> saved)
        {
            keys.Clear();
            if (saved == null)
                return;
            foreach (SavedKey key in saved)
                if (key != null && !string.IsNullOrEmpty(key.id) && key.uses > 0)
                    Add(key.id, key.uses);
        }
    }
}
