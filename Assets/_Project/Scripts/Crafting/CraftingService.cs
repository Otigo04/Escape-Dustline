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
        StorageFull,
        QueueFull,
        NotReady
    }

    // Crafting from storage. All checks happen first, so a failed craft never takes anything.
    // Every craft takes time: the forge works through its jobs one after the other, the result is collected when done.
    public static class CraftingService
    {
        // jobs a forge at level 1 holds at once, the finished ones that still wait to be collected included
        public const int SlotsPerWorkshop = 3;

        public static long Now => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // The building of a forge (upgrades make it faster and give it more places, BuildingLevels).
        public static string BuildingId(Workshop workshop) => workshop == Workshop.WeaponForge ? "weapon_forge" : "armor_forge";

        public static int Slots(GameState state, Workshop workshop) =>
            BaseBuilding.BuildingLevels.CraftSlots(state.Buildings.Level(BuildingId(workshop)));

        // How long a recipe takes in this camp's forge.
        public static int Seconds(GameState state, CraftingRecipe recipe) =>
            BaseBuilding.BuildingLevels.CraftSeconds(recipe.Seconds, state.Buildings.Level(BuildingId(recipe.Workshop)));

        public static int JobCount(GameState state, Workshop workshop)
        {
            int n = 0;
            foreach (CraftJob job in state.CraftJobs)
                if (job.Workshop == workshop)
                    n++;
            return n;
        }

        public static CraftResult Check(GameState state, CraftingRecipe recipe)
        {
            if (recipe == null || recipe.Output == null)
                return CraftResult.InvalidRecipe;

            if (JobCount(state, recipe.Workshop) >= Slots(state, recipe.Workshop))
                return CraftResult.QueueFull;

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

        // Takes the materials and puts the job at the end of the forge's queue.
        public static CraftResult Start(GameState state, CraftingRecipe recipe, long now)
        {
            CraftResult check = Check(state, recipe);
            if (check != CraftResult.Ok)
                return check;

            foreach (Ingredient ingredient in recipe.Ingredients)
                state.Storage.Remove(ingredient.item, ingredient.count);

            state.Wallet.TrySpend(Currency.Coins, recipe.CoinCost);
            long start = now;
            foreach (CraftJob job in state.CraftJobs)
                if (job.Workshop == recipe.Workshop && job.ReadyAt > start)
                    start = job.ReadyAt;
            state.AddCraftJob(new CraftJob(recipe.Output, recipe.OutputCount, recipe.Workshop, start, start + Seconds(state, recipe)));
            return CraftResult.Ok;
        }

        // Gives up a job that is not finished: coins and materials come back, the jobs behind it move up.
        public static CraftResult Cancel(GameState state, CraftJob job, CraftingRecipe recipe, long now)
        {
            if (job == null || recipe == null || recipe.Output != job.Item || !System.Linq.Enumerable.Contains(state.CraftJobs, job))
                return CraftResult.InvalidRecipe;
            if (job.IsReady(now))
                return CraftResult.NotReady;

            GridInventory scratch = state.Storage.Clone();
            foreach (Ingredient ingredient in recipe.Ingredients)
            {
                if (!scratch.CanFit(ingredient.item, ingredient.count))
                    return CraftResult.StorageFull;
                scratch.Add(ingredient.item, ingredient.count);
            }

            state.RemoveCraftJob(job);
            foreach (Ingredient ingredient in recipe.Ingredients)
                state.Storage.Add(ingredient.item, ingredient.count);
            state.Wallet.Add(Currency.Coins, recipe.CoinCost);

            long free = now;
            foreach (CraftJob other in state.CraftJobs)
            {
                if (other.Workshop != job.Workshop)
                    continue;
                // only jobs that have not started yet can start earlier
                if (other.StartAt > now && other.StartAt > free)
                    other.Reschedule(free);
                if (other.ReadyAt > free)
                    free = other.ReadyAt;
            }

            return CraftResult.Ok;
        }

        // Moves a finished job into the storage.
        public static CraftResult Collect(GameState state, CraftJob job, long now)
        {
            if (job == null || !System.Linq.Enumerable.Contains(state.CraftJobs, job))
                return CraftResult.InvalidRecipe;
            if (!job.IsReady(now))
                return CraftResult.NotReady;
            if (!state.Storage.CanFit(job.Item, job.Count))
                return CraftResult.StorageFull;

            state.RemoveCraftJob(job);
            state.Storage.Add(job.Item, job.Count);
            state.NoteCrafted();
            Pass.Progress.Emit("craft", job.Count);
            return CraftResult.Ok;
        }

        static bool FitsAfterTakingIngredients(GameState state, CraftingRecipe recipe)
        {
            // Rebuild a scratch inventory with the same content, take the ingredients, test the result.
            GridInventory scratch = state.Storage.Clone();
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
                case CraftResult.QueueFull: return "The forge is busy. Collect something first";
                case CraftResult.NotReady: return "It is already done. Collect it";
                default: return string.Empty;
            }
        }
    }
}
