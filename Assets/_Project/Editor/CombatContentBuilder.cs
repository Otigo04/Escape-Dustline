using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Characters;
using Dustline.Combat;
using Dustline.Crafting;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Trading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Dustline.EditorTools
{
    // Builds the content around combat and looting: item sizes, ammunition, grenades, backpacks, weapon magazines, enemy types
    // with their bodies, recipes and trader stock. Safe to run again, it overwrites its own assets.
    // Menus: Dustline > Build Combat Content, Dustline > Set Up Raid Enemies.
    public static class CombatContentBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects";
        const string ItemFolder = Root + "/Items";
        const string WeaponFolder = Root + "/Weapons";
        const string EnemyFolder = Root + "/Enemies";
        const string ContainerFolder = Root + "/Containers";
        const string CraftingFolder = Root + "/Crafting";
        const string CombatFolder = Root + "/Combat";
        const string ModelFolder = "Assets/_Project/Art/Models/Items";
        const string ItemIconFolder = "Assets/_Project/UI/Icons";
        const string EnemyPrefabFolder = "Assets/_Project/Prefabs/Enemies";

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static Dictionary<string, ItemDefinition> items;

        // Only what the suburbs add: the loot tier tables (and the Block Captain). Leaves items, prices, recipes and
        // trader stock alone, which Build Combat Content would set back to its first values.
        [MenuItem("Dustline/Build Suburbs Content")]
        public static void BuildSuburbsContent()
        {
            Directory.CreateDirectory(TableFolder);
            LoadItems();
            TierTables();
            Captain();
            RaiderVariants();
            EconomyLoot.Apply();
            AssetDatabase.SaveAssets();
            Debug.Log("Suburbs content built.");
        }

        // Raiders that are dressed at random (RaiderLooks), so a squad never looks like clones.
        static readonly HashSet<string> RandomLook = new HashSet<string> { "Enemy_Raider", "Enemy_Rifleman", "Enemy_Shotgunner" };

        // Two more kinds of raider: the rifleman shoots far, slow and hard and stays back, the shotgunner rushes in and
        // fires a spread of pellets up close. Plus the random look for the old raider.
        static void RaiderVariants()
        {
            EnemyGun("Weapon_RiflemanRifle", "Rifleman Rifle", damage: 12f, interval: 2.4f, range: 18f, spread: 2.5f, burst: 1, burstInterval: 0.1f);
            EnemyGun("Weapon_RaiderShotgun", "Raider Shotgun", damage: 3.5f, interval: 2.0f, range: 7.5f, spread: 22f, burst: 1, burstInterval: 0.1f);
            var shotgun = new SerializedObject(Load<WeaponDefinition>($"{WeaponFolder}/Weapon_RaiderShotgun.asset"));
            shotgun.FindProperty("pellets").intValue = 6;
            shotgun.ApplyModifiedPropertiesWithoutUndo();

            Enemy("Enemy_Rifleman", "Rifleman", EnemyRank.Raider, health: 70f, speed: 3.0f, detection: 18f, min: 10f, max: 14f, windup: 0.7f,
                weapon: "Weapon_RiflemanRifle", corpse: "CorpseRaider", grenade: null, cooldown: 7f);
            Enemy("Enemy_Shotgunner", "Shotgunner", EnemyRank.Raider, health: 100f, speed: 3.8f, detection: 12f, min: 2.5f, max: 5f, windup: 0.4f,
                weapon: "Weapon_RaiderShotgun", corpse: "CorpseRaider", grenade: null, cooldown: 7f);

            EnemyPrefab("Enemy_Rifleman", "hunting_rifle", 1.06f, 1.65f,
                new Appearance { skinTone = 0, hairColor = 1, hair = "hair_short", hat = "hat_goggles", top = "top_green", pants = "pants_brown" },
                "Extra_Scarf");
            EnemyPrefab("Enemy_Shotgunner", "sawed_off", 1.12f, 1.7f,
                new Appearance { skinTone = 2, hairColor = 0, hair = "", hat = "hat_helmet", top = "top_red", pants = "pants_black" },
                "Extra_Vest", "Extra_Tape");

            // the old raider keeps its values, only its look turns random
            GameObject raider = PrefabUtility.LoadPrefabContents($"{EnemyPrefabFolder}/Enemy_Raider.prefab");
            try
            {
                var avatar = new SerializedObject(raider.GetComponent<EnemyAvatar>());
                avatar.FindProperty("randomLook").boolValue = true;
                avatar.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(raider, $"{EnemyPrefabFolder}/Enemy_Raider.prefab");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(raider);
            }
        }

        // The boss of Tungelheim Suburbs: an officer with an assault rifle firing bursts of three, grenades, and a body
        // that always holds one or two items of tier 3 (epic or better, GDD: map bosses give at least tier 4).
        static void Captain()
        {
            EnemyGun("Weapon_CaptainRifle", "Captain Rifle", damage: 8f, interval: 1.6f, range: 15f, spread: 6f, burst: 3, burstInterval: 0.11f);

            Corpse("CorpseCaptain", "Block Captain", 4f, 2, 3,
                new[]
                {
                    G("ammo_rifle", 1f, 30, 45), G("frag_grenade", 1f, 1, 2), G("medkit", 1f), G("gold_ring", 0.8f), G("pack_scout", 0.4f), G("burst_carbine", 0.25f)
                },
                new[] { E("electronics", 20, 2, 4), E("metal", 20, 3, 5), E("adrenaline", 15), E("old_watch", 15), E("work_helmet", 8) });
            var body = new SerializedObject(Load<ContainerDefinition>($"{ContainerFolder}/Container_CorpseCaptain.asset"));
            body.FindProperty("bonusTable").objectReferenceValue = Load<LootTable>($"{TableFolder}/Loot_Tier3.asset");
            body.FindProperty("bonusMin").intValue = 1;
            body.FindProperty("bonusMax").intValue = 2;
            body.ApplyModifiedPropertiesWithoutUndo();

            Enemy("Enemy_Captain", "Block Captain", EnemyRank.Boss, health: 600f, speed: 3f, detection: 15f, min: 5f, max: 10f, windup: 0.5f,
                weapon: "Weapon_CaptainRifle", corpse: "CorpseCaptain", grenade: "Grenade_Enemy", cooldown: 10f);
            EnemyPrefab("Enemy_Captain", "dustline_ar", 1.35f, 2.1f,
                new Appearance { skinTone = 1, hairColor = 1, hair = "hair_short", hat = "hat_cap", top = "top_black", pants = "pants_black" },
                "Extra_Vest", "Extra_Glasses");
            Fights<CaptainBoss>("Enemy_Captain");
        }

        [MenuItem("Dustline/Build Combat Content")]
        public static void Build()
        {
            Directory.CreateDirectory(CombatFolder);
            foreach (string id in new[] { "ammo_pistol", "ammo_rifle", "frag_grenade" })
                ImportIcon($"{ItemIconFolder}/{id}.png");

            GrenadeDefinition frag = Grenade("Grenade_Frag", 70f, 3.2f, 1.5f, 0.7f, 9f);
            Grenade("Grenade_Enemy", 34f, 2.8f, 1.9f, 0.9f, 11f);

            Items(frag);
            Weapons();
            Catalog();
            Corpses();
            Enemies();
            Recipes();
            Trader();

            EconomyBaseline.Apply();
            ForgeRecipeBuilder.Apply();
            EconomyLoot.Apply();
            AssetDatabase.SaveAssets();
            Debug.Log("Combat content built.");
        }

        // ----- Items -----

        static void Items(GrenadeDefinition frag)
        {
            Item("ammo_pistol", "Item_PistolAmmo", "Pistol Ammo", ItemCategory.Ammo, Rarity.Common, 60, 0, 1,
                "For pistols and SMGs.", ammo: AmmoType.Pistol);
            Item("ammo_rifle", "Item_RifleAmmo", "Rifle Ammo", ItemCategory.Ammo, Rarity.Uncommon, 40, 1, 2,
                "Long rounds for rifles.", ammo: AmmoType.Rifle);
            Item("frag_grenade", "Item_FragGrenade", "Frag Grenade", ItemCategory.Throwable, Rarity.Rare, 3, 15, 60,
                "Pull, throw, keep your distance.", grenade: frag);

            Pack("pack_small", "Item_SmallPack", "Small Pack", Rarity.Common, 20, 80, 5, 4, "backpack_small", "Backpack_Small",
                new Color(0.55f, 0.4f, 0.25f), new Vector2Int(2, 2), "A school bag that has seen things.");
            Pack("pack_scout", "Item_ScoutPack", "Scout Pack", Rarity.Uncommon, 50, 0, 6, 5, "backpack_scout", "Backpack_Scout",
                new Color(0.24f, 0.49f, 0.45f), new Vector2Int(3, 3), "Light frame, bed roll, plenty of room.");
            Pack("pack_big", "Item_HaulerPack", "Hauler Pack", Rarity.Rare, 110, 0, 6, 7, "backpack_big", "Backpack_Big",
                new Color(0.34f, 0.38f, 0.24f), new Vector2Int(3, 3), "A military hauler. Carry everything.");

            // cells each item takes
            var sizes = new Dictionary<string, Vector2Int>
            {
                { "scrap_pistol", new Vector2Int(2, 1) }, { "dust_revolver", new Vector2Int(2, 1) }, { "rattler_smg", new Vector2Int(3, 2) },
                { "hunting_rifle", new Vector2Int(5, 1) }, { "dustline_ar", new Vector2Int(4, 2) }, { "medkit", new Vector2Int(2, 2) },
                { "scrap_vest", new Vector2Int(2, 2) }, { "work_helmet", new Vector2Int(2, 2) }, { "trail_boots", new Vector2Int(2, 2) },
            };
            LoadItems();
            foreach (var pair in sizes)
            {
                if (!items.TryGetValue(pair.Key, out ItemDefinition item))
                    continue;

                var so = new SerializedObject(item);
                so.FindProperty("size").vector2IntValue = pair.Value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void Item(string id, string asset, string name, ItemCategory category, Rarity rarity, int stack, int sell, int buy,
            string description, AmmoType ammo = AmmoType.None, GrenadeDefinition grenade = null)
        {
            var so = Basic(id, asset, name, category, rarity, stack, sell, buy, description);
            so.FindProperty("ammoType").intValue = (int)ammo;
            so.FindProperty("grenade").objectReferenceValue = grenade;
            so.FindProperty("size").vector2IntValue = Vector2Int.one;
            so.FindProperty("worldModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}/{id}.fbx");
            so.FindProperty("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>($"{ItemIconFolder}/{id}.png");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Pack(string id, string asset, string name, Rarity rarity, int sell, int buy, int width, int height, string icon,
            string worn, Color color, Vector2Int size, string description)
        {
            var so = Basic(id, asset, name, ItemCategory.Equipment, rarity, 1, sell, buy, description);
            so.FindProperty("equipSlot").intValue = (int)EquipSlot.Backpack;
            so.FindProperty("carrySize").vector2IntValue = new Vector2Int(width, height);
            so.FindProperty("wornModel").stringValue = worn;
            so.FindProperty("wornColor").colorValue = color;
            so.FindProperty("size").vector2IntValue = size;
            so.FindProperty("worldModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}/{id}.fbx");
            so.FindProperty("icon").objectReferenceValue = Resources.Load<Sprite>("Icons/" + icon);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static SerializedObject Basic(string id, string asset, string name, ItemCategory category, Rarity rarity, int stack, int sell,
            int buy, string description)
        {
            var item = LoadOrCreate<ItemDefinition>($"{ItemFolder}/{asset}.asset");
            var so = new SerializedObject(item);
            so.FindProperty("id").stringValue = id;
            so.FindProperty("displayName").stringValue = name;
            so.FindProperty("category").intValue = (int)category;
            so.FindProperty("rarity").intValue = (int)rarity;
            so.FindProperty("maxStack").intValue = stack;
            so.FindProperty("sellValue").intValue = sell;
            so.FindProperty("buyPrice").intValue = buy;
            so.FindProperty("description").stringValue = description;
            return so;
        }

        static GrenadeDefinition Grenade(string asset, float damage, float radius, float fuse, float flight, float range)
        {
            var grenade = LoadOrCreate<GrenadeDefinition>($"{CombatFolder}/{asset}.asset");
            var so = new SerializedObject(grenade);
            so.FindProperty("damage").floatValue = damage;
            so.FindProperty("radius").floatValue = radius;
            so.FindProperty("fuseSeconds").floatValue = fuse;
            so.FindProperty("flightSeconds").floatValue = flight;
            so.FindProperty("throwRange").floatValue = range;
            so.FindProperty("model").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}/frag_grenade.fbx");
            so.ApplyModifiedPropertiesWithoutUndo();
            return grenade;
        }

        // ----- Weapons -----

        static void Weapons()
        {
            Magazine("Weapon_Pistol", AmmoType.Pistol, 12, 1.4f);
            Magazine("Weapon_Revolver", AmmoType.Pistol, 6, 2.0f);
            Magazine("Weapon_Smg", AmmoType.Pistol, 30, 1.8f);
            Magazine("Weapon_HuntingRifle", AmmoType.Rifle, 5, 2.4f);
            Magazine("Weapon_AssaultRifle", AmmoType.Rifle, 30, 2.1f);

            // enemy guns: no ammunition, bursts
            EnemyGun("Weapon_RaiderSmg", "Raider SMG", damage: 4f, interval: 1.7f, range: 12f, spread: 9f, burst: 4, burstInterval: 0.12f);
            EnemyGun("Weapon_WarlordSmg", "Warlord SMG", damage: 6f, interval: 1.5f, range: 13f, spread: 12f, burst: 8, burstInterval: 0.09f);
        }

        static void Magazine(string asset, AmmoType ammo, int size, float reload)
        {
            var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"{WeaponFolder}/{asset}.asset");
            var so = new SerializedObject(weapon);
            so.FindProperty("ammoType").intValue = (int)ammo;
            so.FindProperty("magazineSize").intValue = size;
            so.FindProperty("reloadSeconds").floatValue = reload;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void EnemyGun(string asset, string name, float damage, float interval, float range, float spread, int burst, float burstInterval)
        {
            string path = $"{WeaponFolder}/{asset}.asset";
            if (AssetDatabase.LoadAssetAtPath<WeaponDefinition>(path) == null)
                AssetDatabase.CopyAsset($"{WeaponFolder}/Weapon_EnemyRanged.asset", path);

            var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(path);
            var so = new SerializedObject(weapon);
            so.FindProperty("m_Name").stringValue = asset;
            so.FindProperty("displayName").stringValue = name;
            so.FindProperty("damage").floatValue = damage;
            so.FindProperty("fireInterval").floatValue = interval;
            so.FindProperty("range").floatValue = range;
            so.FindProperty("spreadDegrees").floatValue = spread;
            so.FindProperty("burstCount").intValue = burst;
            so.FindProperty("burstInterval").floatValue = burstInterval;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ----- Catalog, bodies, enemies -----

        static void LoadItems()
        {
            items = new Dictionary<string, ItemDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { ItemFolder }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null)
                    items[item.Id] = item;
            }
        }

        static void Catalog()
        {
            LoadItems();
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Project/Resources/ItemCatalog.asset");
            var list = catalog.Items.Where(i => i != null).ToList();
            list.AddRange(items.Values.Where(i => !list.Contains(i)).OrderBy(i => i.Id));
            SetArray(new SerializedObject(catalog), "items", list);
        }

        // Extra loot deeper in a map: tier 1 uncommon and rare, tier 2 rare and some epic, tier 3 epic and a little
        // legendary. Built from the items by their rarity, so new items join by themselves.
        const string TableFolder = Root + "/LootTables";

        static void TierTables()
        {
            TierTable(1, (Rarity.Uncommon, 3f), (Rarity.Rare, 1f));
            TierTable(2, (Rarity.Rare, 3f), (Rarity.Epic, 0.6f));
            TierTable(3, (Rarity.Epic, 3f), (Rarity.Legendary, 0.35f));
        }

        // Barter goods outnumber gear and valuables about three to one. Split by count they made up half to three
        // quarters of the deep loot, so the "good find" was mostly junk to sell. Now they get a fixed share per rarity.
        const float BarterShare = 0.25f;

        // Only the tier tables, nothing else is touched (bodies of veterans and champions point at the same assets).
        [MenuItem("Dustline/Build Loot Tiers")]
        public static void BuildLootTiers()
        {
            Directory.CreateDirectory(TableFolder);
            LoadItems();
            TierTables();
            AssetDatabase.SaveAssets();
            Debug.Log("Loot tier tables built.");
        }

        static void TierTable(int tier, params (Rarity rarity, float weight)[] shares)
        {
            var entries = new List<LootEntry>();
            foreach (var (rarity, weight) in shares)
            {
                // quest items are placed by the quests, keys by the locked rooms (KeyDirector), blueprints lie in a few tables only
                // (BlueprintPlan.Loot): never rolled
                ItemDefinition[] pool = items.Values.Where(i => i.Rarity == rarity && i.Category != ItemCategory.Quest && i.Category != ItemCategory.Key && i.Category != ItemCategory.Blueprint).OrderBy(i => i.Id).ToArray();
                ItemDefinition[] barter = pool.Where(i => i.Category == ItemCategory.Barter).ToArray();
                ItemDefinition[] rest = pool.Where(i => i.Category != ItemCategory.Barter).ToArray();
                float barterShare = barter.Length == 0 ? 0f : rest.Length == 0 ? 1f : BarterShare;
                foreach (ItemDefinition item in pool)
                {
                    // the share of a rarity is split over its items; stackable things come in small piles
                    bool isBarter = item.Category == ItemCategory.Barter;
                    float share = isBarter ? barterShare / barter.Length : (1f - barterShare) / rest.Length;
                    int max = item.MaxStack > 1 ? Mathf.Min(3, item.MaxStack) : 1;
                    entries.Add(new LootEntry { item = item, weight = weight * share * 10f, minCount = 1, maxCount = max });
                }
            }

            var table = LoadOrCreate<LootTable>($"{TableFolder}/Loot_Tier{tier}.asset");
            var so = new SerializedObject(table);
            SetEntries(so.FindProperty("entries"), entries.ToArray());
            so.FindProperty("minRolls").intValue = 1;
            so.FindProperty("maxRolls").intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Corpses()
        {
            Corpse("CorpseScavenger", "Scavenger", 2.5f, 1, 2,
                new[] { G("ammo_pistol", 0.85f, 8, 18), G("bandage", 0.3f), G("frag_grenade", 0.08f) },
                new[] { E("scrap", 30, 1, 3), E("cloth", 24, 1, 2), E("energy_bar", 10), E("silver_locket", 5), E("old_watch", 4), E("metal", 16) });
            Corpse("CorpseRaider", "Raider", 3f, 1, 3,
                new[] { G("ammo_pistol", 1f, 20, 40), G("rattler_smg", 0.12f), G("medkit", 0.25f), G("frag_grenade", 0.3f), G("pack_small", 0.15f) },
                new[] { E("scrap", 20, 1, 3), E("electronics", 20, 1, 2), E("metal", 32, 1, 3), E("painkillers", 12), E("gold_ring", 6), E("old_watch", 6) });
            Corpse("CorpseWarlord", "Warlord", 4f, 2, 3,
                new[]
                {
                    G("rattler_smg", 0.35f), G("ammo_rifle", 1f, 30, 40), G("ammo_pistol", 1f, 30, 60), G("frag_grenade", 1f, 1, 3),
                    G("medkit", 1f), G("pack_scout", 0.35f), G("gold_ring", 1f), G("plate_carrier", 0.15f)
                },
                new[] { E("electronics", 20, 2, 4), E("metal", 20, 3, 5), E("adrenaline", 15), E("old_watch", 15), E("work_helmet", 8) });
        }

        static LootEntry G(string id, float chance, int min = 1, int max = 1) => new LootEntry { item = items[id], weight = chance, minCount = min, maxCount = max };
        static LootEntry E(string id, float weight, int min = 1, int max = 1) => new LootEntry { item = items[id], weight = weight, minCount = min, maxCount = max };

        static void Corpse(string asset, string name, float searchSeconds, int min, int max, LootEntry[] guaranteed, LootEntry[] entries)
        {
            var table = LoadOrCreate<LootTable>($"{ContainerFolder}/Loot_{asset}.asset");
            var tableObject = new SerializedObject(table);
            SetEntries(tableObject.FindProperty("entries"), entries);
            tableObject.FindProperty("minRolls").intValue = 1;
            tableObject.FindProperty("maxRolls").intValue = 2;
            tableObject.ApplyModifiedPropertiesWithoutUndo();

            var def = LoadOrCreate<ContainerDefinition>($"{ContainerFolder}/Container_{asset}.asset");
            var so = new SerializedObject(def);
            so.FindProperty("id").stringValue = asset.ToLowerInvariant();
            so.FindProperty("displayName").stringValue = name;
            so.FindProperty("description").stringValue = "A fallen " + name.ToLowerInvariant() + ".";
            so.FindProperty("table").objectReferenceValue = table;
            SetEntries(so.FindProperty("guaranteed"), guaranteed);
            so.FindProperty("minItems").intValue = min;
            so.FindProperty("maxItems").intValue = max;
            so.FindProperty("searchSeconds").floatValue = searchSeconds;
            so.FindProperty("revealSeconds").floatValue = 1f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetEntries(SerializedProperty list, LootEntry[] entries)
        {
            list.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                SerializedProperty p = list.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("item").objectReferenceValue = entries[i].item;
                p.FindPropertyRelative("weight").floatValue = entries[i].weight;
                p.FindPropertyRelative("minCount").intValue = entries[i].minCount;
                p.FindPropertyRelative("maxCount").intValue = entries[i].maxCount;
            }
        }

        static void Enemies()
        {
            var scavenger = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{EnemyFolder}/Enemy_Ranged.asset");
            var so = new SerializedObject(scavenger);
            so.FindProperty("rank").intValue = (int)EnemyRank.Scavenger;
            so.FindProperty("corpse").objectReferenceValue = Load<ContainerDefinition>($"{ContainerFolder}/Container_CorpseScavenger.asset");
            so.ApplyModifiedPropertiesWithoutUndo();

            Enemy("Enemy_Raider", "Raider", EnemyRank.Raider, health: 85f, speed: 3.3f, detection: 13f, min: 5f, max: 8f, windup: 0.45f,
                weapon: "Weapon_RaiderSmg", corpse: "CorpseRaider", grenade: null, cooldown: 7f);
            Enemy("Enemy_Warlord", "Scrap Warlord", EnemyRank.Boss, health: 460f, speed: 2.8f, detection: 13f, min: 4f, max: 9f, windup: 0.5f,
                weapon: "Weapon_WarlordSmg", corpse: "CorpseWarlord", grenade: "Grenade_Enemy", cooldown: 9f);

            EnemyPrefab("Enemy_Raider", "rattler_smg", 1.08f, 1.65f,
                new Appearance { skinTone = 1, hairColor = 0, hair = "", hat = "hat_beanie", top = "top_black", pants = "pants_camo" },
                "Extra_Vest", "Extra_Scarf");
            EnemyPrefab("Enemy_Warlord", "rattler_smg", 1.45f, 2.2f,
                new Appearance { skinTone = 2, hairColor = 0, hair = "", hat = "hat_helmet", top = "top_red", pants = "pants_black", backpack = "backpack_big" },
                "Extra_Vest", "Extra_Beard", "Extra_Tape");
            Fights<WarlordBoss>("Enemy_Warlord");
            CleanPrefab($"{EnemyPrefabFolder}/Enemy_Ranged.prefab");
        }

        static void Enemy(string asset, string name, EnemyRank rank, float health, float speed, float detection, float min, float max,
            float windup, string weapon, string corpse, string grenade, float cooldown)
        {
            var enemy = LoadOrCreate<EnemyDefinition>($"{EnemyFolder}/{asset}.asset");
            var so = new SerializedObject(enemy);
            so.FindProperty("displayName").stringValue = name;
            so.FindProperty("rank").intValue = (int)rank;
            so.FindProperty("maxHealth").floatValue = health;
            so.FindProperty("moveSpeed").floatValue = speed;
            so.FindProperty("detectionRange").floatValue = detection;
            so.FindProperty("preferredMinDistance").floatValue = min;
            so.FindProperty("preferredMaxDistance").floatValue = max;
            so.FindProperty("windupSeconds").floatValue = windup;
            so.FindProperty("turnSpeed").floatValue = 360f;
            so.FindProperty("weapon").objectReferenceValue = Load<WeaponDefinition>($"{WeaponFolder}/{weapon}.asset");
            so.FindProperty("corpse").objectReferenceValue = Load<ContainerDefinition>($"{ContainerFolder}/Container_{corpse}.asset");
            so.FindProperty("grenade").objectReferenceValue = grenade != null ? Load<GrenadeDefinition>($"{CombatFolder}/{grenade}.asset") : null;
            so.FindProperty("grenadeCooldown").floatValue = cooldown;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // A variant of the scavenger prefab with its own definition, clothes, gun and size.
        static void EnemyPrefab(string asset, string gun, float scale, float barHeight, Appearance look, params string[] extras)
        {
            GameObject root = PrefabUtility.LoadPrefabContents($"{EnemyPrefabFolder}/Enemy_Ranged.prefab");
            try
            {
                root.name = asset;
                root.transform.localScale = Vector3.one * scale;
                RemoveMissing(root);

                var brain = new SerializedObject(root.GetComponent<RangedEnemy>());
                brain.FindProperty("definition").objectReferenceValue = Load<EnemyDefinition>($"{EnemyFolder}/{asset}.asset");
                brain.ApplyModifiedPropertiesWithoutUndo();

                var bar = new SerializedObject(root.GetComponent<EnemyHealthBar>());
                bar.FindProperty("height").floatValue = barHeight;
                bar.ApplyModifiedPropertiesWithoutUndo();

                // the scavengers in the scene carry their avatar themselves, the prefab does not
                EnemyAvatar component = root.GetComponent<EnemyAvatar>();
                if (component == null)
                    component = root.AddComponent<EnemyAvatar>();
                var avatar = new SerializedObject(component);
                avatar.FindProperty("characterModel").objectReferenceValue = Load<GameObject>("Assets/_Project/Art/Models/Character.fbx");
                avatar.FindProperty("weaponModel").objectReferenceValue = Load<GameObject>($"{ModelFolder}/{gun}.fbx");
                SerializedProperty l = avatar.FindProperty("look");
                l.FindPropertyRelative("skinTone").intValue = look.skinTone;
                l.FindPropertyRelative("hairColor").intValue = look.hairColor;
                l.FindPropertyRelative("hair").stringValue = look.hair;
                l.FindPropertyRelative("hat").stringValue = look.hat;
                l.FindPropertyRelative("top").stringValue = look.top;
                l.FindPropertyRelative("pants").stringValue = look.pants;
                l.FindPropertyRelative("backpack").stringValue = look.backpack;
                SerializedProperty list = avatar.FindProperty("extras");
                list.arraySize = extras.Length;
                for (int i = 0; i < extras.Length; i++)
                    list.GetArrayElementAtIndex(i).stringValue = extras[i];
                avatar.FindProperty("randomLook").boolValue = RandomLook.Contains(asset);
                avatar.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, $"{EnemyPrefabFolder}/{asset}.prefab");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // The way a boss fights, on top of his gun (BossBase).
        static void Fights<T>(string asset) where T : BossBase
        {
            string path = $"{EnemyPrefabFolder}/{asset}.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.GetComponent<T>() == null)
                    root.AddComponent<T>();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void CleanPrefab(string path)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                RemoveMissing(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void RemoveMissing(GameObject root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        }

        // ----- Recipes and trader -----

        static void Recipes()
        {
            LoadItems();
            var made = new[]
            {
                Recipe("Recipe_PistolAmmo", Workshop.WeaponForge, "ammo_pistol", 30, 10, ("metal", 1), ("scrap", 2)),
                Recipe("Recipe_RifleAmmo", Workshop.WeaponForge, "ammo_rifle", 20, 20, ("metal", 2), ("scrap", 2)),
                Recipe("Recipe_FragGrenade", Workshop.WeaponForge, "frag_grenade", 1, 30, ("metal", 2), ("electronics", 1), ("scrap", 1)),
                Recipe("Recipe_SmallPack", Workshop.ArmorForge, "pack_small", 1, 15, ("cloth", 3), ("scrap", 1)),
                Recipe("Recipe_ScoutPack", Workshop.ArmorForge, "pack_scout", 1, 60, ("cloth", 6), ("scrap", 3), ("metal", 2)),
                Recipe("Recipe_HaulerPack", Workshop.ArmorForge, "pack_big", 1, 160, ("cloth", 12), ("metal", 5), ("electronics", 2)),
            };

            var catalog = AssetDatabase.LoadAssetAtPath<RecipeCatalog>("Assets/_Project/Resources/RecipeCatalog.asset");
            var list = catalog.Recipes.Where(r => r != null && !made.Contains(r)).ToList();
            // supplies first, they are needed all the time
            list.InsertRange(0, made);
            SetArray(new SerializedObject(catalog), "recipes", list);
        }

        static CraftingRecipe Recipe(string asset, Workshop workshop, string output, int count, int coins, params (string id, int count)[] parts)
        {
            var recipe = LoadOrCreate<CraftingRecipe>($"{CraftingFolder}/{asset}.asset");
            var so = new SerializedObject(recipe);
            so.FindProperty("workshop").intValue = (int)workshop;
            so.FindProperty("output").objectReferenceValue = items[output];
            so.FindProperty("outputCount").intValue = count;
            so.FindProperty("coinCost").intValue = coins;
            SerializedProperty list = so.FindProperty("ingredients");
            list.arraySize = parts.Length;
            for (int i = 0; i < parts.Length; i++)
            {
                SerializedProperty p = list.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("item").objectReferenceValue = items[parts[i].id];
                p.FindPropertyRelative("count").intValue = parts[i].count;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return recipe;
        }

        static void Trader()
        {
            var stock = AssetDatabase.LoadAssetAtPath<TraderStock>($"{Root}/Trading/Stock_Quartermaster.asset");
            var list = stock.Items.Where(i => i != null).ToList();
            foreach (string id in new[] { "ammo_pistol", "ammo_rifle", "frag_grenade", "pack_small" })
                if (!list.Contains(items[id]))
                    list.Add(items[id]);
            SetArray(new SerializedObject(stock), "items", list);
        }

        // ----- Raid scene -----

        // The raid's HUD is built in code now: the old canvas objects go. Adds the raiders and the warlord.
        [MenuItem("Dustline/Set Up Raid Enemies")]
        public static void SetUpRaid()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name != "Raid")
            {
                Debug.LogError("Open the Raid scene first.");
                return;
            }

            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == "Raid HUD" || (go.name == "UI" && go.GetComponentInChildren<Canvas>(true) != null))
                    Object.DestroyImmediate(go);
                else
                    RemoveMissing(go);
            }

            GameObject group = scene.GetRootGameObjects().First(g => g.name == "Enemies");
            foreach (Transform child in group.transform.Cast<Transform>().ToArray())
                if (child.name.StartsWith("Enemy_Raider") || child.name.StartsWith("Enemy_Warlord"))
                    Object.DestroyImmediate(child.gameObject);

            float height = group.transform.childCount > 0 ? group.transform.GetChild(0).position.y : 1.1f;
            // two raiders in the middle and near the upper path, the warlord guards the weapon case in the far corner
            Place(group.transform, "Enemy_Raider", new Vector3(3f, height, 6f), scene);
            Place(group.transform, "Enemy_Raider", new Vector3(12f, height, -2f), scene);
            Place(group.transform, "Enemy_Warlord", new Vector3(-13f, height * 1.45f, 13f), scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Raid scene set up.");
        }

        static void Place(Transform group, string asset, Vector3 position, Scene scene)
        {
            var prefab = Load<GameObject>($"{EnemyPrefabFolder}/{asset}.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.transform.SetParent(group, false);
            instance.transform.position = position;
            instance.transform.rotation = Quaternion.Euler(0f, 210f, 0f);
        }

        // ----- Helpers -----

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
                throw new InvalidOperationException("Missing asset: " + path);
            return asset;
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

        static void SetArray<T>(SerializedObject so, string property, IReadOnlyList<T> values) where T : Object
        {
            SerializedProperty list = so.FindProperty(property);
            list.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ImportIcon(string path)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single)
                return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
    }
}
