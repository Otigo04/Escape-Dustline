using System.Collections.Generic;
using System.Linq;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Writes the numbers of ForgeRecipes into the recipe assets and the catalog. The builders that make
    // recipes of their own call Apply at the end, so running them again keeps the economy's numbers.
    public static class ForgeRecipeBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects";

        [MenuItem("Dustline/Build Forge Recipes")]
        public static void Build()
        {
            int written = Apply();
            AssetDatabase.SaveAssets();
            Debug.Log($"Forge recipes built: {written}.");
        }

        // Returns how many recipes were written. Does not save; the caller does.
        public static int Apply()
        {
            var items = new Dictionary<string, ItemDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { $"{Root}/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null && !string.IsNullOrEmpty(item.Id))
                    items[item.Id] = item;
            }

            var made = new List<CraftingRecipe>();
            foreach (ForgeRecipes.Recipe data in ForgeRecipes.All)
            {
                if (!items.ContainsKey(data.Output) || data.Parts.Any(p => !items.ContainsKey(p.id)))
                {
                    Debug.LogWarning($"Forge recipe {data.Asset}: an item is missing, skipped.");
                    continue;
                }

                string path = $"{Root}/Crafting/Recipe_{data.Asset}.asset";
                var recipe = AssetDatabase.LoadAssetAtPath<CraftingRecipe>(path);
                if (recipe == null)
                {
                    recipe = ScriptableObject.CreateInstance<CraftingRecipe>();
                    AssetDatabase.CreateAsset(recipe, path);
                }

                var so = new SerializedObject(recipe);
                so.FindProperty("workshop").intValue = (int)data.Workshop;
                so.FindProperty("output").objectReferenceValue = items[data.Output];
                so.FindProperty("outputCount").intValue = data.Count;
                so.FindProperty("coinCost").intValue = data.Coins;
                so.FindProperty("seconds").intValue = data.Seconds;
                SerializedProperty list = so.FindProperty("ingredients");
                list.arraySize = data.Parts.Length;
                for (int i = 0; i < data.Parts.Length; i++)
                {
                    SerializedProperty p = list.GetArrayElementAtIndex(i);
                    p.FindPropertyRelative("item").objectReferenceValue = items[data.Parts[i].id];
                    p.FindPropertyRelative("count").intValue = data.Parts[i].count;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(recipe);
                made.Add(recipe);
            }

            var catalog = AssetDatabase.LoadAssetAtPath<RecipeCatalog>("Assets/_Project/Resources/RecipeCatalog.asset");
            List<CraftingRecipe> all = catalog.Recipes.Where(r => r != null).ToList();
            all.AddRange(made.Where(r => !all.Contains(r)));
            var catalogObject = new SerializedObject(catalog);
            SerializedProperty recipes = catalogObject.FindProperty("recipes");
            recipes.arraySize = all.Count;
            for (int i = 0; i < all.Count; i++)
                recipes.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
            catalogObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            return made.Count;
        }
    }
}
