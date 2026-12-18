using Dustline.Economy;

namespace Dustline.BaseBuilding
{
    public enum PurchaseResult
    {
        Ok,
        NotEnoughCoins,
        NotEnoughCrystals,
        UnknownDecoration
    }

    // Buying things for the plot (decorations, defenses, buildings). The price is checked as a whole first, so a failed purchase never takes anything.
    public static class DecorationShop
    {
        public static PurchaseResult TryBuy(Wallet wallet, BaseLayout layout, PlaceableDefinition decoration)
        {
            if (decoration == null)
                return PurchaseResult.UnknownDecoration;

            if (!wallet.CanAfford(Currency.Coins, decoration.CoinCost))
                return PurchaseResult.NotEnoughCoins;

            if (!wallet.CanAfford(Currency.Crystals, decoration.CrystalCost))
                return PurchaseResult.NotEnoughCrystals;

            // Ownership first: if the layout does not know the decoration, nothing is paid.
            if (!layout.AddOwned(decoration.Id, 1))
                return PurchaseResult.UnknownDecoration;

            wallet.TrySpend(Currency.Coins, decoration.CoinCost);
            wallet.TrySpend(Currency.Crystals, decoration.CrystalCost);
            return PurchaseResult.Ok;
        }

        public static string Describe(PurchaseResult result)
        {
            switch (result)
            {
                case PurchaseResult.NotEnoughCoins: return "Not enough coins";
                case PurchaseResult.NotEnoughCrystals: return "Not enough crystals";
                case PurchaseResult.UnknownDecoration: return "This item is not available";
                default: return string.Empty;
            }
        }
    }
}
