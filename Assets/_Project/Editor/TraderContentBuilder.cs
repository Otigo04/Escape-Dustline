using System.Collections.Generic;
using System.Linq;
using Dustline.Combat;
using Dustline.Crafting;
using Dustline.Hub;
using Dustline.Loot;
using Dustline.Trading;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // The four traders with their goods, barter deals and quest lines. Safe to run again: it rewrites the stocks and the prices.
    // Run "Dustline/Build Weapon Pack" first (the weapons), then this one. New armor uses the pictures of the old armor until
    // it gets its own icons (see Icon Dump/Anforderungen/ICON-LISTE.md).
    public static class TraderContentBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects";

        static Dictionary<string, ItemDefinition> items;

        struct Armor
        {
            public string id, asset, name, about, icon;
            public EquipSlot slot;
            public Rarity rarity;
            public float reduction;
            public int sell, buy;
            public Vector2Int size;
        }

        static readonly Armor[] NewArmor =
        {
            new Armor { id = "raider_helmet", asset = "RaiderHelmet", name = "Raider Helmet", about = "Taken off a raider who no longer needs it.", icon = "work_helmet",
                slot = EquipSlot.Head, rarity = Rarity.Uncommon, reduction = 0.14f, sell = 35, buy = 280, size = new Vector2Int(2, 2) },
            new Armor { id = "riot_helmet", asset = "RiotHelmet", name = "Riot Helmet", about = "Thick plastic and a visor. Stops most things.", icon = "work_helmet",
                slot = EquipSlot.Head, rarity = Rarity.Rare, reduction = 0.22f, sell = 80, buy = 960, size = new Vector2Int(2, 2) },
            new Armor { id = "plate_carrier", asset = "PlateCarrier", name = "Plate Carrier", about = "Steel plates in a canvas vest. Heavy and honest.", icon = "scrap_vest",
                slot = EquipSlot.Body, rarity = Rarity.Rare, reduction = 0.26f, sell = 80, buy = 800, size = new Vector2Int(2, 2) },
            new Armor { id = "warlord_plate", asset = "WarlordPlate", name = "Warlord Plate", about = "Made from what the Scrap Warlord wore.", icon = "scrap_vest",
                slot = EquipSlot.Body, rarity = Rarity.Epic, reduction = 0.42f, sell = 280, buy = 5500, size = new Vector2Int(2, 3) },
            new Armor { id = "runner_boots", asset = "RunnerBoots", name = "Dust Runner Boots", about = "Light soles and a tight lace. Made for running.", icon = "trail_boots",
                slot = EquipSlot.Feet, rarity = Rarity.Uncommon, reduction = 0.10f, sell = 35, buy = 320, size = new Vector2Int(2, 2) },
            new Armor { id = "heavy_boots", asset = "HeavyBoots", name = "Heavy Boots", about = "Steel toes, steel soles, steel nerves.", icon = "trail_boots",
                slot = EquipSlot.Feet, rarity = Rarity.Rare, reduction = 0.16f, sell = 95, buy = 1200, size = new Vector2Int(2, 2) },
        };

        struct Ammo
        {
            public string id, asset, name, about;
            public AmmoType type;
            public Rarity rarity;
            public AmmoTier tier;
            // against a body without armor; what armor does to the grade is in Ballistics
            public float damage;
            public int buy;
        }

        const string ArmorPiercing = "Bites through armor: raiders, heavies, bosses. Weaker against bare skin.";
        const string HollowPoint = "Tears bare skin: scavengers and animals. Armor stops it, bosses laugh at it.";

        // Rounds in three grades: plain (the old items), armor piercing (green) and hollow point (blue). None is simply the best:
        // AP is made for armor and weak against rags, HP the other way round (Combat/Ballistics.cs). A reload picks the kind
        // that suits the nearest enemy.
        static readonly Ammo[] AmmoTiers =
        {
            new Ammo { id = "ammo_pistol_ap", asset = "AmmoPistolAp", name = "Pistol Ammo AP", tier = AmmoTier.ArmorPiercing, about = ArmorPiercing, type = AmmoType.Pistol, rarity = Rarity.Uncommon, damage = 0.9f, buy = 4 },
            new Ammo { id = "ammo_pistol_hp", asset = "AmmoPistolHp", name = "Pistol Ammo HP", tier = AmmoTier.HollowPoint, about = HollowPoint, type = AmmoType.Pistol, rarity = Rarity.Rare, damage = 1.25f, buy = 5 },
            new Ammo { id = "ammo_rifle_ap", asset = "AmmoRifleAp", name = "Rifle Ammo AP", tier = AmmoTier.ArmorPiercing, about = ArmorPiercing, type = AmmoType.Rifle, rarity = Rarity.Uncommon, damage = 0.9f, buy = 8 },
            new Ammo { id = "ammo_rifle_hp", asset = "AmmoRifleHp", name = "Rifle Ammo HP", tier = AmmoTier.HollowPoint, about = HollowPoint, type = AmmoType.Rifle, rarity = Rarity.Rare, damage = 1.2f, buy = 10 },
            new Ammo { id = "energy_cell_ap", asset = "EnergyCellAp", name = "Charged Cell", tier = AmmoTier.ArmorPiercing, about = ArmorPiercing, type = AmmoType.Energy, rarity = Rarity.Uncommon, damage = 0.9f, buy = 10 },
            new Ammo { id = "energy_cell_hp", asset = "EnergyCellHp", name = "Overcharged Cell", tier = AmmoTier.HollowPoint, about = HollowPoint, type = AmmoType.Energy, rarity = Rarity.Rare, damage = 1.2f, buy = 12 },
        };

        [MenuItem("Dustline/Build Traders")]
        public static void Build()
        {
            LoadItems();
            MakeArmor();
            MakeAmmo();
            Prices();

            var quartermaster = AssetDatabase.LoadAssetAtPath<TraderStock>($"{Root}/Trading/Stock_Quartermaster.asset");
            Quartermaster(quartermaster);
            var weapons = Stock("WeaponDealer", "Weapon Dealer", "weapon_dealer");
            WeaponDealer(weapons);
            var armor = Stock("ArmorDealer", "Armor Dealer", "armor_dealer");
            ArmorDealer(armor);
            var scrap = Stock("ScrapDealer", "Scrap Dealer", "scrap_dealer");
            ScrapDealer(scrap);

            var config = AssetDatabase.LoadAssetAtPath<HubConfig>("Assets/_Project/Resources/HubConfig.asset");
            Set(config, so =>
            {
                SerializedProperty list = so.FindProperty("dealerStocks");
                list.arraySize = 3;
                list.GetArrayElementAtIndex(0).objectReferenceValue = weapons;
                list.GetArrayElementAtIndex(1).objectReferenceValue = armor;
                list.GetArrayElementAtIndex(2).objectReferenceValue = scrap;
            });

            IndustrialWeaponBuilder.StockTraders();
            GearSupplyBuilder.StockTraders();
            KeyContentBuilder.StockTraders();
            EconomyBaseline.Apply();
            EconomyContentBuilder.ApplyDeals();
            AssetDatabase.SaveAssets();
            Debug.Log("Traders built: Quartermaster, Weapon, Armor and Scrap Dealer with quest lines.");
        }

        // ----- Quartermaster: the camp's supplies -----

        static void Quartermaster(TraderStock stock)
        {
            stock.SetRanks("quartermaster", new[]
            {
                Rank("Open Shelves", "A few bandages, a few boxes of rounds. It is not much, but it keeps people alive.",
                    new[] { "ammo_pistol", "bandage", "energy_bar", "painkillers" }, 0),
                Rank("Paying Dues", "Everyone wants bullets, nobody wants to pay the freight. Prove you can bring something home and I will stock the real supplies.",
                    new[] { "ammo_rifle", "medkit", "frag_grenade" }, 250,
                    new[] { Want(QuestKind.Extract, 2), Want(QuestKind.SearchCrates, 8) }, ("scrap", 6)),
                Rank("Dead Men's Pockets", "The raiders carry what we need and they do not mind being asked. Go through their pockets. And bring wire.",
                    new[] { "energy_cell", "adrenaline" }, 700,
                    new[] { Want(QuestKind.SearchBodies, 6), Want(QuestKind.DefeatEnemies, 12), Want(QuestKind.HandIn, 3, "electronics") }, ("metal", 8)),
                Rank("Warehouse Rights", "Keep the roads quiet and I can run a real warehouse. Then people trade with me for goods, not only for coins.",
                    new string[0], 1500,
                    new[] { Want(QuestKind.Extract, 5), Want(QuestKind.ThrowGrenades, 5), Want(QuestKind.LootValue, 2000) }),
            });
            SetName(stock, "Quartermaster");
            stock.SetBarters(
                Deal("medkit", 2, 0, 4, ("silver_locket", 1)),
                Deal("adrenaline", 2, 0, 4, ("old_watch", 1)),
                Deal("frag_grenade", 3, 0, 4, ("metal", 6), ("scrap", 10)));
            EditorUtility.SetDirty(stock);
        }

        // ----- Weapon Dealer: guns, from a sawed-off to a rail gun -----

        static void WeaponDealer(TraderStock stock)
        {
            stock.SetRanks("weapon_dealer", new[]
            {
                Rank("Open for Business", "A table, a cloth and what I could carry. Cheap iron for people with more courage than coins.",
                    new[] { "dust_revolver", "sawed_off" }, 0),
                Rank("Proof of Steel", "Talk is cheap. Bring down ten of them and I will believe you can hold a gun without shooting your own foot.",
                    new[] { "rattler_smg", "hand_cannon" }, 400,
                    new[] { Want(QuestKind.DefeatEnemies, 10), Want(QuestKind.Extract, 2) }),
                Rank("Raider Bounty", "The raiders took good guns from good people. Take them back, and show me you can handle a grenade.",
                    new[] { "arc_pistol", "hunting_rifle", "ammo_pistol_ap", "ammo_rifle_ap", "energy_cell_ap" }, 1200,
                    new[] { Want(QuestKind.DefeatRaiders, 6), Want(QuestKind.ThrowGrenades, 3), Want(QuestKind.HandIn, 10, "metal") }),
                Rank("The Collector", "I know a man who pays well for the Warlord's head. I pay better. And I trade the rare ones for shiny things.",
                    new[] { "ridge_dmr", "dustline_ar", "ammo_pistol_hp", "ammo_rifle_hp", "energy_cell_hp" }, 3000,
                    new[] { Want(QuestKind.DefeatBoss, 1), Want(QuestKind.Extract, 4) }, ("electronics", 8)),
                Rank("Legends", "Plasma, rails, lightning. The guns people whisper about. They go to the one who ends the Warlord twice.",
                    new[] { "plasma_rifle", "rail_gun" }, 8000,
                    new[] { Want(QuestKind.DefeatBoss, 2), Want(QuestKind.DefeatRaiders, 15), Want(QuestKind.LootValue, 6000) }, ("electronics", 20)),
            });
            SetName(stock, "Weapon Dealer");
            stock.SetBarters(
                Deal("grinder_lmg", 1, 0, 4, ("gold_ring", 3), ("metal", 20), ("electronics", 10)),
                Deal("tesla_scatter", 1, 0, 5, ("old_watch", 4), ("gold_ring", 2), ("electronics", 12)));
            EditorUtility.SetDirty(stock);
        }

        // ----- Armor Dealer: from hand-me-downs to the Warlord's plate -----

        static void ArmorDealer(TraderStock stock)
        {
            stock.SetRanks("armor_dealer", new[]
            {
                Rank("Hand-Me-Downs", "Dented, patched, but it stops a bullet now and then. That is more than a shirt does.",
                    new[] { "work_helmet", "scrap_vest", "trail_boots", "pack_small" }, 0),
                Rank("Padded and Patched", "Cloth and a steady hand keep a man alive. Bring me cloth, and show me you can walk out of a raid on your own legs.",
                    new[] { "raider_helmet", "runner_boots", "pack_scout" }, 350,
                    new[] { Want(QuestKind.Extract, 3), Want(QuestKind.SearchCrates, 10), Want(QuestKind.HandIn, 12, "cloth") }),
                Rank("Plated", "Steel plates, riveted. Heavy but honest. The raiders wear them, so take them off the raiders.",
                    new[] { "plate_carrier", "riot_helmet", "pack_big" }, 1100,
                    new[] { Want(QuestKind.DefeatRaiders, 5), Want(QuestKind.SearchBodies, 8), Want(QuestKind.HandIn, 12, "metal") }),
                Rank("Warlord's Weight", "I want the plate off the Warlord's back. Bring me his hide, and I will make you one just like it.",
                    new[] { "warlord_plate", "heavy_boots" }, 3500,
                    new[] { Want(QuestKind.DefeatBoss, 1), Want(QuestKind.Extract, 5) }, ("metal", 20), ("cloth", 10)),
            });
            SetName(stock, "Armor Dealer");
            stock.SetBarters(
                Deal("riot_helmet", 1, 0, 3, ("electronics", 10), ("metal", 12)),
                Deal("plate_carrier", 1, 0, 3, ("metal", 20), ("cloth", 12)));
            EditorUtility.SetDirty(stock);
        }

        // ----- Scrap Dealer: goods for goods -----

        static void ScrapDealer(TraderStock stock)
        {
            stock.SetRanks("scrap_dealer", new[]
            {
                Rank("Open Heap", "Scrap by the bucket, cloth by the roll. Coins are fine. Soon I will want better things than coins.",
                    new[] { "scrap", "cloth" }, 0),
                Rank("Fair Weights", "A scale never lies. Fill my crates and I will sell you metal at fair weight, and trade a grenade or two.",
                    new[] { "metal" }, 150,
                    new[] { Want(QuestKind.SearchCrates, 15), Want(QuestKind.Extract, 2) }),
                Rank("Wire and Sparks", "People pay silly money for circuits. I do not ask where you got them. I only ask for more.",
                    new[] { "electronics" }, 500,
                    new[] { Want(QuestKind.SearchBodies, 10), Want(QuestKind.Extract, 3), Want(QuestKind.HandIn, 20, "scrap") }),
                Rank("The Black Market", "Now I trade in things that have no price tag: goods for goods. Rings, watches, lockets. You know where to look.",
                    new string[0], 1500,
                    new[] { Want(QuestKind.LootValue, 3000), Want(QuestKind.HandIn, 1, "gold_ring"), Want(QuestKind.DefeatEnemies, 15) }),
            });
            SetName(stock, "Scrap Dealer");
            stock.SetBarters(
                Deal("frag_grenade", 2, 0, 2, ("metal", 4), ("scrap", 8)),
                Deal("medkit", 2, 0, 3, ("cloth", 10), ("scrap", 6)),
                Deal("adrenaline", 2, 0, 4, ("old_watch", 1)),
                Deal("pack_scout", 1, 0, 4, ("cloth", 20), ("metal", 8)),
                Deal("hand_cannon", 1, 0, 4, ("old_watch", 2), ("electronics", 12)),
                Deal("sawed_off", 1, 0, 3, ("scrap", 30), ("metal", 20)));
            EditorUtility.SetDirty(stock);
        }

        // ----- Items and prices -----

        static void Prices()
        {
            var prices = new Dictionary<string, int>
            {
                { "dust_revolver", 380 }, { "sawed_off", 420 }, { "rattler_smg", 750 }, { "hand_cannon", 950 }, { "arc_pistol", 1150 },
                { "hunting_rifle", 1800 }, { "ridge_dmr", 2600 }, { "dustline_ar", 4500 }, { "plasma_rifle", 5200 }, { "rail_gun", 9000 },
                // armor and backpacks: PriceRules.Baseline (EconomyBaseline runs at the end of Build)
                { "scrap", 6 }, { "cloth", 9 }, { "metal", 15 }, { "electronics", 40 },
                { "ammo_pistol", 2 }, { "ammo_rifle", 4 }, { "energy_cell", 5 },
            };
            foreach (var pair in prices)
                if (items.TryGetValue(pair.Key, out ItemDefinition item))
                    Set(item, so => so.FindProperty("buyPrice").intValue = pair.Value);
        }

        static void MakeArmor()
        {
            var made = new List<ItemDefinition>();
            foreach (Armor a in NewArmor)
            {
                string path = $"{Root}/Items/Item_{a.asset}.asset";
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (item == null)
                {
                    item = ScriptableObject.CreateInstance<ItemDefinition>();
                    AssetDatabase.CreateAsset(item, path);
                }

                var look = new SerializedObject(items[a.icon]);
                Set(item, so =>
                {
                    so.FindProperty("id").stringValue = a.id;
                    so.FindProperty("displayName").stringValue = a.name;
                    so.FindProperty("category").intValue = (int)ItemCategory.Equipment;
                    so.FindProperty("rarity").intValue = (int)a.rarity;
                    so.FindProperty("maxStack").intValue = 1;
                    so.FindProperty("sellValue").intValue = a.sell;
                    so.FindProperty("buyPrice").intValue = a.buy;
                    so.FindProperty("description").stringValue = $"{a.about} Absorbs {Mathf.RoundToInt(a.reduction * 100f)}% damage.";
                    so.FindProperty("equipSlot").intValue = (int)a.slot;
                    so.FindProperty("damageReduction").floatValue = a.reduction;
                    so.FindProperty("size").vector2IntValue = a.size;
                    so.FindProperty("icon").objectReferenceValue = Sprite(a.id) ?? (Object)look.FindProperty("icon").objectReferenceValue;
                    so.FindProperty("worldModel").objectReferenceValue = look.FindProperty("worldModel").objectReferenceValue;
                });
                items[a.id] = item;
                made.Add(item);
            }

            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Project/Resources/ItemCatalog.asset");
            var all = catalog.Items.Where(i => i != null).ToList();
            all.AddRange(made.Where(i => !all.Contains(i)));
            Set(catalog, so =>
            {
                SerializedProperty list = so.FindProperty("items");
                list.arraySize = all.Count;
                for (int i = 0; i < all.Count; i++)
                    list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
            });
        }

        static Sprite Sprite(string id) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/UI/Icons/{id}.png");

        static void MakeAmmo()
        {
            var made = new List<ItemDefinition>();
            foreach (Ammo a in AmmoTiers)
            {
                string path = $"{Root}/Items/Item_{a.asset}.asset";
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (item == null)
                {
                    item = ScriptableObject.CreateInstance<ItemDefinition>();
                    AssetDatabase.CreateAsset(item, path);
                }

                Set(item, so =>
                {
                    so.FindProperty("id").stringValue = a.id;
                    so.FindProperty("displayName").stringValue = a.name;
                    so.FindProperty("category").intValue = (int)ItemCategory.Ammo;
                    so.FindProperty("rarity").intValue = (int)a.rarity;
                    so.FindProperty("maxStack").intValue = 60;
                    so.FindProperty("sellValue").intValue = 1;
                    so.FindProperty("buyPrice").intValue = a.buy;
                    so.FindProperty("description").stringValue = a.about;
                    so.FindProperty("ammoType").intValue = (int)a.type;
                    so.FindProperty("ammoDamage").floatValue = a.damage;
                    so.FindProperty("ammoTier").intValue = (int)a.tier;
                    so.FindProperty("size").vector2IntValue = Vector2Int.one;
                    so.FindProperty("icon").objectReferenceValue = Sprite(a.id);
                    // the dropped box looks like the plain one
                    string plain = a.type == AmmoType.Pistol ? "ammo_pistol" : a.type == AmmoType.Rifle ? "ammo_rifle" : "energy_cell";
                    so.FindProperty("worldModel").objectReferenceValue = new SerializedObject(items[plain]).FindProperty("worldModel").objectReferenceValue;
                });
                items[a.id] = item;
                made.Add(item);
            }

            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Project/Resources/ItemCatalog.asset");
            var all = catalog.Items.Where(i => i != null).ToList();
            all.AddRange(made.Where(i => !all.Contains(i)));
            Set(catalog, so =>
            {
                SerializedProperty list = so.FindProperty("items");
                list.arraySize = all.Count;
                for (int i = 0; i < all.Count; i++)
                    list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
            });
        }

        // ----- Helpers -----

        static TraderStock Stock(string asset, string name, string id)
        {
            string path = $"{Root}/Trading/Stock_{asset}.asset";
            var stock = AssetDatabase.LoadAssetAtPath<TraderStock>(path);
            if (stock == null)
            {
                stock = ScriptableObject.CreateInstance<TraderStock>();
                AssetDatabase.CreateAsset(stock, path);
            }

            SetName(stock, name);
            return stock;
        }

        static void SetName(TraderStock stock, string name) => Set(stock, so => so.FindProperty("traderName").stringValue = name);

        static void LoadItems()
        {
            items = new Dictionary<string, ItemDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { $"{Root}/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null && !string.IsNullOrEmpty(item.Id))
                    items[item.Id] = item;
            }
        }

        static Quest Want(QuestKind kind, int count, string item = null) =>
            new Quest { kind = kind, count = count, item = item != null ? items[item] : null };

        static TraderRank Rank(string title, string story, string[] goods, int coins, Quest[] quests = null, params (string id, int count)[] materials) => new TraderRank
        {
            title = title,
            story = story,
            items = goods.Select(id => items[id]).ToArray(),
            coins = coins,
            quests = quests ?? new Quest[0],
            materials = materials.Select(m => new Ingredient(items[m.id], m.count)).ToArray()
        };

        static BarterDeal Deal(string item, int count, int coins, int level, params (string id, int count)[] pay) => new BarterDeal
        {
            item = items[item],
            count = count,
            coins = coins,
            level = level,
            pay = pay.Select(p => new Ingredient(items[p.id], p.count)).ToArray()
        };

        static void Set(Object asset, System.Action<SerializedObject> change)
        {
            var so = new SerializedObject(asset);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }
    }
}
