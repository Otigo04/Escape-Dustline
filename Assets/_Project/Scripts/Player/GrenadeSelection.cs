using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;

namespace Dustline.Player
{
    // Which grenade the button throws: the kind the player picked, otherwise the first one in the backpack. Plain C#, no UI.
    public class GrenadeSelection
    {
        // Null for automatic. Kept when it runs out, so finding more brings it back.
        public ItemDefinition Chosen { get; private set; }

        public void Choose(ItemDefinition item) => Chosen = item;

        static bool Throwable(GridInventory.Entry entry) => !entry.Hidden && entry.Item.Grenade != null;

        // The stack the next throw takes from. Null without grenades.
        public GridInventory.Entry Current(GridInventory grid)
        {
            GridInventory.Entry first = null;
            // by index: the HUD asks every frame, a foreach over the interface would allocate
            IReadOnlyList<GridInventory.Entry> entries = grid.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                if (!Throwable(entries[i]))
                    continue;
                if (entries[i].Item == Chosen)
                    return entries[i];
                first ??= entries[i];
            }

            return first;
        }

        // How many pieces of one kind are packed, or of all kinds.
        public static int CountOf(GridInventory grid, ItemDefinition item = null)
        {
            int count = 0;
            IReadOnlyList<GridInventory.Entry> entries = grid.Entries;
            for (int i = 0; i < entries.Count; i++)
                if (Throwable(entries[i]) && (item == null || entries[i].Item == item))
                    count += entries[i].Count;
            return count;
        }

        // Fills the list with every kind in the backpack, in a fixed order, so entries do not jump when the bag is sorted.
        public static void List(GridInventory grid, List<HealSelection.Kind> kinds)
        {
            kinds.Clear();
            IReadOnlyList<GridInventory.Entry> entries = grid.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                ItemDefinition item = entries[i].Item;
                if (!Throwable(entries[i]))
                    continue;

                int at = 0;
                while (at < kinds.Count && string.CompareOrdinal(kinds[at].Item.Id, item.Id) < 0)
                    at++;
                if (at < kinds.Count && kinds[at].Item == item)
                    kinds[at] = new HealSelection.Kind { Item = item, Count = kinds[at].Count + entries[i].Count };
                else
                    kinds.Insert(at, new HealSelection.Kind { Item = item, Count = entries[i].Count });
            }
        }

        public static string LabelOf(GrenadeDefinition grenade)
        {
            switch (grenade.Kind)
            {
                case GrenadeKind.Smoke: return "Smoke";
                case GrenadeKind.Flash: return "Flash";
                case GrenadeKind.Decoy: return "Lure";
                case GrenadeKind.Mine: return "Mine";
                case GrenadeKind.Sticky: return "Sticky";
                default: return grenade.StunSeconds > 0f ? "Shock" : grenade.BurnDamage > 0f ? "Fire" : "Blast";
            }
        }
    }
}
