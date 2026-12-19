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

        public string TraderName => traderName;
        public string Id => id;
        public TraderRank[] Ranks => ranks;

        // Everything this trader ever sells, level by level.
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
        }

        public static TraderStock CreateRuntime(string traderName, params ItemDefinition[] items)
        {
            var stock = CreateInstance<TraderStock>();
            stock.traderName = traderName;
            stock.items = items;
            return stock;
        }
    }
}
