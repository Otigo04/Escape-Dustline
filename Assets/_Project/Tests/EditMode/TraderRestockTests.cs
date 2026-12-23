using System.Collections.Generic;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Save;
using Dustline.Trading;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class TraderRestockTests
    {
        const long Start = 1_800_000_000 / TraderRestock.Seconds * TraderRestock.Seconds;

        readonly List<Object> made = new List<Object>();
        ItemDefinition scrap, rifle;
        GameState state;
        TraderStock stock;
        long now;

        [SetUp]
        public void SetUp()
        {
            now = Start;
            TraderRestock.Now = () => now;
            scrap = Make(ItemDefinition.CreateRuntime("Scrap", ItemCategory.Material, Rarity.Common, 50, id: "scrap", buyPrice: 6));
            rifle = Make(ItemDefinition.CreateRuntime("Rifle", ItemCategory.Equipment, Rarity.Rare, 1, id: "rifle", buyPrice: 300, equipSlot: EquipSlot.Weapon, size: new Vector2Int(3, 1)));
            stock = Make(TraderStock.CreateRuntime("Trader", scrap, rifle));
            state = GameState.CreateNew();
            state.Wallet.Add(Currency.Coins, 100000);
        }

        T Make<T>(T asset) where T : Object
        {
            made.Add(asset);
            return asset;
        }

        [TearDown]
        public void TearDown()
        {
            TraderRestock.Now = TraderRestock.DeviceNow;
            foreach (Object o in made)
                Object.DestroyImmediate(o);
            made.Clear();
        }

        TradeOffer Scrap => stock.Offers()[0];

        [Test]
        public void Scrap_ThirtyPerRestock_ThenSoldOut()
        {
            Assert.AreEqual(30, TradeService.MaxDeals(state, Scrap));
            Assert.AreEqual(TradeResult.SoldOut, TradeService.BuyOffer(state, Scrap, 31));
            Assert.AreEqual(TradeResult.Ok, TradeService.BuyOffer(state, Scrap, 20));
            Assert.AreEqual(10, TradeService.MaxDeals(state, Scrap));
            Assert.AreEqual(TradeResult.Ok, TradeService.BuyOffer(state, Scrap, 10));

            int coins = state.Wallet.Coins;
            Assert.AreEqual(TradeResult.SoldOut, TradeService.BuyOffer(state, Scrap, 1));
            Assert.AreEqual(coins, state.Wallet.Coins);
            Assert.AreEqual(30, state.Storage.CountOf(scrap));
        }

        [Test]
        public void ThreeHoursLater_TheShelvesAreFullAgain()
        {
            TradeService.BuyOffer(state, Scrap, 30);
            now += TraderRestock.Seconds - 1;
            Assert.AreEqual(0, TradeService.MaxDeals(state, Scrap));
            now += 1;
            Assert.AreEqual(30, TradeService.MaxDeals(state, Scrap));
        }

        [Test]
        public void ClockTurnedBack_GivesNoRestock_AndDoesNotLockTheTrader()
        {
            TradeService.BuyOffer(state, Scrap, 30);
            now -= 10 * TraderRestock.Seconds;
            Assert.AreEqual(0, TradeService.MaxDeals(state, Scrap));
            now += TraderRestock.Seconds;
            Assert.AreEqual(30, TradeService.MaxDeals(state, Scrap));
        }

        [Test]
        public void EachGoodHasItsOwnShelf_AndABarterItsOwnToo()
        {
            stock.SetBarters(new BarterDeal { item = rifle, pay = new[] { new Ingredient(scrap, 2) } });
            List<TradeOffer> offers = stock.Offers();
            TradeService.BuyOffer(state, offers[0], 30);
            Assert.AreEqual(TradeResult.Ok, TradeService.BuyOffer(state, offers[1], 1));
            Assert.AreEqual(TradeResult.SoldOut, TradeService.BuyOffer(state, offers[1], 1));
            Assert.AreEqual(TradeResult.Ok, TradeService.BuyOffer(state, offers[2], 1));
        }

        [Test]
        public void HigherTraderLevel_HasMoreMaterial_ButNotMoreGear()
        {
            Assert.AreEqual(37, TraderRestock.LimitOf(Scrap, 2));
            Assert.AreEqual(1, TraderRestock.LimitOf(stock.Offers()[1], 4));
        }

        [Test]
        public void WhatWasBought_SurvivesSaving()
        {
            TradeService.BuyOffer(state, Scrap, 12);
            TraderProgress loaded = JsonUtility.FromJson<TraderProgress>(JsonUtility.ToJson(state.Trader(stock.Id)));
            Assert.AreEqual(1, loaded.sold.Count);
            Assert.AreEqual(12, loaded.sold[0].count);
            Assert.AreEqual(state.Trader(stock.Id).restock, loaded.restock);
            Assert.AreEqual(0, JsonUtility.FromJson<TraderProgress>("{\"id\":\"old\",\"level\":3}").sold.Count);
        }

        // Clicking a cheap good used to copy the whole game state up to 999 times (about two seconds).
        [Test]
        public void MaxDeals_OnACheapGoodWithoutLimit_IsQuick()
        {
            var offer = new TradeOffer { Item = scrap, Count = 1, Coins = 1 };
            TradeService.MaxDeals(state, offer);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Assert.AreEqual(999, TradeService.MaxDeals(state, offer));
            Assert.Less(watch.ElapsedMilliseconds, 100);
        }

        [Test]
        public void MaxDeals_StopsWhereTheStorageIsFull()
        {
            ItemDefinition filler = Make(ItemDefinition.CreateRuntime("Filler", ItemCategory.Material, Rarity.Common, 1, id: "filler"));
            state.Storage.Add(filler, state.Storage.Capacity - 1);
            Assert.AreEqual(50, TradeService.MaxDeals(state, new TradeOffer { Item = scrap, Count = 1, Coins = 1 }));
        }

        // What lies in a case can be handed over, and what is bought goes into the case.
        [Test]
        public void Barter_PaysFromTheCase_AndPurchasesGoIntoIt()
        {
            state.Storage.Add(scrap, 30);
            ItemDefinition metal = Make(ItemDefinition.CreateRuntime("Metal", ItemCategory.Material, Rarity.Uncommon, 50, id: "metal"));
            state.Storage.Add(metal, 10);
            Assert.AreEqual(CaseResult.Ok, state.BuyCase(StorageCases.JunkId));
            GridInventory junk = state.Case(StorageCases.JunkId).Grid;

            Assert.AreEqual(TradeResult.Ok, TradeService.BuyOffer(state, Scrap, 20));
            Assert.AreEqual(20, junk.CountOf(scrap));
            Assert.AreEqual(0, state.Storage.CountOf(scrap));

            var swap = new TradeOffer { Item = metal, Count = 2, Pay = new[] { new Ingredient(scrap, 5) } };
            Assert.AreEqual(4, TradeService.MaxDeals(state, swap));
            Assert.AreEqual(TradeResult.Ok, TradeService.BuyOffer(state, swap, 4));
            Assert.AreEqual(0, junk.CountOf(scrap));
            Assert.AreEqual(8, junk.CountOf(metal));
        }

        [Test]
        public void SimpleThings_NeverRunOut_GoodOnesDo()
        {
            var dealer = UnityEditor.AssetDatabase.LoadAssetAtPath<TraderStock>("Assets/_Project/ScriptableObjects/Trading/Stock_WeaponDealer.asset");
            List<TradeOffer> offers = dealer.Offers();
            foreach (string id in new[] { "scrap_pistol", "nail_gun", "pipe_smg", "ammo_pistol", "ammo_rifle" })
            {
                TradeOffer offer = offers.Find(o => o.Item.Id == id && !o.IsBarter);
                Assert.IsNotNull(offer, id);
                Assert.AreEqual(1, offer.RequiredLevel, id);
                Assert.AreEqual(0, offer.Limit, id);
                Assert.Greater(offer.Coins, offer.Item.SellValue * offer.Count, id + ": no money out of thin air");
                for (int i = 0; i < 12; i++)
                    Assert.AreEqual(TradeResult.Ok, TradeService.BuyOffer(state, offer, 1), id);
            }
            foreach (TradeOffer offer in offers)
                if (offer.IsBarter || offer.Item.Rarity >= Rarity.Rare)
                    Assert.Greater(offer.Limit, 0, offer.Key);
        }

        [Test]
        public void Barters_CanBeDoneSeveralTimes_ExceptForTheBestThings()
        {
            Assert.AreEqual(15, TraderRestock.BarterLimit(scrap));
            Assert.AreEqual(2, TraderRestock.BarterLimit(rifle));
        }
    }
}
