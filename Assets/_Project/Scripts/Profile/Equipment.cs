using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Profile
{
    public enum EquipResult
    {
        Ok,
        NotEquipment,
        NotInStorage,
        StorageFull
    }

    // What the player wears and carries into a raid: one item per slot. The item left storage when it was equipped.
    // Equipped gear is not lost when you die (placeholder rule, see docs/hub-plan.md).
    public class Equipment
    {
        readonly Dictionary<EquipSlot, ItemDefinition> slots = new Dictionary<EquipSlot, ItemDefinition>();

        public event Action Changed;

        public ItemDefinition Get(EquipSlot slot) => slots.TryGetValue(slot, out ItemDefinition item) ? item : null;

        public ItemDefinition WeaponItem => Get(EquipSlot.Weapon);

        // The weapon data for the raid, or null if nothing (valid) is equipped.
        public WeaponDefinition Weapon => WeaponItem != null ? WeaponItem.Weapon : null;

        // Total share of damage absorbed by the worn armor, capped at 0.8.
        public float DamageReduction
        {
            get
            {
                float total = 0f;
                foreach (var pair in slots)
                    if (pair.Key != EquipSlot.Weapon && pair.Value != null)
                        total += pair.Value.DamageReduction;
                return Mathf.Min(total, 0.8f);
            }
        }

        public IEnumerable<KeyValuePair<EquipSlot, ItemDefinition>> All => slots;

        // Moves one piece from storage into its slot. A piece that was worn there goes back into storage.
        public EquipResult Equip(ItemDefinition item, Inventory storage)
        {
            if (item == null || !item.IsEquipment)
                return EquipResult.NotEquipment;

            if (storage.CountOf(item) < 1)
                return EquipResult.NotInStorage;

            ItemDefinition previous = Get(item.EquipSlot);
            if (previous != null)
            {
                // The new piece frees a slot first, so test with it removed.
                var scratch = new Inventory(storage.Capacity);
                foreach (ItemStack stack in storage.Snapshot())
                    scratch.Add(stack.Item, stack.Count);
                scratch.Remove(item, 1);
                if (!scratch.CanFit(previous, 1))
                    return EquipResult.StorageFull;
            }

            storage.Remove(item, 1);
            if (previous != null)
                storage.Add(previous, 1);

            slots[item.EquipSlot] = item;
            Changed?.Invoke();
            return EquipResult.Ok;
        }

        public EquipResult Unequip(EquipSlot slot, Inventory storage)
        {
            ItemDefinition item = Get(slot);
            if (item == null)
                return EquipResult.NotEquipment;

            if (!storage.CanFit(item, 1))
                return EquipResult.StorageFull;

            storage.Add(item, 1);
            slots.Remove(slot);
            Changed?.Invoke();
            return EquipResult.Ok;
        }

        // Sets a slot directly (loading a save, new game). Ignores items that do not belong in the slot.
        public void Set(EquipSlot slot, ItemDefinition item)
        {
            if (item == null)
                slots.Remove(slot);
            else if (item.EquipSlot == slot)
                slots[slot] = item;
            else
                return;

            Changed?.Invoke();
        }

        // Wears exactly what another set wears, with one Changed event. The raid works on such a copy.
        public void CopyFrom(Equipment other)
        {
            slots.Clear();
            foreach (var pair in other.slots)
                if (pair.Value != null)
                    slots[pair.Key] = pair.Value;

            Changed?.Invoke();
        }

        public static string Describe(EquipResult result)
        {
            switch (result)
            {
                case EquipResult.NotEquipment: return "This cannot be equipped";
                case EquipResult.NotInStorage: return "You do not have this";
                case EquipResult.StorageFull: return "Your storage is full";
                default: return string.Empty;
            }
        }
    }
}
