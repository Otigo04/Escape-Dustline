using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Save;
using Dustline.Trading;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class TradeOfferTests
    {
        ItemDefinition ammo, rifle, scrap, watch;
        GameState state;

        [SetUp]
        public void SetUp()
        {
            ammo = ItemDefinition.CreateRuntime("Ammo", ItemCategory.Ammo, Rarity.Common, 60, id: "ammo", buyPrice: 2);
            rifle = ItemDefinition.CreateRuntime("Rifle", ItemCategory.Equipment, Rarity.Rare, 1, id: "rifle", buyPrice: 300, equipSlot: EquipSlot.Weapon, size: new Vector2Int(3, 1));
            scrap = ItemDefinition.CreateRuntime("Scrap", ItemCategory.Material, Rarity.Common, 20, id: "scrap");
            watch = ItemDefinition.CreateRuntime("Watch", ItemCategory.Valuable, Rarity.Rare, 1, id: "watch");
            state = GameState.CreateNew();
            state.Wallet.Add(Currency.Coins, 1000);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (ItemDefinition item in new[] { ammo, rifle, scrap, watch })
                Object.DestroyImmediate(item);
        }

        [Test]
        public void Offers_AmmoComesByTheBox_AndGoodsWithoutAPriceAreNotOffered()
        {
            TraderStock stock = TraderStock.CreateRuntime("Trader", ammo, rifle, scrap);

            var offers = stock.Offers();

            Assert.AreEqual(2, offers.Count);
            Assert.AreEqual(20, offers[0].Count);
            Assert.AreEqual(40, offers[0].Coins);
            Assert.AreEqual(1, offers[1].Count);
            Assert.AreEqual(300, offers[1].Coins);
        }

        [Test]
        public void Offers_IncludeBarterDeals()
        {
            TraderStock stock = TraderStock.CreateRuntime("Trader", ammo);
            stock.SetBartersForTests(new BarterDeal { item = rifle, count = 1, pay = new[] { new Ingredient(watch, 2) }, level = 2 });

            var offers = stock.Offers();

            Assert.AreEqual(2, offers.Count);
            Assert.IsTrue(offers[1].IsBarter);
            Assert.AreEqual(2, offers[1].RequiredLevel);
        }

        [Test]
        public void BuyOffer_PaysCoins_AndPutsTheGoodsIntoTheStorage()
        {
            var offer = new TradeOffer { Item = ammo, Count = 20, Coins = 40 };

            TradeResult result = TradeService.BuyOffer(state, offer, 3);

            Assert.AreEqual(TradeResult.Ok, result);
            Assert.AreEqual(1000 + GameState.StartCoins - 120, state.Wallet.Coins);
            Assert.AreEqual(60, state.Storage.CountOf(ammo));
        }

        [Test]
        public void BuyOffer_NotEnoughCoins_ChangesNothing()
        {
            var offer = new TradeOffer { Item = rifle, Count = 1, Coins = 5000 };

            Assert.AreEqual(TradeResult.NotEnoughCoins, TradeService.BuyOffer(state, offer, 1));
            Assert.AreEqual(0, state.Storage.CountOf(rifle));
        }

        [Test]
        public void BuyOffer_Barter_TakesTheGoods()
        {
            state.Storage.Add(watch, 3);
            var offer = new TradeOffer { Item = rifle, Count = 1, Pay = new[] { new Ingredient(watch, 2) } };

            Assert.AreEqual(TradeResult.Ok, TradeService.BuyOffer(state, offer, 1));
            Assert.AreEqual(1, state.Storage.CountOf(watch));
            Assert.AreEqual(1, state.Storage.CountOf(rifle));
            Assert.AreEqual(1000 + GameState.StartCoins, state.Wallet.Coins);
        }

        [Test]
        public void BuyOffer_Barter_WithoutTheGoods_ChangesNothing()
        {
            state.Storage.Add(watch, 1);
            var offer = new TradeOffer { Item = rifle, Count = 1, Coins = 10, Pay = new[] { new Ingredient(watch, 2) } };

            Assert.AreEqual(TradeResult.NotEnoughItems, TradeService.BuyOffer(state, offer, 1));
            Assert.AreEqual(1, state.Storage.CountOf(watch));
            Assert.AreEqual(1000 + GameState.StartCoins, state.Wallet.Coins);
        }

        [Test]
        public void BuyOffer_TooLowTraderLevel_IsLocked()
        {
            var offer = new TradeOffer { Item = rifle, Count = 1, Coins = 10, RequiredLevel = 3 };

            Assert.AreEqual(TradeResult.Locked, TradeService.BuyOffer(state, offer, 1, traderLevel: 2));
            Assert.AreEqual(TradeResult.Ok, TradeService.BuyOffer(state, offer, 1, traderLevel: 3));
        }

        [Test]
        public void BuyOffer_FullStorage_PaysNothing()
        {
            ItemDefinition filler = ItemDefinition.CreateRuntime("Filler", ItemCategory.Material, Rarity.Common, 1, id: "filler");
            state.Storage.Add(filler, state.Storage.Capacity);
            var offer = new TradeOffer { Item = rifle, Count = 1, Coins = 10 };
            int coins = state.Wallet.Coins;

            Assert.AreEqual(TradeResult.StorageFull, TradeService.BuyOffer(state, offer, 1));
            Assert.AreEqual(coins, state.Wallet.Coins);
            Object.DestroyImmediate(filler);
        }

        [Test]
        public void BuyOffer_TheGoodsHandedOverMakeRoomForTheNewOne()
        {
            ItemDefinition filler = ItemDefinition.CreateRuntime("Filler", ItemCategory.Material, Rarity.Common, 1, id: "filler");
            state.Storage.Add(filler, state.Storage.Capacity - 1);
            state.Storage.Add(watch, 1);                      // the last cell
            var offer = new TradeOffer { Item = scrap, Count = 5, Pay = new[] { new Ingredient(watch, 1) } };

            Assert.AreEqual(TradeResult.Ok, TradeService.BuyOffer(state, offer, 1));
            Assert.AreEqual(5, state.Storage.CountOf(scrap));
            Object.DestroyImmediate(filler);
        }

        [Test]
        public void MaxDeals_FollowsCoinsAndGoods()
        {
            var offer = new TradeOffer { Item = ammo, Count = 20, Coins = 40 };

            Assert.AreEqual(30, TradeService.MaxDeals(state, offer));          // 1200 coins / 40

            var barter = new TradeOffer { Item = scrap, Count = 1, Pay = new[] { new Ingredient(watch, 2) } };
            state.Storage.Add(watch, 5);
            Assert.AreEqual(2, TradeService.MaxDeals(state, barter));
        }
    }
}
