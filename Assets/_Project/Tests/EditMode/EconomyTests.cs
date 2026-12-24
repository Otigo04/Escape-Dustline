using System.Linq;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Hub;
using Dustline.Loot;
using Dustline.Save;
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
            Assert.AreEqual(10, (int)ItemCategory.Blueprint);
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

        // ----- W2: barter goods, loot shares, boss trophies -----

        [Test]
        public void EconomyContent_ItemsAreInTheCatalogWithTheirData()
        {
            var byId = Catalog.Items.Where(i => i != null).GroupBy(i => i.Id).ToDictionary(g => g.Key, g => g.First());
            foreach (EconomyContent.Item data in EconomyContent.Items)
            {
                Assert.IsTrue(byId.TryGetValue(data.Id, out ItemDefinition item), $"{data.Id} missing (run Dustline > Build Economy Content)");
                Assert.AreEqual(data.Category, item.Category, data.Id);
                Assert.AreEqual(data.Rarity, item.Rarity, data.Id);
                Assert.AreEqual(data.Tags, item.Tags, data.Id);
                Assert.AreEqual(data.Sell, item.SellValue, data.Id);
                Assert.AreEqual(data.Buy, item.BuyPrice, data.Id);
                Assert.AreEqual(data.Stack, item.MaxStack, data.Id);
                Assert.AreEqual(new Vector2Int(data.Width, data.Height), new Vector2Int(item.Width, item.Height), data.Id);
                Assert.IsNotNull(item.Icon, $"{data.Id} has no icon");
            }
        }

        [Test]
        public void EconomyContent_HasTheTrophiesOfAllThreeBosses()
        {
            var trophies = EconomyContent.Items.Where(i => (i.Tags & ItemTag.Trophy) != 0).Select(i => i.Id).ToList();
            CollectionAssert.IsSubsetOf(new[] { "warlord_crown", "captain_signet", "foreman_key" }, trophies);
            Assert.IsTrue(EconomyContent.Items.All(i => i.Category == ItemCategory.Barter || i.Category == ItemCategory.Valuable));
        }

        [Test]
        public void EconomyContent_DealsAreAtTheTraders()
        {
            var offers = Dealers.All.SelectMany(d => Config.StockFor(d.StockId).Offers().Where(o => o.IsBarter)).ToList();
            foreach (EconomyContent.Deal deal in EconomyContent.Deals)
            {
                bool found = offers.Any(o => o.Item.Id == deal.Out && o.Count == deal.Count && o.RequiredLevel == deal.Level
                    && o.Pay.Length == deal.Pay.Length && deal.Pay.All(p => o.Pay.Any(x => x.item.Id == p.id && x.count == p.count)));
                Assert.IsTrue(found, $"{deal.Stock}: {deal.Count}x {deal.Out} (run Dustline > Build Economy Content)");
            }
        }

        static EconomyContent.Share Share(int percent, ItemTag prefer) =>
            new EconomyContent.Share("test", percent, prefer, new[] { 55, 27, 12, 5, 1, 0 });

        [Test]
        public void LootShares_GoodsTakeTheirShareAndPreferredTagsComeMoreOften()
        {
            var normal = new[]
            {
                new LootEntry { item = Item("scrap", 2), weight = 30, minCount = 1, maxCount = 3 },
                new LootEntry { item = Item("cloth", 3), weight = 70, minCount = 1, maxCount = 2 },
            };
            var bolts = ItemDefinition.CreateRuntime("bolts", ItemCategory.Barter, Rarity.Common, 20, "bolts", 4, tags: ItemTag.Tools);
            var soap = ItemDefinition.CreateRuntime("soap", ItemCategory.Barter, Rarity.Common, 10, "soap", 4, tags: ItemTag.Household);
            var crown = ItemDefinition.CreateRuntime("crown", ItemCategory.Barter, Rarity.Unique, 1, "crown", 1500, tags: ItemTag.Trophy);
            var own = new System.Collections.Generic.HashSet<string> { "bolts", "soap", "crown" };
            var goods = new[] { bolts, soap, crown };

            LootEntry[] mixed = LootShares.Mix(normal, own, goods, Share(40, ItemTag.Tools));
            Assert.AreEqual(0.4f, LootShares.ShareOf(mixed, own), 0.001f);
            Assert.AreEqual(30f, mixed[0].weight, "the old entries keep their weights");
            float boltsWeight = mixed.Single(e => e.item == bolts).weight;
            float soapWeight = mixed.Single(e => e.item == soap).weight;
            Assert.AreEqual(LootShares.PreferFactor, boltsWeight / soapWeight, 0.001f);
            Assert.IsFalse(mixed.Any(e => e.item == crown), "trophies never come from containers");
            Assert.AreEqual(3, mixed.Single(e => e.item == bolts).maxCount, "common stackable goods come in small piles");

            LootEntry[] again = LootShares.Mix(mixed, own, goods, Share(40, ItemTag.Tools));
            Assert.AreEqual(mixed.Length, again.Length, "running it again replaces its own entries");
            Assert.AreEqual(0.4f, LootShares.ShareOf(again, own), 0.001f);
        }

        [Test]
        public void Loot_EveryContainerHasItsShareOfGoods()
        {
            var own = new System.Collections.Generic.HashSet<string>(EconomyContent.Items.Select(i => i.Id));
            foreach (EconomyContent.Share share in EconomyContent.Loot)
            {
                var table = UnityEditor.AssetDatabase.LoadAssetAtPath<LootTable>($"Assets/_Project/ScriptableObjects/Containers/{share.Table}.asset");
                Assert.IsNotNull(table, share.Table);
                Assert.AreEqual(share.Percent / 100f, LootShares.ShareOf(table.Entries, own), 0.01f, $"{share.Table} (run Dustline > Build Economy Content)");
                Assert.IsFalse(table.Entries.Any(e => e.item != null && e.item.HasTag(ItemTag.Trophy)), share.Table);
            }
        }

        [Test]
        public void BossTrophy_SureOnTheFirstWinThenAQuarter()
        {
            var crown = ItemDefinition.CreateRuntime("crown", ItemCategory.Barter, Rarity.Unique, 1, "crown", 1500, tags: ItemTag.Trophy);
            var none = new string[0];
            var dropped = new[] { "crown" };

            Assert.AreEqual(1f, BossTrophies.Chance("crown", none));
            Assert.AreEqual(BossTrophies.RepeatChance, BossTrophies.Chance("crown", dropped));
            Assert.AreEqual(0.25f, BossTrophies.RepeatChance);

            var random = new System.Random(7);
            for (int i = 0; i < 50; i++)
                Assert.IsTrue(BossTrophies.Roll(crown, none, random, out LootEntry entry) && entry.item == crown && entry.weight >= 1f);

            random = new System.Random(7);
            int hits = 0;
            for (int i = 0; i < 4000; i++)
                if (BossTrophies.Roll(crown, dropped, random, out _))
                    hits++;
            Assert.AreEqual(0.25f, hits / 4000f, 0.03f);
            Assert.IsFalse(BossTrophies.Roll(null, none, random, out _));
        }

        [Test]
        public void BossTrophy_DroppedTrophiesSurviveSaveAndLoad()
        {
            GameState state = GameState.CreateNew();
            state.MarkTrophyDropped("warlord_crown");
            SaveData data = state.ToSaveData();
            CollectionAssert.Contains(data.trophiesDropped, "warlord_crown");

            GameState loaded = GameState.FromSaveData(data, Catalog);
            CollectionAssert.Contains(loaded.TrophiesDropped.ToList(), "warlord_crown");

            // a file from before the field existed
            data.trophiesDropped = null;
            Assert.IsEmpty(GameState.FromSaveData(data, Catalog).TrophiesDropped);
        }

        [Test]
        public void BossBodies_HaveTheirTrophy()
        {
            foreach (var (corpse, trophy) in EconomyContent.Trophies)
            {
                var body = UnityEditor.AssetDatabase.LoadAssetAtPath<ContainerDefinition>($"Assets/_Project/ScriptableObjects/Containers/{corpse}.asset");
                Assert.IsNotNull(body, corpse);
                Assert.IsNotNull(body.Trophy, $"{corpse} (run Dustline > Build Economy Content)");
                Assert.AreEqual(trophy, body.Trophy.Id);
            }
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
