using Dustline.Economy;
using Dustline.Loot;
using Dustline.Save;

namespace Dustline.Crafting
{
    public enum CraftResult
    {
        Ok,
        InvalidRecipe,
        MissingIngredients,
        NotEnoughCoins,
        StorageFull
    }

    // Crafting from storage. All checks happen first, so a failed craft never takes anything.
    public static class CraftingService
    {
        public static CraftResult Check(GameState state, CraftingRecipe recipe)
        {
            if (recipe == null || recipe.Output == null)
                return CraftResult.InvalidRecipe;

            foreach (Ingredient ingredient in recipe.Ingredients)
            {
                if (ingredient.item == null || ingredient.count <= 0)
                    return CraftResult.InvalidRecipe;

                if (state.Storage.CountOf(ingredient.item) < ingredient.count)
                    return CraftResult.MissingIngredients;
            }

            if (!state.Wallet.CanAfford(Currency.Coins, recipe.CoinCost))
                return CraftResult.NotEnoughCoins;

            // The ingredients leave first, so their slots may free room for the result.
            // Check against a copy of the storage rules: simulate by looking at what remains.
            if (!FitsAfterTakingIngredients(state, recipe))
                return CraftResult.StorageFull;

            return CraftResult.Ok;
        }

        public static CraftResult Craft(GameState state, CraftingRecipe recipe)
        {
            CraftResult check = Check(state, recipe);
            if (check != CraftResult.Ok)
                return check;

            foreach (Ingredient ingredient in recipe.Ingredients)
                state.Storage.Remove(ingredient.item, ingredient.count);

            state.Wallet.TrySpend(Currency.Coins, recipe.CoinCost);
            state.Storage.Add(recipe.Output, recipe.OutputCount);
            return CraftResult.Ok;
        }

        static bool FitsAfterTakingIngredients(GameState state, CraftingRecipe recipe)
        {
            // Rebuild a scratch inventory with the same content, take the ingredients, test the result.
            var scratch = new Inventory(state.Storage.Capacity);
            foreach (ItemStack stack in state.Storage.Snapshot())
                scratch.Add(stack.Item, stack.Count);

            foreach (Ingredient ingredient in recipe.Ingredients)
                scratch.Remove(ingredient.item, ingredient.count);

            return scratch.CanFit(recipe.Output, recipe.OutputCount);
        }

        public static string Describe(CraftResult result)
        {
            switch (result)
            {
                case CraftResult.MissingIngredients: return "You are missing materials";
                case CraftResult.NotEnoughCoins: return "Not enough coins";
                case CraftResult.StorageFull: return "Your storage is full";
                case CraftResult.InvalidRecipe: return "This recipe is not available";
                default: return string.Empty;
            }
        }
    }
}
