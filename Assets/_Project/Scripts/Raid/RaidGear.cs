using Dustline.Loot;
using Dustline.Profile;

namespace Dustline.Raid
{
    public enum RaidGearResult
    {
        Ok,
        NotEquipment,
        NotRemovable,
        NothingWorn,
        NoRoom,
        // added with gear wear: a broken piece cannot be put on
        Broken
    }

    // Changing gear in the middle of a raid. Pure logic on the grids: nothing may get lost, so every change is first tried on
    // copies and only done for real if it works. The worn piece goes into the backpack, or to the other side (ground, container).
    public static class RaidGear
    {
        // Puts the piece of this entry on. The piece that was worn there moves into the backpack or to the other side.
        // A new backpack changes the size of the grid, what no longer fits moves to the other side.
        public static RaidGearResult Equip(Equipment gear, GridInventory backpack, GridInventory other, GridInventory.Entry entry)
        {
            if (entry == null || entry.Hidden || entry.Item == null || !entry.Item.IsEquipment)
                return RaidGearResult.NotEquipment;

            bool inBackpack = backpack.Contains(entry);
            if (!inBackpack && !other.Contains(entry))
                return RaidGearResult.NotEquipment;

            if (GearWear.IsBroken(entry.Wear))
                return RaidGearResult.Broken;

            int index = IndexOf(inBackpack ? backpack : other, entry);

            ItemDefinition item = entry.Item;
            ItemDefinition previous = gear.Get(item.EquipSlot);
            // the piece keeps its wear in both directions
            var old = new ItemStack(previous, 1, gear.WearOf(item.EquipSlot));
            float wear = entry.Wear;

            GridInventory testPack = backpack.Clone();
            GridInventory testOther = other.Clone();
            GridInventory.Entry testEntry = (inBackpack ? testPack : testOther).Entries[index];
            if (!Swap(testPack, testOther, testEntry, old))
                return RaidGearResult.NoRoom;

            Swap(backpack, other, entry, old);
            gear.Set(item.EquipSlot, item, wear);
            return RaidGearResult.Ok;
        }

        // Takes a piece of armor or the sight or suppressor off. Weapon and backpack are only swapped, never taken off.
        public static RaidGearResult TakeOff(Equipment gear, GridInventory backpack, GridInventory other, EquipSlot slot)
        {
            if (slot != EquipSlot.Head && slot != EquipSlot.Body && slot != EquipSlot.Feet && !WeaponFit.IsAttachment(slot))
                return RaidGearResult.NotRemovable;

            ItemDefinition worn = gear.Get(slot);
            if (worn == null)
                return RaidGearResult.NothingWorn;

            var piece = new ItemStack(worn, 1, gear.WearOf(slot));
            if (!Store(backpack.Clone(), other.Clone(), piece))
                return RaidGearResult.NoRoom;

            Store(backpack, other, piece);
            gear.Set(slot, null);
            return RaidGearResult.Ok;
        }

        // Takes the entry out of its grid, resizes the backpack if it is one, then stores the piece that was worn.
        static bool Swap(GridInventory backpack, GridInventory other, GridInventory.Entry entry, ItemStack previous)
        {
            ItemDefinition item = entry.Item;
            (backpack.Contains(entry) ? backpack : other).TakeFrom(entry, 1);

            if (item.EquipSlot == EquipSlot.Backpack)
            {
                var size = Loadout.SizeFor(item);
                foreach (ItemStack stack in backpack.Resize(size.x, size.y))
                    if (other.Add(stack) > 0)
                        return false;
            }

            return previous.Item == null || Store(backpack, other, previous);
        }

        static bool Store(GridInventory backpack, GridInventory other, ItemStack piece) =>
            backpack.Add(piece) == 0 || other.Add(piece) == 0;

        static int IndexOf(GridInventory grid, GridInventory.Entry entry)
        {
            for (int i = 0; i < grid.Entries.Count; i++)
                if (grid.Entries[i] == entry)
                    return i;

            return -1;
        }
    }
}
