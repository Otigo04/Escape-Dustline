using System;

namespace Dustline.Store
{
    // One crystal pack.
    public sealed class CrystalPack : StoreOffer
    {
        public int Amount { get; }
        public int Bonus { get; }

        // picture in Resources/Icons
        public string Icon => "crystals_" + Amount;

        public CrystalPack(int amount, int bonus, decimal fallbackPrice) : base("crystals_" + amount, fallbackPrice, false)
        {
            Amount = amount;
            Bonus = bonus;
        }

        public override string Title => $"{CrystalTotal} crystals";
        public override int CrystalTotal => Amount + Bonus;
    }

    // The packs on sale. Bigger packs never give fewer crystals for the money (OfferStoreTests checks the ladder).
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
