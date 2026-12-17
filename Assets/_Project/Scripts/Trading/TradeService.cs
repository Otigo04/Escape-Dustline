using Dustline.Economy;
using Dustline.Loot;
using Dustline.Save;

namespace Dustline.Trading
{
    public enum TradeResult
    {
        Ok,
        NotForSale,
        NotEnoughCoins,
        StorageFull
    }

    // Buying from a trader into storage. Nothing is paid if the goods do not fit.
    public static class TradeService
    {
        public static TradeResult Buy(GameState state, ItemDefinition item, int count = 1)
        {
            if (item == null || item.BuyPrice <= 0 || count <= 0)
                return TradeResult.NotForSale;

            long total = (long)item.BuyPrice * count;
            if (total > int.MaxValue || !state.Wallet.CanAfford(Currency.Coins, (int)total))
                return TradeResult.NotEnoughCoins;

            if (!state.Storage.CanFit(item, count))
                return TradeResult.StorageFull;

            state.Wallet.TrySpend(Currency.Coins, (int)total);
            state.Storage.Add(item, count);
            return TradeResult.Ok;
        }

        public static string Describe(TradeResult result)
        {
            switch (result)
            {
                case TradeResult.NotForSale: return "This is not for sale";
                case TradeResult.NotEnoughCoins: return "Not enough coins";
                case TradeResult.StorageFull: return "Your storage is full";
                default: return string.Empty;
            }
        }
    }
}
