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
            // Feedback 0.6.1 (too much money, the first boss dropped a gun worth 1500): found gear sells for little, traders
            // ask a clear premium for rare and better, and a trophy is a prize but no fortune. The forge is the cheap way (ForgeRecipes).
            { "service_pistol", (40, 300) }, { "scrap_crossbow", (45, 340) }, { "dust_revolver", (45, 380) }, { "lever_rifle", (50, 440) },
            { "sawed_off", (50, 420) }, { "machine_pistol", (90, 1100) }, { "rattler_smg", (95, 1150) }, { "pump_shotgun", (105, 1500) },
            { "burst_carbine", (115, 1650) }, { "hand_cannon", (110, 1450) }, { "arc_pistol", (130, 1750) }, { "hunting_rifle", (230, 3600) },
            { "drumbeat_smg", (250, 4500) }, { "dust_torch", (260, 0) }, { "ridge_dmr", (260, 5000) }, { "breacher", (270, 5400) },
            { "battle_rifle", (300, 6200) }, { "grinder_lmg", (310, 0) }, { "harvester_lmg", (330, 7500) }, { "tesla_scatter", (340, 0) },
            { "plasma_rifle", (400, 10000) }, { "dustline_ar", (600, 12000) }, { "longshot", (700, 15000) }, { "rail_gun", (800, 18000) },
            { "storm_coil", (1300, 0) }, { "scrap_launcher", (1350, 0) }, { "rivet_cannon", (1400, 0) }, { "biker_helmet", (25, 180) },
            { "scav_goggles", (25, 200) }, { "raider_helmet", (35, 280) }, { "gas_mask", (75, 900) }, { "riot_helmet", (80, 960) },
            { "night_ops_helmet", (230, 4500) }, { "juggernaut_helm", (620, 0) }, { "welding_mask", (1200, 0) }, { "windbreaker", (30, 240) },
            { "kevlar_vest", (40, 300) }, { "plate_carrier", (80, 800) }, { "scav_coat", (85, 1000) }, { "medic_vest", (90, 1100) },
            { "ghillie_poncho", (90, 1100) }, { "assault_rig", (260, 5000) }, { "warlord_plate", (280, 5500) }, { "juggernaut_suit", (660, 0) },
            { "runner_boots", (35, 320) }, { "silent_soles", (85, 1050) }, { "heavy_boots", (95, 1200) }, { "juggernaut_boots", (580, 0) },
            { "exo_greaves", (600, 0) }, { "pack_scout", (30, 200) }, { "pack_big", (70, 900) }, { "tactical_pack", (85, 1200) },
            { "military_ruck", (230, 6000) }, { "mule_frame", (600, 0) }, { "warlord_crown", (540, 0) }, { "captain_signet", (560, 0) },
            { "reaper_sickle", (600, 0) }, { "foreman_key", (680, 0) }, { "dynamo_core", (660, 0) }, { "compactor_plate", (660, 0) },
            { "signal_lantern", (660, 0) }, { "powderman_plunger", (700, 0) }, { "mungel_mask", (720, 0) }, { "bullnuss_helmet", (780, 0) },
            { "poacher_whistle", (800, 0) }, { "lampman_lantern", (850, 0) }, { "paulingo_mask", (900, 0) },
            { "lineman_spurs", (920, 0) }, { "weatherman_barometer", (940, 0) }, { "announcer_microphone", (980, 0) },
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
