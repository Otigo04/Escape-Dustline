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
        StorageFull,
        SoldOut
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

        // Whether a number of deals would work right now. Changes nothing.
        public static TradeResult Check(GameState state, TradeOffer offer, int deals, int traderLevel = 1)
        {
            if (offer == null || offer.Item == null || offer.Count <= 0 || deals <= 0)
                return TradeResult.NotForSale;
            if (offer.RequiredLevel > traderLevel)
                return TradeResult.Locked;
            if (deals > TraderRestock.Left(state, offer, traderLevel))
                return TradeResult.SoldOut;

            long coins = (long)offer.Coins * deals;
            if (coins > int.MaxValue || !state.Wallet.CanAfford(Currency.Coins, (int)coins))
                return TradeResult.NotEnoughCoins;

            foreach (Crafting.Ingredient pay in offer.Pay)
                if (pay.item != null && state.Storage.CountOf(pay.item) < (long)pay.count * deals)
                    return TradeResult.NotEnoughItems;

            return Fits(state, offer, deals) ? TradeResult.Ok : TradeResult.StorageFull;
        }

        // Tried on a copy: the goods of a barter leave first and may make room.
        static bool Fits(GameState state, TradeOffer offer, int deals)
        {
            if (!offer.IsBarter)
                return state.Storage.CanFit(offer.Item, offer.Count * deals);

            Loot.GridInventory scratch = state.Storage.Clone();
            foreach (Crafting.Ingredient pay in offer.Pay)
                if (pay.item != null)
                    scratch.Remove(pay.item, pay.count * deals);
            return scratch.CanFit(offer.Item, offer.Count * deals);
        }

        // Takes a number of deals of an offer: coins and goods go, the item goes into the storage. Nothing changes unless it all works.
        public static TradeResult BuyOffer(GameState state, TradeOffer offer, int deals, int traderLevel = 1)
        {
            TradeResult result = Check(state, offer, deals, traderLevel);
            if (result != TradeResult.Ok)
                return result;

            // first, so the save that follows the payment already knows about it
            TraderRestock.Record(state, offer, deals);
            state.Wallet.TrySpend(Currency.Coins, offer.Coins * deals);
            foreach (Crafting.Ingredient pay in offer.Pay)
                if (pay.item != null)
                    state.Storage.Remove(pay.item, pay.count * deals);
            state.Storage.Add(offer.Item, offer.Count * deals);
            return TradeResult.Ok;
        }

        // The most deals the player can pay for and store right now (0 if none). Called whenever the trade page is drawn:
        // money, goods and shelves are plain divisions, only the room in the storage has to be tried out.
        public static int MaxDeals(GameState state, TradeOffer offer, int traderLevel = 1)
        {
            if (offer == null || offer.Item == null || offer.Count <= 0 || offer.RequiredLevel > traderLevel)
                return 0;

            int most = System.Math.Min(999, TraderRestock.Left(state, offer, traderLevel));
            if (offer.Coins > 0)
                most = System.Math.Min(most, state.Wallet.Coins / offer.Coins);
            foreach (Crafting.Ingredient pay in offer.Pay)
                if (pay.item != null && pay.count > 0)
                    most = System.Math.Min(most, state.Storage.CountOf(pay.item) / pay.count);
            if (most <= 0 || Fits(state, offer, most))
                return System.Math.Max(0, most);

            // more never fits where less does not: halve the range
            int fits = 0;
            while (most - fits > 1)
            {
                int middle = (fits + most) / 2;
                if (Fits(state, offer, middle))
                    fits = middle;
                else
                    most = middle;
            }

            return fits;
        }

        public static string Describe(TradeResult result)
        {
            switch (result)
            {
                case TradeResult.NotForSale: return "This is not for sale";
                case TradeResult.NotEnoughCoins: return "Not enough coins";
                case TradeResult.NotEnoughItems: return "You do not have the goods for this deal";
                case TradeResult.Locked: return "The trader does not offer this yet";
                case TradeResult.SoldOut: return "Sold out until the next restock";
                case TradeResult.StorageFull: return "Your storage is full";
                default: return string.Empty;
            }
        }
    }
}
