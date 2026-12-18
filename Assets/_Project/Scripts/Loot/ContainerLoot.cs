using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Loot
{
    // The contents of one container while it is searched: the items are rolled once, then they show up one after another
    // (Tarkov style), each after the reveal time, and the player takes what shows up. Plain C#, so it is tested without a scene.
    public class ContainerLoot
    {
        public sealed class Slot
        {
            public ItemStack Stack;
            public bool Revealed;
            public bool Taken;

            public bool IsAvailable => Revealed && !Taken && !Stack.IsEmpty;
        }

        readonly List<Slot> slots = new List<Slot>();
        int nextToReveal;
        float progress;

        public IReadOnlyList<Slot> Slots => slots;

        // Reveal time passed for the item that is shown next (seconds).
        public float Progress => progress;

        public bool FullyRevealed => nextToReveal >= slots.Count;

        // Number of items that are shown and not taken yet.
        public int AvailableCount
        {
            get
            {
                int n = 0;
                foreach (Slot slot in slots)
                    if (slot.IsAvailable)
                        n++;
                return n;
            }
        }

        // True when everything is revealed and taken.
        public bool IsEmpty
        {
            get
            {
                foreach (Slot slot in slots)
                    if (!slot.Taken && !slot.Stack.IsEmpty)
                        return false;
                return true;
            }
        }

        // Fires with the slot index when an item shows up.
        public event Action<int> Revealed;
        public event Action Changed;

        // Rolls the table until between minItems and maxItems stacks are there (never fewer than minItems).
        public static ContainerLoot Roll(LootTable table, int minItems, int maxItems, System.Random random)
        {
            var loot = new ContainerLoot();
            if (table == null)
                return loot;

            minItems = Mathf.Max(1, minItems);
            maxItems = Mathf.Max(minItems, maxItems);
            int wanted = random.Next(minItems, maxItems + 1);

            var rolled = new List<ItemStack>();
            int guard = 0;
            while (rolled.Count < wanted && guard++ < 40)
                table.Roll(random, rolled);

            if (rolled.Count > wanted)
                rolled.RemoveRange(wanted, rolled.Count - wanted);

            foreach (ItemStack stack in rolled)
                loot.slots.Add(new Slot { Stack = stack });
            return loot;
        }

        // For tests and fixed contents.
        public static ContainerLoot FromStacks(IEnumerable<ItemStack> stacks)
        {
            var loot = new ContainerLoot();
            foreach (ItemStack stack in stacks)
                loot.slots.Add(new Slot { Stack = stack });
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
                int index = nextToReveal++;
                slots[index].Revealed = true;
                revealed++;
                Revealed?.Invoke(index);
            }

            if (FullyRevealed)
                progress = 0f;
            if (revealed > 0)
                Changed?.Invoke();
            return revealed;
        }

        // Moves a revealed item into the inventory. Returns true if everything fitted (a partial take leaves the rest in the slot).
        public bool Take(int index, Inventory inventory)
        {
            if (index < 0 || index >= slots.Count || inventory == null)
                return false;

            Slot slot = slots[index];
            if (!slot.IsAvailable)
                return false;

            int left = inventory.Add(slot.Stack.Item, slot.Stack.Count);
            if (left >= slot.Stack.Count)
                return false;

            if (left > 0)
            {
                slot.Stack.Count = left;
                Changed?.Invoke();
                return false;
            }

            slot.Taken = true;
            Changed?.Invoke();
            return true;
        }

        // Takes every available item that fits. Returns how many slots were emptied.
        public int TakeAll(Inventory inventory)
        {
            int taken = 0;
            for (int i = 0; i < slots.Count; i++)
                if (slots[i].IsAvailable && Take(i, inventory))
                    taken++;
            return taken;
        }
    }
}
