using System;
using System.Collections.Generic;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Loot
{
    // A grid of cells, items take Width x Height cells (Tarkov style). Used for the backpack, containers, bodies, the ground
    // and the stash view. Plain C#, so it is tested without a scene.
    public class GridInventory
    {
        public sealed class Entry
        {
            public ItemDefinition Item;
            public int Count;
            public int X, Y;
            public bool Rotated;

            // Not searched yet: the item is not visible and cannot be moved.
            public bool Hidden;

            // Used-up share of the durability (gear only, 0 = like new). Worn pieces never merge with others.
            public float Wear;

            public int Width => Rotated ? Item.Height : Item.Width;
            public int Height => Rotated ? Item.Width : Item.Height;
            public ItemStack Stack => new ItemStack(Item, Count, Wear);

            public bool Covers(int x, int y) => x >= X && y >= Y && x < X + Width && y < Y + Height;
        }

        readonly List<Entry> entries = new List<Entry>();

        public GridInventory(int width, int height)
        {
            Width = Mathf.Max(1, width);
            Height = Mathf.Max(1, height);
        }

        public int Width { get; private set; }
        public int Height { get; private set; }
        // Which items may lie in here, null = everything (storage cases only take their kind of goods).
        public Predicate<ItemDefinition> Filter { get; set; }
        public bool Allows(ItemDefinition item) => item != null && (Filter == null || Filter(item));

        // Number of cells.
        public int Capacity => Width * Height;

        // Number of stacks in the grid.
        public int UsedSlots => entries.Count;

        public int UsedCells
        {
            get
            {
                int n = 0;
                foreach (Entry e in entries)
                    n += e.Width * e.Height;
                return n;
            }
        }

        public IReadOnlyList<Entry> Entries => entries;

        public event Action Changed;

        public Entry EntryAt(int x, int y)
        {
            foreach (Entry e in entries)
                if (e.Covers(x, y))
                    return e;
            return null;
        }

        public bool Contains(Entry entry) => entry != null && entries.Contains(entry);

        // True if a w x h block at (x, y) lies inside the grid and on free cells (ignored entries do not count).
        bool Free(int x, int y, int w, int h, Entry ignore, Entry ignore2 = null)
        {
            if (x < 0 || y < 0 || x + w > Width || y + h > Height)
                return false;

            foreach (Entry e in entries)
            {
                if (e == ignore || e == ignore2)
                    continue;

                if (x < e.X + e.Width && x + w > e.X && y < e.Y + e.Height && y + h > e.Y)
                    return false;
            }

            return true;
        }

        public bool Fits(ItemDefinition item, int x, int y, bool rotated, Entry ignore = null)
        {
            if (!Allows(item))
                return false;

            return Free(x, y, rotated ? item.Height : item.Width, rotated ? item.Width : item.Height, ignore);
        }

        // First free place, row by row. The item is turned only if it does not fit the normal way anywhere.
        public bool TryFindSpace(ItemDefinition item, out int x, out int y, out bool rotated)
        {
            for (int turn = 0; turn < 2; turn++)
            {
                rotated = turn == 1;
                if (rotated && item.Width == item.Height)
                    break;

                for (y = 0; y < Height; y++)
                    for (x = 0; x < Width; x++)
                        if (Fits(item, x, y, rotated))
                            return true;
            }

            x = y = 0;
            rotated = false;
            return false;
        }

        // Puts a new stack at exactly this place. Null if it does not fit there.
        public Entry Place(ItemDefinition item, int count, int x, int y, bool rotated, bool hidden = false)
        {
            if (item == null || count <= 0 || !Fits(item, x, y, rotated))
                return null;

            var entry = new Entry { Item = item, Count = Mathf.Min(count, item.MaxStack), X = x, Y = y, Rotated = rotated, Hidden = hidden };
            entries.Add(entry);
            Changed?.Invoke();
            return entry;
        }

        // Fills existing stacks first, then free space. Returns the amount that did not fit.
        public int Add(ItemDefinition item, int count)
        {
            if (item == null || count <= 0)
                return Mathf.Max(0, count);

            int remaining = count;
            foreach (Entry e in entries)
            {
                if (remaining <= 0)
                    break;
                if (e.Item != item || e.Hidden || e.Wear > 0f)
                    continue;

                int space = item.MaxStack - e.Count;
                if (space <= 0)
                    continue;

                int moved = Mathf.Min(space, remaining);
                e.Count += moved;
                remaining -= moved;
            }

            while (remaining > 0 && TryFindSpace(item, out int x, out int y, out bool rotated))
            {
                int moved = Mathf.Min(item.MaxStack, remaining);
                entries.Add(new Entry { Item = item, Count = moved, X = x, Y = y, Rotated = rotated });
                remaining -= moved;
            }

            if (remaining != count)
                Changed?.Invoke();

            return remaining;
        }

        // Adds a stack and keeps its wear: a worn piece gets a place of its own. Returns the amount that did not fit.
        public int Add(ItemStack stack)
        {
            if (stack.Wear <= 0f)
                return Add(stack.Item, stack.Count);
            if (stack.Item == null || stack.Count <= 0)
                return Mathf.Max(0, stack.Count);

            int remaining = stack.Count;
            while (remaining > 0 && TryFindSpace(stack.Item, out int x, out int y, out bool rotated))
            {
                entries.Add(new Entry { Item = stack.Item, Count = 1, X = x, Y = y, Rotated = rotated, Wear = stack.Wear });
                remaining--;
            }

            if (remaining != stack.Count)
                Changed?.Invoke();

            return remaining;
        }

        public bool CanFit(ItemDefinition item, int count)
        {
            if (item == null || count <= 0)
                return true;

            return Clone().Add(item, count) == 0;
        }

        public int CountOf(ItemDefinition item)
        {
            int total = 0;
            foreach (Entry e in entries)
                if (e.Item == item && !e.Hidden)
                    total += e.Count;
            return total;
        }

        // Removes up to count of the item, the last stacks first. Returns the amount removed.
        public int Remove(ItemDefinition item, int count)
        {
            if (item == null || count <= 0)
                return 0;

            int remaining = count;
            for (int i = entries.Count - 1; i >= 0 && remaining > 0; i--)
            {
                Entry e = entries[i];
                if (e.Item != item || e.Hidden)
                    continue;

                int taken = Mathf.Min(e.Count, remaining);
                e.Count -= taken;
                remaining -= taken;
                if (e.Count <= 0)
                    entries.RemoveAt(i);
            }

            if (remaining != count)
                Changed?.Invoke();

            return count - remaining;
        }

        // Takes pieces out of one stack. Returns the amount taken.
        public int TakeFrom(Entry entry, int count)
        {
            if (!Contains(entry) || count <= 0)
                return 0;

            int taken = Mathf.Min(entry.Count, count);
            entry.Count -= taken;
            if (entry.Count <= 0)
                entries.Remove(entry);
            Changed?.Invoke();
            return taken;
        }

        public void RemoveEntry(Entry entry)
        {
            if (entries.Remove(entry))
                Changed?.Invoke();
        }

        // ----- Ammunition -----

        public int CountAmmo(AmmoType type)
        {
            int total = 0;
            foreach (Entry e in entries)
                if (!e.Hidden && type != AmmoType.None && e.Item.AmmoType == type)
                    total += e.Count;
            return total;
        }

        // Takes up to count rounds for one kind of weapon, those that hurt this armor most first. Returns what was taken, kind by kind.
        public List<ItemStack> TakeAmmo(AmmoType type, int count, ArmorClass against = ArmorClass.None)
        {
            var taken = new List<ItemStack>();
            int remaining = count;
            var candidates = new List<Entry>();
            foreach (Entry e in entries)
                if (!e.Hidden && type != AmmoType.None && e.Item.AmmoType == type)
                    candidates.Add(e);
            candidates.Sort((a, b) => b.Item.AmmoDamageAgainst(against).CompareTo(a.Item.AmmoDamageAgainst(against)));

            foreach (Entry e in candidates)
            {
                if (remaining <= 0)
                    break;

                int part = Mathf.Min(e.Count, remaining);
                taken.Add(new ItemStack(e.Item, part));
                e.Count -= part;
                remaining -= part;
                if (e.Count <= 0)
                    entries.Remove(e);
            }

            if (remaining != count)
                Changed?.Invoke();

            return taken;
        }

        // First visible stack that matches.
        public Entry Find(Predicate<ItemDefinition> match)
        {
            foreach (Entry e in entries)
                if (!e.Hidden && match(e.Item))
                    return e;
            return null;
        }

        // ----- Moving (click the item, click the place) -----

        // Moves an entry of this grid to the clicked cell of target (the same or another grid). The item is placed so that it
        // covers the cell; equal items merge; a single item in the way swaps places. False if nothing changed.
        public bool MoveToCell(Entry entry, GridInventory target, int cellX, int cellY)
        {
            if (!Contains(entry) || entry.Hidden || target == null || cellX < 0 || cellY < 0 || cellX >= target.Width || cellY >= target.Height)
                return false;
            if (target != this && !target.Allows(entry.Item))
                return false;

            Entry other = target.EntryAt(cellX, cellY);
            if (other != null && other.Hidden)
                return false;

            if (other != null && other != entry && other.Item == entry.Item && other.Count < entry.Item.MaxStack && other.Wear <= 0f && entry.Wear <= 0f)
            {
                int moved = Mathf.Min(entry.Item.MaxStack - other.Count, entry.Count);
                other.Count += moved;
                entry.Count -= moved;
                if (entry.Count <= 0)
                    entries.Remove(entry);
                RaiseMove(target);
                return true;
            }

            // free place covering the clicked cell, first as the item lies now, then turned
            for (int turn = 0; turn < 2; turn++)
            {
                bool rotated = turn == 0 ? entry.Rotated : !entry.Rotated;
                int w = rotated ? entry.Item.Height : entry.Item.Width;
                int h = rotated ? entry.Item.Width : entry.Item.Height;
                Entry ignore = target == this ? entry : null;
                for (int dy = 0; dy < h; dy++)
                {
                    for (int dx = 0; dx < w; dx++)
                    {
                        int x = Mathf.Clamp(cellX - dx, 0, Mathf.Max(0, target.Width - w));
                        int y = Mathf.Clamp(cellY - dy, 0, Mathf.Max(0, target.Height - h));
                        if (!target.Free(x, y, w, h, ignore))
                            continue;

                        Transfer(entry, target, x, y, rotated);
                        return true;
                    }
                }
            }

            return other != null && other != entry && Swap(entry, target, other);
        }

        bool Swap(Entry a, GridInventory target, Entry b)
        {
            // b goes to the place of a, a to the place of b
            if (target != this && !Allows(b.Item))
                return false;
            if (!Free(a.X, a.Y, b.Width, b.Height, a, target == this ? b : null))
                return false;
            if (!target.Free(b.X, b.Y, a.Width, a.Height, b, target == this ? a : null))
                return false;

            int ax = a.X, ay = a.Y, bx = b.X, by = b.Y;
            // within one grid the two new areas must not overlap each other
            if (target == this && bx < ax + b.Width && bx + a.Width > ax && by < ay + b.Height && by + a.Height > ay)
                return false;

            if (target != this)
            {
                entries.Remove(a);
                target.entries.Remove(b);
                entries.Add(b);
                target.entries.Add(a);
            }

            a.X = bx;
            a.Y = by;
            b.X = ax;
            b.Y = ay;
            RaiseMove(target);
            return true;
        }

        void Transfer(Entry entry, GridInventory target, int x, int y, bool rotated)
        {
            if (target != this)
            {
                entries.Remove(entry);
                target.entries.Add(entry);
            }

            entry.X = x;
            entry.Y = y;
            entry.Rotated = rotated;
            RaiseMove(target);
        }

        void RaiseMove(GridInventory target)
        {
            Changed?.Invoke();
            if (target != this)
                target.Changed?.Invoke();
        }

        // Quick move to another grid: merges into equal stacks, then takes free space. Returns the number of pieces moved.
        public int MoveTo(Entry entry, GridInventory target) => MoveTo(entry, target, int.MaxValue);

        // The same with only a part of the stack.
        public int MoveTo(Entry entry, GridInventory target, int count)
        {
            if (!Contains(entry) || entry.Hidden || target == null || target == this || count <= 0 || !target.Allows(entry.Item))
                return 0;

            int wanted = Mathf.Min(entry.Count, count);
            int moved = wanted - target.Add(new ItemStack(entry.Item, wanted, entry.Wear));
            if (moved <= 0)
                return 0;

            entry.Count -= moved;
            if (entry.Count <= 0)
                entries.Remove(entry);
            Changed?.Invoke();
            return moved;
        }

        // Puts count pieces of a stack on a free place of this grid, as a stack of their own. Null if there is no free place,
        // or if nothing would stay behind.
        public Entry Split(Entry entry, int count)
        {
            if (!Contains(entry) || entry.Hidden || count <= 0 || count >= entry.Count
                || !TryFindSpace(entry.Item, out int x, out int y, out bool rotated))
                return null;

            var part = new Entry { Item = entry.Item, Count = count, X = x, Y = y, Rotated = rotated, Wear = entry.Wear };
            entry.Count -= count;
            entries.Add(part);
            Changed?.Invoke();
            return part;
        }

        // Turns an item by a quarter where it lies, or at the next free place.
        public bool Rotate(Entry entry)
        {
            if (!Contains(entry) || entry.Hidden || entry.Item.Width == entry.Item.Height)
                return false;

            bool rotated = !entry.Rotated;
            int w = rotated ? entry.Item.Height : entry.Item.Width;
            int h = rotated ? entry.Item.Width : entry.Item.Height;
            int x = Mathf.Clamp(entry.X, 0, Mathf.Max(0, Width - w));
            int y = Mathf.Clamp(entry.Y, 0, Mathf.Max(0, Height - h));
            bool found = Free(x, y, w, h, entry);
            for (int yy = 0; yy < Height && !found; yy++)
                for (int xx = 0; xx < Width && !found; xx++)
                    if (Free(xx, yy, w, h, entry))
                    {
                        x = xx;
                        y = yy;
                        found = true;
                    }

            if (!found)
                return false;

            Transfer(entry, this, x, y, rotated);
            return true;
        }

        // ----- Whole grid -----

        public GridInventory Clone()
        {
            var copy = new GridInventory(Width, Height) { Filter = Filter };
            foreach (Entry e in entries)
                copy.entries.Add(new Entry { Item = e.Item, Count = e.Count, X = e.X, Y = e.Y, Rotated = e.Rotated, Hidden = e.Hidden, Wear = e.Wear });
            return copy;
        }

        public List<ItemStack> Snapshot()
        {
            var result = new List<ItemStack>(entries.Count);
            foreach (Entry e in entries)
                result.Add(e.Stack);
            return result;
        }

        public List<ItemStack> TakeAll()
        {
            List<ItemStack> taken = Snapshot();
            if (taken.Count == 0)
                return taken;

            entries.Clear();
            Changed?.Invoke();
            return taken;
        }

        // Replaces the content with a copy of another grid, keeping this object (and its listeners).
        public void CopyFrom(GridInventory source)
        {
            Width = source.Width;
            Height = source.Height;
            entries.Clear();
            foreach (Entry e in source.entries)
                entries.Add(new Entry { Item = e.Item, Count = e.Count, X = e.X, Y = e.Y, Rotated = e.Rotated, Hidden = e.Hidden, Wear = e.Wear });
            Changed?.Invoke();
        }

        // Packs everything again: big things first, then by kind, rarity and name. Stacks that fit together merge.
        // Tried on a copy first: a nearly full grid may not pack again in the new order, and nothing may get lost.
        // False (and nothing changed) if it does not fit, or while something in here is not searched yet.
        public bool Sort()
        {
            foreach (Entry e in entries)
                if (e.Hidden)
                    return false;

            GridInventory sorted = Clone();
            if (!sorted.Pack(sorted.TakeAll()))
                return false;
            CopyFrom(sorted);
            return true;
        }

        // Fills an empty grid with these stacks. A tight one may only work in another order, so there are three tries.
        // False if none did; the grid is empty again then.
        public bool Pack(List<ItemStack> stacks)
        {
            for (int order = 0; order < 3; order++)
            {
                stacks.Sort((a, b) => InOrder(a, b, order));
                bool all = true;
                foreach (ItemStack stack in stacks)
                    if (Add(stack) > 0)
                    {
                        all = false;
                        break;
                    }
                if (all)
                    return true;
                TakeAll();
            }
            return false;
        }

        // 0: big ones first, 1: long ones first, 2: high ones first. Then by kind, rarity and name.
        static int InOrder(ItemStack a, ItemStack b, int order)
        {
            int Size(ItemDefinition i) => order == 0 ? i.Width * i.Height
                : order == 1 ? Mathf.Max(i.Width, i.Height) * 100 + i.Width * i.Height : i.Height * 100 + i.Width;
            int bySize = Size(b.Item).CompareTo(Size(a.Item));
            if (bySize != 0)
                return bySize;
            int byKind = a.Item.Category.CompareTo(b.Item.Category);
            if (byKind != 0)
                return byKind;
            int byRarity = b.Item.Rarity.CompareTo(a.Item.Rarity);
            if (byRarity != 0)
                return byRarity;
            int byName = string.Compare(a.Item.DisplayName, b.Item.DisplayName, StringComparison.Ordinal);
            return byName != 0 ? byName : a.Wear.CompareTo(b.Wear);
        }

        // Changes the size (another backpack). Items that stay inside keep their place, the rest moves to free space.
        // Returns what does not fit any more.
        public List<ItemStack> Resize(int width, int height)
        {
            var overflow = new List<ItemStack>();
            width = Mathf.Max(1, width);
            height = Mathf.Max(1, height);
            if (width == Width && height == Height)
                return overflow;

            Width = width;
            Height = height;
            var outside = entries.FindAll(e => e.X + e.Width > width || e.Y + e.Height > height);
            foreach (Entry e in outside)
                entries.Remove(e);

            foreach (Entry e in outside)
            {
                if (TryFindSpace(e.Item, out int x, out int y, out bool rotated))
                {
                    e.X = x;
                    e.Y = y;
                    e.Rotated = rotated;
                    entries.Add(e);
                }
                else
                {
                    overflow.Add(e.Stack);
                }
            }

            Changed?.Invoke();
            return overflow;
        }
    }
}
