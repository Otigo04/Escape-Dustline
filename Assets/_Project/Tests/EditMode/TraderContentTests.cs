using Dustline.Hub;
using Dustline.Loot;
using Dustline.Trading;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The real trader assets: every dealer has a stock, a quest line and goods that can really be bought.
    public class TraderContentTests
    {
        static HubConfig Config => Resources.Load<HubConfig>("HubConfig");

        [Test]
        public void EveryDealer_HasAStock_WithItsOwnId()
        {
            foreach (Dealer dealer in Dealers.All)
            {
                TraderStock stock = Config.StockFor(dealer.StockId);
                Assert.IsNotNull(stock, dealer.Name);
                Assert.AreEqual(dealer.StockId, stock.Id);
                Assert.AreEqual(dealer.Name, stock.TraderName);
            }
        }

        [Test]
        public void EveryStock_HasALevelledQuestLine_WithTitlesAndStories()
        {
            foreach (Dealer dealer in Dealers.All)
            {
                TraderStock stock = Config.StockFor(dealer.StockId);
                Assert.GreaterOrEqual(stock.Ranks.Length, 4, dealer.Name);
                for (int i = 0; i < stock.Ranks.Length; i++)
                {
                    TraderRank rank = stock.Ranks[i];
                    Assert.IsNotEmpty(rank.title, $"{dealer.Name} level {i + 1}");
                    Assert.IsNotEmpty(rank.story, $"{dealer.Name} level {i + 1}");
                    if (i > 0)
                        Assert.IsTrue(rank.quests.Length > 0 || rank.coins > 0, $"{dealer.Name} level {i + 1} asks for nothing");
                    foreach (Quest quest in rank.quests)
                    {
                        Assert.Greater(quest.count, 0);
                        if (quest.kind == QuestKind.HandIn)
                            Assert.IsNotNull(quest.item, $"{dealer.Name} level {i + 1}");
                    }
                }
            }
        }

        [Test]
        public void EveryOffer_IsBuyable_AndBarterDealsAskForRealGoods()
        {
            foreach (Dealer dealer in Dealers.All)
            {
                TraderStock stock = Config.StockFor(dealer.StockId);
                var offers = stock.Offers();
                Assert.Greater(offers.Count, 0, dealer.Name);
                foreach (TradeOffer offer in offers)
                {
                    Assert.IsNotNull(offer.Item, dealer.Name);
                    Assert.LessOrEqual(offer.RequiredLevel, stock.Ranks.Length, offer.Item.DisplayName);
                    Assert.IsTrue(offer.Coins > 0 || offer.IsBarter, $"{dealer.Name}: {offer.Item.DisplayName} is free");
                    foreach (var pay in offer.Pay)
                        Assert.IsNotNull(pay.item, $"{dealer.Name}: {offer.Item.DisplayName}");
                }
            }
        }

        [Test]
        public void TheWeaponDealer_SellsTheBigGuns()
        {
            var offers = Config.StockFor("weapon_dealer").Offers();
            foreach (string id in new[] { "rail_gun", "plasma_rifle", "dustline_ar", "tesla_scatter", "grinder_lmg" })
                Assert.IsTrue(offers.Exists(o => o.Item.Id == id), id);
        }

        [Test]
        public void NoOneButTheWeaponDealer_SellsRealWeapons_AtFullPrice()
        {
            foreach (string id in new[] { "quartermaster", "armor_dealer" })
                foreach (TradeOffer offer in Config.StockFor(id).Offers())
                    Assert.AreNotEqual(EquipSlot.Weapon, offer.Item.EquipSlot, id);
        }
    }
}
