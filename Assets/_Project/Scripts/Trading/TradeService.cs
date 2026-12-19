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
        NotEnoughItems,
        Locked,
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

        // Takes a number of deals of an offer: coins and goods go, the item goes into the storage. Nothing changes unless it all works.
        public static TradeResult BuyOffer(GameState state, TradeOffer offer, int deals, int traderLevel = 1)
        {
            if (offer == null || offer.Item == null || offer.Count <= 0 || deals <= 0)
                return TradeResult.NotForSale;
            if (offer.RequiredLevel > traderLevel)
                return TradeResult.Locked;

            long coins = (long)offer.Coins * deals;
            if (coins > int.MaxValue || !state.Wallet.CanAfford(Currency.Coins, (int)coins))
                return TradeResult.NotEnoughCoins;

            foreach (Crafting.Ingredient pay in offer.Pay)
                if (pay.item != null && state.Storage.CountOf(pay.item) < (long)pay.count * deals)
                    return TradeResult.NotEnoughItems;

            // try it on a copy: the goods leave first and may make room
            Loot.GridInventory scratch = state.Storage.Clone();
            foreach (Crafting.Ingredient pay in offer.Pay)
                if (pay.item != null)
                    scratch.Remove(pay.item, pay.count * deals);
            if (!scratch.CanFit(offer.Item, offer.Count * deals))
                return TradeResult.StorageFull;

            state.Wallet.TrySpend(Currency.Coins, (int)coins);
            foreach (Crafting.Ingredient pay in offer.Pay)
                if (pay.item != null)
                    state.Storage.Remove(pay.item, pay.count * deals);
            state.Storage.Add(offer.Item, offer.Count * deals);
            return TradeResult.Ok;
        }

        // The most deals the player can pay for and store right now (0 if none).
        public static int MaxDeals(GameState state, TradeOffer offer, int traderLevel = 1)
        {
            if (offer == null || offer.RequiredLevel > traderLevel)
                return 0;

            int deals = 0;
            while (deals < 999 && BuyOffer(CloneForCheck(state), offer, deals + 1, traderLevel) == TradeResult.Ok)
                deals++;
            return deals;
        }

        // a state with the same wallet and storage, to ask "would this work" without paying
        static GameState CloneForCheck(GameState state)
        {
            var copy = GameState.CreateNew();
            copy.Wallet.TrySpend(Currency.Coins, copy.Wallet.Coins);
            copy.Wallet.TrySpend(Currency.Crystals, copy.Wallet.Crystals);
            copy.Wallet.Add(Currency.Coins, state.Wallet.Coins);
            copy.Storage.CopyFrom(state.Storage);
            return copy;
        }

        public static string Describe(TradeResult result)
        {
            switch (result)
            {
                case TradeResult.NotForSale: return "This is not for sale";
                case TradeResult.NotEnoughCoins: return "Not enough coins";
                case TradeResult.NotEnoughItems: return "You do not have the goods for this deal";
                case TradeResult.Locked: return "The trader does not offer this yet";
                case TradeResult.StorageFull: return "Your storage is full";
                default: return string.Empty;
            }
        }
    }
}
