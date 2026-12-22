using System.Collections.Generic;
using System.Linq;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Trading;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Builds the economy content (EconomyContent, generated from tools/economy): the barter goods and valuables as item
    // assets in the catalog, their barter deals at the traders, their share of the container loot and the boss trophies.
    // Safe to run again. Until the Gemini icons arrive an item borrows icon and model from an existing item with a fitting tag.
    public static class EconomyContentBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects";
        const string ItemFolder = Root + "/Items";

        [MenuItem("Dustline/Build Economy Content")]
        public static void Build()
        {
            Dictionary<string, ItemDefinition> items = LoadItems();
            int made = MakeItems(items);
            int deals = ApplyDeals(items);
            int tables = EconomyLoot.Apply();
            AssetDatabase.SaveAssets();
            Debug.Log($"Economy content built: {EconomyContent.Items.Length} items ({made} new), {deals} barter deals, {tables} loot tables.");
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

        static int MakeItems(Dictionary<string, ItemDefinition> items)
        {
            int made = 0;
            var built = new List<ItemDefinition>();
            foreach (EconomyContent.Item data in EconomyContent.Items)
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
                so.FindProperty("category").intValue = (int)data.Category;
                so.FindProperty("rarity").intValue = (int)data.Rarity;
                so.FindProperty("tags").intValue = (int)data.Tags;
                so.FindProperty("maxStack").intValue = data.Stack;
                so.FindProperty("sellValue").intValue = data.Sell;
                so.FindProperty("buyPrice").intValue = data.Buy;
                so.FindProperty("description").stringValue = data.About;
                so.FindProperty("size").vector2IntValue = new Vector2Int(data.Width, data.Height);
                so.FindProperty("icon").objectReferenceValue = own != null ? own : look != null ? look.Icon : null;
                so.FindProperty("worldModel").objectReferenceValue = look != null ? look.WorldModel : null;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(item);

                items[data.Id] = item;
                built.Add(item);
            }

            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Project/Resources/ItemCatalog.asset");
            var all = catalog.Items.Where(i => i != null).ToList();
            all.AddRange(built.Where(i => !all.Contains(i)));
            var cso = new SerializedObject(catalog);
            SerializedProperty list = cso.FindProperty("items");
            list.arraySize = all.Count;
            for (int i = 0; i < all.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
            cso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            return made;
        }

        // Puts the economy's deals into the trader stocks. Deals that give or take one of the economy's items, gear or supplies are the
        // economy's own and are replaced; the traders' other deals (TraderContentBuilder) stay. Returns the deals written.
        public static int ApplyDeals(Dictionary<string, ItemDefinition> items = null)
        {
            items ??= LoadItems();
            var own = new HashSet<string>(EconomyContent.Items.Concat(EconomyContent.WearAndSupplies).Select(i => i.Id));
            int written = 0;

            foreach (IGrouping<string, EconomyContent.Deal> group in EconomyContent.Deals.GroupBy(d => d.Stock))
            {
                var stock = AssetDatabase.LoadAssetAtPath<TraderStock>($"{Root}/Trading/Stock_{group.Key}.asset");
                if (stock == null)
                    continue;

                var so = new SerializedObject(stock);
                SerializedProperty list = so.FindProperty("barters");
                for (int i = list.arraySize - 1; i >= 0; i--)
                    if (IsOwn(list.GetArrayElementAtIndex(i), own))
                        list.DeleteArrayElementAtIndex(i);

                foreach (EconomyContent.Deal deal in group)
                {
                    if (!items.TryGetValue(deal.Out, out ItemDefinition output) || deal.Pay.Any(p => !items.ContainsKey(p.id)))
                    {
                        Debug.LogWarning($"Economy deal {deal.Stock} {deal.Out}: an item is missing, deal skipped.");
                        continue;
                    }

                    int index = list.arraySize;
                    list.arraySize++;
                    SerializedProperty p = list.GetArrayElementAtIndex(index);
                    p.FindPropertyRelative("item").objectReferenceValue = output;
                    p.FindPropertyRelative("count").intValue = deal.Count;
                    p.FindPropertyRelative("coins").intValue = 0;
                    p.FindPropertyRelative("level").intValue = deal.Level;
                    SerializedProperty pay = p.FindPropertyRelative("pay");
                    pay.arraySize = deal.Pay.Length;
                    for (int k = 0; k < deal.Pay.Length; k++)
                    {
                        SerializedProperty part = pay.GetArrayElementAtIndex(k);
                        part.FindPropertyRelative(nameof(Ingredient.item)).objectReferenceValue = items[deal.Pay[k].id];
                        part.FindPropertyRelative(nameof(Ingredient.count)).intValue = deal.Pay[k].count;
                    }
                    written++;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(stock);
            }

            return written;
        }

        static bool IsOwn(SerializedProperty deal, HashSet<string> own)
        {
            if (deal.FindPropertyRelative("item").objectReferenceValue is ItemDefinition output && own.Contains(output.Id))
                return true;
            SerializedProperty pay = deal.FindPropertyRelative("pay");
            for (int i = 0; i < pay.arraySize; i++)
                if (pay.GetArrayElementAtIndex(i).FindPropertyRelative(nameof(Ingredient.item)).objectReferenceValue is ItemDefinition part && own.Contains(part.Id))
                    return true;
            return false;
        }
    }
}
