using System;

namespace Dustline.BaseBuilding
{
    // The upgrade table of the camp buildings (docs/analyse-progression.md, F4; T4 / B5).
    // Level 1 is what every camp starts with, level 10 is the top. Values are data, the sim in
    // tools/economy/sim/config.js (scenario "fix") uses the same numbers.
    public static class BuildingLevels
    {
        public const int MaxLevel = 10;

        // Ids of the buildings that can be upgraded. The dealers grow with their trader rank instead.
        // The workbench (W3) joins this list when it exists.
        public static readonly string[] Upgradable = { "storage", "weapon_forge", "armor_forge", "container" };

        // Build time in minutes to reach a level (index = target level).
        static readonly int[] Minutes = { 0, 0, 5, 30, 120, 240, 480, 720, 960, 1200, 1440 };

        // Player level needed to start the upgrade to a level (index = target level).
        static readonly int[] PlayerLevelGate = { 0, 0, 2, 4, 7, 10, 14, 19, 25, 31, 38 };

        // Materials as second cost: about 10 % of the coin price in goods (6 % metal, 4 % electronics).
        public const string MetalId = "metal";
        public const string ElectronicsId = "electronics";
        const int MetalValue = 5;
        const int ElectronicsValue = 12;

        // A skip costs one crystal for every started quarter hour that is left.
        public const int SkipSecondsPerCrystal = 15 * 60;

        public static bool IsUpgradable(string id) => Array.IndexOf(Upgradable, id) >= 0;

        // Coins to reach a level: 500 x 1.75^(L-2), so 500 / 875 / 1531 / ... / 43980.
        public static int CoinCost(int level) =>
            level < 2 || level > MaxLevel ? 0 : (int)Math.Round(500.0 * Math.Pow(1.75, level - 2));

        public static long Seconds(int level) => level < 2 || level > MaxLevel ? 0 : Minutes[level] * 60L;

        public static int RequiredPlayerLevel(int level) => level < 2 || level > MaxLevel ? 0 : PlayerLevelGate[level];

        public static int MetalCost(int level) => level < 2 ? 0 : Math.Max(1, (int)Math.Round(CoinCost(level) * 0.06 / MetalValue));

        public static int ElectronicsCost(int level) => level < 2 ? 0 : Math.Max(1, (int)Math.Round(CoinCost(level) * 0.04 / ElectronicsValue));

        public static int SkipCrystals(long secondsLeft) =>
            secondsLeft <= 0 ? 0 : (int)((secondsLeft + SkipSecondsPerCrystal - 1) / SkipSecondsPerCrystal);

        // ----- What a level does -----

        // Storage: twelve columns, two rows more per level (12 x 12 = 144 cells at level 1, 12 x 30 = 360 at level 10). As wide
        // as fits every screen beside the backpack, so it only ever scrolls down.
        public const int StorageColumns = 12;
        public static int StorageRows(int level) => 12 + 2 * (Clamp(level) - 1);

        // Forges: 5 % less craft time per level (level 10 = 55 % of the time) ...
        public static float CraftTimeFactor(int level) => 1f - 0.05f * (Clamp(level) - 1);

        public static int CraftSeconds(int recipeSeconds, int level) => CraftSeconds(recipeSeconds, CraftTimeFactor(level));
        public static int CraftSeconds(int recipeSeconds, float factor) =>
            recipeSeconds <= 0 ? 0 : Math.Max(1, (int)Math.Round(recipeSeconds * factor));

        // ... and bigger batches: how often a recipe can be made in one job. The places in the queue are bought (CraftPlaces).
        static readonly int[] Batch = { 0, 3, 6, 12, 15, 18, 22, 26, 30, 35, 40 };
        public static int CraftBatch(int level) => Batch[Clamp(level)];

        // Locker: the safe pockets that keep their content when the player dies in a raid (T5, GDD: 4 places).
        // 4 at level 1, one more at level 3, 5, 7 and 9, 8 at level 10: a big safe would take the sting out of dying
        // (feedback 0.6.1: 9 to 10 cells after three hours).
        public static int SafeSlots(int level) => 3 + (Clamp(level) + 1) / 2;
        // up to version 0.6.2; files from then keep their cells
        public static int OldSafeSlots(int level) => 3 + (Clamp(level) + 2) / 2;

        // One line about what the building does at a level, for the upgrade card.
        public static string Effect(string id, int level) => Effect(id, level, CraftTimeFactor(level), 0);

        // The same with what the perks of a camp add (GameState.BuildingEffect).
        public static string Effect(string id, int level, float craftTime, int extraRows)
        {
            switch (id)
            {
                case "storage": return $"{(StorageRows(level) + extraRows) * StorageColumns} cells";
                case "weapon_forge":
                case "armor_forge":
                    int faster = (int)Math.Round((1f - craftTime) * 100f);
                    string gear = level >= Crafting.CraftingService.LegendaryForge ? "Legendary" : level >= Crafting.CraftingService.EpicForge ? "Epic"
                        : level >= Crafting.CraftingService.RareForge ? "Rare" : "Uncommon";
                    return $"{gear} gear, up to {CraftBatch(level)} at once" + (faster > 0 ? $", {faster}% faster" : "");
                case "container": return $"{SafeSlots(level)} safe slots";
                default: return string.Empty;
            }
        }

        static int Clamp(int level) => Math.Max(1, Math.Min(MaxLevel, level));
    }
}
