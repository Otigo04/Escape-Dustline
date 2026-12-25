using System.Collections.Generic;
using System.Linq;
using Dustline.Crafting;
using Dustline.Loot;

namespace Dustline.Economy
{
    // The blueprints in one place: what each one teaches, at which forge and level, and where it comes from. Learned once at
    // home (Crafting.Blueprints), the recipe stays for good. Dustline > Build Blueprints writes the items, the recipes stand in
    // ForgeRecipes. tools/quest_audit.py and tools/economy/sim read the lines of All.
    public static class BlueprintPlan
    {
        public sealed class Blueprint
        {
            public EconomyContent.Item Item;
            // the item it teaches, a recipe in ForgeRecipes
            public string Output;
            public Workshop Workshop;
            // level of the forge, for learning and for making it
            public int Level;
            // where to get it, for the forge
            public string Source;
            // The forge level this recipe asked for before there were blueprints, 0 = nobody could make it. Older files
            // keep what they could already make (GameState.Blueprints).
            public int LevelBefore;
        }

        static Blueprint Plan(string id, string asset, string output, string name, Rarity rarity, int sell, int buy, Workshop workshop, int level, int before, string source, string about) =>
            new Blueprint
            {
                Item = new EconomyContent.Item(id, asset, "Blueprint: " + name, ItemCategory.Blueprint, rarity, ItemTag.Intel, 1, 1, 1, sell, buy, "raider_orders",
                    $"Teaches you to make: {name}. Learn it in your storage. Needs {Blueprints.ForgeName(workshop)} level {level}. {about}"),
                Output = output, Workshop = workshop, Level = level, LevelBefore = before, Source = source
            };

        public static readonly Blueprint[] All =
        {
            Plan("bp_molotov", "Item_BpMolotov", "fire_bottle", "Molotov", Rarity.Uncommon, 22, 0, Workshop.WeaponForge, 2, 0,
                "From the Quartermaster's quests, rarely in toolboxes and weapon cases", "Step one: a bottle. Step two: run."),
            Plan("bp_crossbow", "Item_BpCrossbow", "scrap_crossbow", "Scrap Crossbow", Rarity.Uncommon, 24, 0, Workshop.WeaponForge, 1, 1,
                "From the Weapon Dealer's quests, rarely in toolboxes", "There is a beer ring on it."),
            Plan("bp_tripwire", "Item_BpTripwire", "tripwire_mine", "Tripwire Mine", Rarity.Rare, 60, 0, Workshop.WeaponForge, 2, 1,
                "From the Quartermaster's quests, rarely in weapon cases", "Read it to the end before you start."),
            Plan("bp_suppressor", "Item_BpSuppressor", "suppressor", "Suppressor", Rarity.Rare, 66, 0, Workshop.WeaponForge, 3, 3,
                "From the Weapon Dealer's quests, rarely in weapon cases", "Folded very small. Somebody wanted it quiet."),
            Plan("bp_ghillie", "Item_BpGhillie", "ghillie_poncho", "Ghillie Poncho", Rarity.Rare, 70, 450, Workshop.ArmorForge, 3, 0,
                "Sold by the Armor Dealer (rank 3), rarely on the Poacher", "Mostly a drawing of a bush."),
            Plan("bp_drum_mag", "Item_BpDrumMag", "drumbeat_smg", "Drumbeat SMG", Rarity.Epic, 190, 0, Workshop.WeaponForge, 6, 6,
                "From the Weapon Dealer's quests, rarely on the Powderman", "The drum takes up most of the page."),
            Plan("bp_assault_rig", "Item_BpAssaultRig", "assault_rig", "Assault Rig", Rarity.Epic, 200, 0, Workshop.ArmorForge, 6, 6,
                "From the Armor Dealer's quests, rarely on the Bullnuss", "Every pocket has a number."),
            Plan("bp_thermal", "Item_BpThermal", "scope_thermal", "Thermal Scope", Rarity.Epic, 210, 0, Workshop.WeaponForge, 7, 6,
                "From the Weapon Dealer's quests, rarely on Paulingo", "Sees what is warm. Wants glass nobody makes any more."),
            Plan("bp_mule_frame", "Item_BpMuleFrame", "mule_frame", "Mule Frame", Rarity.Legendary, 560, 0, Workshop.ArmorForge, 9, 0,
                "From the Armor Dealer's quests", "Drawn by a mule, says a note in the margin."),
            Plan("bp_longshot", "Item_BpLongshot", "longshot", "Longshot .50", Rarity.Legendary, 580, 0, Workshop.WeaponForge, 8, 8,
                "From the Weapon Dealer's quests, rarely on the Lampman", "One gun, eleven pages."),
        };

        public static IEnumerable<EconomyContent.Item> Items => All.Select(b => b.Item);

        // Traders: stock asset, level of the post, item.
        public static readonly (string stock, int level, string item)[] Shelves =
        {
            ("ArmorDealer", 3, "bp_ghillie")
        };

        // Percent of a table's ordinary weight (like GadgetPlan.Loot). Few and rare: the quests are the way to a blueprint. The
        // map's loot level thins them out by rarity (LootLevels.Graded), and the loot tiers never hold any.
        public static readonly (string table, string item, int percent)[] Loot =
        {
            ("Loot_Toolbox", "bp_molotov", 1), ("Loot_WeaponCase", "bp_molotov", 1), ("Loot_Toolbox", "bp_crossbow", 1),
            ("Loot_WeaponCase", "bp_tripwire", 1), ("Loot_WeaponCase", "bp_suppressor", 1), ("Loot_CorpsePoacher", "bp_ghillie", 4),
            ("Loot_CorpsePowderman", "bp_drum_mag", 3), ("Loot_CorpseBullnuss", "bp_assault_rig", 3), ("Loot_CorpsePaulingo", "bp_thermal", 3),
            ("Loot_CorpseLampman", "bp_longshot", 2)
        };
    }
}
