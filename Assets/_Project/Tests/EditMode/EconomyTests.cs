using System.Linq;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Hub;
using Dustline.Loot;
using Dustline.Trading;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The economy's invariants (spec: docs/superpowers/specs/2026-12-20-economy-design.md, section 15),
    // first on hand-made items, then over the real catalog, traders and recipes.
    public class EconomyTests
    {
        static ItemDefinition Item(string id, int sell, int buy = 0, ItemCategory category = ItemCategory.Material, Rarity rarity = Rarity.Common) =>
            ItemDefinition.CreateRuntime(id, category, rarity, 10, id, sell, buy);

        static ItemCatalog Catalog => Resources.Load<ItemCatalog>("ItemCatalog");
        static HubConfig Config => Resources.Load<HubConfig>("HubConfig");

        [Test]
        public void NewCategories_AreAppendedAtTheEnd()
        {
            // Unity stores enums as numbers: the old values must never move.
            Assert.AreEqual(5, (int)ItemCategory.Throwable);
            Assert.AreEqual(6, (int)ItemCategory.Barter);
            Assert.AreEqual(7, (int)ItemCategory.Component);
        }

        [Test]
        public void Tags_CanBeCombined()
        {
            var tape = ItemDefinition.CreateRuntime("Duct Tape", ItemCategory.Barter, Rarity.Common, 10, tags: ItemTag.Tools | ItemTag.Household);
            Assert.IsTrue(tape.HasTag(ItemTag.Tools));
            Assert.IsTrue(tape.HasTag(ItemTag.Household));
            Assert.IsFalse(tape.HasTag(ItemTag.Electric));
        }

        [Test]
        public void BarterBand_FlagsDealsThatPrintMoney()
        {
            var gun = Item("gun", sell: 900);
            var ring = Item("ring", sell: 260);
            var metal = Item("metal", sell: 5);

            EconomyChecks.BarterBand cheap = EconomyChecks.Barter(gun, 1, new[] { new Ingredient(ring, 2), new Ingredient(metal, 10) });
            Assert.AreEqual(570, cheap.Goods);
            Assert.AreEqual(990, cheap.Floor);
            Assert.IsTrue(cheap.PrintsMoney);

            EconomyChecks.BarterBand fair = EconomyChecks.Barter(gun, 1, new[] { new Ingredient(ring, 3), new Ingredient(metal, 50) });
            Assert.IsTrue(fair.Ok, fair.ToString());
            Assert.IsFalse(fair.HasCeiling, "not sold for coins, so no upper limit");
        }

        [Test]
        public void BarterBand_FlagsDealsNobodyWouldTake()
        {
            var vest = Item("vest", sell: 100, buy: 400);
            var gold = Item("gold", sell: 300);
            EconomyChecks.BarterBand band = EconomyChecks.Barter(vest, 1, new[] { new Ingredient(gold, 1) });
            Assert.AreEqual(280, band.Ceiling);
            Assert.IsTrue(band.TooExpensive);
        }

        [Test]
        public void BarterFloor_RoundsUp()
        {
            // 90 x 1.1 = 99 exactly; goods worth 99 are allowed, 98 are not
            var shot = Item("shot", sell: 45);
            Assert.AreEqual(99, EconomyChecks.Barter(shot, 2, new[] { new Ingredient(Item("x", 99), 1) }).Floor);
            Assert.AreEqual(50, EconomyChecks.Barter(Item("g", 15), 3, new Ingredient[0]).Floor, "45 x 1.1 = 49.5 rounds up");
        }

        [Test]
        public void Markup_MustSurviveEveryBonus()
        {
            Assert.IsTrue(EconomyChecks.MarkupOk(Item("ok", sell: 10, buy: 25)));
            Assert.IsFalse(EconomyChecks.MarkupOk(Item("thin", sell: 10, buy: 15)), "below 1.6x");
            Assert.IsFalse(EconomyChecks.MarkupOk(Item("bonus", sell: 10, buy: 18)), "1.8x, but the bonuses would beat it");
            Assert.IsTrue(EconomyChecks.MarkupOk(Item("free", sell: 10, buy: 0)), "not sold by traders");
        }

        [Test]
        public void Recipe_MustNotPrintMoney()
        {
            var plate = Item("plate", sell: 20);
            var scrap = Item("scrap", sell: 2);
            Assert.IsTrue(EconomyChecks.RecipeOk(CraftingRecipe.CreateRuntime(Workshop.WeaponForge, plate, 1, 10, new Ingredient(scrap, 6))));
            Assert.IsFalse(EconomyChecks.RecipeOk(CraftingRecipe.CreateRuntime(Workshop.WeaponForge, plate, 1, 0, new Ingredient(scrap, 6))));
        }

        [Test]
        public void RarityOrder_FindsInversions()
        {
            var items = new[]
            {
                Item("locket", 60, category: ItemCategory.Valuable, rarity: Rarity.Uncommon),
                Item("watch", 40, category: ItemCategory.Valuable, rarity: Rarity.Rare),
            };
            Assert.AreEqual(1, EconomyChecks.RarityOrderProblems(items).Count);
        }

        // ----- real content -----

        [Test]
        public void Catalog_HasTheBaselinePrices()
        {
            var byId = Catalog.Items.Where(i => i != null).ToDictionary(i => i.Id);
            foreach (var pair in PriceRules.Baseline)
            {
                Assert.IsTrue(byId.ContainsKey(pair.Key), pair.Key);
                Assert.AreEqual(pair.Value.sell, byId[pair.Key].SellValue, $"{pair.Key} sell (run Dustline > Apply Economy Baseline)");
                Assert.AreEqual(pair.Value.buy, byId[pair.Key].BuyPrice, $"{pair.Key} buy");
            }
            foreach (var pair in PriceRules.BaselineTags)
                Assert.AreEqual(pair.Value, byId[pair.Key].Tags, $"{pair.Key} tags");
        }

        [Test]
        public void Catalog_NoItemCanBeBoughtAndSoldForProfit()
        {
            var bad = Catalog.Items.Where(i => i != null && !EconomyChecks.MarkupOk(i)).Select(i => $"{i.Id} {i.SellValue}/{i.BuyPrice}").ToList();
            Assert.IsEmpty(bad, string.Join(", ", bad));
        }

        [Test]
        public void Catalog_ValueRisesWithRarity()
        {
            var problems = EconomyChecks.RarityOrderProblems(Catalog.Items);
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        [Test]
        public void Traders_EveryBarterDealIsInTheBand()
        {
            var bad = new System.Collections.Generic.List<string>();
            foreach (Dealer dealer in Dealers.All)
                foreach (TradeOffer offer in Config.StockFor(dealer.StockId).Offers().Where(o => o.IsBarter))
                {
                    EconomyChecks.BarterBand band = EconomyChecks.Barter(offer.Item, offer.Count, offer.Pay, offer.Coins);
                    if (!band.Ok)
                        bad.Add($"{dealer.Name}: {offer.Count}x {offer.Item.Id} ({band})");
                }
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        [Test]
        public void Recipes_NoneSellsForMoreThanItCosts()
        {
            var bad = Resources.Load<RecipeCatalog>("RecipeCatalog").Recipes
                .Where(r => r != null && !EconomyChecks.RecipeOk(r)).Select(r => r.Output.Id).ToList();
            Assert.IsEmpty(bad, string.Join(", ", bad));
        }
    }
}
