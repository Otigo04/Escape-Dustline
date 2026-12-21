using System;
using System.Collections.Generic;

namespace Dustline.Loot
{
    // One size of a storage case: how wide it is (always as high as the storage) and what it costs to get there.
    public sealed class StorageCaseLevel
    {
        public readonly int Columns;
        public readonly int Coins;
        public readonly (string itemId, int count)[] Materials;

        public StorageCaseLevel(int columns, int coins, params (string itemId, int count)[] materials)
        {
            Columns = columns;
            Coins = coins;
            Materials = materials;
        }

        public int Cells => Columns * StorageCases.Rows;
    }

    // Static data of one kind of case.
    public sealed class StorageCaseDefinition
    {
        // Used in save files, never change it.
        public readonly string Id;
        public readonly string Name;
        // The short name on the tab.
        public readonly string Tab;
        // What goes in, as part of a sentence: "Only ... go in here".
        public readonly string Goods;
        public readonly string Icon;
        public readonly StorageCaseLevel[] Levels;
        readonly ItemCategory[] categories;

        public StorageCaseDefinition(string id, string name, string tab, string goods, string icon, ItemCategory[] categories,
            params StorageCaseLevel[] levels)
        {
            Id = id;
            Name = name;
            Tab = tab;
            Goods = goods;
            Icon = icon;
            this.categories = categories;
            Levels = levels;
        }

        public int MaxLevel => Levels.Length;

        public bool Accepts(ItemDefinition item) =>
            item != null && !item.IsEquipment && Array.IndexOf(categories, item.Category) >= 0;
    }

    // The cases that can be bought for the storage, all numbers in one place (docs/storage-cases.md).
    // A case is a fixed part of the storage, not an item: it cannot be moved and nothing nests. Every item belongs to one
    // case at most. Gear, valuables and quest items stay in the storage.
    //
    // Prices: a raid pays 120 to 250 coins on Valeria and 300 to 650 in the Suburbs. Level 1 costs about 3 raids, level 2 is a
    // Suburbs goal, level 3 a goal for the Industrial Zone. A cell stays cheaper than a storage upgrade of the same time,
    // because it only takes one kind of goods.
    public static class StorageCases
    {
        // As high as the storage, so the cells keep their size when the tab changes.
        public const int Rows = BaseBuilding.BuildingLevels.StorageRows;

        public const string JunkId = "junk_case";
        public const string AmmoId = "ammo_case";
        public const string MedicalId = "medical_case";

        public static readonly StorageCaseDefinition[] All =
        {
            new StorageCaseDefinition(JunkId, "Junk Case", "Junk", "materials and barter goods", "case_junk",
                new[] { ItemCategory.Material, ItemCategory.Barter, ItemCategory.Component },
                new StorageCaseLevel(8, 600, ("scrap", 30), ("metal", 10)),
                new StorageCaseLevel(14, 1800, ("metal", 30), ("electronics", 5)),
                new StorageCaseLevel(22, 5000, ("metal", 80), ("electronics", 20))),

            new StorageCaseDefinition(AmmoId, "Ammo Case", "Ammo", "ammo and grenades", "case_ammo",
                new[] { ItemCategory.Ammo, ItemCategory.Throwable },
                new StorageCaseLevel(4, 400, ("metal", 15)),
                new StorageCaseLevel(8, 1200, ("metal", 30), ("electronics", 5)),
                new StorageCaseLevel(12, 3000, ("metal", 60), ("electronics", 15))),

            new StorageCaseDefinition(MedicalId, "Medical Case", "Medical", "healing items and food", "case_medical",
                new[] { ItemCategory.Consumable },
                new StorageCaseLevel(4, 400, ("cloth", 20)),
                new StorageCaseLevel(8, 1200, ("cloth", 40), ("electronics", 5)),
                new StorageCaseLevel(12, 3000, ("cloth", 80), ("electronics", 15))),
        };
    }

    // One case of the player: its size level (0 = not bought yet) and its own grid, which only takes its kind of goods.
    public sealed class StorageCase
    {
        public StorageCase(StorageCaseDefinition definition)
        {
            Definition = definition;
            Grid = new GridInventory(definition.Levels[0].Columns, StorageCases.Rows) { FillColumns = true, Filter = definition.Accepts };
        }

        public StorageCaseDefinition Definition { get; }
        public GridInventory Grid { get; }
        public int Level { get; private set; }
        public bool Owned => Level > 0;

        // What the next size costs, null at the top.
        public StorageCaseLevel Next => Level < Definition.MaxLevel ? Definition.Levels[Level] : null;

        // Cases only ever grow, so nothing inside is pushed out.
        internal void RaiseTo(int level)
        {
            level = Math.Min(level, Definition.MaxLevel);
            if (level <= Level)
                return;

            Level = level;
            Grid.Resize(Math.Max(Grid.Width, Definition.Levels[level - 1].Columns), StorageCases.Rows);
        }

        public static IReadOnlyList<StorageCase> CreateAll()
        {
            var cases = new List<StorageCase>();
            foreach (StorageCaseDefinition definition in StorageCases.All)
                cases.Add(new StorageCase(definition));
            return cases;
        }
    }
}
