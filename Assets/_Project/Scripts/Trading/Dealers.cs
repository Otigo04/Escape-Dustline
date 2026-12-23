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
            // quest items have no price and go back to the quest giver (questline masterplan 4.4)
            if (item == null || item.Category == ItemCategory.Quest)
                return TradeGoods.None;
            if (item.EquipSlot == EquipSlot.Weapon || item.EquipSlot == EquipSlot.Optic)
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

        // Sells up to count pieces from storage. Returns the coins paid, 0 if the dealer does not take it.
        public static int Sell(GameState state, Dealer dealer, ItemDefinition item, int count) =>
            Accepts(dealer, item) ? state.SellFromStorage(item, count) : 0;

        // Sells everything the dealer takes. Returns the coins paid.
        public static int SellAll(GameState state, Dealer dealer)
        {
            int total = 0;
            var sold = new System.Collections.Generic.HashSet<ItemDefinition>();
            foreach (ItemStack stack in state.Owned.Snapshot())
                if (Accepts(dealer, stack.Item) && sold.Add(stack.Item))
                    total += state.SellFromStorage(stack.Item, int.MaxValue);
            return total;
        }

        // What the dealer would pay for everything he takes from storage.
        public static int ValueOfAll(GameState state, Dealer dealer)
        {
            long total = 0;
            var counted = new System.Collections.Generic.HashSet<ItemDefinition>();
            foreach (ItemStack stack in state.Owned.Snapshot())
                if (Accepts(dealer, stack.Item) && counted.Add(stack.Item))
                    total += state.SalePrice(stack.Item, int.MaxValue);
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
