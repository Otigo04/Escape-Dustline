using System.Collections.Generic;
using System.Linq;
using Dustline.Combat;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Trading;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dustline.EditorTools
{
    // The third batch of weapons: twelve ordinary guns, from a welded pipe to a .50 rifle. Safe to run again: it only
    // writes its own assets, its own loot entries and its own places at the Weapon Dealer. Models come from
    // tools/blender/make_weapons2.py. Build Traders and the loot builders call StockTraders and AddLoot again.
    public static class WeaponPack2Builder
    {
        const string Root = "Assets/_Project/ScriptableObjects";
        const string Models = "Assets/_Project/Art/Models/Items";
        const string Icons = "Assets/_Project/UI/Icons";

        struct Gun
        {
            public string id, asset, name, about;
            public WeaponClass kind;
            public Rarity rarity;
            public float damage, interval, range, speed, spread, reload, noise, burstInterval;
            public AmmoType ammo;
            // level: from which level of the Weapon Dealer
            public int magazine, pellets, burst, sell, buy, level, coins, seconds;
            public Vector2Int size;
            public (string id, int count)[] parts;
        }

        static readonly Gun[] Guns =
        {
            new Gun { id = "pipe_smg", asset = "PipeSmg", name = "Pipe SMG", about = "Welded in a shed. Sprays more than it aims.",
                kind = WeaponClass.Pistol, rarity = Rarity.Common, damage = 4f, interval = 0.13f, range = 8f, speed = 22f, spread = 12f,
                reload = 1.9f, ammo = AmmoType.Pistol, magazine = 24, pellets = 1, burst = 1, noise = 1f, sell = 22, buy = 90, level = 1,
                coins = 40, seconds = 30, size = new Vector2Int(3, 2), parts = new[] { ("scrap", 6), ("metal", 2) } },
            new Gun { id = "service_pistol", asset = "ServicePistol", name = "Service Pistol", about = "Plain, black, always works.",
                kind = WeaponClass.Pistol, rarity = Rarity.Uncommon, damage = 14f, interval = 0.3f, range = 12f, speed = 26f, spread = 2f,
                reload = 1.3f, ammo = AmmoType.Pistol, magazine = 15, pellets = 1, burst = 1, noise = 1f, sell = 40, buy = 300, level = 1,
                coins = 120, seconds = 60, size = new Vector2Int(2, 1), parts = new[] { ("scrap", 4), ("metal", 4) } },
            // one bolt at a time, but nobody hears it
            new Gun { id = "scrap_crossbow", asset = "ScrapCrossbow", name = "Scrap Crossbow", about = "Leaf springs and a string. Nobody hears it coming.",
                kind = WeaponClass.Rifle, rarity = Rarity.Uncommon, damage = 46f, interval = 0.4f, range = 17f, speed = 28f, spread = 0.5f,
                reload = 1.3f, ammo = AmmoType.Rifle, magazine = 1, pellets = 1, burst = 1, noise = 0.15f, sell = 45, buy = 340, level = 2,
                coins = 140, seconds = 75, size = new Vector2Int(3, 2), parts = new[] { ("scrap", 10), ("cloth", 4) } },
            new Gun { id = "lever_rifle", asset = "LeverRifle", name = "Lever Rifle", about = "Grandfather's brass. Work the lever, breathe, repeat.",
                kind = WeaponClass.Rifle, rarity = Rarity.Uncommon, damage = 30f, interval = 0.72f, range = 17f, speed = 32f, spread = 1f,
                reload = 2.6f, ammo = AmmoType.Rifle, magazine = 8, pellets = 1, burst = 1, noise = 1f, sell = 50, buy = 440, level = 2,
                coins = 170, seconds = 90, size = new Vector2Int(5, 1), parts = new[] { ("scrap", 6), ("metal", 6) } },
            new Gun { id = "machine_pistol", asset = "MachinePistol", name = "Machine Pistol", about = "Empty in a second and a half. Make it count.",
                kind = WeaponClass.Pistol, rarity = Rarity.Rare, damage = 6f, interval = 0.075f, range = 8f, speed = 24f, spread = 11f,
                reload = 1.5f, ammo = AmmoType.Pistol, magazine = 20, pellets = 1, burst = 1, noise = 1f, sell = 90, buy = 1100, level = 2,
                coins = 360, seconds = 120, size = new Vector2Int(2, 2), parts = new[] { ("scrap", 6), ("metal", 7) } },
            new Gun { id = "pump_shotgun", asset = "PumpShotgun", name = "Pump Shotgun", about = "The sound alone clears a hallway.",
                kind = WeaponClass.Rifle, rarity = Rarity.Rare, damage = 9f, interval = 0.95f, range = 9f, speed = 26f, spread = 18f,
                reload = 2.6f, ammo = AmmoType.Pistol, magazine = 5, pellets = 8, burst = 1, noise = 1f, sell = 105, buy = 1500, level = 3,
                coins = 450, seconds = 150, size = new Vector2Int(4, 1), parts = new[] { ("scrap", 8), ("metal", 8) } },
            new Gun { id = "burst_carbine", asset = "BurstCarbine", name = "Burst Carbine", about = "Three rounds per pull, one hole if you hold still.",
                kind = WeaponClass.Rifle, rarity = Rarity.Rare, damage = 12f, interval = 0.58f, range = 16f, speed = 34f, spread = 2f,
                reload = 2f, ammo = AmmoType.Rifle, magazine = 24, pellets = 1, burst = 3, burstInterval = 0.07f, noise = 1f, sell = 115, buy = 1650, level = 3,
                coins = 500, seconds = 180, size = new Vector2Int(4, 2), parts = new[] { ("metal", 9), ("electronics", 2) } },
            new Gun { id = "drumbeat_smg", asset = "DrumbeatSmg", name = "Drumbeat SMG", about = "Fifty heavy rounds, one steady beat.",
                kind = WeaponClass.Pistol, rarity = Rarity.Epic, damage = 10f, interval = 0.11f, range = 12f, speed = 25f, spread = 6f,
                reload = 2.8f, ammo = AmmoType.Pistol, magazine = 50, pellets = 1, burst = 1, noise = 1f, sell = 250, buy = 4500, level = 4,
                coins = 1100, seconds = 240, size = new Vector2Int(4, 2), parts = new[] { ("metal", 12), ("scrap", 8) } },
            new Gun { id = "breacher", asset = "Breacher", name = "Breacher", about = "A shotgun that forgot how to stop.",
                kind = WeaponClass.Rifle, rarity = Rarity.Epic, damage = 7f, interval = 0.42f, range = 8f, speed = 25f, spread = 24f,
                reload = 3.2f, ammo = AmmoType.Pistol, magazine = 12, pellets = 7, burst = 1, noise = 1.1f, sell = 270, buy = 5400, level = 4,
                coins = 1250, seconds = 300, size = new Vector2Int(4, 2), parts = new[] { ("metal", 14), ("electronics", 2) } },
            new Gun { id = "battle_rifle", asset = "BattleRifle", name = "Battle Rifle", about = "Big rounds, no hurry. Goes where you point it.",
                kind = WeaponClass.Rifle, rarity = Rarity.Epic, damage = 25f, interval = 0.25f, range = 18f, speed = 36f, spread = 2f,
                reload = 2.4f, ammo = AmmoType.Rifle, magazine = 20, pellets = 1, burst = 1, noise = 1.1f, sell = 300, buy = 6200, level = 4,
                coins = 1450, seconds = 360, size = new Vector2Int(5, 2), parts = new[] { ("metal", 14), ("electronics", 4) } },
            // slower than the Grinder, but it reaches further and stays on the target
            new Gun { id = "harvester_lmg", asset = "HarvesterLmg", name = "Harvester LMG", about = "Belt-fed. Mows from one end of the street to the other.",
                kind = WeaponClass.Rifle, rarity = Rarity.Epic, damage = 16f, interval = 0.125f, range = 17f, speed = 32f, spread = 4.5f,
                reload = 4.2f, ammo = AmmoType.Rifle, magazine = 60, pellets = 1, burst = 1, noise = 1.2f, sell = 330, buy = 7500, level = 5,
                coins = 1700, seconds = 420, size = new Vector2Int(5, 2), parts = new[] { ("metal", 18), ("scrap", 10) } },
            new Gun { id = "longshot", asset = "Longshot", name = "Longshot .50", about = "One round, one problem less. The whole map hears it.",
                kind = WeaponClass.Rifle, rarity = Rarity.Legendary, damage = 140f, interval = 2f, range = 26f, speed = 70f, spread = 0f,
                reload = 3.2f, ammo = AmmoType.Rifle, magazine = 5, pellets = 1, burst = 1, noise = 1.4f, sell = 700, buy = 15000, level = 5,
                coins = 3000, seconds = 780, size = new Vector2Int(5, 2), parts = new[] { ("metal", 20), ("electronics", 10) } },
        };

        // Percent of a table's ordinary weight. Uncommon and better also come from the loot tiers, by their rarity.
        static readonly (string table, string id, int percent)[] Finds =
        {
            ("Loot_WeaponCase", "pipe_smg", 6), ("Loot_WeaponCase", "service_pistol", 5), ("Loot_WeaponCase", "scrap_crossbow", 3),
            ("Loot_WeaponCase", "lever_rifle", 3), ("Loot_WeaponCase", "machine_pistol", 2), ("Loot_WeaponCase", "pump_shotgun", 2),
            ("Loot_WeaponCase", "burst_carbine", 2),
            ("Loot_ArmoredCrate", "pump_shotgun", 3), ("Loot_ArmoredCrate", "burst_carbine", 3), ("Loot_ArmoredCrate", "drumbeat_smg", 1),
            ("Loot_ArmoredCrate", "breacher", 1), ("Loot_ArmoredCrate", "battle_rifle", 1), ("Loot_ArmoredCrate", "harvester_lmg", 1),
            ("Loot_DuffelBag", "pipe_smg", 2), ("Loot_DuffelBag", "service_pistol", 1),
            ("Loot_Toolbox", "pipe_smg", 1),
        };

        [MenuItem("Dustline/Build Weapon Pack 2")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            Dictionary<string, ItemDefinition> items = LoadItems();
            var bullet = AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"{Root}/Weapons/Weapon_Pistol.asset").ProjectilePrefab;
            var made = new List<ItemDefinition>();
            var recipes = new List<CraftingRecipe>();
            foreach (Gun gun in Guns)
            {
                ItemDefinition item = Item(gun, Weapon(gun, bullet));
                items[gun.id] = item;
                made.Add(item);
                recipes.Add(Recipe(gun, items));
            }

            AddToCatalogs(made, recipes);
            StockTraders();
            // the containers (calls AddLoot), then the tiers that are filled by rarity
            EconomyLoot.Apply();
            CombatContentBuilder.BuildLootTiers();
            EconomyBaseline.Apply();
            ForgeRecipeBuilder.Apply();
            AssetDatabase.SaveAssets();
            Debug.Log($"Weapon pack 2 built: {Guns.Length} weapons.");
        }

        // Puts the guns on the Weapon Dealer's shelves. Build Traders rewrites the levels and calls this again.
        public static void StockTraders()
        {
            var stock = AssetDatabase.LoadAssetAtPath<TraderStock>($"{Root}/Trading/Stock_WeaponDealer.asset");
            if (stock == null)
                return;

            Dictionary<string, ItemDefinition> items = LoadItems();
            var own = new HashSet<string>(Guns.Select(g => g.id));
            var shelves = new List<List<ItemDefinition>>();
            for (int i = 0; i < stock.Ranks.Length; i++)
            {
                List<ItemDefinition> goods = stock.Ranks[i].items.Where(g => g != null && !own.Contains(g.Id)).ToList();
                goods.AddRange(Guns.Where(g => g.level == i + 1 && items.ContainsKey(g.id)).Select(g => items[g.id]));
                shelves.Add(goods);
            }

            Set(stock, so =>
            {
                SerializedProperty ranks = so.FindProperty("ranks");
                for (int i = 0; i < shelves.Count; i++)
                    Fill(ranks.GetArrayElementAtIndex(i).FindPropertyRelative("items"), shelves[i]);
            });
        }

        // Puts the guns into the containers. EconomyLoot.Apply calls it before it mixes in the goods.
        public static void AddLoot()
        {
            Dictionary<string, ItemDefinition> items = LoadItems();
            var own = new HashSet<string>(Guns.Select(g => g.id));
            // what other builders put in as a percentage does not count as ordinary weight, or running twice would shift it
            var shares = new HashSet<string>(EconomyContent.Items.Concat(EconomyContent.Gear).Select(i => i.Id));
            foreach (var group in Finds.GroupBy(f => f.table))
            {
                var table = AssetDatabase.LoadAssetAtPath<LootTable>($"{Root}/Containers/{group.Key}.asset");
                if (table == null)
                    continue;

                List<(ItemDefinition item, int percent)> finds = group.Where(f => items.ContainsKey(f.id)).Select(f => (items[f.id], f.percent)).ToList();
                if (finds.Count == 0)
                    continue;

                LootEntry[] entries = LootShares.WithGear(table.Entries, shares, own, finds);
                Set(table, so =>
                {
                    SerializedProperty list = so.FindProperty("entries");
                    list.arraySize = entries.Length;
                    for (int i = 0; i < entries.Length; i++)
                    {
                        SerializedProperty p = list.GetArrayElementAtIndex(i);
                        p.FindPropertyRelative("item").objectReferenceValue = entries[i].item;
                        p.FindPropertyRelative("weight").floatValue = entries[i].weight;
                        p.FindPropertyRelative("minCount").intValue = entries[i].minCount;
                        p.FindPropertyRelative("maxCount").intValue = entries[i].maxCount;
                    }
                });
            }
        }

        static WeaponDefinition Weapon(Gun gun, Projectile bullet)
        {
            var weapon = LoadOrCreate<WeaponDefinition>($"{Root}/Weapons/Weapon_{gun.asset}.asset");
            Set(weapon, so =>
            {
                so.FindProperty("displayName").stringValue = gun.name;
                so.FindProperty("weaponClass").intValue = (int)gun.kind;
                so.FindProperty("damage").floatValue = gun.damage;
                so.FindProperty("fireInterval").floatValue = gun.interval;
                so.FindProperty("range").floatValue = gun.range;
                so.FindProperty("projectileSpeed").floatValue = gun.speed;
                so.FindProperty("spreadDegrees").floatValue = gun.spread;
                so.FindProperty("projectilePrefab").objectReferenceValue = bullet;
                so.FindProperty("ammoType").intValue = (int)gun.ammo;
                so.FindProperty("magazineSize").intValue = gun.magazine;
                so.FindProperty("reloadSeconds").floatValue = gun.reload;
                so.FindProperty("pellets").intValue = gun.pellets;
                so.FindProperty("burstCount").intValue = gun.burst;
                if (gun.burst > 1)
                    so.FindProperty("burstInterval").floatValue = gun.burstInterval;
                so.FindProperty("noiseScale").floatValue = gun.noise;
            });
            return weapon;
        }

        static ItemDefinition Item(Gun gun, WeaponDefinition weapon)
        {
            var item = LoadOrCreate<ItemDefinition>($"{Root}/Items/Item_{gun.asset}.asset");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{gun.id}.fbx");
            Sprite icon = Icon($"{Icons}/{gun.id}.png");
            if (model == null || icon == null)
                Debug.LogWarning($"Weapon pack 2: {gun.id} has no {(model == null ? "model" : "icon")} (tools/blender/make_weapons2.py).");
            Set(item, so =>
            {
                so.FindProperty("id").stringValue = gun.id;
                so.FindProperty("displayName").stringValue = gun.name;
                so.FindProperty("category").intValue = (int)ItemCategory.Equipment;
                so.FindProperty("rarity").intValue = (int)gun.rarity;
                so.FindProperty("maxStack").intValue = 1;
                so.FindProperty("sellValue").intValue = gun.sell;
                so.FindProperty("buyPrice").intValue = gun.buy;
                so.FindProperty("description").stringValue = gun.about;
                so.FindProperty("size").vector2IntValue = gun.size;
                so.FindProperty("worldModel").objectReferenceValue = model;
                so.FindProperty("icon").objectReferenceValue = icon;
                so.FindProperty("equipSlot").intValue = (int)EquipSlot.Weapon;
                so.FindProperty("weapon").objectReferenceValue = weapon;
            });
            return item;
        }

        static CraftingRecipe Recipe(Gun gun, Dictionary<string, ItemDefinition> items)
        {
            var recipe = LoadOrCreate<CraftingRecipe>($"{Root}/Crafting/Recipe_{gun.asset}.asset");
            Set(recipe, so =>
            {
                so.FindProperty("workshop").intValue = (int)Workshop.WeaponForge;
                so.FindProperty("output").objectReferenceValue = items[gun.id];
                so.FindProperty("outputCount").intValue = 1;
                so.FindProperty("coinCost").intValue = gun.coins;
                so.FindProperty("seconds").intValue = gun.seconds;
                SerializedProperty list = so.FindProperty("ingredients");
                list.arraySize = gun.parts.Length;
                for (int i = 0; i < gun.parts.Length; i++)
                {
                    SerializedProperty p = list.GetArrayElementAtIndex(i);
                    p.FindPropertyRelative("item").objectReferenceValue = items[gun.parts[i].id];
                    p.FindPropertyRelative("count").intValue = gun.parts[i].count;
                }
            });
            return recipe;
        }

        static void AddToCatalogs(List<ItemDefinition> made, List<CraftingRecipe> recipes)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Project/Resources/ItemCatalog.asset");
            List<ItemDefinition> all = catalog.Items.Where(i => i != null).ToList();
            all.AddRange(made.Where(i => !all.Contains(i)));
            Set(catalog, so => Fill(so.FindProperty("items"), all));

            var recipeCatalog = AssetDatabase.LoadAssetAtPath<RecipeCatalog>("Assets/_Project/Resources/RecipeCatalog.asset");
            List<CraftingRecipe> list = recipeCatalog.Recipes.Where(r => r != null).ToList();
            list.AddRange(recipes.Where(r => !list.Contains(r)));
            Set(recipeCatalog, so => Fill(so.FindProperty("recipes"), list));
        }

        static Sprite Icon(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                return null;
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Dictionary<string, ItemDefinition> LoadItems()
        {
            var items = new Dictionary<string, ItemDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { $"{Root}/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null && !string.IsNullOrEmpty(item.Id))
                    items[item.Id] = item;
            }
            return items;
        }

        static void Fill<T>(SerializedProperty list, List<T> values) where T : Object
        {
            list.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        static void Set(Object asset, System.Action<SerializedObject> change)
        {
            var so = new SerializedObject(asset);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
