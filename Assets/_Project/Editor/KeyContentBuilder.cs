using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.Trading;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // The keys of KeyPlan as item assets in the catalog, what the locked rooms are filled with (Resources/Keys/KeyContent), and
    // the keys on the traders' shelves. The doors need no builder, KeyDirector puts them into the maps when a raid starts.
    // Safe to run again. Command line: -executeMethod Dustline.EditorTools.KeyContentBuilder.Build
    public static class KeyContentBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects";
        const string ItemFolder = Root + "/Items";
        const string CatalogPath = "Assets/_Project/Resources/ItemCatalog.asset";
        const string ContentPath = "Assets/_Project/Resources/Keys/KeyContent.asset";
        // the look of a key that lies on the ground
        const string Borrow = "gold_ring";

        [MenuItem("Dustline/Build Keys")]
        public static void Build()
        {
            Dictionary<string, ItemDefinition> items = LoadItems();
            items.TryGetValue(Borrow, out ItemDefinition look);
            var built = new List<ItemDefinition>();
            var plain = new List<string>();
            foreach (LockedRoom room in KeyPlan.Rooms)
            {
                if (!items.TryGetValue(room.Key, out ItemDefinition item))
                {
                    item = ScriptableObject.CreateInstance<ItemDefinition>();
                    AssetDatabase.CreateAsset(item, $"{ItemFolder}/Item_{string.Concat(room.Key.Split('_').Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)))}.asset");
                }
                Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/UI/Icons/{room.Key}.png");
                if (icon == null)
                    plain.Add(room.Key);
                var so = new SerializedObject(item);
                so.FindProperty("id").stringValue = room.Key;
                so.FindProperty("displayName").stringValue = room.KeyName;
                so.FindProperty("category").intValue = (int)ItemCategory.Key;
                so.FindProperty("rarity").intValue = (int)room.Rarity;
                so.FindProperty("maxStack").intValue = 1;
                so.FindProperty("sellValue").intValue = room.Sell;
                so.FindProperty("buyPrice").intValue = room.Buy;
                so.FindProperty("description").stringValue = KeyPlan.Description(room);
                so.FindProperty("size").vector2IntValue = Vector2Int.one;
                so.FindProperty("icon").objectReferenceValue = icon != null ? icon : look != null ? look.Icon : null;
                so.FindProperty("worldModel").objectReferenceValue = look != null ? look.WorldModel : null;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(item);
                built.Add(item);
            }
            AddToCatalog(built);
            Content();
            StockTraders();
            AssetDatabase.SaveAssets();
            if (plain.Count > 0)
                Debug.LogWarning("Keys without an icon of their own: " + string.Join(", ", plain));
            Debug.Log($"Keys built: {built.Count} keys and locked rooms.");
        }

        static Dictionary<string, ItemDefinition> LoadItems()
        {
            var items = new Dictionary<string, ItemDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { ItemFolder }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null)
                    items[item.Id] = item;
            }
            return items;
        }

        static void AddToCatalog(List<ItemDefinition> built)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogPath);
            List<ItemDefinition> all = catalog.Items.Where(i => i != null).ToList();
            all.AddRange(built.Where(i => !all.Contains(i)));
            var so = new SerializedObject(catalog);
            SerializedProperty list = so.FindProperty("items");
            list.arraySize = all.Count;
            for (int i = 0; i < all.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        static void Content()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ContentPath));
            var content = AssetDatabase.LoadAssetAtPath<KeyContent>(ContentPath);
            if (content == null)
                AssetDatabase.CreateAsset(content = ScriptableObject.CreateInstance<KeyContent>(), ContentPath);
            content.containers = KeyPlan.Rooms.SelectMany(KeyPlan.Strongboxes).Distinct().OrderBy(k => k)
                .Select(k => Asset<GameObject>($"Assets/_Project/Prefabs/Containers/Container_{k}.prefab")).ToArray();
            content.tiers = new[] { 1, 2, 3 }.Select(n => Asset<LootTable>($"{Root}/LootTables/Loot_Tier{n}.asset")).ToArray();
            EditorUtility.SetDirty(content);
        }

        static T Asset<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
                Debug.LogError("Missing: " + path);
            return asset;
        }

        // Build Traders rewrites the ranks and calls this again.
        public static void StockTraders()
        {
            Dictionary<string, ItemDefinition> items = LoadItems();
            foreach (LockedRoom room in KeyPlan.Rooms)
            {
                if (room.Dealer == null || !items.TryGetValue(room.Key, out ItemDefinition key))
                    continue;
                var stock = AssetDatabase.LoadAssetAtPath<TraderStock>($"{Root}/Trading/Stock_{room.Dealer}.asset");
                if (stock == null || stock.Ranks.Length < room.DealerLevel || stock.Items.Contains(key))
                    continue;
                var so = new SerializedObject(stock);
                SerializedProperty goods = so.FindProperty("ranks").GetArrayElementAtIndex(room.DealerLevel - 1).FindPropertyRelative("items");
                goods.arraySize++;
                goods.GetArrayElementAtIndex(goods.arraySize - 1).objectReferenceValue = key;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(stock);
            }
        }
    }
}
