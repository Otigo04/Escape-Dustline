using System.Collections.Generic;
using Dustline.Loot;

namespace Dustline.Economy
{
    // The numbers behind every price, in one place (see docs/superpowers/specs/2026-12-20-economy-design.md).
    // Editor builders read Baseline, so running a builder again does not undo a price decision.
    public static class PriceRules
    {
        // Rough coin value of one item per rarity, Common to Unique. Each tier is worth about three times the one below.
        public static readonly int[] RarityBase = { 6, 18, 55, 160, 480, 1400 };

        // A trader's price is at least this many times what he pays for the same item.
        public const float MinBuyToSell = 1.6f;

        // Upper limits of the bonuses that raise a sell price. Most of them come in later phases; the checks
        // already use the worst case, so no combination can ever turn buy-and-resell into profit.
        public const float MaxRankSellBonus = 0.08f;
        public const float PreferenceBonus = 0.15f;
        public const float DailyDemandBonus = 0.5f;
        public const float CollectionSellBonus = 0.05f;
        public const float MaxRankBuyDiscount = 0.12f;

        public static float MaxSellFactor =>
            (1f + MaxRankSellBonus) * (1f + PreferenceBonus) * (1f + DailyDemandBonus) * (1f + CollectionSellBonus);

        // A barter deal asks for goods worth at least 1.1x what the item sells for (else: barter, sell, profit)
        // and at most 0.7x its coin price (else nobody would barter). Stored as tenths for exact integer math.
        public const int BarterFloorTenths = 11;
        public const int BarterCeilingTenths = 7;

        // Prices decided for the economy, by item id: coins a trader pays (sell) and asks (buy, 0 = not sold).
        public static readonly IReadOnlyDictionary<string, (int sell, int buy)> Baseline = new Dictionary<string, (int, int)>
        {
            // valuables climb with rarity (the locket used to be worth more than the watch)
            { "silver_locket", (40, 0) }, { "old_watch", (110, 0) }, { "gold_ring", (260, 0) },
            // armor and backpacks cost 4x their sell value instead of up to 9x
            { "work_helmet", (20, 80) }, { "scrap_vest", (25, 100) }, { "pack_small", (20, 80) }, { "trail_boots", (30, 120) },
            { "raider_helmet", (70, 280) }, { "runner_boots", (80, 320) }, { "pack_scout", (50, 200) },
            { "plate_carrier", (120, 480) }, { "riot_helmet", (160, 640) }, { "heavy_boots", (200, 800) }, { "pack_big", (110, 440) },
            { "warlord_plate", (600, 2400) },
        };

        // Tags of the items that already exist. New items get their tags where they are built.
        public static readonly IReadOnlyDictionary<string, ItemTag> BaselineTags = new Dictionary<string, ItemTag>
        {
            { "bandage", ItemTag.Medical }, { "painkillers", ItemTag.Medical }, { "medkit", ItemTag.Medical }, { "adrenaline", ItemTag.Medical },
            { "energy_bar", ItemTag.Household }, { "electronics", ItemTag.Electric },
            { "silver_locket", ItemTag.Valuable }, { "old_watch", ItemTag.Valuable }, { "gold_ring", ItemTag.Valuable },
        };
    }
}
