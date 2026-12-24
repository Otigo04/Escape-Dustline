using System;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Save;

namespace Dustline.Trading
{
    [Flags]
    public enum TradeGoods
    {
        None = 0,
        Weapons = 1,
        Armor = 2,
        Materials = 4,
        Valuables = 8,
        Supplies = 16
    }

    // A trader who buys loot. Each one only takes his own kind of goods, so loot is sold at the right stall.
    // The building id is the id of the building the player has to put up first.
    public sealed class Dealer
    {
        public readonly string BuildingId;
        public readonly string Name;
        public readonly TradeGoods Buys;
        public readonly string Greeting;
        // the id of his stock asset (and of his progress in the save)
        public readonly string StockId;

        public Dealer(string buildingId, string name, TradeGoods buys, string greeting, string stockId)
        {
            StockId = stockId;
            BuildingId = buildingId;
            Name = name;
            Buys = buys;
            Greeting = greeting;
        }
    }

    public static class Dealers
    {
        // The Quartermaster of the Trader Post also sells (see TraderWindow); the others only buy.
        public static readonly Dealer[] All =
        {
            new Dealer("trader_post", "Quartermaster", TradeGoods.Supplies, "Bandages, ammo, grenades: bring me what you can spare.", "quartermaster"),
            new Dealer("weapon_dealer", "Weapon Dealer", TradeGoods.Weapons, "Guns, any state. If it shoots, I pay.", "weapon_dealer"),
            new Dealer("armor_dealer", "Armor Dealer", TradeGoods.Armor, "Vests, helmets, boots and packs. Dented is fine.", "armor_dealer"),
            new Dealer("scrap_dealer", "Scrap Dealer", TradeGoods.Materials | TradeGoods.Valuables, "Scrap, parts and shiny things. I take it all.", "scrap_dealer"),
        };

        public static Dealer For(string buildingId)
        {
            foreach (Dealer dealer in All)
                if (dealer.BuildingId == buildingId)
                    return dealer;
            return null;
        }

        public static bool IsDealer(string buildingId) => For(buildingId) != null;

        // Which kind of goods an item belongs to. Odd bits and pieces count as materials, so everything can be sold somewhere.
        public static TradeGoods KindOf(ItemDefinition item)
        {
            // keys hang on the key ring and are not sold; quest items have no price and go back to the quest giver (questline masterplan 4.4)
            if (item == null || item.Category == ItemCategory.Quest || item.Category == ItemCategory.Key)
                return TradeGoods.None;
            if (item.EquipSlot == EquipSlot.Weapon || WeaponFit.IsAttachment(item.EquipSlot))
                return TradeGoods.Weapons;
            if (item.EquipSlot != EquipSlot.None)
                return TradeGoods.Armor;
            if (item.Category == ItemCategory.Valuable)
                return TradeGoods.Valuables;
            if (item.IsSupply)
                return TradeGoods.Supplies;
            return TradeGoods.Materials;
        }

        public static bool Accepts(Dealer dealer, ItemDefinition item) =>
            dealer != null && item != null && (dealer.Buys & KindOf(item)) != 0;

        // Sells up to count pieces from one place. Returns the coins paid, 0 if the dealer does not take it.
        public static int Sell(GameState state, Dealer dealer, ItemDefinition item, int count, GoodsPlace place = GoodsPlace.Storage) =>
            Accepts(dealer, item) ? state.Sell(item, count, place) : 0;

        static readonly GoodsPlace[] Places = { GoodsPlace.Storage, GoodsPlace.Backpack, GoodsPlace.Safe };

        // Something the dealer buys, how many of it lie at one place.
        public readonly struct Goods
        {
            public readonly ItemDefinition Item;
            public readonly GoodsPlace Place;
            public readonly int Count;

            public Goods(ItemDefinition item, GoodsPlace place, int count)
            {
                Item = item;
                Place = place;
                Count = count;
            }

            // Packed for the next raid (supplies and spare gear in the backpack or the safe container): only sold one by one,
            // never with "Sell everything". Loot that is still in there goes with the rest.
            public bool Packed => Place != GoodsPlace.Storage && (Item.IsSupply || Item.IsEquipment);
        }

        // Everything the player can sell to this dealer, one entry per item and place: the storage with its cases, the backpack
        // and the safe container. Quest items and worn gear are never in it.
        public static System.Collections.Generic.List<Goods> GoodsFor(GameState state, Dealer dealer)
        {
            var goods = new System.Collections.Generic.List<Goods>();
            var seen = new System.Collections.Generic.HashSet<ItemDefinition>();
            foreach (GoodsPlace place in Places)
            {
                OwnedGrids grids = state.GoodsAt(place);
                seen.Clear();
                foreach (ItemStack stack in grids.Snapshot())
                    if (Accepts(dealer, stack.Item) && seen.Add(stack.Item))
                        goods.Add(new Goods(stack.Item, place, grids.Count(stack.Item)));
            }

            return goods;
        }

        // "Sell everything" leaves what is packed for the next raid, and blueprints that can still be learned.
        public static bool SoldWithAll(GameState state, Goods goods) => !goods.Packed && !Crafting.Blueprints.WorthKeeping(state, goods.Item);

        // Sells everything the dealer takes, except what stays (SoldWithAll). Returns the coins paid.
        public static int SellAll(GameState state, Dealer dealer)
        {
            int total = 0;
            foreach (Goods goods in GoodsFor(state, dealer))
                if (SoldWithAll(state, goods))
                    total += state.Sell(goods.Item, goods.Count, goods.Place);
            return total;
        }

        // What the dealer would pay for all of that.
        public static int ValueOfAll(GameState state, Dealer dealer)
        {
            long total = 0;
            foreach (Goods goods in GoodsFor(state, dealer))
                if (SoldWithAll(state, goods))
                    total += state.SalePrice(goods.Item, goods.Count, goods.Place);
            return (int)Math.Min(total, int.MaxValue);
        }

        public static string Describe(TradeGoods goods)
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (TradeGoods value in Enum.GetValues(typeof(TradeGoods)))
                if (value != TradeGoods.None && (goods & value) == value)
                    names.Add(value.ToString().ToLowerInvariant());
            return names.Count == 0 ? "nothing" : string.Join(" and ", names);
        }
    }
}
