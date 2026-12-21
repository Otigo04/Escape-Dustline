using System.Collections.Generic;
using System.Linq;
using Dustline.Economy;
using Dustline.Loot;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Builds the 18 quest items (EconomyContent.QuestItems, phase Q of the questline masterplan) as item assets and puts
    // them into the catalog. Touches nothing else: no loot tables (quests place their items themselves), no traders.
    // Safe to run again. An item takes its icon from UI/Icons/<id>.png, else it borrows the look of an existing item.
    public static class QuestContentBuilder
    {
        const string ItemFolder = "Assets/_Project/ScriptableObjects/Items";
        const string CatalogPath = "Assets/_Project/Resources/ItemCatalog.asset";

        [MenuItem("Dustline/Build Quest Items")]
        public static void Build()
        {
            var items = new Dictionary<string, ItemDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { ItemFolder }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null && !string.IsNullOrEmpty(item.Id))
                    items[item.Id] = item;
            }

            int made = 0;
            var built = new List<ItemDefinition>();
            foreach (EconomyContent.Item data in EconomyContent.QuestItems)
            {
                string path = $"{ItemFolder}/{data.Asset}.asset";
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (item == null)
                {
                    item = ScriptableObject.CreateInstance<ItemDefinition>();
                    AssetDatabase.CreateAsset(item, path);
                    made++;
                }

                items.TryGetValue(data.Borrow, out ItemDefinition look);
                Sprite own = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/UI/Icons/{data.Id}.png");
                var so = new SerializedObject(item);
                so.FindProperty("id").stringValue = data.Id;
                so.FindProperty("displayName").stringValue = data.Name;
                so.FindProperty("category").intValue = (int)ItemCategory.Quest;
                so.FindProperty("rarity").intValue = (int)data.Rarity;
                so.FindProperty("tags").intValue = (int)data.Tags;
                so.FindProperty("maxStack").intValue = data.Stack;
                // no price: never sold, never bought (masterplan 4.4)
                so.FindProperty("sellValue").intValue = 0;
                so.FindProperty("buyPrice").intValue = 0;
                so.FindProperty("description").stringValue = data.About;
                so.FindProperty("size").vector2IntValue = new Vector2Int(data.Width, data.Height);
                so.FindProperty("icon").objectReferenceValue = own != null ? own : look != null ? look.Icon : null;
                so.FindProperty("worldModel").objectReferenceValue = look != null ? look.WorldModel : null;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(item);
                built.Add(item);
            }

            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogPath);
            var all = catalog.Items.Where(i => i != null).ToList();
            int added = built.Count(i => !all.Contains(i));
            all.AddRange(built.Where(i => !all.Contains(i)));
            var cso = new SerializedObject(catalog);
            SerializedProperty list = cso.FindProperty("items");
            list.arraySize = all.Count;
            for (int i = 0; i < all.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
            cso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"Quest items built: {built.Count} ({made} new assets, {added} added to the catalog).");
        }
    }
}
