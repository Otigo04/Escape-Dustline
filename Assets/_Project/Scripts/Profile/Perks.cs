using System;

namespace Dustline.Profile
{
    // One lasting comfort of the camp.
    public sealed class Perk
    {
        // Used in save files and season packs, never change it.
        public readonly string Id;
        public readonly string Name;
        public readonly string Effect;
        public readonly string Icon;

        public Perk(string id, string name, string effect, string icon)
        {
            Id = id;
            Name = name;
            Effect = effect;
            Icon = icon;
        }
    }

    // What premium season pass buyers keep forever, also after the season. A perk is owned or not, it never stacks with itself:
    // a later pass that has it again pays ReplacementCrate instead (Pass.GameStateRewards). Comfort and a little XP, never damage.
    // The numbers are used in GameState.Perks.cs, each with its limit together with what the camp gives already.
    public static class Perks
    {
        public const string Builder = "builder", Forge = "forge", Shelves = "shelves", Repair = "repair", Gift = "gift", Trader = "trader", Xp = "xp";

        // Raids, quests and orders; not the first raid and not the practice skills.
        public const int XpPercent = 10;
        // Camp upgrades take a quarter less time. Nothing else makes them shorter.
        public const float UpgradeTime = 0.75f;
        // On top of the forge level (55 % of the time at level 10); both together never go below the floor.
        public const float CraftTime = 0.8f, CraftTimeFloor = 0.4f;
        // Four columns of six cells, as much as one level of the storage.
        public const int StorageColumns = 4;
        public const float RepairCost = 0.75f;
        public const int DailyCoinsPercent = 50;
        // Added to the renown bonus (up to 150), together at most the limit.
        public const int SellPermille = 50, SellPermilleLimit = 200;

        public const string ReplacementCrate = "armory";

        public static readonly Perk[] All =
        {
            new Perk(Builder, "Master Builder", "Camp upgrades take 25% less time", "ui_build_time"),
            new Perk(Xp, "Fast Learner", "10% more XP from raids, quests and orders", "perk_xp"),
            new Perk(Forge, "Night Shift", "Forges work 20% faster", "ui_hammer"),
            new Perk(Shelves, "Extra Shelves", "24 more storage cells", "ui_storage"),
            new Perk(Repair, "Gunsmith Friend", "Repairs cost 25% less", "act_craft"),
            new Perk(Gift, "Bigger Gift", "50% more coins from the daily gift", "ui_gift"),
            new Perk(Trader, "Good Name", "Traders pay you 5% more", "perk_trader")
        };

        public static Perk Get(string id) => Array.Find(All, p => p.Id == id);
    }
}
