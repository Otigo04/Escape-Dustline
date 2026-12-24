using System.Collections.Generic;
using System.Linq;
using Dustline.Combat;
using Dustline.Crafting;
using Dustline.Loot;
using Dustline.Trading;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // The second batch of weapons (with sci-fi ones and their energy cells) and the crafting times of all recipes.
    // Safe to run again: it updates the assets it finds. Models and icons come from tools/blender/make_weapons.py.
    public static class WeaponPackBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects";
        const string Models = "Assets/_Project/Art/Models/Items";
        const string Icons = "Assets/_Project/UI/Icons";

        static Dictionary<string, ItemDefinition> items;

        struct Gun
        {
            public string id, asset, name, about;
            public WeaponClass kind;
            public Rarity rarity;
            public float damage, interval, range, speed, spread, reload;
            public AmmoType ammo;
            public int magazine, pellets, sell, coins, seconds;
            public Color beam;
            public Vector2Int size;
            public (string id, int count)[] parts;
        }

        static readonly Color None = new Color(0f, 0f, 0f, 0f);

        static readonly Gun[] Guns =
        {
            new Gun { id = "sawed_off", asset = "SawedOff", name = "Sawed-Off", about = "Two barrels, no manners. Deadly up close.",
                kind = WeaponClass.Rifle, rarity = Rarity.Uncommon, damage = 9f, interval = 0.9f, range = 8f, speed = 24f, spread = 24f,
                reload = 1.8f, ammo = AmmoType.Pistol, magazine = 2, pellets = 6, sell = 50, coins = 200, seconds = 60, beam = None,
                size = new Vector2Int(3, 1), parts = new[] { ("scrap", 6), ("metal", 3) } },
            new Gun { id = "hand_cannon", asset = "HandCannon", name = "Hand Cannon", about = "Kicks like a mule, hits like two.",
                kind = WeaponClass.Pistol, rarity = Rarity.Rare, damage = 42f, interval = 0.75f, range = 13f, speed = 30f, spread = 2f,
                reload = 1.8f, ammo = AmmoType.Pistol, magazine = 7, pellets = 1, sell = 110, coins = 500, seconds = 90, beam = None,
                size = new Vector2Int(2, 1), parts = new[] { ("scrap", 6), ("metal", 6) } },
            new Gun { id = "arc_pistol", asset = "ArcPistol", name = "Arc Pistol", about = "Old-world tech. Spits charged light.",
                kind = WeaponClass.Pistol, rarity = Rarity.Rare, damage = 18f, interval = 0.25f, range = 12f, speed = 34f, spread = 1.5f,
                reload = 1.2f, ammo = AmmoType.Energy, magazine = 20, pellets = 1, sell = 130, coins = 600, seconds = 120,
                beam = new Color(0.2f, 0.9f, 1f, 1f), size = new Vector2Int(2, 1), parts = new[] { ("electronics", 4), ("metal", 4) } },
            new Gun { id = "ridge_dmr", asset = "RidgeCarbine", name = "Ridge Carbine", about = "One careful shot after another.",
                kind = WeaponClass.Rifle, rarity = Rarity.Epic, damage = 32f, interval = 0.45f, range = 19f, speed = 36f, spread = 1f,
                reload = 2.2f, ammo = AmmoType.Rifle, magazine = 15, pellets = 1, sell = 260, coins = 1200, seconds = 240, beam = None,
                size = new Vector2Int(5, 1), parts = new[] { ("metal", 10), ("electronics", 3) } },
            new Gun { id = "grinder_lmg", asset = "Grinder", name = "Grinder LMG", about = "Eighty rounds and no reason to stop.",
                kind = WeaponClass.Rifle, rarity = Rarity.Epic, damage = 13f, interval = 0.09f, range = 15f, speed = 30f, spread = 7f,
                reload = 3.6f, ammo = AmmoType.Rifle, magazine = 80, pellets = 1, sell = 310, coins = 1600, seconds = 360, beam = None,
                size = new Vector2Int(5, 2), parts = new[] { ("metal", 14), ("scrap", 10) } },
            new Gun { id = "tesla_scatter", asset = "TeslaScatter", name = "Tesla Scatter", about = "A fistful of lightning.",
                kind = WeaponClass.Rifle, rarity = Rarity.Epic, damage = 14f, interval = 0.6f, range = 9f, speed = 28f, spread = 28f,
                reload = 2f, ammo = AmmoType.Energy, magazine = 10, pellets = 5, sell = 340, coins = 1800, seconds = 360,
                beam = new Color(0.62f, 0.45f, 1f, 1f), size = new Vector2Int(4, 2), parts = new[] { ("electronics", 8), ("metal", 6) } },
            new Gun { id = "plasma_rifle", asset = "PlasmaRifle", name = "Plasma Rifle", about = "Slow green bolts that melt armor and pride.",
                kind = WeaponClass.Rifle, rarity = Rarity.Epic, damage = 40f, interval = 0.35f, range = 15f, speed = 20f, spread = 2f,
                reload = 2f, ammo = AmmoType.Energy, magazine = 24, pellets = 1, sell = 400, coins = 2200, seconds = 480,
                beam = new Color(0.45f, 1f, 0.3f, 1f), size = new Vector2Int(4, 2), parts = new[] { ("electronics", 10), ("metal", 10) } },
            // pierces two bodies and the tank's plate (pierce = 2, set by Dustline > Build Enemy Roster); no longer one-shots raiders
            new Gun { id = "rail_gun", asset = "RailGun", name = "Rail Gun", about = "Through the plate, through him, through the one behind.",
                kind = WeaponClass.Rifle, rarity = Rarity.Legendary, damage = 52f, interval = 0.6f, range = 22f, speed = 80f, spread = 0f,
                reload = 2.8f, ammo = AmmoType.Energy, magazine = 6, pellets = 1, sell = 800, coins = 3500, seconds = 900,
                beam = new Color(1f, 0.3f, 0.75f, 1f), size = new Vector2Int(5, 2), parts = new[] { ("electronics", 16), ("metal", 14) } },
        };

        [MenuItem("Dustline/Build Weapon Pack")]
        public static void Build()
        {
            LoadItems();
            var made = new List<ItemDefinition>();
            var recipes = new List<CraftingRecipe>();

            ItemDefinition cell = Item("energy_cell", "Item_EnergyCell", "Energy Cell", ItemCategory.Ammo, Rarity.Rare, 60, 1, 3,
                "Charge for energy weapons.", Vector2Int.one);
            Set(cell, so => so.FindProperty("ammoType").intValue = (int)AmmoType.Energy);
            items["energy_cell"] = cell;
            made.Add(cell);

            var bullet = AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"{Root}/Weapons/Weapon_Pistol.asset").ProjectilePrefab;
            foreach (Gun gun in Guns)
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
                    so.FindProperty("beamColor").colorValue = gun.beam;
                });

                ItemDefinition item = Item(gun.id, "Item_" + gun.asset, gun.name, ItemCategory.Equipment, gun.rarity, 1, gun.sell, 0,
                    gun.about, gun.size);
                Set(item, so =>
                {
                    so.FindProperty("equipSlot").intValue = (int)EquipSlot.Weapon;
                    so.FindProperty("weapon").objectReferenceValue = weapon;
                });
                items[gun.id] = item;
                made.Add(item);
                recipes.Add(Recipe("Recipe_" + gun.asset, gun.id, 1, gun.coins, gun.seconds, gun.parts));
            }

            recipes.Insert(0, Recipe("Recipe_EnergyCell", "energy_cell", 10, 12, 20, new[] { ("electronics", 1), ("metal", 1) }));

            Times();
            AddToCatalogs(made, recipes, cell);
            EconomyBaseline.Apply();
            ForgeRecipeBuilder.Apply();
            AssetDatabase.SaveAssets();
            Debug.Log($"Weapon pack built: {Guns.Length} weapons and energy cells.");
        }

        // Every craft takes time; small things seconds, the big guns minutes.
        static void Times()
        {
            Recipe("Recipe_PistolAmmo", "ammo_pistol", 10, 4, 10, new[] { ("metal", 1), ("scrap", 1) });
            Amount("Recipe_RifleAmmo", 10, 10, 15);
            Seconds("Recipe_SmallPack", 20);
            Seconds("Recipe_TrailBoots", 30);
            Seconds("Recipe_FragGrenade", 30);
            Seconds("Recipe_WorkHelmet", 45);
            Seconds("Recipe_ScoutPack", 45);
            Seconds("Recipe_ScrapVest", 60);
            Seconds("Recipe_DustRevolver", 60);
            Seconds("Recipe_HaulerPack", 120);
            Seconds("Recipe_RattlerSmg", 180);
            Seconds("Recipe_HuntingRifle", 300);
            Seconds("Recipe_DustlineAr", 600);
        }

        static CraftingRecipe Existing(string asset) => AssetDatabase.LoadAssetAtPath<CraftingRecipe>($"{Root}/Crafting/{asset}.asset");

        static void Seconds(string asset, int seconds) => Set(Existing(asset), so => so.FindProperty("seconds").intValue = seconds);

        static void Amount(string asset, int count, int coins, int seconds) => Set(Existing(asset), so =>
        {
            so.FindProperty("outputCount").intValue = count;
            so.FindProperty("coinCost").intValue = coins;
            so.FindProperty("seconds").intValue = seconds;
        });

        static CraftingRecipe Recipe(string asset, string output, int count, int coins, int seconds, (string id, int count)[] parts)
        {
            var recipe = LoadOrCreate<CraftingRecipe>($"{Root}/Crafting/{asset}.asset");
            Set(recipe, so =>
            {
                so.FindProperty("workshop").intValue = (int)Workshop.WeaponForge;
                so.FindProperty("output").objectReferenceValue = items[output];
                so.FindProperty("outputCount").intValue = count;
                so.FindProperty("coinCost").intValue = coins;
                so.FindProperty("seconds").intValue = seconds;
                SerializedProperty list = so.FindProperty("ingredients");
                list.arraySize = parts.Length;
                for (int i = 0; i < parts.Length; i++)
                {
                    SerializedProperty p = list.GetArrayElementAtIndex(i);
                    p.FindPropertyRelative("item").objectReferenceValue = items[parts[i].id];
                    p.FindPropertyRelative("count").intValue = parts[i].count;
                }
            });
            return recipe;
        }

        static void LoadItems()
        {
            items = new Dictionary<string, ItemDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { $"{Root}/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null)
                    items[item.Id] = item;
            }
        }

        static ItemDefinition Item(string id, string asset, string name, ItemCategory category, Rarity rarity, int stack, int sell,
            int buy, string description, Vector2Int size)
        {
            var item = LoadOrCreate<ItemDefinition>($"{Root}/Items/{asset}.asset");
            Sprite icon = Sprite($"{Icons}/{id}.png");
            Set(item, so =>
            {
                so.FindProperty("id").stringValue = id;
                so.FindProperty("displayName").stringValue = name;
                so.FindProperty("category").intValue = (int)category;
                so.FindProperty("rarity").intValue = (int)rarity;
                so.FindProperty("maxStack").intValue = stack;
                so.FindProperty("sellValue").intValue = sell;
                so.FindProperty("buyPrice").intValue = buy;
                so.FindProperty("description").stringValue = description;
                so.FindProperty("size").vector2IntValue = size;
                so.FindProperty("worldModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{id}.fbx");
                so.FindProperty("icon").objectReferenceValue = icon;
            });
            return item;
        }

        static Sprite Sprite(string path)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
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

        static void AddToCatalogs(List<ItemDefinition> made, List<CraftingRecipe> recipes, ItemDefinition cell)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Project/Resources/ItemCatalog.asset");
            var all = catalog.Items.Where(i => i != null).ToList();
            all.AddRange(made.Where(i => !all.Contains(i)));
            SetList(catalog, "items", all);

            var recipeCatalog = AssetDatabase.LoadAssetAtPath<RecipeCatalog>("Assets/_Project/Resources/RecipeCatalog.asset");
            var list = recipeCatalog.Recipes.Where(r => r != null).ToList();
            list.AddRange(recipes.Where(r => !list.Contains(r)));
            SetList(recipeCatalog, "recipes", list);

            var stock = AssetDatabase.LoadAssetAtPath<TraderStock>($"{Root}/Trading/Stock_Quartermaster.asset");
            var goods = stock.Items.Where(i => i != null).ToList();
            if (!goods.Contains(cell))
                goods.Add(cell);
            SetList(stock, "items", goods);
        }

        static void SetList<T>(Object asset, string property, List<T> values) where T : Object => Set(asset, so =>
        {
            SerializedProperty list = so.FindProperty(property);
            list.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        });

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
