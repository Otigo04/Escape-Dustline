using System;
using Dustline.Loot;
using Dustline.Profile;

namespace Dustline.Save
{
    // Losing worn gear in a death (Profile.GearLoss has the numbers), and the pistol nobody is ever left without.
    public partial class GameState
    {
        const string StartAmmoId = "ammo_pistol";
        const int LentRounds = 30;

        // Decides what a death in the running raid costs. Drawn and saved when the raid starts, so closing the app gives the
        // same result as dying, and starting the game again does not roll again. 0 = no raid, or a file from before.
        public int RaidSeed { get; set; }

        // What the raid cost that never ended, for the camp to tell once with AbandonedRaidNotice (not saved).
        public GearLossReport AbandonedLoss { get; private set; }

        // How many of the player's start pistols were lent by the camp. They sell for nothing, so dying is no income.
        public int LentPistols { get; private set; }

        // Takes the pieces the player loses by dying and lends a pistol if no usable weapon is left. Call it after the wear of
        // the death and after the packed backpack was emptied: a lost backpack shrinks the grid.
        public GearLossReport LoseGear(ItemCatalog items)
        {
            var report = new GearLossReport();
            int seed = RaidSeed != 0 ? RaidSeed : unchecked(Profile.TotalXp * 31 + Stats.raids * 7919 + Wallet.Coins);

            // the start pistol does not go when it is the last usable weapon: it would only come right back
            ItemDefinition held = Equipment.WeaponItem;
            bool lastPistol = held != null && held.Id == StartWeaponId && !HasSpareWeapon();
            var lost = GearLoss.Roll(Equipment, Profile.Level, new Random(seed), lastPistol ? EquipSlot.Weapon : EquipSlot.None);

            foreach (EquipSlot slot in GearLoss.Slots)
            {
                ItemDefinition item = Equipment.Get(slot);
                if (item != null)
                    (lost.Contains(slot) ? report.Lost : report.Kept).Add(new ItemStack(item, 1, Equipment.WearOf(slot)));
            }

            foreach (EquipSlot slot in lost)
                Equipment.Set(slot, null);
            // a sight or suppressor rolls for itself; what is left of a lost gun goes into the storage
            if (lost.Contains(EquipSlot.Weapon))
                foreach (EquipSlot slot in new[] { EquipSlot.Optic, EquipSlot.Muzzle })
                    PutAway(slot);

            foreach (ItemStack stack in report.Lost)
                ForgetLent(stack.Item);
            report.Lent = LendWeapon(items);
            return report;
        }

        // Gives the start pistol, with rounds if there are none, to a player who has no weapon that works: neither in the hand
        // nor put away. A broken one in the hand goes into the storage. Returns the pistol, or null if none was needed.
        // withRounds false: a loaded file, the raid itself hands out rounds to whoever has none (RaidManager.PackBackpack).
        public ItemDefinition LendWeapon(ItemCatalog items, bool withRounds = true)
        {
            bool armed = Equipment.WeaponItem != null && !Equipment.IsBroken(EquipSlot.Weapon);
            if (armed || HasSpareWeapon() || items == null || !items.TryGet(StartWeaponId, out ItemDefinition pistol))
                return null;

            PutAway(EquipSlot.Weapon);
            Equipment.Set(EquipSlot.Weapon, pistol);
            LentPistols++;
            if (withRounds && items.TryGet(StartAmmoId, out ItemDefinition rounds) && CountOwned(rounds) + Backpack.CountOf(rounds) + SafeBox.CountOf(rounds) == 0)
                KeepPacked(new ItemStack(rounds, LentRounds));
            RaiseChanged();
            return pistol;
        }

        void PutAway(EquipSlot slot)
        {
            ItemDefinition item = Equipment.Get(slot);
            if (item == null)
                return;
            var stack = new ItemStack(item, 1, Equipment.WearOf(slot));
            Equipment.Set(slot, null);
            KeepItem(stack);
        }

        void KeepPacked(ItemStack stack)
        {
            int left = Backpack.Add(stack);
            if (left > 0)
                KeepItem(new ItemStack(stack.Item, left, stack.Wear));
        }

        // A weapon that works and could be put on, in the storage or the backpack.
        bool HasSpareWeapon()
        {
            foreach (GridInventory grid in new[] { Storage, Backpack })
                foreach (GridInventory.Entry e in grid.Entries)
                    if (e.Item.IsEquipment && e.Item.EquipSlot == EquipSlot.Weapon && !GearWear.IsBroken(e.Wear))
                        return true;
            return false;
        }

        int PistolsOwned(ItemDefinition pistol) =>
            CountOwned(pistol) + Backpack.CountOf(pistol) + (Equipment.WeaponItem == pistol ? 1 : 0);

        // After pistols are gone: no more of them can be lent than there are.
        void ForgetLent(ItemDefinition item)
        {
            if (LentPistols > 0 && item.Id == StartWeaponId)
                LentPistols = Math.Min(LentPistols, PistolsOwned(item));
        }

        // How many of these pieces the traders pay for: lent pistols are the last ones that go.
        int PaidPieces(ItemDefinition item, int count) =>
            LentPistols > 0 && item.Id == StartWeaponId ? Math.Min(count, Math.Max(0, PistolsOwned(item) - LentPistols)) : count;
    }
}
