using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Loot
{
    // Extra items from a second table on top of a container's own roll: better loot deeper in a map, the boss' rare drop.
    public readonly struct LootBonus
    {
        public readonly LootTable Table;
        public readonly int Min, Max;

        public LootBonus(LootTable table, int min, int max)
        {
            Table = table;
            Min = Mathf.Max(0, min);
            Max = Mathf.Max(Min, max);
        }

        public bool Active => Table != null && Max > 0;
    }

    // The contents of one container or body: the items are rolled once and lie in a grid. They are hidden at first and show
    // up one after another while the player looks (Tarkov style). Items can be moved out and in. Plain C#, tested without a scene.
    public class ContainerLoot
    {
        public const int Columns = 6;
        public const int Rows = 6;

        readonly List<GridInventory.Entry> order = new List<GridInventory.Entry>();
        int nextToReveal;
        float progress;

        public ContainerLoot(int columns = Columns, int rows = Rows)
        {
            Grid = new GridInventory(columns, rows);
        }

        public GridInventory Grid { get; }

        // The rolled items in the order they show up.
        public IReadOnlyList<GridInventory.Entry> Items => order;

        // Reveal time passed for the item that is shown next (seconds).
        public float Progress => progress;

        public bool FullyRevealed => nextToReveal >= order.Count;

        // The item that shows up next, or null.
        public GridInventory.Entry Next => FullyRevealed ? null : order[nextToReveal];

        // Stacks that are visible and can be taken.
        public int AvailableCount
        {
            get
            {
                int n = 0;
                foreach (GridInventory.Entry e in Grid.Entries)
                    if (!e.Hidden)
                        n++;
                return n;
            }
        }

        public bool IsEmpty => Grid.UsedSlots == 0;

        // Fires when an item shows up.
        public event Action<GridInventory.Entry> Revealed;

        // Rolls the table until between minItems and maxItems stacks are there, plus the guaranteed entries
        // (their weight is the chance from 0 to 1), plus between bonus.Min and bonus.Max stacks from the bonus table.
        // Without a bonus the result for a seed is the same as before bonuses existed.
        // With a loot level the result is brought down to what the map gives (Economy.LootLevels);
        // odds = the control panel (Economy.LootControl), one more thing comes from the better table if there is one;
        // wishes = goods a quest is waiting for (Economy.LootWishes).
        public static ContainerLoot Roll(LootTable table, int minItems, int maxItems, System.Random random,
            IReadOnlyList<LootEntry> guaranteed = null, LootBonus bonus = default, int columns = Columns, int rows = Rows,
            Economy.LootLevel level = null, Economy.LootSource source = Economy.LootSource.Crate,
            IReadOnlyList<ItemDefinition> wishes = null, Economy.LootOdds odds = null)
        {
            var rolled = new List<ItemStack>();

            if (guaranteed != null)
            {
                foreach (LootEntry entry in guaranteed)
                {
                    if (entry.item == null || random.NextDouble() > entry.weight)
                        continue;

                    int min = Mathf.Max(1, entry.minCount);
                    rolled.Add(new ItemStack(entry.item, random.Next(min, Mathf.Max(min, entry.maxCount) + 1)));
                }
            }

            int sure = rolled.Count;
            if (odds != null)
            {
                int more = odds.Extra(random);
                if (more > 0 && bonus.Active)
                    bonus = new LootBonus(bonus.Table, bonus.Min + more, bonus.Max + more);
                else if (more > 0 && maxItems > 0)
                {
                    minItems += more;
                    maxItems += more;
                }
            }
            if (table != null && maxItems > 0)
            {
                minItems = Mathf.Max(0, minItems);
                maxItems = Mathf.Max(minItems, maxItems);
                int wanted = rolled.Count + random.Next(minItems, maxItems + 1);
                int guard = 0;
                while (rolled.Count < wanted && guard++ < 40)
                    table.Roll(random, rolled, odds?.Rarities);

                if (rolled.Count > wanted)
                    rolled.RemoveRange(wanted, rolled.Count - wanted);
            }

            if (bonus.Active)
            {
                int wanted = rolled.Count + random.Next(bonus.Min, bonus.Max + 1);
                int guard = 0;
                while (rolled.Count < wanted && guard++ < 40)
                    bonus.Table.Roll(random, rolled, odds?.Rarities);
                if (rolled.Count > wanted)
                    rolled.RemoveRange(wanted, rolled.Count - wanted);
            }

            Economy.LootLevels.Apply(rolled, level, source, sure, table, random, odds);
            // first, so it always finds its place
            if (Economy.LootWishes.TryRoll(wishes, level, source, random, out ItemStack wish))
                rolled.Insert(0, wish);
            return FromStacks(rolled, columns, rows);
        }

        // For tests and fixed contents. Stacks that find no space are left out.
        public static ContainerLoot FromStacks(IEnumerable<ItemStack> stacks, int columns = Columns, int rows = Rows)
        {
            var loot = new ContainerLoot(columns, rows);
            foreach (ItemStack stack in stacks)
            {
                if (stack.IsEmpty || !loot.Grid.TryFindSpace(stack.Item, out int x, out int y, out bool rotated))
                    continue;

                loot.order.Add(loot.Grid.Place(stack.Item, stack.Count, x, y, rotated, hidden: true));
            }

            return loot;
        }

        // Advances the reveal. Returns the number of items that showed up during this call.
        public int Tick(float deltaTime, float revealSeconds)
        {
            if (FullyRevealed || deltaTime <= 0f)
                return 0;

            revealSeconds = Mathf.Max(0.05f, revealSeconds);
            progress += deltaTime;

            int revealed = 0;
            while (!FullyRevealed && progress >= revealSeconds)
            {
                progress -= revealSeconds;
                GridInventory.Entry entry = order[nextToReveal++];
                entry.Hidden = false;
                revealed++;
                Revealed?.Invoke(entry);
            }

            if (FullyRevealed)
                progress = 0f;
            return revealed;
        }

        // Moves a visible stack into the inventory. True if all of it fitted.
        public bool Take(GridInventory.Entry entry, GridInventory inventory)
        {
            if (entry == null || inventory == null || !Grid.Contains(entry) || entry.Hidden)
                return false;

            Grid.MoveTo(entry, inventory);
            return !Grid.Contains(entry);
        }

        // Takes every visible item that fits. Returns how many stacks were emptied.
        public int TakeAll(GridInventory inventory)
        {
            int taken = 0;
            foreach (GridInventory.Entry entry in new List<GridInventory.Entry>(Grid.Entries))
                if (Take(entry, inventory))
                    taken++;
            return taken;
        }
    }
}
