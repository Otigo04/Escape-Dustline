using System.Collections.Generic;
using Dustline.Crafting;
using Dustline.Loot;

namespace Dustline.Economy
{
    // The economy's invariants as plain functions. Tests run them over the real catalog, builders can run them too.
    public static class EconomyChecks
    {
        // What a barter deal asks for, compared with what it gives.
        public readonly struct BarterBand
        {
            public readonly int Goods, Floor, Ceiling;
            public BarterBand(int goods, int floor, int ceiling) { Goods = goods; Floor = floor; Ceiling = ceiling; }

            public bool HasCeiling => Ceiling >= 0;
            public bool PrintsMoney => Goods < Floor;
            public bool TooExpensive => HasCeiling && Goods > Ceiling;
            public bool Ok => !PrintsMoney && !TooExpensive;
            public override string ToString() => $"goods {Goods}, allowed {Floor}..{(HasCeiling ? Ceiling.ToString() : "any")}";
        }

        // Sell value of the goods plus the coins paid on top.
        public static int GoodsValue(Ingredient[] pay, int coins = 0)
        {
            int value = coins;
            if (pay != null)
                foreach (Ingredient part in pay)
                    if (part.item != null)
                        value += part.item.SellValue * part.count;
            return value;
        }

        public static BarterBand Barter(ItemDefinition item, int count, Ingredient[] pay, int coins = 0)
        {
            int sell = item.SellValue * count;
            int floor = (sell * PriceRules.BarterFloorTenths + 9) / 10;
            int ceiling = item.BuyPrice > 0 ? item.BuyPrice * count * PriceRules.BarterCeilingTenths / 10 : -1;
            return new BarterBand(GoodsValue(pay, coins), floor, ceiling);
        }

        // Buying from a trader and selling back never pays, even with every sell bonus and the best rank discount.
        public static bool MarkupOk(ItemDefinition item)
        {
            if (item.BuyPrice <= 0 || item.SellValue <= 0)
                return true;
            float best = item.BuyPrice * (1f - PriceRules.MaxRankBuyDiscount) / (item.SellValue * PriceRules.MaxSellFactor);
            return item.BuyPrice >= item.SellValue * PriceRules.MinBuyToSell && best >= 1f;
        }

        // Crafting never prints money: the result sells for at most what went in (goods plus fee).
        public static bool RecipeOk(CraftingRecipe recipe) =>
            recipe.Output == null || recipe.Output.SellValue * recipe.OutputCount <= GoodsValue(recipe.Ingredients, recipe.CoinCost);

        // Inside each category, the median sell value rises with rarity. Items worth 1 coin or less (ammo) are left out.
        public static List<string> RarityOrderProblems(IEnumerable<ItemDefinition> items)
        {
            var byCategory = new Dictionary<ItemCategory, SortedDictionary<Rarity, List<int>>>();
            foreach (ItemDefinition item in items)
            {
                if (item == null || item.SellValue <= 1)
                    continue;
                if (!byCategory.TryGetValue(item.Category, out var tiers))
                    byCategory[item.Category] = tiers = new SortedDictionary<Rarity, List<int>>();
                if (!tiers.TryGetValue(item.Rarity, out var values))
                    tiers[item.Rarity] = values = new List<int>();
                values.Add(item.SellValue);
            }

            var problems = new List<string>();
            foreach (var category in byCategory)
            {
                Rarity? lastRarity = null;
                int last = 0;
                foreach (var tier in category.Value)
                {
                    tier.Value.Sort();
                    int median = tier.Value[(tier.Value.Count - 1) / 2];
                    if (lastRarity.HasValue && median <= last)
                        problems.Add($"{category.Key}: {tier.Key} median {median} <= {lastRarity} median {last}");
                    lastRarity = tier.Key;
                    last = median;
                }
            }
            return problems;
        }
    }
}
