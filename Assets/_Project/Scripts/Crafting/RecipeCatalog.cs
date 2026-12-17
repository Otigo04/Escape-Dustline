using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Crafting
{
    // All recipes of the game. Lives in Resources.
    [CreateAssetMenu(menuName = "Dustline/Recipe Catalog", fileName = "RecipeCatalog")]
    public class RecipeCatalog : ScriptableObject
    {
        [SerializeField] CraftingRecipe[] recipes = System.Array.Empty<CraftingRecipe>();

        public IReadOnlyList<CraftingRecipe> Recipes => recipes;

        public List<CraftingRecipe> For(Workshop workshop)
        {
            var list = new List<CraftingRecipe>();
            foreach (CraftingRecipe recipe in recipes)
                if (recipe != null && recipe.Workshop == workshop)
                    list.Add(recipe);
            return list;
        }
    }
}
