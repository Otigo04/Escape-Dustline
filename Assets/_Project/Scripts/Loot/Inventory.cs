using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Loot
{
    public struct ItemStack
    {
        public ItemDefinition Item;
        public int Count;
        // Share of the durability that is used up (gear only): 0 = like new, 1 = broken. See Profile/GearWear.
        public float Wear;

        public ItemStack(ItemDefinition item, int count, float wear = 0f)
        {
            Item = item;
            Count = count;
            Wear = wear;
        }

        public bool IsEmpty => Item == null || Count <= 0;
    }

    // Fixed number of slots, stackable items. No Unity lifecycle, so it can be tested without a scene.
    public class Inventory
    {
        readonly ItemStack[] slots;

        public Inventory(int capacity)
        {
            slots = new ItemStack[Mathf.Max(1, capacity)];
        }

        public int Capacity => slots.Length;

        public event Action Changed;

        public ItemStack GetSlot(int index) => slots[index];

        public int UsedSlots
        {
            get
            {
                int used = 0;
                foreach (ItemStack slot in slots)
                    if (!slot.IsEmpty)
                        used++;
                return used;
            }
        }

        public int CountOf(ItemDefinition item)
        {
            int total = 0;
            foreach (ItemStack slot in slots)
                if (!slot.IsEmpty && slot.Item == item)
                    total += slot.Count;
            return total;
        }

        // True if the whole amount fits.
        public bool CanFit(ItemDefinition item, int count)
        {
            if (item == null || count <= 0)
                return true;

            long room = 0;
            foreach (ItemStack slot in slots)
            {
                if (slot.IsEmpty)
                    room += item.MaxStack;
                else if (slot.Item == item)
                    room += item.MaxStack - slot.Count;
            }

            return room >= count;
        }

        // Fills existing stacks first, then empty slots. Returns the amount that did not fit.
        public int Add(ItemDefinition item, int count)
        {
            if (item == null || count <= 0)
                return Mathf.Max(0, count);

            int remaining = count;

            for (int i = 0; i < slots.Length && remaining > 0; i++)
            {
                if (slots[i].IsEmpty || slots[i].Item != item)
                    continue;

                int space = item.MaxStack - slots[i].Count;
                if (space <= 0)
                    continue;

                int moved = Mathf.Min(space, remaining);
                slots[i].Count += moved;
                remaining -= moved;
            }

            for (int i = 0; i < slots.Length && remaining > 0; i++)
            {
                if (!slots[i].IsEmpty)
                    continue;

                int moved = Mathf.Min(item.MaxStack, remaining);
                slots[i] = new ItemStack(item, moved);
                remaining -= moved;
            }

            if (remaining != count)
                Changed?.Invoke();

            return remaining;
        }

        // Removes up to count of the item, emptying the last stacks first. Returns the amount actually removed.
        public int Remove(ItemDefinition item, int count)
        {
            if (item == null || count <= 0)
                return 0;

            int remaining = count;
            for (int i = slots.Length - 1; i >= 0 && remaining > 0; i--)
            {
                if (slots[i].IsEmpty || slots[i].Item != item)
                    continue;

                int taken = Mathf.Min(slots[i].Count, remaining);
                slots[i].Count -= taken;
                remaining -= taken;

                if (slots[i].Count <= 0)
                    slots[i] = default;
            }

            int removed = count - remaining;
            if (removed > 0)
                Changed?.Invoke();

            return removed;
        }

        // Non-empty stacks as a copy.
        public List<ItemStack> Snapshot()
        {
            var result = new List<ItemStack>();
            foreach (ItemStack slot in slots)
                if (!slot.IsEmpty)
                    result.Add(slot);
            return result;
        }

        // Replaces the whole content in one step (the stash view writes itself back). Returns what did not fit.
        public List<ItemStack> ReplaceAll(IEnumerable<ItemStack> stacks)
        {
            var overflow = new List<ItemStack>();
            Array.Clear(slots, 0, slots.Length);
            int i = 0;
            foreach (ItemStack stack in stacks)
            {
                if (stack.IsEmpty)
                    continue;

                if (i < slots.Length)
                    slots[i++] = stack;
                else
                    overflow.Add(stack);
            }

            Changed?.Invoke();
            return overflow;
        }

        // Removes everything and returns what was inside.
        public List<ItemStack> TakeAll()
        {
            List<ItemStack> taken = Snapshot();
            if (taken.Count == 0)
                return taken;

            Array.Clear(slots, 0, slots.Length);
            Changed?.Invoke();
            return taken;
        }
    }
}
