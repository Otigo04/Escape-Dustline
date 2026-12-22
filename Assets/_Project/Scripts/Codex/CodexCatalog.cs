using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Codex
{
    // One thing that can be entered: an item or an enemy type.
    public class CodexEntry
    {
        public string Id;
        public string Name;
        // exactly one of the two is set
        public ItemDefinition Item;
        public EnemyDefinition Enemy;
    }

    public class CodexPage
    {
        public string Id;
        public string Name;
        // the title for the full page
        public string Title;
        public bool Enemies;
        public readonly List<CodexEntry> Entries = new List<CodexEntry>();
    }

    // What the book can hold, sorted into pages. Built from the game's lists each run, so new content just shows up.
    public class CodexCatalog
    {
        public const string Valuables = "valuables";
        public const string Barter = "barter";
        public const string Weapons = "weapons";
        public const string Gear = "gear";
        public const string Supplies = "supplies";
        public const string Materials = "materials";
        public const string EnemyPage = "enemies";

        // empty pages are left out
        public List<CodexPage> Pages { get; } = new List<CodexPage>();

        readonly Dictionary<string, CodexEntry> items = new Dictionary<string, CodexEntry>();
        // by asset name and by display name: definitions that share a name are one type (the tutorial scavenger)
        readonly Dictionary<string, CodexEntry> enemyIds = new Dictionary<string, CodexEntry>();
        readonly Dictionary<string, CodexEntry> enemyNames = new Dictionary<string, CodexEntry>();

        public CodexCatalog(IEnumerable<ItemDefinition> allItems, IEnumerable<EnemyDefinition> allEnemies)
        {
            var pages = new[]
            {
                new CodexPage { Id = Valuables, Name = "Valuables", Title = "Treasure Hunter" },
                new CodexPage { Id = Barter, Name = "Barter Goods", Title = "Horse Trader" },
                new CodexPage { Id = Weapons, Name = "Weapons", Title = "Walking Arsenal" },
                new CodexPage { Id = Gear, Name = "Gear", Title = "Iron Hide" },
                new CodexPage { Id = Supplies, Name = "Supplies", Title = "Well Stocked" },
                new CodexPage { Id = Materials, Name = "Materials", Title = "Master Salvager" },
                new CodexPage { Id = EnemyPage, Name = "Enemies", Title = "Legend of the Dust", Enemies = true },
            };

            if (allItems != null)
                foreach (ItemDefinition item in allItems)
                {
                    string page = PageOf(item);
                    if (page == null || items.ContainsKey(item.Id))
                        continue;
                    var entry = new CodexEntry { Id = item.Id, Name = item.DisplayName, Item = item };
                    items.Add(entry.Id, entry);
                    System.Array.Find(pages, p => p.Id == page).Entries.Add(entry);
                }

            if (allEnemies != null)
                foreach (EnemyDefinition enemy in allEnemies)
                {
                    if (enemy == null)
                        continue;
                    if (!enemyNames.TryGetValue(enemy.DisplayName, out CodexEntry entry))
                    {
                        entry = new CodexEntry { Id = enemy.name, Name = enemy.DisplayName, Enemy = enemy };
                        enemyNames.Add(entry.Name, entry);
                        pages[pages.Length - 1].Entries.Add(entry);
                    }
                    enemyIds[enemy.name] = entry;
                }

            foreach (CodexPage page in pages)
            {
                if (page.Entries.Count == 0)
                    continue;
                if (page.Enemies)
                    page.Entries.Sort((a, b) => a.Enemy.Rank != b.Enemy.Rank ? a.Enemy.Rank.CompareTo(b.Enemy.Rank) : string.CompareOrdinal(a.Name, b.Name));
                else
                    page.Entries.Sort((a, b) => a.Item.Rarity != b.Item.Rarity ? a.Item.Rarity.CompareTo(b.Item.Rarity) : string.CompareOrdinal(a.Name, b.Name));
                Pages.Add(page);
            }
        }

        // The page an item belongs on, null for what the book leaves out (quest items).
        public static string PageOf(ItemDefinition item)
        {
            if (item == null)
                return null;
            switch (item.Category)
            {
                case ItemCategory.Valuable: return Valuables;
                case ItemCategory.Barter: return Barter;
                case ItemCategory.Equipment: return item.EquipSlot == EquipSlot.Weapon || item.Weapon != null ? Weapons : Gear;
                case ItemCategory.Consumable:
                case ItemCategory.Ammo:
                case ItemCategory.Throwable: return Supplies;
                case ItemCategory.Material:
                case ItemCategory.Component: return Materials;
                default: return null;
            }
        }

        public CodexPage Page(string id) => Pages.Find(p => p.Id == id);

        public CodexEntry Find(ItemDefinition item) => item != null && items.TryGetValue(item.Id, out CodexEntry e) ? e : null;

        public CodexEntry Find(EnemyDefinition enemy)
        {
            if (enemy == null)
                return null;
            return enemyIds.TryGetValue(enemy.name, out CodexEntry e) || enemyNames.TryGetValue(enemy.DisplayName, out e) ? e : null;
        }

        // The catalog of the running game. Enemies come from the prefab list the spawners use (EnemyContent).
        public static CodexCatalog FromGame()
        {
            var enemies = new List<EnemyDefinition>();
            EnemyContent content = EnemyContent.Load();
            if (content != null)
                foreach (GameObject prefab in content.Prefabs)
                    if (prefab != null && prefab.TryGetComponent(out RangedEnemy enemy) && enemy.Definition != null)
                        enemies.Add(enemy.Definition);

            var items = Resources.Load<ItemCatalog>("ItemCatalog");
            return new CodexCatalog(items != null ? items.Items : null, enemies);
        }
    }
}
