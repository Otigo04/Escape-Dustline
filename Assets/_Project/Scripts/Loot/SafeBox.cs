using System.Collections.Generic;

namespace Dustline.Loot
{
    // The safe container (GDD: "Tod: Items im sicheren Container bleiben erhalten", T5 in docs/analyse-progression.md).
    // A small strip of cells that goes into every raid and keeps what lies in it, on death as on extraction. It stays filled
    // between raids, like a pocket that is never emptied. 4 cells at container level 1, one more per level (one row).
    public static class SafeBox
    {
        public const int Rows = 1;
        public const int StartSlots = 4;

        // Cells at this level of the container building (1 = start), the rule of BuildingLevels.SafeSlots.
        public static int Slots(int containerLevel) => BaseBuilding.BuildingLevels.SafeSlots(containerLevel);

        // Loot only: worn gear (weapons, armor, backpacks) does not go in. Its risk is part of a raid (GearLoss).
        // Quest items neither (questline masterplan 4.4): they have to be carried out.
        public static bool Allows(ItemDefinition item) => item != null && !item.IsEquipment && item.Category != ItemCategory.Quest;

        // What the raid added to the safe: per item, the count after minus the count before (never negative). It stays in the safe,
        // but counts as loot of the extraction (lootValue, XP). Supplies never count as loot.
        public static List<ItemStack> Gained(GridInventory before, GridInventory after)
        {
            var gained = new List<ItemStack>();
            if (after == null)
                return gained;

            var seen = new HashSet<ItemDefinition>();
            foreach (GridInventory.Entry e in after.Entries)
            {
                if (e.Hidden || e.Item == null || e.Item.IsSupply || !seen.Add(e.Item))
                    continue;

                int extra = after.CountOf(e.Item) - (before != null ? before.CountOf(e.Item) : 0);
                if (extra > 0)
                    gained.Add(new ItemStack(e.Item, extra));
            }

            return gained;
        }
    }
}
