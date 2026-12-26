using System.Collections.Generic;
using System.IO;
using Dustline.Loot;
using Dustline.Save;
using Dustline.Trading;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The goods the owner of the server puts on the shelves (trade_get).
    public class TraderShelvesTests
    {
        readonly List<Object> created = new List<Object>();
        ItemDefinition candle, scrap;
        ItemCatalog items;
        TraderStock stock;
        string folder;

        [SetUp]
        public void SetUp()
        {
            candle = ItemDefinition.CreateRuntime("Candle Stub", ItemCategory.Barter, Rarity.Common, 10, "candle");
            scrap = ItemDefinition.CreateRuntime("Scrap", ItemCategory.Material, Rarity.Common, 20, "scrap", buyPrice: 5);
            items = ItemCatalog.CreateRuntime(candle, scrap);
            stock = TraderStock.CreateRuntime("Dealer", scrap);
            created.AddRange(new Object[] { candle, scrap, items, stock });
            folder = Path.Combine(Path.GetTempPath(), "dustline-trade-" + System.Guid.NewGuid());
            Directory.CreateDirectory(folder);
            TraderShelves.Forget();
            TraderShelves.Open(folder, items);
        }

        [TearDown]
        public void TearDown()
        {
            TraderShelves.Forget();
            Directory.Delete(folder, true);
            foreach (Object o in created)
                Object.DestroyImmediate(o);
            created.Clear();
        }

        // as the server writes it
        static TraderShelves.Answer Said(string deals, bool own = true, int rev = 3, long restock = 0) => JsonUtility.FromJson<TraderShelves.Answer>(
            $"{{\"rev\":{rev},\"traders\":[{{\"id\":\"trader\",\"own\":{(own ? "true" : "false")},\"deals\":[{deals}],\"restock\":{restock}}}]}}");

        const string Candle = "{\"item\":\"candle\",\"count\":1,\"coins\":21,\"level\":1,\"limit\":8,\"pay\":[]}";

        [Test]
        public void WithoutAWord_TheTraderSellsWhatTheGameHas()
        {
            Assert.AreSame(scrap, stock.Offers()[0].Item);
            TraderShelves.Take(Said("", own: false));
            Assert.AreSame(scrap, stock.Offers()[0].Item);
        }

        [Test]
        public void AnOwnList_ReplacesEverything_AlsoAnEmptyOne()
        {
            TraderShelves.Take(Said(Candle));
            TradeOffer offer = stock.Offers()[0];
            Assert.AreEqual(1, stock.Offers().Count);
            Assert.AreSame(candle, offer.Item);
            Assert.AreEqual(21, offer.Coins);
            Assert.AreEqual(8, TraderRestock.LimitOf(offer, 1));
            Assert.AreEqual(10, TraderRestock.LimitOf(offer, 2));
            TraderShelves.Take(Said(""));
            Assert.AreEqual(0, stock.Offers().Count);
        }

        [Test]
        public void AnUnknownItem_TakesTheWholeDealAway()
        {
            TraderShelves.Take(Said(Candle + ",{\"item\":\"later\",\"count\":1,\"coins\":5,\"level\":1}," +
                "{\"item\":\"scrap\",\"count\":1,\"coins\":0,\"level\":1,\"pay\":[{\"item\":\"candle\",\"count\":2},{\"item\":\"later\",\"count\":1}]}," +
                "{\"item\":\"scrap\",\"count\":1,\"coins\":0,\"level\":1}"));
            Assert.AreEqual(1, stock.Offers().Count);
        }

        [Test]
        public void TheLastAnswer_StaysOnTheDevice()
        {
            TraderShelves.Take(Said(Candle));
            TraderShelves.Forget();
            Assert.AreEqual(0, TraderShelves.Rev);
            TraderShelves.Open(folder, items);
            Assert.AreEqual(3, TraderShelves.Rev);
            Assert.AreSame(candle, stock.Offers()[0].Item);

            File.WriteAllText(Path.Combine(folder, TraderShelves.FileName), "{ broken");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Trade"));
            TraderShelves.Open(folder, items);
            Assert.AreSame(scrap, stock.Offers()[0].Item);
        }

        [Test]
        public void ARestockForEverybody_FillsTheShelfOnce()
        {
            GameState state = GameState.CreateNew();
            state.Wallet.Add(Economy.Currency.Coins, 1000);
            TraderShelves.Take(Said(Candle));
            TradeOffer offer = stock.Offers()[0];
            Assert.AreEqual(TradeResult.Ok, TradeService.BuyOffer(state, offer, 8));
            Assert.AreEqual(0, TraderRestock.Left(state, offer, 1));
            TraderShelves.Take(Said(Candle, rev: 4, restock: 1000));
            Assert.AreEqual(8, TraderRestock.Left(state, offer, 1));
            Assert.AreEqual(TradeResult.Ok, TradeService.BuyOffer(state, offer, 2));
            Assert.AreEqual(6, TraderRestock.Left(state, offer, 1));
        }

        [Test]
        public void AChangedPrice_IsAnotherOffer()
        {
            TraderShelves.Take(Said(Candle));
            TradeOffer before = stock.Offers()[0];
            Assert.IsTrue(stock.Offers()[0].Same(before));
            TraderShelves.Take(Said(Candle.Replace("21", "40")));
            Assert.IsFalse(stock.Offers()[0].Same(before));
        }
    }
}
