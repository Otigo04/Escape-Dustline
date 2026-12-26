using System;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Trading
{
    // What one trader NPC sells. Prices come from the items (BuyPrice).
    [CreateAssetMenu(menuName = "Dustline/Trader Stock", fileName = "TraderStock")]
    public class TraderStock : ScriptableObject
    {
        [SerializeField] string traderName = "Trader";
        [SerializeField] ItemDefinition[] items = Array.Empty<ItemDefinition>();

        // used in the save file
        [SerializeField] string id = "trader";
        // level 1 first; empty for a stall without levels
        [SerializeField] TraderRank[] ranks = Array.Empty<TraderRank>();
        // deals paid with goods instead of (or besides) coins
        [SerializeField] BarterDeal[] barters = Array.Empty<BarterDeal>();

        public string TraderName => traderName;
        public string Id => id;
        public TraderRank[] Ranks => ranks;

        // Everything this trader ever sells, level by level, as the game was built. What he offers now: Offers.
        public ItemDefinition[] Items
        {
            get
            {
                if (ranks.Length == 0)
                    return items;

                var all = new System.Collections.Generic.List<ItemDefinition>();
                foreach (TraderRank rank in ranks)
                    all.AddRange(rank.items);
                return all.ToArray();
            }
        }

        // Deals a quest opened before their rank (questline masterplan 4.3, DEAL): trader id and item id. Set by the quest
        // book of the running game (Dustline.Quests.QuestRuntime); null in tests.
        public static Func<string, string, bool> OpenedEarly;

        int RequiredFor(ItemDefinition item, int level) => OpenedEarly != null && OpenedEarly(id, item.Id) ? 1 : level;

        // Ammunition is sold by the box.
        public static int BundleOf(ItemDefinition item) => item != null && item.Category == ItemCategory.Ammo ? 20 : 1;

        // Everything this trader offers: what the owner of the server has put there, or his goods for coins, then the barter deals.
        public System.Collections.Generic.List<TradeOffer> Offers()
        {
            if (TraderShelves.Offers(id, RequiredFor) is System.Collections.Generic.List<TradeOffer> own)
                return own;

            var offers = new System.Collections.Generic.List<TradeOffer>();
            foreach (ItemDefinition item in Items)
            {
                if (item == null || item.BuyPrice <= 0)
                    continue;

                int bundle = BundleOf(item);
                offers.Add(new TradeOffer { Item = item, Count = bundle, Coins = item.BuyPrice * bundle, RequiredLevel = RequiredFor(item, LevelOf(item)), TraderId = id, Limit = TraderRestock.CoinLimit(item) });
            }

            foreach (BarterDeal deal in barters)
                if (deal != null && deal.item != null && deal.count > 0)
                    offers.Add(new TradeOffer { Item = deal.item, Count = deal.count, Coins = deal.coins, Pay = deal.pay, RequiredLevel = RequiredFor(deal.item, Math.Max(1, deal.level)), TraderId = id, Limit = TraderRestock.BarterLimit(deal.item) });

            return offers;
        }

        public int LevelOf(ItemDefinition item)
        {
            for (int i = 0; i < ranks.Length; i++)
                if (Array.IndexOf(ranks[i].items, item) >= 0)
                    return i + 1;
            return 1;
        }

        public void SetRanks(string traderId, TraderRank[] levels)
        {
            id = traderId;
            ranks = levels;
            // the builders write the level gates into the asset, so a modder sees and can change them per rank
            for (int i = 0; ranks != null && i < ranks.Length; i++)
                if (ranks[i] != null && ranks[i].minLevel <= 0)
                    ranks[i].minLevel = TraderLevelGates.For(traderId, i + 1);
        }

        public void SetBarters(params BarterDeal[] deals) => barters = deals;

        public static TraderStock CreateRuntime(string traderName, params ItemDefinition[] items)
        {
            var stock = CreateInstance<TraderStock>();
            stock.traderName = traderName;
            stock.items = items;
            return stock;
        }
    }
}
