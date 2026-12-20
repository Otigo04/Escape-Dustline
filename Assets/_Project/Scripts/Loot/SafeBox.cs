namespace Dustline.Loot
{
    // The safe container (GDD: "Tod: Items im sicheren Container bleiben erhalten", T5 in docs/analyse-progression.md).
    // A small strip of cells that goes into every raid and keeps what lies in it, on death as on extraction. It stays filled
    // between raids, like a pocket that is never emptied. 4 cells at container level 1, one more per level (one row).
    public static class SafeBox
    {
        public const int Rows = 1;
        public const int StartSlots = 4;

        // Cells at this level of the container building (1 = start). Same rule as BuildingLevels.SafeSlots.
        public static int Slots(int containerLevel) => StartSlots + System.Math.Max(0, containerLevel - 1);

        // Loot only: worn gear (weapons, armor, backpacks) does not go in. Gear is never lost anyway.
        public static bool Allows(ItemDefinition item) => item != null && !item.IsEquipment;
    }
}
