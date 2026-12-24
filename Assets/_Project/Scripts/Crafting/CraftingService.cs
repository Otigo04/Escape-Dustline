using Dustline.Economy;
using Dustline.Combat;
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
        NotReady,
        ForgeLevel,
        Blueprint
    }

    // Crafting from storage. All checks happen first, so a failed craft never takes anything.
    // Every craft takes time: the forge works through its jobs one after the other, the result is collected when done.
    public static class CraftingService
    {
        public static long Now => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // The building of a forge (upgrades make it faster and let it make more at once, BuildingLevels).
        public static string BuildingId(Workshop workshop) => workshop == Workshop.WeaponForge ? "weapon_forge" : "armor_forge";

        // How often a recipe can be made in one job.
        public static int MaxBatch(GameState state, Workshop workshop) =>
            BaseBuilding.BuildingLevels.CraftBatch(state.Buildings.Level(BuildingId(workshop)));

        public const int RareForge = 3, EpicForge = 6, LegendaryForge = 8;

        // Level the forge needs for a recipe: better gear and better rounds ask for a better forge (feedback 0.6.1). A bigger
        // backpack means more loot from every raid, so it comes later than the armor of its rarity.
        public static int ForgeLevel(CraftingRecipe recipe)
        {
            ItemDefinition output = recipe.Output;
            if (output == null)
                return 1;
            // what is learned from a blueprint says its level there
            BlueprintPlan.Blueprint blueprint = Blueprints.For(output);
            if (blueprint != null)
                return blueprint.Level;
            if (output.IsEquipment)
            {
                int level = output.Rarity >= Rarity.Legendary ? LegendaryForge : output.Rarity == Rarity.Epic ? EpicForge : output.Rarity == Rarity.Rare ? RareForge : 1;
                return output.EquipSlot == EquipSlot.Backpack && level > 1 ? System.Math.Min(level + 2, BaseBuilding.BuildingLevels.MaxLevel) : level;
            }
            return output.AmmoTier == AmmoTier.HollowPoint ? 4 : output.AmmoTier == AmmoTier.ArmorPiercing ? 2 : 1;
        }

        // Ammunition, grenades and the like are made in batches; weapons and armor one piece per job, so gear never arrives in heaps.
        public static int MaxBatch(GameState state, CraftingRecipe recipe) =>
            recipe.Output != null && recipe.Output.Category == ItemCategory.Equipment ? 1 : MaxBatch(state, recipe.Workshop);

        // How long a recipe takes in this camp's forge. In a batch every piece after the first takes half the time.
        public static int Seconds(GameState state, CraftingRecipe recipe, int batch = 1)
        {
            int one = BaseBuilding.BuildingLevels.CraftSeconds(recipe.Seconds, state.CraftTimeFactor(state.Buildings.Level(BuildingId(recipe.Workshop))));
            return (one * (batch + 1) + 1) / 2;
        }

        // The biggest batch the materials, the coins and the forge allow right now (0 if not even one).
        public static int Affordable(GameState state, CraftingRecipe recipe)
        {
            int most = MaxBatch(state, recipe);
            if (recipe.CoinCost > 0)
                most = System.Math.Min(most, state.Wallet.Coins / recipe.CoinCost);
            foreach (Ingredient ingredient in recipe.Ingredients)
                if (ingredient.item != null && ingredient.count > 0)
                    most = System.Math.Min(most, state.CountOwned(ingredient.item) / ingredient.count);
            return most;
        }

        public static int JobCount(GameState state, Workshop workshop)
        {
            int n = 0;
            foreach (CraftJob job in state.CraftJobs)
                if (job.Workshop == workshop)
                    n++;
            return n;
        }

        public static CraftResult Check(GameState state, CraftingRecipe recipe, int batch = 1)
        {
            if (recipe == null || recipe.Output == null || batch < 1 || batch > MaxBatch(state, recipe))
                return CraftResult.InvalidRecipe;

            if (!Blueprints.Knows(state, recipe.Output))
                return CraftResult.Blueprint;

            if (state.Buildings.Level(BuildingId(recipe.Workshop)) < ForgeLevel(recipe))
                return CraftResult.ForgeLevel;

            if (JobCount(state, recipe.Workshop) >= CraftPlaces.Unlocked(state))
                return CraftResult.QueueFull;

            foreach (Ingredient ingredient in recipe.Ingredients)
            {
                if (ingredient.item == null || ingredient.count <= 0)
                    return CraftResult.InvalidRecipe;

                if (state.CountOwned(ingredient.item) < ingredient.count * batch)
                    return CraftResult.MissingIngredients;
            }

            if (!state.Wallet.CanAfford(Currency.Coins, recipe.CoinCost * batch))
                return CraftResult.NotEnoughCoins;

            // The ingredients leave first, so their slots may free room for the result.
            // Check against a copy of the storage rules: simulate by looking at what remains.
            if (!FitsAfterTakingIngredients(state, recipe, batch))
                return CraftResult.StorageFull;

            return CraftResult.Ok;
        }

        // Takes the materials and puts the job at the end of the forge's queue.
        public static CraftResult Start(GameState state, CraftingRecipe recipe, long now, int batch = 1)
        {
            CraftResult check = Check(state, recipe, batch);
            if (check != CraftResult.Ok)
                return check;

            foreach (Ingredient ingredient in recipe.Ingredients)
                state.TakeOwned(ingredient.item, ingredient.count * batch);

            state.Wallet.TrySpend(Currency.Coins, recipe.CoinCost * batch);
            long start = now;
            foreach (CraftJob job in state.CraftJobs)
                if (job.Workshop == recipe.Workshop && job.ReadyAt > start)
                    start = job.ReadyAt;
            state.AddCraftJob(new CraftJob(recipe.Output, recipe.OutputCount * batch, recipe.Workshop, start, start + Seconds(state, recipe, batch)));
            return CraftResult.Ok;
        }

        // Gives up a job that is not finished: coins and materials come back, the jobs behind it move up.
        public static CraftResult Cancel(GameState state, CraftJob job, CraftingRecipe recipe, long now)
        {
            if (job == null || recipe == null || recipe.Output != job.Item || !System.Linq.Enumerable.Contains(state.CraftJobs, job))
                return CraftResult.InvalidRecipe;
            if (job.IsReady(now))
                return CraftResult.NotReady;

            int batch = System.Math.Max(1, job.Count / recipe.OutputCount);
            OwnedGrids scratch = state.Owned.Clone();
            foreach (Ingredient ingredient in recipe.Ingredients)
            {
                if (scratch.Store(ingredient.item, ingredient.count * batch) > 0)
                    return CraftResult.StorageFull;
            }

            state.RemoveCraftJob(job);
            foreach (Ingredient ingredient in recipe.Ingredients)
                state.StoreItem(ingredient.item, ingredient.count * batch);
            state.Wallet.Add(Currency.Coins, recipe.CoinCost * batch);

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
            if (!state.CanStore(job.Item, job.Count))
                return CraftResult.StorageFull;

            state.RemoveCraftJob(job);
            state.StoreItem(job.Item, job.Count);
            state.NoteCrafted();
            Pass.Progress.Emit("craft", job.Count);
            return CraftResult.Ok;
        }

        // Everything this forge has finished, as far as it fits. Returns the number of jobs taken out, left is what stays
        // because the storage is full.
        public static int CollectAll(GameState state, Workshop workshop, long now, out int left)
        {
            int taken = 0;
            left = 0;
            foreach (CraftJob job in new System.Collections.Generic.List<CraftJob>(state.CraftJobs))
            {
                if (job.Workshop != workshop || !job.IsReady(now))
                    continue;
                if (Collect(state, job, now) == CraftResult.Ok)
                    taken++;
                else
                    left++;
            }

            return taken;
        }

        static bool FitsAfterTakingIngredients(GameState state, CraftingRecipe recipe, int batch)
        {
            // Rebuild a scratch inventory with the same content, take the ingredients, test the result.
            OwnedGrids scratch = state.Owned.Clone();
            foreach (Ingredient ingredient in recipe.Ingredients)
                scratch.Take(ingredient.item, ingredient.count * batch);

            return scratch.CanStore(recipe.Output, recipe.OutputCount * batch);
        }

        public static string Describe(CraftResult result, CraftingRecipe recipe) =>
            result == CraftResult.ForgeLevel && recipe != null ? $"Needs forge level {ForgeLevel(recipe)}" : Describe(result);

        public static string Describe(CraftResult result)
        {
            switch (result)
            {
                case CraftResult.MissingIngredients: return "You are missing materials";
                case CraftResult.NotEnoughCoins: return "Not enough coins";
                case CraftResult.StorageFull: return "Your storage is full";
                case CraftResult.InvalidRecipe: return "This recipe is not available";
                case CraftResult.QueueFull: return "No free place in the queue";
                case CraftResult.Blueprint: return "Needs blueprint";
                case CraftResult.ForgeLevel: return "Your forge is too simple for this";
                case CraftResult.NotReady: return "It is already done. Collect it";
                default: return string.Empty;
            }
        }
    }
}
