using System.Collections.Generic;
using System.Linq;
using Dustline.Combat;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Trading;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dustline.EditorTools
{
    // The gear of the Industrial Zone: five weapons, the fireproof welding mask, two throwables and the bodies of the three
    // bosses with their trophies. Names, prices and sizes come from EconomyContent.Gear, the combat values are here. Safe to
    // run again: it only writes its own assets, its own loot entries and its own places at the traders. Missing models
    // and icons (tools/blender/make_industrial_gear.py) are borrowed from similar items, with one warning.
    public static class IndustrialWeaponBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects";
        const string Models = "Assets/_Project/Art/Models/Items";
        const string Icons = "Assets/_Project/UI/Icons";
        const string Containers = Root + "/Containers";

        struct Gun
        {
            public string id, asset;
            public WeaponClass kind;
            public float damage, interval, range, speed, spread, reload;
            public AmmoType ammo;
            public int magazine, pellets, pierce;
            public Color beam;
            public float burnDamage, burnSeconds, chainRange, chainFactor, blast, noise;
            public int chainTargets;
        }

        static readonly Gun[] Guns =
        {
            new Gun { id = "nail_gun", asset = "NailGun", kind = WeaponClass.Pistol, damage = 8f, interval = 0.3f, range = 8f, speed = 26f, spread = 3f,
                reload = 1.4f, ammo = AmmoType.Pistol, magazine = 24, pellets = 1, noise = 0.4f },
            // 45 damage per second at the nozzle; three pellets instead of the design's five, so a phone has fewer bullets to move
            new Gun { id = "dust_torch", asset = "DustTorch", kind = WeaponClass.Rifle, damage = 1.5f, interval = 0.1f, range = 6f, speed = 14f, spread = 14f,
                reload = 2.4f, ammo = AmmoType.Energy, magazine = 60, pellets = 3, noise = 1f, beam = new Color(1f, 0.48f, 0.12f, 1f),
                burnDamage = 6f, burnSeconds = 2f },
            new Gun { id = "rivet_cannon", asset = "RivetCannon", kind = WeaponClass.Rifle, damage = 70f, interval = 0.7f, range = 14f, speed = 34f, spread = 1f,
                reload = 2.2f, ammo = AmmoType.Rifle, magazine = 6, pellets = 1, pierce = 2, noise = 1f },
            new Gun { id = "storm_coil", asset = "StormCoil", kind = WeaponClass.Rifle, damage = 26f, interval = 0.5f, range = 12f, speed = 32f, spread = 1.5f,
                reload = 2f, ammo = AmmoType.Energy, magazine = 14, pellets = 1, noise = 1f, beam = new Color(0.37f, 0.89f, 1f, 1f),
                chainTargets = 2, chainRange = 4.5f, chainFactor = 0.6f },
            new Gun { id = "scrap_launcher", asset = "ScrapLauncher", kind = WeaponClass.Rifle, damage = 55f, interval = 1.1f, range = 13f, speed = 18f, spread = 1.5f,
                reload = 2.8f, ammo = AmmoType.Rifle, magazine = 4, pellets = 1, noise = 1f, blast = 2.2f },
        };

        [MenuItem("Dustline/Build Industrial Weapons")]
        public static void Build()
        {
            var missing = new List<string>();
            Dictionary<string, ItemDefinition> items = LoadItems();
            foreach (EconomyContent.Item data in EconomyContent.Gear)
                items[data.Id] = MakeItem(data, items, missing);

            var bullet = AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"{Root}/Weapons/Weapon_Pistol.asset").ProjectilePrefab;
            foreach (Gun gun in Guns)
                MakeWeapon(gun, items[gun.id], bullet);

            Set(items["welding_mask"], so =>
            {
                so.FindProperty("equipSlot").intValue = (int)EquipSlot.Head;
                so.FindProperty("damageReduction").floatValue = 0.3f;
                so.FindProperty("fireProof").boolValue = true;
            });
            Throwable("fire_bottle", "Grenade_FireBottle", items, damage: 12f, radius: 2.5f, fuse: 0.75f, flight: 0.7f, burn: 8f, burnSeconds: 5f, stun: 0f);
            Throwable("shock_grenade", "Grenade_Shock", items, damage: 8f, radius: 4f, fuse: 1.2f, flight: 0.7f, burn: 0f, burnSeconds: 0f, stun: 2.5f);
            AddToCatalog(EconomyContent.Gear.Select(g => items[g.Id]));

            // the bodies first, so the economy finds them for the trophies and the barter goods
            BossBody("Foreman", "The Foreman", items, ("rivet_cannon", 0.05f), ("welding_mask", 0.05f));
            BossBody("Dynamo", "The Dynamo", items, ("storm_coil", 0.05f));
            BossBody("Compactor", "The Compactor", items, ("scrap_launcher", 0.05f));

            StockTraders();
            EconomyContentBuilder.Build();
            // the loot tiers are filled by rarity: Fire Bottle in tier 1, Shock Grenade in 1 and 2, Dust Torch in 2 and 3
            CombatContentBuilder.BuildLootTiers();
            AssetDatabase.SaveAssets();
            if (missing.Count > 0)
                Debug.LogWarning("Industrial weapons: borrowed looks, run again when the files are there: " + string.Join(", ", missing));
            Debug.Log($"Industrial weapons built: {EconomyContent.Gear.Length} items, 3 boss bodies.");
        }

        // Puts the gear with a price on the traders' shelves. Build Traders rewrites the ranks and calls this again.
        public static void StockTraders()
        {
            Dictionary<string, ItemDefinition> items = LoadItems();
            Shelf("WeaponDealer", 1, "nail_gun", items);
            Shelf("Quartermaster", 2, "fire_bottle", items);
            Shelf("WeaponDealer", 3, "shock_grenade", items);
            WeaponPack2Builder.StockTraders();
        }

        static void Shelf(string stockName, int level, string id, Dictionary<string, ItemDefinition> items)
        {
            var stock = AssetDatabase.LoadAssetAtPath<TraderStock>($"{Root}/Trading/Stock_{stockName}.asset");
            if (stock == null || !items.TryGetValue(id, out ItemDefinition item) || stock.Ranks.Length < level || stock.Items.Contains(item))
                return;

            Set(stock, so =>
            {
                SerializedProperty goods = so.FindProperty("ranks").GetArrayElementAtIndex(level - 1).FindPropertyRelative("items");
                goods.arraySize++;
                goods.GetArrayElementAtIndex(goods.arraySize - 1).objectReferenceValue = item;
            });
        }

        static ItemDefinition MakeItem(EconomyContent.Item data, Dictionary<string, ItemDefinition> items, List<string> missing)
        {
            var item = LoadOrCreate<ItemDefinition>($"{Root}/Items/{data.Asset}.asset");
            items.TryGetValue(data.Borrow, out ItemDefinition look);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{data.Id}.fbx");
            var icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{Icons}/{data.Id}.png");
            if (model == null)
                missing.Add(data.Id + ".fbx");
            if (icon == null)
                missing.Add(data.Id + ".png");

            Set(item, so =>
            {
                so.FindProperty("id").stringValue = data.Id;
                so.FindProperty("displayName").stringValue = data.Name;
                so.FindProperty("category").intValue = (int)data.Category;
                so.FindProperty("rarity").intValue = (int)data.Rarity;
                so.FindProperty("tags").intValue = (int)data.Tags;
                so.FindProperty("maxStack").intValue = data.Stack;
                so.FindProperty("sellValue").intValue = data.Sell;
                so.FindProperty("buyPrice").intValue = data.Buy;
                so.FindProperty("description").stringValue = data.About;
                so.FindProperty("size").vector2IntValue = new Vector2Int(data.Width, data.Height);
                so.FindProperty("icon").objectReferenceValue = icon != null ? icon : look != null ? look.Icon : null;
                so.FindProperty("worldModel").objectReferenceValue = model != null ? model : look != null ? look.WorldModel : null;
            });
            return item;
        }

        static void MakeWeapon(Gun gun, ItemDefinition item, Projectile bullet)
        {
            var weapon = LoadOrCreate<WeaponDefinition>($"{Root}/Weapons/Weapon_{gun.asset}.asset");
            Set(weapon, so =>
            {
                so.FindProperty("displayName").stringValue = item.DisplayName;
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
                so.FindProperty("pierce").intValue = gun.pierce;
                so.FindProperty("burnDamage").floatValue = gun.burnDamage;
                so.FindProperty("burnSeconds").floatValue = gun.burnSeconds;
                so.FindProperty("chainTargets").intValue = gun.chainTargets;
                so.FindProperty("chainRange").floatValue = gun.chainRange;
                so.FindProperty("chainFactor").floatValue = gun.chainFactor;
                so.FindProperty("blastRadius").floatValue = gun.blast;
                so.FindProperty("noiseScale").floatValue = gun.noise;
            });
            Set(item, so =>
            {
                so.FindProperty("equipSlot").intValue = (int)EquipSlot.Weapon;
                so.FindProperty("weapon").objectReferenceValue = weapon;
            });
        }

        static void Throwable(string id, string asset, Dictionary<string, ItemDefinition> items, float damage, float radius, float fuse, float flight,
            float burn, float burnSeconds, float stun)
        {
            var grenade = LoadOrCreate<GrenadeDefinition>($"{Root}/Combat/{asset}.asset");
            Set(grenade, so =>
            {
                so.FindProperty("damage").floatValue = damage;
                so.FindProperty("radius").floatValue = radius;
                so.FindProperty("fuseSeconds").floatValue = fuse;
                so.FindProperty("flightSeconds").floatValue = flight;
                so.FindProperty("throwRange").floatValue = 9f;
                so.FindProperty("model").objectReferenceValue = items[id].WorldModel;
                so.FindProperty("burnDamage").floatValue = burn;
                so.FindProperty("burnSeconds").floatValue = burnSeconds;
                so.FindProperty("stunSeconds").floatValue = stun;
            });
            Set(items[id], so => so.FindProperty("grenade").objectReferenceValue = grenade);
        }

        // Like the Block Captain's body (CombatContentBuilder.Captain): supplies for sure, one or two pieces of tier 3 on top,
        // and the boss's own gear with a small chance. The trophy comes from EconomyContent.Trophies.
        static void BossBody(string boss, string name, Dictionary<string, ItemDefinition> items, params (string id, float chance)[] prizes)
        {
            LootEntry E(string id, float weight, int min = 1, int max = 1) =>
                new LootEntry { item = items[id], weight = weight, minCount = min, maxCount = max };

            var table = LoadOrCreate<LootTable>($"{Containers}/Loot_Corpse{boss}.asset");
            Set(table, so =>
            {
                Entries(so.FindProperty("entries"), new List<LootEntry> { E("electronics", 20, 2, 4), E("metal", 20, 3, 5), E("adrenaline", 15), E("old_watch", 15) });
                so.FindProperty("minRolls").intValue = 1;
                so.FindProperty("maxRolls").intValue = 2;
            });

            var sure = new List<LootEntry>
            {
                E("ammo_rifle", 1f, 40, 60), E("energy_cell", 1f, 20, 40), E("frag_grenade", 1f, 1, 2), E("medkit", 1f), E("gold_ring", 0.8f), E("pack_big", 0.15f)
            };
            sure.AddRange(prizes.Select(p => E(p.id, p.chance)));

            var body = LoadOrCreate<ContainerDefinition>($"{Containers}/Container_Corpse{boss}.asset");
            Set(body, so =>
            {
                so.FindProperty("id").stringValue = "corpse" + boss.ToLowerInvariant();
                so.FindProperty("displayName").stringValue = name;
                so.FindProperty("description").stringValue = $"{name} will not give orders again.";
                so.FindProperty("table").objectReferenceValue = table;
                Entries(so.FindProperty("guaranteed"), sure);
                so.FindProperty("minItems").intValue = 2;
                so.FindProperty("maxItems").intValue = 3;
                so.FindProperty("searchSeconds").floatValue = 2.2f;
                so.FindProperty("revealSeconds").floatValue = 0.6f;
                so.FindProperty("bonusTable").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LootTable>($"{Root}/LootTables/Loot_Tier3.asset");
                so.FindProperty("bonusMin").intValue = 1;
                so.FindProperty("bonusMax").intValue = 2;
            });
        }

        static void Entries(SerializedProperty list, List<LootEntry> entries)
        {
            list.arraySize = entries.Count;
            for (int i = 0; i < entries.Count; i++)
            {
                SerializedProperty p = list.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("item").objectReferenceValue = entries[i].item;
                p.FindPropertyRelative("weight").floatValue = entries[i].weight;
                p.FindPropertyRelative("minCount").intValue = entries[i].minCount;
                p.FindPropertyRelative("maxCount").intValue = entries[i].maxCount;
            }
        }

        static void AddToCatalog(IEnumerable<ItemDefinition> made)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Project/Resources/ItemCatalog.asset");
            List<ItemDefinition> all = catalog.Items.Where(i => i != null).ToList();
            all.AddRange(made.Where(i => !all.Contains(i)));
            Set(catalog, so =>
            {
                SerializedProperty list = so.FindProperty("items");
                list.arraySize = all.Count;
                for (int i = 0; i < all.Count; i++)
                    list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
            });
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

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static void Set(Object asset, System.Action<SerializedObject> change)
        {
            var so = new SerializedObject(asset);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }
    }
}
