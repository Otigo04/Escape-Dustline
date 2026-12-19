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
        NoRoom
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

            int index = IndexOf(inBackpack ? backpack : other, entry);

            ItemDefinition item = entry.Item;
            ItemDefinition previous = gear.Get(item.EquipSlot);

            GridInventory testPack = backpack.Clone();
            GridInventory testOther = other.Clone();
            GridInventory.Entry testEntry = (inBackpack ? testPack : testOther).Entries[index];
            if (!Swap(testPack, testOther, testEntry, previous))
                return RaidGearResult.NoRoom;

            Swap(backpack, other, entry, previous);
            gear.Set(item.EquipSlot, item);
            return RaidGearResult.Ok;
        }

        // Takes a piece of armor off. Weapon and backpack are only swapped, never taken off.
        public static RaidGearResult TakeOff(Equipment gear, GridInventory backpack, GridInventory other, EquipSlot slot)
        {
            if (slot != EquipSlot.Head && slot != EquipSlot.Body && slot != EquipSlot.Feet)
                return RaidGearResult.NotRemovable;

            ItemDefinition worn = gear.Get(slot);
            if (worn == null)
                return RaidGearResult.NothingWorn;

            if (!Store(backpack.Clone(), other.Clone(), worn))
                return RaidGearResult.NoRoom;

            Store(backpack, other, worn);
            gear.Set(slot, null);
            return RaidGearResult.Ok;
        }

        // Takes the entry out of its grid, resizes the backpack if it is one, then stores the piece that was worn.
        static bool Swap(GridInventory backpack, GridInventory other, GridInventory.Entry entry, ItemDefinition previous)
        {
            ItemDefinition item = entry.Item;
            (backpack.Contains(entry) ? backpack : other).TakeFrom(entry, 1);

            if (item.EquipSlot == EquipSlot.Backpack)
            {
                var size = Loadout.SizeFor(item);
                foreach (ItemStack stack in backpack.Resize(size.x, size.y))
                    if (other.Add(stack.Item, stack.Count) > 0)
                        return false;
            }

            return previous == null || Store(backpack, other, previous);
        }

        static bool Store(GridInventory backpack, GridInventory other, ItemDefinition item) =>
            backpack.Add(item, 1) == 0 || other.Add(item, 1) == 0;

        static int IndexOf(GridInventory grid, GridInventory.Entry entry)
        {
            for (int i = 0; i < grid.Entries.Count; i++)
                if (grid.Entries[i] == entry)
                    return i;

            return -1;
        }
    }
}
