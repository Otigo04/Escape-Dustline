using System.Collections.Generic;
using Dustline.Loot;

namespace Dustline.Player
{
    // What the heal button uses. The player's choice holds for the whole raid. Without a choice, or while the chosen kind
    // is used up, it is the smallest item that covers the missing health, else the strongest. Food and stims with an effect
    // are only taken by themselves if nothing plain is left: the player decides when to use them. Plain C#, no UI in here.
    // Only items that restore health count (HealAmount above zero), whatever they are: bandage, energy bar, adrenaline.
    public class HealSelection
    {
        // One kind of healing item in the backpack, all stacks together.
        public struct Kind
        {
            public ItemDefinition Item;
            public int Count;
        }

        // The kind the player picked, null for automatic. Kept when it runs out, so finding more brings it back.
        public ItemDefinition Chosen { get; private set; }

        public void Choose(ItemDefinition item) => Chosen = item;

        // The stack the next heal takes from. Null if nothing in the backpack heals.
        public GridInventory.Entry Current(GridInventory grid, float missing) =>
            (Chosen != null ? Find(grid, Chosen) : null) ?? Pick(grid, missing);

        public static bool Heals(GridInventory.Entry entry) => !entry.Hidden && entry.Item.HealAmount > 0;

        // The loops count by index: a foreach over the interface would allocate, and the HUD asks every frame.
        public static GridInventory.Entry Find(GridInventory grid, ItemDefinition item)
        {
            IReadOnlyList<GridInventory.Entry> entries = grid.Entries;
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].Item == item && Heals(entries[i]))
                    return entries[i];
            return null;
        }

        // The smallest item that fills the gap, otherwise the strongest one: nothing big is wasted on a scratch.
        public static GridInventory.Entry Pick(GridInventory grid, float missing) => Pick(grid, missing, false) ?? Pick(grid, missing, true);

        static GridInventory.Entry Pick(GridInventory grid, float missing, bool effects)
        {
            GridInventory.Entry enough = null, strongest = null;
            IReadOnlyList<GridInventory.Entry> entries = grid.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                GridInventory.Entry e = entries[i];
                if (!Heals(e) || e.Item.HasEffect != effects)
                    continue;

                if (strongest == null || e.Item.HealAmount > strongest.Item.HealAmount)
                    strongest = e;
                if (e.Item.HealAmount >= missing && (enough == null || e.Item.HealAmount < enough.Item.HealAmount))
                    enough = e;
            }

            return enough ?? strongest;
        }

        // How many pieces of one kind are packed, or of all healing items without a kind.
        public static int CountOf(GridInventory grid, ItemDefinition item = null)
        {
            int count = 0;
            IReadOnlyList<GridInventory.Entry> entries = grid.Entries;
            for (int i = 0; i < entries.Count; i++)
                if (Heals(entries[i]) && (item == null || entries[i].Item == item))
                    count += entries[i].Count;
            return count;
        }

        // Fills the list with every healing kind in the backpack, the weakest first.
        public static void List(GridInventory grid, List<Kind> kinds)
        {
            kinds.Clear();
            IReadOnlyList<GridInventory.Entry> entries = grid.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                GridInventory.Entry e = entries[i];
                if (!Heals(e))
                    continue;

                int at = 0;
                while (at < kinds.Count && kinds[at].Item != e.Item)
                    at++;
                if (at < kinds.Count)
                {
                    kinds[at] = new Kind { Item = e.Item, Count = kinds[at].Count + e.Count };
                    continue;
                }

                at = 0;
                while (at < kinds.Count && kinds[at].Item.HealAmount <= e.Item.HealAmount)
                    at++;
                kinds.Insert(at, new Kind { Item = e.Item, Count = e.Count });
            }
        }
    }

    // A press on the heal button: short is a tap (heal), held long enough it opens the choice instead.
    public class HoldPress
    {
        public const float HoldSeconds = 0.25f;

        float since;

        public bool IsDown { get; private set; }
        // The press has turned into a hold.
        public bool Held { get; private set; }

        public void Begin(float now)
        {
            IsDown = true;
            Held = false;
            since = now;
        }

        // True once, in the moment the press becomes a hold.
        public bool Tick(float now)
        {
            if (!IsDown || Held || now - since < HoldSeconds)
                return false;

            Held = true;
            return true;
        }

        // The finger lifts. True if it was a tap.
        public bool End()
        {
            bool tap = IsDown && !Held;
            Cancel();
            return tap;
        }

        public void Cancel() => IsDown = Held = false;
    }
}
