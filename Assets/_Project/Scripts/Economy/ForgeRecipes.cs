using Dustline.Crafting;

namespace Dustline.Economy
{
    // Everything the forges make, in one place: asset name (Recipe_...), forge, output, pieces, coins, seconds, materials.
    // Crafting costs about half of the trader's price and mostly metal (feedback 0.6.1: the forges were pointless), but the
    // good things need a better forge (CraftingService.ForgeLevel), and some a blueprint first (BlueprintPlan). Written into the assets by Dustline > Build Forge Recipes;
    // the content builders call it at the end, so none of them brings old costs back.
    public static class ForgeRecipes
    {
        public readonly struct Recipe
        {
            public readonly string Asset, Output;
            public readonly Workshop Workshop;
            public readonly int Count, Coins, Seconds;
            public readonly (string id, int count)[] Parts;

            public Recipe(string asset, Workshop workshop, string output, int count, int coins, int seconds, params (string id, int count)[] parts)
            {
                Asset = asset;
                Workshop = workshop;
                Output = output;
                Count = count;
                Coins = coins;
                Seconds = seconds;
                Parts = parts;
            }
        }

        public static readonly Recipe[] All =
        {
            new Recipe("PistolAmmo", Workshop.WeaponForge, "ammo_pistol", 15, 4, 10, ("metal", 1), ("scrap", 1)),
            new Recipe("RifleAmmo", Workshop.WeaponForge, "ammo_rifle", 12, 10, 15, ("metal", 1), ("scrap", 2)),
            new Recipe("EnergyCell", Workshop.WeaponForge, "energy_cell", 15, 12, 20, ("electronics", 1), ("metal", 1)),
            new Recipe("PistolAmmoAp", Workshop.WeaponForge, "ammo_pistol_ap", 10, 6, 20, ("metal", 1), ("scrap", 2)),
            new Recipe("RifleAmmoAp", Workshop.WeaponForge, "ammo_rifle_ap", 10, 14, 25, ("metal", 2), ("scrap", 2)),
            new Recipe("EnergyCellAp", Workshop.WeaponForge, "energy_cell_ap", 10, 15, 30, ("electronics", 1), ("metal", 1)),
            new Recipe("PistolAmmoHp", Workshop.WeaponForge, "ammo_pistol_hp", 10, 14, 40, ("metal", 2), ("scrap", 2)),
            new Recipe("RifleAmmoHp", Workshop.WeaponForge, "ammo_rifle_hp", 10, 25, 50, ("metal", 4), ("scrap", 2)),
            new Recipe("EnergyCellHp", Workshop.WeaponForge, "energy_cell_hp", 10, 30, 60, ("electronics", 2), ("metal", 2)),
            new Recipe("FragGrenade", Workshop.WeaponForge, "frag_grenade", 1, 5, 30, ("metal", 1), ("electronics", 1), ("scrap", 1)),
            new Recipe("NoiseMaker", Workshop.WeaponForge, "noise_maker", 1, 3, 15, ("scrap", 2)),
            new Recipe("SmokeGrenade", Workshop.WeaponForge, "smoke_grenade", 1, 8, 30, ("scrap", 2), ("cloth", 2)),
            new Recipe("Flashbang", Workshop.WeaponForge, "flashbang", 1, 8, 40, ("metal", 1), ("electronics", 1), ("scrap", 1)),
            new Recipe("StickyBomb", Workshop.WeaponForge, "sticky_bomb", 1, 14, 60, ("metal", 2), ("electronics", 1), ("cloth", 1)),
            new Recipe("FireBottle", Workshop.WeaponForge, "fire_bottle", 2, 8, 30, ("scrap", 3), ("cloth", 2), ("matchbox", 1)),
            new Recipe("TripwireMine", Workshop.WeaponForge, "tripwire_mine", 1, 15, 60, ("metal", 2), ("electronics", 1), ("scrap", 2)),
            new Recipe("SodaSuppressor", Workshop.WeaponForge, "soda_suppressor", 1, 4, 20, ("scrap", 3), ("cloth", 1)),
            new Recipe("HoloSight", Workshop.WeaponForge, "scope_holo", 1, 45, 120, ("electronics", 1), ("metal", 3)),
            new Recipe("PrismSight", Workshop.WeaponForge, "scope_3x", 1, 60, 150, ("metal", 5), ("electronics", 1)),
            new Recipe("Suppressor", Workshop.WeaponForge, "suppressor", 1, 90, 180, ("metal", 11), ("scrap", 4)),
            new Recipe("LongSuppressor", Workshop.WeaponForge, "suppressor_long", 1, 190, 300, ("metal", 20), ("electronics", 2)),
            new Recipe("LongScope", Workshop.WeaponForge, "scope_6x", 1, 170, 300, ("metal", 12), ("electronics", 4)),
            new Recipe("ThermalScope", Workshop.WeaponForge, "scope_thermal", 1, 1800, 900, ("nv_tube", 1), ("optic_lens", 2), ("electronics", 24), ("metal", 16)),
            new Recipe("PipeSmg", Workshop.WeaponForge, "pipe_smg", 1, 20, 30, ("scrap", 5), ("metal", 2)),
            new Recipe("ServicePistol", Workshop.WeaponForge, "service_pistol", 1, 50, 60, ("scrap", 5), ("metal", 5)),
            new Recipe("ScrapCrossbow", Workshop.WeaponForge, "scrap_crossbow", 1, 60, 75, ("scrap", 10), ("cloth", 4)),
            new Recipe("SawedOff", Workshop.WeaponForge, "sawed_off", 1, 70, 60, ("scrap", 6), ("metal", 5)),
            new Recipe("DustRevolver", Workshop.WeaponForge, "dust_revolver", 1, 70, 60, ("scrap", 8), ("metal", 6)),
            new Recipe("LeverRifle", Workshop.WeaponForge, "lever_rifle", 1, 80, 90, ("scrap", 6), ("metal", 8)),
            new Recipe("MachinePistol", Workshop.WeaponForge, "machine_pistol", 1, 150, 120, ("metal", 14), ("scrap", 6)),
            new Recipe("RattlerSmg", Workshop.WeaponForge, "rattler_smg", 1, 160, 180, ("metal", 14), ("electronics", 3)),
            new Recipe("HandCannon", Workshop.WeaponForge, "hand_cannon", 1, 180, 90, ("metal", 16), ("electronics", 2)),
            new Recipe("PumpShotgun", Workshop.WeaponForge, "pump_shotgun", 1, 200, 150, ("metal", 18), ("scrap", 8)),
            new Recipe("BurstCarbine", Workshop.WeaponForge, "burst_carbine", 1, 220, 180, ("metal", 18), ("electronics", 4)),
            new Recipe("ArcPistol", Workshop.WeaponForge, "arc_pistol", 1, 220, 120, ("electronics", 10), ("metal", 8)),
            new Recipe("HuntingRifle", Workshop.WeaponForge, "hunting_rifle", 1, 700, 300, ("metal", 32), ("electronics", 8), ("cloth", 4)),
            new Recipe("DrumbeatSmg", Workshop.WeaponForge, "drumbeat_smg", 1, 800, 240, ("metal", 38), ("scrap", 8), ("electronics", 6)),
            new Recipe("RidgeCarbine", Workshop.WeaponForge, "ridge_dmr", 1, 900, 240, ("metal", 36), ("electronics", 10)),
            new Recipe("Breacher", Workshop.WeaponForge, "breacher", 1, 950, 300, ("metal", 42), ("electronics", 8)),
            new Recipe("BattleRifle", Workshop.WeaponForge, "battle_rifle", 1, 1100, 360, ("metal", 44), ("electronics", 12)),
            new Recipe("Grinder", Workshop.WeaponForge, "grinder_lmg", 1, 1200, 360, ("metal", 50), ("scrap", 15), ("electronics", 10)),
            new Recipe("HarvesterLmg", Workshop.WeaponForge, "harvester_lmg", 1, 1300, 420, ("metal", 52), ("scrap", 12), ("electronics", 12)),
            new Recipe("TeslaScatter", Workshop.WeaponForge, "tesla_scatter", 1, 1400, 360, ("electronics", 26), ("metal", 22)),
            new Recipe("PlasmaRifle", Workshop.WeaponForge, "plasma_rifle", 1, 1700, 480, ("electronics", 30), ("metal", 26)),
            new Recipe("DustlineAr", Workshop.WeaponForge, "dustline_ar", 1, 3000, 600, ("metal", 70), ("electronics", 30), ("old_watch", 1)),
            new Recipe("Longshot", Workshop.WeaponForge, "longshot", 1, 3500, 780, ("metal", 80), ("electronics", 32)),
            new Recipe("RailGun", Workshop.WeaponForge, "rail_gun", 1, 4000, 900, ("electronics", 50), ("metal", 60)),
            new Recipe("SmallPack", Workshop.ArmorForge, "pack_small", 1, 10, 20, ("cloth", 3), ("scrap", 1)),
            new Recipe("ScoutPack", Workshop.ArmorForge, "pack_scout", 1, 30, 45, ("cloth", 8), ("scrap", 3), ("metal", 2)),
            new Recipe("HaulerPack", Workshop.ArmorForge, "pack_big", 1, 180, 120, ("cloth", 24), ("metal", 10), ("electronics", 3)),
            new Recipe("MilitaryRuck", Workshop.ArmorForge, "military_ruck", 1, 1300, 420, ("cloth", 60), ("metal", 26), ("electronics", 8)),
            new Recipe("MuleFrame", Workshop.ArmorForge, "mule_frame", 1, 3200, 780, ("cloth", 80), ("metal", 60), ("electronics", 12)),
            new Recipe("TrailBoots", Workshop.ArmorForge, "trail_boots", 1, 15, 30, ("cloth", 6), ("metal", 1)),
            new Recipe("RunnerBoots", Workshop.ArmorForge, "runner_boots", 1, 50, 60, ("cloth", 12), ("scrap", 4)),
            new Recipe("HeavyBoots", Workshop.ArmorForge, "heavy_boots", 1, 170, 150, ("metal", 16), ("cloth", 12)),
            new Recipe("WorkHelmet", Workshop.ArmorForge, "work_helmet", 1, 15, 45, ("metal", 2), ("scrap", 3)),
            new Recipe("RaiderHelmet", Workshop.ArmorForge, "raider_helmet", 1, 50, 60, ("metal", 6), ("cloth", 3)),
            new Recipe("RiotHelmet", Workshop.ArmorForge, "riot_helmet", 1, 150, 150, ("metal", 14), ("electronics", 2), ("cloth", 4)),
            new Recipe("NightOpsHelmet", Workshop.ArmorForge, "night_ops_helmet", 1, 900, 360, ("metal", 24), ("electronics", 16), ("cloth", 8)),
            new Recipe("ScrapVest", Workshop.ArmorForge, "scrap_vest", 1, 15, 60, ("cloth", 5), ("scrap", 5)),
            new Recipe("KevlarVest", Workshop.ArmorForge, "kevlar_vest", 1, 60, 60, ("cloth", 12), ("metal", 3)),
            new Recipe("PlateCarrier", Workshop.ArmorForge, "plate_carrier", 1, 140, 150, ("metal", 16), ("cloth", 8)),
            new Recipe("GhilliePoncho", Workshop.ArmorForge, "ghillie_poncho", 1, 150, 180, ("cloth", 34), ("scrap", 6)),
            new Recipe("AssaultRig", Workshop.ArmorForge, "assault_rig", 1, 1000, 420, ("metal", 40), ("cloth", 24), ("electronics", 4)),
            new Recipe("WarlordPlate", Workshop.ArmorForge, "warlord_plate", 1, 1200, 480, ("metal", 54), ("cloth", 14), ("electronics", 6)),
        };
    }
}
