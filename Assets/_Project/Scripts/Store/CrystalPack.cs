using System;

namespace Dustline.Store
{
    // One crystal pack sold for real money. The price the player sees and pays always comes from the store (it knows the
    // country and the currency); FallbackPrice is only shown by the test store.
    public sealed class CrystalPack
    {
        public const string SkuPrefix = "com.otigo.dustline.crystals_";

        // the product id in App Store Connect and Google Play; never change one that is on sale
        public string Sku { get; }
        public int Amount { get; }
        public int Bonus { get; }
        public decimal FallbackPrice { get; }

        public CrystalPack(int amount, int bonus, decimal fallbackPrice)
        {
            Sku = SkuPrefix + amount;
            Amount = amount;
            Bonus = bonus;
            FallbackPrice = fallbackPrice;
        }

        // what the player gets
        public int Total => Amount + Bonus;
    }

    // The packs on sale. Bigger packs always give more crystals for the money (CrystalStoreTests checks the ladder).
    public static class CrystalPacks
    {
        public static readonly CrystalPack[] All =
        {
            new CrystalPack(500, 0, 4.99m),
            new CrystalPack(1000, 100, 9.99m),
            new CrystalPack(2000, 300, 19.99m),
            new CrystalPack(5000, 1000, 49.99m),
            new CrystalPack(10000, 2500, 99.99m)
        };

        public static CrystalPack Get(string sku) => Array.Find(All, p => p.Sku == sku);
    }
}
