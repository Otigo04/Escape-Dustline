using System;
using Dustline.Crafting;
using Dustline.Loot;

namespace Dustline.Trading
{
    // One deal a trader offers, as in Tarkov: you get Count pieces of the item for coins, for goods (a barter) or for both.
    // The player picks how many deals he wants.
    public sealed class TradeOffer
    {
        public ItemDefinition Item;
        // how many pieces one deal gives (ammunition comes by the box)
        public int Count = 1;
        public int Coins;
        // goods the player hands over for one deal; empty for a plain purchase
        public Ingredient[] Pay = Array.Empty<Ingredient>();
        // the level the trader needs before he offers it
        public int RequiredLevel = 1;

        // Whose shelf it is on and how many deals he has per restock (TraderRestock). 0: no limit.
        public string TraderId;
        public int Limit;

        // tells the deals of one trader apart in the save
        public string Key
        {
            get
            {
                string key = Item.Id;
                foreach (Ingredient pay in Pay)
                    if (pay.item != null)
                        key += "+" + pay.item.Id;
                return key;
            }
        }

        // The same deal in every number, also after the list was read again.
        public bool Same(TradeOffer other)
        {
            if (other == null || other.TraderId != TraderId || other.Key != Key || other.Count != Count || other.Coins != Coins || other.RequiredLevel != RequiredLevel)
                return false;
            for (int i = 0; i < Pay.Length; i++)
                if (Pay[i].count != other.Pay[i].count)
                    return false;
            return true;
        }

        public bool IsBarter => Pay != null && Pay.Length > 0;
    }

    // A barter deal as it is written into a trader's asset: this trader gives the item for the goods (and coins on top).
    [Serializable]
    public class BarterDeal
    {
        public ItemDefinition item;
        public int count = 1;
        public int coins;
        public Ingredient[] pay = Array.Empty<Ingredient>();
        public int level = 1;
    }
}
