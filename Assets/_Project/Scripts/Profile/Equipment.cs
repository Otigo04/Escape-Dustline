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
        StorageFull,
        // added with gear wear: the piece is broken and must be repaired first
        Broken
    }

    // What the player wears and carries into a raid: one item per slot. The item left storage when it was equipped.
    // Equipped gear is not lost when you die (placeholder rule, see docs/hub-plan.md).
    public class Equipment
    {
        readonly Dictionary<EquipSlot, ItemDefinition> slots = new Dictionary<EquipSlot, ItemDefinition>();
        // used-up durability per slot (GearWear); a slot without an entry is like new
        readonly Dictionary<EquipSlot, float> wear = new Dictionary<EquipSlot, float>();

        public event Action Changed;

        public ItemDefinition Get(EquipSlot slot) => slots.TryGetValue(slot, out ItemDefinition item) ? item : null;

        public ItemDefinition WeaponItem => Get(EquipSlot.Weapon);

        // The weapon data for the raid, or null if nothing (valid) is equipped. A broken weapon is not used.
        public WeaponDefinition Weapon => WeaponItem != null && !IsBroken(EquipSlot.Weapon) ? WeaponItem.Weapon : null;

        public float WearOf(EquipSlot slot) => wear.TryGetValue(slot, out float w) ? w : 0f;

        public bool IsBroken(EquipSlot slot) => Get(slot) != null && GearWear.IsBroken(WearOf(slot));

        public void SetWear(EquipSlot slot, float value)
        {
            value = GearWear.Clamp(value);
            if (Get(slot) == null || value <= 0f || !GearWear.Wears(slot))
                wear.Remove(slot);
            else
                wear[slot] = value;
            Changed?.Invoke();
        }

        // Wears out the weapon and the armor (not the backpack) by this share, after a raid.
        public void ApplyWear(float amount)
        {
            if (amount <= 0f)
                return;

            foreach (var pair in slots)
                if (pair.Value != null && GearWear.Wears(pair.Key))
                    wear[pair.Key] = GearWear.Clamp(WearOf(pair.Key) + amount * pair.Value.WearRate);
            Changed?.Invoke();
        }

        // The most damage the worn armor can absorb. 60 %: full late gear (plate, riot helmet, heavy boots) still more than
        // doubles the time to die (x2.5), but a raider squad stays a threat; at 80 % it took a raider 78 s (docs/mvp-check.md).
        public const float ArmorCap = 0.6f;

        // Share of damage absorbed by the worn armor. The pieces stack multiplicatively (each absorbs its share of what the
        // others let through), so every piece still counts on the way to the cap: 0.42, 0.22, 0.16 -> 62 % -> 60 %.
        public float DamageReduction
        {
            get
            {
                float through = 1f;
                foreach (var pair in slots)
                    if (pair.Key != EquipSlot.Weapon && pair.Value != null && !GearWear.IsBroken(WearOf(pair.Key)))
                        through *= 1f - Mathf.Clamp01(pair.Value.DamageReduction);
                return Mathf.Min(1f - through, ArmorCap);
            }
        }

        // What the worn pieces change besides armor, added up without caps (Raid.GearEffects has them). Broken gear does nothing.
        public GearModifiers Modifiers
        {
            get
            {
                GearModifiers sum = default;
                foreach (var pair in slots)
                    if (Works(pair.Key, pair.Value))
                        sum += pair.Value.Modifiers;
                return sum;
            }
        }

        // the gun it is about, broken or not (Unity objects: no ?.)
        WeaponDefinition HeldWeapon => WeaponItem != null ? WeaponItem.Weapon : null;

        static float MuzzleShare(ItemDefinition item) => item != null ? item.Suppression : 0f;

        // Worn, in one piece and, for a sight or suppressor, on a gun it fits.
        bool Works(EquipSlot slot, ItemDefinition item) =>
            item != null && !GearWear.IsBroken(WearOf(slot)) && (!WeaponFit.IsAttachment(slot) || WeaponFit.Fits(item, HeldWeapon));

        // The sight or suppressor that does something right now, null without one, when it is broken or does not fit.
        public ItemDefinition Attachment(EquipSlot slot)
        {
            ItemDefinition item = Get(slot);
            return WeaponFit.IsAttachment(slot) && Works(slot, item) ? item : null;
        }

        // It is on, but does not go on the gun in the hand.
        public bool IsMisfit(EquipSlot slot) => WeaponFit.IsAttachment(slot) && !WeaponFit.Fits(Get(slot), HeldWeapon);

        // The share of a shot's noise the suppressor swallows, 0 without one.
        public float Suppression => MuzzleShare(Attachment(EquipSlot.Muzzle));

        // The stacking rule on its own, for balance math: 1 - (1 - a)(1 - b)..., capped at ArmorCap.
        public static float Stack(params float[] pieces)
        {
            float through = 1f;
            foreach (float piece in pieces)
                through *= 1f - Mathf.Clamp01(piece);
            return Mathf.Min(1f - through, ArmorCap);
        }

        public IEnumerable<KeyValuePair<EquipSlot, ItemDefinition>> All => slots;

        // Moves one piece from storage into its slot. A piece that was worn there goes back into storage.
        public EquipResult Equip(ItemDefinition item, GridInventory storage)
        {
            if (item == null || !item.IsEquipment)
                return EquipResult.NotEquipment;

            // the least worn piece of this kind
            GridInventory.Entry entry = null;
            int index = -1;
            for (int i = 0; i < storage.Entries.Count; i++)
            {
                GridInventory.Entry e = storage.Entries[i];
                if (e.Item == item && !e.Hidden && (entry == null || e.Wear < entry.Wear))
                {
                    entry = e;
                    index = i;
                }
            }

            if (entry == null)
                return EquipResult.NotInStorage;
            if (GearWear.IsBroken(entry.Wear))
                return EquipResult.Broken;

            EquipSlot slot = item.EquipSlot;
            ItemDefinition previous = Get(slot);
            var old = new ItemStack(previous, 1, WearOf(slot));
            if (previous != null)
            {
                // The new piece frees a slot first, so test with it removed.
                GridInventory scratch = storage.Clone();
                scratch.TakeFrom(scratch.Entries[index], 1);
                if (scratch.Add(old) > 0)
                    return EquipResult.StorageFull;
            }

            float newWear = entry.Wear;
            storage.TakeFrom(entry, 1);
            if (previous != null)
                storage.Add(old);

            slots[slot] = item;
            SetWear(slot, newWear);
            return EquipResult.Ok;
        }

        public EquipResult Unequip(EquipSlot slot, GridInventory storage)
        {
            ItemDefinition item = Get(slot);
            if (item == null)
                return EquipResult.NotEquipment;

            var stack = new ItemStack(item, 1, WearOf(slot));
            if (storage.Clone().Add(stack) > 0)
                return EquipResult.StorageFull;

            storage.Add(stack);
            slots.Remove(slot);
            wear.Remove(slot);
            Changed?.Invoke();
            return EquipResult.Ok;
        }

        // Sets a slot directly (loading a save, new game). Ignores items that do not belong in the slot.
        // The piece is like new, or worn by the given share.
        public void Set(EquipSlot slot, ItemDefinition item, float wornShare = 0f)
        {
            if (item == null)
                slots.Remove(slot);
            else if (item.EquipSlot == slot)
                slots[slot] = item;
            else
                return;

            wornShare = GearWear.Clamp(wornShare);
            if (item == null || wornShare <= 0f)
                wear.Remove(slot);
            else
                wear[slot] = wornShare;

            Changed?.Invoke();
        }

        // Wears exactly what another set wears, with one Changed event. The raid works on such a copy.
        public void CopyFrom(Equipment other)
        {
            slots.Clear();
            wear.Clear();
            foreach (var pair in other.slots)
                if (pair.Value != null)
                    slots[pair.Key] = pair.Value;
            foreach (var pair in other.wear)
                if (slots.ContainsKey(pair.Key))
                    wear[pair.Key] = pair.Value;

            Changed?.Invoke();
        }

        public static string Describe(EquipResult result)
        {
            switch (result)
            {
                case EquipResult.NotEquipment: return "This cannot be equipped";
                case EquipResult.NotInStorage: return "You do not have this";
                case EquipResult.StorageFull: return "Your storage is full";
                case EquipResult.Broken: return "It is broken, repair it in the forge";
                default: return string.Empty;
            }
        }
    }
}
