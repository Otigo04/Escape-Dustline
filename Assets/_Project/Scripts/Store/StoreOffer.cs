using System;
using System.Collections.Generic;

namespace Dustline.Store
{
    // Something sold for real money: a crystal pack or a bundle. The price the player sees and pays always comes from the
    // store (it knows the country and the currency); FallbackPrice is only shown by the test store.
    public abstract class StoreOffer
    {
        public const string SkuPrefix = "com.otigo.dustline.";

        // the product id in App Store Connect and Google Play; never change one that is on sale
        public string Sku { get; }
        public decimal FallbackPrice { get; }
        // Bought once per store account ("non-consumable" at the stores) and restorable. Everything else can be bought again.
        public bool OneTime { get; }
        // Sold once per save only. For the stores it is an ordinary consumable, because everything in it is used up and there
        // is nothing to restore; the limit is kept in the save. A new save may buy it again, for the full price and contents.
        public bool OncePerSave { get; }
        public bool Limited => OneTime || OncePerSave;
        public abstract string Title { get; }
        // crystals the buyer gets, bonus included
        public abstract int CrystalTotal { get; }

        protected StoreOffer(string id, decimal fallbackPrice, bool oneTime, bool oncePerSave = false)
        {
            Sku = SkuPrefix + id;
            FallbackPrice = fallbackPrice;
            OneTime = oneTime;
            OncePerSave = oncePerSave;
        }
    }

    // Everything on sale, in one list for the store.
    public static class StoreOffers
    {
        public static readonly IReadOnlyList<StoreOffer> All = Collect();

        public static StoreOffer Get(string sku)
        {
            foreach (StoreOffer offer in All)
                if (offer.Sku == sku)
                    return offer;
            return null;
        }

        static List<StoreOffer> Collect()
        {
            var all = new List<StoreOffer>();
            all.AddRange(StoreBundles.All);
            all.AddRange(CrystalPacks.All);
            return all;
        }
    }
}
