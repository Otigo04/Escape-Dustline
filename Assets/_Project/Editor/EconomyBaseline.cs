using Dustline.Economy;
using Dustline.Loot;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Writes the decided prices and tags (PriceRules) into the item assets. The content builders call it at the end,
    // so running "Build Traders", "Build Weapon Pack" or "Build Combat Content" again keeps the economy's numbers.
    public static class EconomyBaseline
    {
        [MenuItem("Dustline/Apply Economy Baseline")]
        public static void ApplyAndSave()
        {
            int changed = Apply();
            AssetDatabase.SaveAssets();
            Debug.Log($"Economy baseline: {changed} items updated.");
        }

        // Returns how many items changed. Does not save; the caller does.
        public static int Apply()
        {
            int changed = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/ScriptableObjects/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item == null)
                    continue;

                var so = new SerializedObject(item);
                bool dirty = false;
                if (PriceRules.Baseline.TryGetValue(item.Id, out var price))
                {
                    dirty |= SetInt(so, "sellValue", price.sell);
                    dirty |= SetInt(so, "buyPrice", price.buy);
                }
                if (PriceRules.BaselineTags.TryGetValue(item.Id, out ItemTag tags))
                    dirty |= SetInt(so, "tags", (int)tags);

                if (!dirty)
                    continue;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(item);
                changed++;
            }
            return changed;
        }

        static bool SetInt(SerializedObject so, string field, int value)
        {
            SerializedProperty property = so.FindProperty(field);
            if (property.intValue == value)
                return false;
            property.intValue = value;
            return true;
        }
    }
}
