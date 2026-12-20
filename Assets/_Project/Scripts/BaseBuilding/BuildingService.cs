using Dustline.Economy;
using Dustline.Loot;
using Dustline.Save;

namespace Dustline.BaseBuilding
{
    public enum UpgradeResult
    {
        Ok,
        NotUpgradable,
        MaxLevel,
        Busy,
        NoBuilder,
        LevelTooLow,
        NotEnoughCoins,
        MissingMaterials,
        NotUpgrading,
        NotEnoughCrystals
    }

    // Upgrading camp buildings with coins and materials from storage. All checks happen first, a failed upgrade takes nothing.
    public static class BuildingService
    {
        public static long Now => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        public static int NextLevel(GameState state, string id) => state.Buildings.Level(id) + 1;

        public static UpgradeResult Check(GameState state, string id)
        {
            if (!BuildingLevels.IsUpgradable(id))
                return UpgradeResult.NotUpgradable;

            BuildingUpgrades b = state.Buildings;
            int next = b.Level(id) + 1;
            if (next > BuildingLevels.MaxLevel)
                return UpgradeResult.MaxLevel;
            if (b.IsUpgrading(id))
                return UpgradeResult.Busy;
            if (!b.HasFreeBuilder)
                return UpgradeResult.NoBuilder;
            if (state.Profile.Level < BuildingLevels.RequiredPlayerLevel(next))
                return UpgradeResult.LevelTooLow;
            if (!state.Wallet.CanAfford(Currency.Coins, BuildingLevels.CoinCost(next)))
                return UpgradeResult.NotEnoughCoins;
            if (CountOf(state, BuildingLevels.MetalId) < BuildingLevels.MetalCost(next) ||
                CountOf(state, BuildingLevels.ElectronicsId) < BuildingLevels.ElectronicsCost(next))
                return UpgradeResult.MissingMaterials;
            return UpgradeResult.Ok;
        }

        // Pays and starts the timer.
        public static UpgradeResult Start(GameState state, string id, long now)
        {
            UpgradeResult check = Check(state, id);
            if (check != UpgradeResult.Ok)
                return check;

            int next = state.Buildings.Level(id) + 1;
            Take(state, BuildingLevels.MetalId, BuildingLevels.MetalCost(next));
            Take(state, BuildingLevels.ElectronicsId, BuildingLevels.ElectronicsCost(next));
            state.Wallet.TrySpend(Currency.Coins, BuildingLevels.CoinCost(next));
            state.Buildings.Begin(id, now, BuildingLevels.Seconds(next));
            // a 0 second level (none today) would be done at once
            state.Buildings.Complete(now);
            return UpgradeResult.Ok;
        }

        public static int SkipCost(GameState state, string id, long now) =>
            BuildingLevels.SkipCrystals(state.Buildings.SecondsLeft(id, now));

        // Ends a running upgrade now for crystals (GDD: timer skips).
        public static UpgradeResult FinishNow(GameState state, string id, long now)
        {
            if (!state.Buildings.IsUpgrading(id))
                return UpgradeResult.NotUpgrading;

            int crystals = SkipCost(state, id, now);
            if (!state.Wallet.TrySpend(Currency.Crystals, crystals))
                return UpgradeResult.NotEnoughCrystals;

            state.Buildings.FinishNow(id, now);
            return UpgradeResult.Ok;
        }

        public static int CountOf(GameState state, string itemId)
        {
            int n = 0;
            foreach (GridInventory.Entry e in state.Storage.Entries)
                if (e.Item != null && e.Item.Id == itemId)
                    n += e.Count;
            return n;
        }

        static void Take(GameState state, string itemId, int count)
        {
            if (count <= 0)
                return;
            foreach (GridInventory.Entry e in state.Storage.Entries)
            {
                if (e.Item != null && e.Item.Id == itemId)
                {
                    state.Storage.Remove(e.Item, count);
                    return;
                }
            }
        }

        public static string Describe(UpgradeResult result, int nextLevel = 0)
        {
            switch (result)
            {
                case UpgradeResult.NotUpgradable: return "This building cannot be upgraded";
                case UpgradeResult.MaxLevel: return "Fully upgraded";
                case UpgradeResult.Busy: return "Already upgrading";
                case UpgradeResult.NoBuilder: return "All builders are busy";
                case UpgradeResult.LevelTooLow: return $"Requires level {BuildingLevels.RequiredPlayerLevel(nextLevel)}";
                case UpgradeResult.NotEnoughCoins: return "Not enough coins";
                case UpgradeResult.MissingMaterials: return "You are missing materials";
                case UpgradeResult.NotUpgrading: return "Nothing to finish";
                case UpgradeResult.NotEnoughCrystals: return "Not enough crystals";
                default: return string.Empty;
            }
        }
    }
}
