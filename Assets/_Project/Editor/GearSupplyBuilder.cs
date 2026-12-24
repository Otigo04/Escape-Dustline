using System.Collections.Generic;
using System.Linq;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Trading;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Builds the gear, food and stims of the economy (EconomyContent.Wear and Supplies, generated from
    // tools/economy/data3.js): item assets with armor, look and modifiers, the modifiers of the older gear (WearMods), the
    // catalog, the traders' shelves, then the economy content (deals, container loot) and the loot tiers. Safe to run again.
    // The icons come from tools/blender/make_goods2.py, the looks on the body are parts of Character.fbx.
    public static class GearSupplyBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects";
        const string ItemFolder = Root + "/Items";
        const string Icons = "Assets/_Project/UI/Icons";

        [MenuItem("Dustline/Build Gear and Supplies")]
        public static void Build()
        {
            var missing = new List<string>();
            Dictionary<string, ItemDefinition> items = LoadItems();
            var made = new List<ItemDefinition>();

            foreach (EconomyContent.Wearable wear in EconomyContent.Wear)
            {
                ItemDefinition item = MakeItem(wear.Item, items, missing);
                Set(item, so =>
                {
                    so.FindProperty("equipSlot").intValue = (int)wear.Slot;
                    so.FindProperty("damageReduction").floatValue = wear.Armor;
                    so.FindProperty("carrySize").vector2IntValue = new Vector2Int(wear.CarryWidth, wear.CarryHeight);
                    so.FindProperty("wornModel").stringValue = wear.Look;
                    so.FindProperty("wornColor").colorValue = ColorUtility.TryParseHtmlString(wear.Color, out Color color) ? color : Color.white;
                    SetModifiers(so, wear.Mods);
                });
                made.Add(item);
            }

            foreach (EconomyContent.Supply supply in EconomyContent.Supplies)
            {
                ItemDefinition item = MakeItem(supply.Item, items, missing);
                Set(item, so =>
                {
                    so.FindProperty("healAmount").intValue = supply.Heal;
                    so.FindProperty("effectSeconds").floatValue = supply.Seconds;
                    SetModifiers(so, supply.Mods);
                });
                made.Add(item);
            }

            foreach (var (id, mods) in EconomyContent.WearMods)
                if (items.TryGetValue(id, out ItemDefinition old))
                    Set(old, so => SetModifiers(so, mods));
                else
                    missing.Add(id);

            AddToCatalog(made);
            StockTraders();
            EconomyContentBuilder.Build();
            // the loot tiers are filled by rarity from the whole catalog
            CombatContentBuilder.BuildLootTiers();
            AssetDatabase.SaveAssets();
            if (missing.Count > 0)
                Debug.LogWarning("Gear and supplies, missing: " + string.Join(", ", missing));
            Debug.Log($"Gear and supplies built: {EconomyContent.Wear.Length} pieces of gear, {EconomyContent.Supplies.Length} supplies.");
        }

        // The Weapon Dealer has the simplest gun and the plain rounds from the first day.
        static readonly (string stock, int level, string item)[] Basics =
        {
            ("WeaponDealer", 1, "scrap_pistol"), ("WeaponDealer", 1, "ammo_pistol"), ("WeaponDealer", 1, "ammo_rifle")
        };
        const int ScrapPistolPrice = 30;

        // Puts what has a price on the traders' shelves. Build Traders rewrites the ranks and calls this again.
        public static void StockTraders()
        {
            Dictionary<string, ItemDefinition> items = LoadItems();
            if (items.TryGetValue("scrap_pistol", out ItemDefinition pistol) && pistol.BuyPrice != ScrapPistolPrice)
                Set(pistol, so => so.FindProperty("buyPrice").intValue = ScrapPistolPrice);
            foreach (var (stockName, level, id) in EconomyContent.Shelves.Concat(ScopeBuilder.Shelves).Concat(GadgetPlan.Shelves).Concat(BlueprintPlan.Shelves).Concat(Basics))
            {
                var stock = AssetDatabase.LoadAssetAtPath<TraderStock>($"{Root}/Trading/Stock_{stockName}.asset");
                if (stock == null || !items.TryGetValue(id, out ItemDefinition item) || stock.Ranks.Length < level || stock.Items.Contains(item))
                    continue;

                Set(stock, so =>
                {
                    SerializedProperty goods = so.FindProperty("ranks").GetArrayElementAtIndex(level - 1).FindPropertyRelative("items");
                    goods.arraySize++;
                    goods.GetArrayElementAtIndex(goods.arraySize - 1).objectReferenceValue = item;
                });
            }
        }

        // for ScopeBuilder, GadgetBuilder and BlueprintBuilder
        internal static ItemDefinition Make(EconomyContent.Item data, GearModifiers mods, EquipSlot slot)
        {
            var missing = new List<string>();
            ItemDefinition item = MakeItem(data, LoadItems(), missing);
            Set(item, so =>
            {
                so.FindProperty("equipSlot").intValue = (int)slot;
                SetModifiers(so, mods);
            });
            AddToCatalog(new List<ItemDefinition> { item });
            return item;
        }

        static ItemDefinition MakeItem(EconomyContent.Item data, Dictionary<string, ItemDefinition> items, List<string> missing)
        {
            string path = $"{ItemFolder}/{data.Asset}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemDefinition>();
                AssetDatabase.CreateAsset(item, path);
            }

            // on the ground it is the model of a similar item
            items.TryGetValue(data.Borrow, out ItemDefinition look);
            var icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{Icons}/{data.Id}.png");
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
                so.FindProperty("worldModel").objectReferenceValue = look != null ? look.WorldModel : null;
            });
            items[data.Id] = item;
            return item;
        }

        static void SetModifiers(SerializedObject so, GearModifiers mods)
        {
            SerializedProperty p = so.FindProperty("modifiers");
            p.FindPropertyRelative(nameof(GearModifiers.MoveSpeed)).floatValue = mods.MoveSpeed;
            p.FindPropertyRelative(nameof(GearModifiers.Reload)).floatValue = mods.Reload;
            p.FindPropertyRelative(nameof(GearModifiers.Spread)).floatValue = mods.Spread;
            p.FindPropertyRelative(nameof(GearModifiers.Noise)).floatValue = mods.Noise;
            p.FindPropertyRelative(nameof(GearModifiers.Search)).floatValue = mods.Search;
            p.FindPropertyRelative(nameof(GearModifiers.Healing)).floatValue = mods.Healing;
            p.FindPropertyRelative(nameof(GearModifiers.Dodge)).floatValue = mods.Dodge;
            p.FindPropertyRelative(nameof(GearModifiers.Damage)).floatValue = mods.Damage;
            p.FindPropertyRelative(nameof(GearModifiers.Armor)).floatValue = mods.Armor;
            p.FindPropertyRelative(nameof(GearModifiers.Range)).floatValue = mods.Range;
            p.FindPropertyRelative(nameof(GearModifiers.View)).floatValue = mods.View;
        }

        static void AddToCatalog(List<ItemDefinition> made)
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
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { ItemFolder }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null && !string.IsNullOrEmpty(item.Id))
                    items[item.Id] = item;
            }
            return items;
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
