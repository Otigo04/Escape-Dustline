using System;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Crafting
{
    [Serializable]
    public struct Ingredient
    {
        public ItemDefinition item;
        [Min(1)] public int count;

        public Ingredient(ItemDefinition item, int count)
        {
            this.item = item;
            this.count = count;
        }
    }

    // Which workshop makes the item.
    public enum Workshop
    {
        WeaponForge,
        ArmorForge
    }

    // One thing the forge can make: ingredients from storage plus a coin fee.
    [CreateAssetMenu(menuName = "Dustline/Crafting Recipe", fileName = "Recipe")]
    public class CraftingRecipe : ScriptableObject
    {
        [SerializeField] Workshop workshop = Workshop.WeaponForge;
        [SerializeField] ItemDefinition output;
        [SerializeField, Min(1)] int outputCount = 1;
        [SerializeField, Min(0)] int coinCost;
        // how long the forge needs
        [SerializeField, Min(0)] int seconds = 10;
        [SerializeField] Ingredient[] ingredients = Array.Empty<Ingredient>();

        public Workshop Workshop => workshop;
        public ItemDefinition Output => output;
        public int OutputCount => Mathf.Max(1, outputCount);
        public int CoinCost => Mathf.Max(0, coinCost);
        public Ingredient[] Ingredients => ingredients;
        public int Seconds => Mathf.Max(0, seconds);

        public CraftingRecipe WithSeconds(int value)
        {
            seconds = Mathf.Max(0, value);
            return this;
        }

        public static CraftingRecipe CreateRuntime(Workshop workshop, ItemDefinition output, int outputCount, int coinCost, params Ingredient[] ingredients)
        {
            var recipe = CreateInstance<CraftingRecipe>();
            recipe.name = "Recipe " + (output != null ? output.DisplayName : "?");
            recipe.workshop = workshop;
            recipe.output = output;
            recipe.outputCount = Mathf.Max(1, outputCount);
            recipe.coinCost = Mathf.Max(0, coinCost);
            recipe.ingredients = ingredients ?? Array.Empty<Ingredient>();
            return recipe;
        }
    }
}
