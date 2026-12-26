using System;
using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Save;

namespace Dustline.Trading
{
    // How often a deal was taken since the last restock (part of the save, inside TraderProgress).
    [Serializable]
    public class SoldDeal
    {
        public string key;
        public int count;
    }

    // The simple things (Plenty) never run out. Of everything else a trader has a limited amount of each good and fills his shelves every three hours. The traders restock one after
    // the other, 45 minutes apart, so there is something new in the camp more often than every three hours.
    public static class TraderRestock
    {
        public const long Seconds = 3 * 3600;
        const long Apart = Seconds / 4;

        // Each trader level above the one a good needs adds a quarter to its amount (not for gear).
        const float PerLevel = 0.25f;

        // unix seconds; tests set their own clock
        public static Func<long> Now = DeviceNow;
        public static long DeviceNow() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        static readonly string[] Order = { "quartermaster", "scrap_dealer", "armor_dealer", "weapon_dealer" };

        static long Shifted(string traderId) => Now() + Math.Max(0, Array.IndexOf(Order, traderId)) * Apart;

        public static long SecondsLeft(string traderId) => Seconds - Shifted(traderId) % Seconds;

        // "2:05:09"
        public static string Countdown(string traderId)
        {
            long left = SecondsLeft(traderId);
            return $"{left / 3600}:{left / 60 % 60:00}:{left % 60:00}";
        }

        // Fills the shelves when a restock has passed since the last visit.
        public static void Refresh(TraderProgress progress)
        {
            TraderShelves.Refresh(progress);
            long period = Shifted(progress.id) / Seconds;
            if (period > progress.restock)
            {
                progress.restock = period;
                progress.sold.Clear();
            }
            else if (period < progress.restock - 1)
            {
                // the device clock was turned back: no free restock, but no waiting for days either
                progress.restock = period;
            }
        }

        // How many deals of an offer the trader has per restock, 0 for no limit.
        public static int LimitOf(TradeOffer offer, int traderLevel)
        {
            if (offer.Limit <= 0 || offer.Item.IsEquipment)
                return offer.Limit;

            return offer.Limit + (int)(offer.Limit * PerLevel * Math.Max(0, traderLevel - offer.RequiredLevel));
        }

        // How many deals are left until the next restock.
        public static int Left(GameState state, TradeOffer offer, int traderLevel)
        {
            int limit = LimitOf(offer, traderLevel);
            if (limit <= 0)
                return int.MaxValue;

            TraderProgress progress = state.Trader(offer.TraderId);
            Refresh(progress);
            SoldDeal sold = Find(progress, offer.Key);
            return Math.Max(0, limit - (sold != null ? sold.count : 0));
        }

        public static void Record(GameState state, TradeOffer offer, int deals)
        {
            if (offer.Limit <= 0)
                return;

            TraderProgress progress = state.Trader(offer.TraderId);
            Refresh(progress);
            SoldDeal sold = Find(progress, offer.Key);
            if (sold == null)
                progress.sold.Add(sold = new SoldDeal { key = offer.Key });
            sold.count += deals;
        }

        static SoldDeal Find(TraderProgress progress, string key)
        {
            foreach (SoldDeal sold in progress.sold)
                if (sold.key == key)
                    return sold;
            return null;
        }

        // What a player always gets for coins, so nobody goes out empty-handed after a bad raid: plain pistol and rifle
        // rounds, common guns and gear, common food and bandages. Materials stay limited, they feed the crafting.
        public static bool Plenty(ItemDefinition item)
        {
            if (item.Id == RifleAmmo)
                return true;
            return item.Rarity <= Rarity.Common &&
                   (item.Category == ItemCategory.Ammo || item.Category == ItemCategory.Equipment || item.Category == ItemCategory.Consumable);
        }

        // uncommon, but the plain round of every rifle
        const string RifleAmmo = "ammo_rifle";

        // The deals per restock for a good sold for coins (ammunition: boxes), 0 for no limit.
        public static int CoinLimit(ItemDefinition item)
        {
            if (Plenty(item))
                return 0;

            switch (item.Category)
            {
                case ItemCategory.Material: return ByRarity(item.Rarity, 30, 20, 10, 4);
                case ItemCategory.Ammo: return ByRarity(item.Rarity, 8, 5, 4, 2);
                case ItemCategory.Consumable: return ByRarity(item.Rarity, 10, 5, 3, 1);
                case ItemCategory.Throwable: return ByRarity(item.Rarity, 6, 5, 4, 2);
                // one key lasts for many raids
                case ItemCategory.Key: return 1;
                case ItemCategory.Blueprint: return 1;
                case ItemCategory.Equipment: return ByRarity(item.Rarity, 3, 2, 1, 1);
                default: return ByRarity(item.Rarity, 5, 3, 2, 1);
            }
        }

        // The swaps per restock for a barter deal.
        public static int BarterLimit(ItemDefinition item) =>
            item.IsEquipment ? ByRarity(item.Rarity, 5, 3, 2, 1) : ByRarity(item.Rarity, 15, 10, 6, 2);

        static int ByRarity(Rarity rarity, int common, int uncommon, int rare, int better) =>
            rarity <= Rarity.Common ? common : rarity == Rarity.Uncommon ? uncommon : rarity == Rarity.Rare ? rare : better;
    }
}
