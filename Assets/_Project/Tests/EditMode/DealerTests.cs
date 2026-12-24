using Dustline.Economy;
using Dustline.Loot;
using Dustline.Save;
using Dustline.Trading;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class DealerTests
    {
        ItemDefinition pistol, vest, pack, scrap, watch, bandage, ammo, gadget;
        GameState state;

        [SetUp]
        public void SetUp()
        {
            pistol = ItemDefinition.CreateRuntime("Pistol", ItemCategory.Equipment, Rarity.Common, 1, id: "pistol", sellValue: 40, equipSlot: EquipSlot.Weapon);
            vest = ItemDefinition.CreateRuntime("Vest", ItemCategory.Equipment, Rarity.Common, 1, id: "vest", sellValue: 30, equipSlot: EquipSlot.Body);
            pack = ItemDefinition.CreateRuntime("Pack", ItemCategory.Equipment, Rarity.Common, 1, id: "pack", sellValue: 25, equipSlot: EquipSlot.Backpack);
            scrap = ItemDefinition.CreateRuntime("Scrap", ItemCategory.Material, Rarity.Common, 20, id: "scrap", sellValue: 3);
            watch = ItemDefinition.CreateRuntime("Watch", ItemCategory.Valuable, Rarity.Rare, 1, id: "watch", sellValue: 90);
            bandage = ItemDefinition.CreateRuntime("Bandage", ItemCategory.Consumable, Rarity.Common, 5, id: "bandage", sellValue: 8);
            ammo = ItemDefinition.CreateRuntime("Ammo", ItemCategory.Ammo, Rarity.Common, 60, id: "ammo", sellValue: 1);
            gadget = ItemDefinition.CreateRuntime("Gadget", ItemCategory.Equipment, Rarity.Common, 1, id: "gadget", sellValue: 10);
            state = GameState.CreateNew();
            state.Storage.Add(pistol, 1);
            state.Storage.Add(vest, 1);
            state.Storage.Add(pack, 1);
            state.Storage.Add(scrap, 10);
            state.Storage.Add(watch, 1);
            state.Storage.Add(bandage, 3);
            state.Storage.Add(ammo, 40);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (ItemDefinition item in new[] { pistol, vest, pack, scrap, watch, bandage, ammo, gadget })
                Object.DestroyImmediate(item);
        }

        [Test]
        public void KindOf_SortsGoodsIntoTheTradersKinds()
        {
            Assert.AreEqual(TradeGoods.Weapons, Dealers.KindOf(pistol));
            Assert.AreEqual(TradeGoods.Armor, Dealers.KindOf(vest));
            Assert.AreEqual(TradeGoods.Armor, Dealers.KindOf(pack));
            Assert.AreEqual(TradeGoods.Materials, Dealers.KindOf(scrap));
            Assert.AreEqual(TradeGoods.Valuables, Dealers.KindOf(watch));
            Assert.AreEqual(TradeGoods.Supplies, Dealers.KindOf(bandage));
            Assert.AreEqual(TradeGoods.Supplies, Dealers.KindOf(ammo));
            Assert.AreEqual(TradeGoods.None, Dealers.KindOf(null));
        }

        [Test]
        public void Everything_CanBeSoldToSomeone()
        {
            foreach (ItemDefinition item in new[] { pistol, vest, pack, scrap, watch, bandage, ammo, gadget })
            {
                bool taken = false;
                foreach (Dealer dealer in Dealers.All)
                    taken |= Dealers.Accepts(dealer, item);
                Assert.IsTrue(taken, item.DisplayName);
            }
        }

        [Test]
        public void EachItem_IsTakenByExactlyOneDealer()
        {
            foreach (ItemDefinition item in new[] { pistol, vest, pack, scrap, watch, bandage, ammo, gadget })
            {
                int takers = 0;
                foreach (Dealer dealer in Dealers.All)
                    takers += Dealers.Accepts(dealer, item) ? 1 : 0;
                Assert.AreEqual(1, takers, item.DisplayName);
            }
        }

        [Test]
        public void Sell_PaysTheSellValue_AndTakesItFromStorage()
        {
            int before = state.Wallet.Coins;

            int paid = Dealers.Sell(state, Dealers.For("scrap_dealer"), scrap, 4);

            Assert.AreEqual(12, paid);
            Assert.AreEqual(before + 12, state.Wallet.Coins);
            Assert.AreEqual(6, state.Storage.CountOf(scrap));
        }

        [Test]
        public void Sell_ToTheWrongDealer_PaysNothingAndKeepsTheItem()
        {
            int before = state.Wallet.Coins;

            int paid = Dealers.Sell(state, Dealers.For("weapon_dealer"), vest, 1);

            Assert.AreEqual(0, paid);
            Assert.AreEqual(before, state.Wallet.Coins);
            Assert.AreEqual(1, state.Storage.CountOf(vest));
        }

        [Test]
        public void SellAll_TakesOnlyHisKind_AndValueOfAllMatches()
        {
            Dealer scrapper = Dealers.For("scrap_dealer");
            int expected = 10 * 3 + 90;
            Assert.AreEqual(expected, Dealers.ValueOfAll(state, scrapper));
            int before = state.Wallet.Coins;

            int paid = Dealers.SellAll(state, scrapper);

            Assert.AreEqual(expected, paid);
            Assert.AreEqual(before + expected, state.Wallet.Coins);
            Assert.AreEqual(0, state.Storage.CountOf(scrap));
            Assert.AreEqual(0, state.Storage.CountOf(watch));
            Assert.AreEqual(1, state.Storage.CountOf(pistol));
            Assert.AreEqual(3, state.Storage.CountOf(bandage));
        }

        [Test]
        public void Renown_RaisesEverySalePrice_Once()
        {
            state.Renown.Restore(10, 0, 0);   // +3 %
            Dealer scrapper = Dealers.For("scrap_dealer");
            Assert.AreEqual(92, state.SalePrice(watch, 1), "90 + 3 %");
            Assert.AreEqual(30, state.SalePrice(scrap, 10), "small sums round down to the base price");
            Assert.AreEqual("+3 % Renown", TradeView.SellHint(state, scrap, 1));

            int expected = state.SalePrice(scrap, 10) + state.SalePrice(watch, 1);
            Assert.AreEqual(expected, Dealers.ValueOfAll(state, scrapper));
            int before = state.Wallet.Coins;
            Assert.AreEqual(expected, Dealers.SellAll(state, scrapper));
            Assert.AreEqual(before + expected, state.Wallet.Coins);
        }

        [Test]
        public void WornGear_SellsForLess_BrokenForHalf()
        {
            Assert.AreEqual(1f, Dustline.Profile.GearWear.SellFactor(0f));
            Assert.AreEqual(0.75f, Dustline.Profile.GearWear.SellFactor(0.5f), 1e-5f);
            Assert.AreEqual(0.5f, Dustline.Profile.GearWear.SellFactor(1f), 1e-5f);

            var worn = state.Storage.Entries[0];   // the pistol, 40 c
            Assert.AreSame(pistol, worn.Item);
            worn.Wear = 0.5f;
            Assert.AreEqual(30, state.SalePrice(pistol, 1));
            Assert.AreEqual("worn: -25 %", TradeView.SellHint(state, pistol, 1));
            worn.Wear = 1f;
            Assert.AreEqual(20, state.SalePrice(pistol, 1));

            int before = state.Wallet.Coins;
            Assert.AreEqual(20, Dealers.Sell(state, Dealers.For("weapon_dealer"), pistol, 1));
            Assert.AreEqual(before + 20, state.Wallet.Coins);
        }

        [Test]
        public void NoRenown_NoHint_AndBasePrice()
        {
            Assert.AreEqual(30, state.SalePrice(scrap, 10));
            Assert.IsNull(TradeView.SellHint(state, scrap, 1));
            Assert.AreEqual(30, state.SalePrice(scrap, 100), "never more than owned");
        }

        // ----- Selling out of the backpack and the safe container -----

        [Test]
        public void Sell_FromTheBackpack_TakesOnlyFromThere()
        {
            state.Backpack.Add(scrap, 5);

            Assert.AreEqual(9, Dealers.Sell(state, Dealers.For("scrap_dealer"), scrap, 3, GoodsPlace.Backpack));
            Assert.AreEqual(2, state.Backpack.CountOf(scrap));
            Assert.AreEqual(10, state.Storage.CountOf(scrap));
            Assert.AreEqual(6, Dealers.Sell(state, Dealers.For("scrap_dealer"), scrap, 99, GoodsPlace.Backpack), "never more than lie there");
            Assert.AreEqual(10, state.Storage.CountOf(scrap));
        }

        [Test]
        public void GoodsFor_ListsEveryPlaceOnItsOwn()
        {
            state.Backpack.Add(scrap, 5);
            state.SafeBox.Add(watch, 1);

            var goods = Dealers.GoodsFor(state, Dealers.For("scrap_dealer"));

            Assert.AreEqual(4, goods.Count);
            Assert.AreEqual(10, goods.Find(g => g.Item == scrap && g.Place == GoodsPlace.Storage).Count);
            Assert.AreEqual(5, goods.Find(g => g.Item == scrap && g.Place == GoodsPlace.Backpack).Count);
            Assert.AreEqual(1, goods.Find(g => g.Item == watch && g.Place == GoodsPlace.Safe).Count);
        }

        [Test]
        public void SellAll_SellsLootFromEverywhere_ButKeepsWhatIsPacked()
        {
            state.Backpack.Add(scrap, 5);
            state.SafeBox.Add(watch, 1);
            state.Backpack.Add(ammo, 60);
            state.SafeBox.Add(bandage, 2);
            state.Backpack.Add(pistol, 1);

            foreach (Dealer dealer in Dealers.All)
            {
                int worth = Dealers.ValueOfAll(state, dealer);
                Assert.AreEqual(worth, Dealers.SellAll(state, dealer), dealer.Name);
            }

            Assert.AreEqual(0, state.Backpack.CountOf(scrap));
            Assert.AreEqual(0, state.SafeBox.CountOf(watch));
            Assert.AreEqual(0, state.Storage.CountOf(ammo), "the storage is sold as before");
            Assert.AreEqual(60, state.Backpack.CountOf(ammo), "packed supplies stay");
            Assert.AreEqual(2, state.SafeBox.CountOf(bandage));
            Assert.AreEqual(1, state.Backpack.CountOf(pistol), "a packed spare weapon stays");
        }

        [Test]
        public void QuestItemsAndWornGear_AreNeverForSale()
        {
            var letter = ItemDefinition.CreateRuntime("Letter", ItemCategory.Quest, Rarity.Common, 1, id: "letter", sellValue: 5);
            state.Storage.TakeAll();
            state.Backpack.Add(letter, 1);
            state.Equipment.Set(EquipSlot.Body, vest);

            foreach (Dealer dealer in Dealers.All)
            {
                Assert.AreEqual(0, Dealers.GoodsFor(state, dealer).Count, dealer.Name);
                Assert.AreEqual(0, Dealers.Sell(state, dealer, letter, 1, GoodsPlace.Backpack));
                Assert.AreEqual(0, Dealers.Sell(state, dealer, vest, 1));
            }

            Assert.AreEqual(1, state.Backpack.CountOf(letter));
            Assert.AreSame(vest, state.Equipment.Get(EquipSlot.Body));
            Object.DestroyImmediate(letter);
        }

        [Test]
        public void ForAndIsDealer_KnowTheBuildings()
        {
            Assert.IsTrue(Dealers.IsDealer("trader_post"));
            Assert.IsTrue(Dealers.IsDealer("armor_dealer"));
            Assert.IsFalse(Dealers.IsDealer("storage"));
            Assert.IsNull(Dealers.For("storage"));
        }

        [Test]
        public void Describe_NamesTheKinds()
        {
            Assert.AreEqual("weapons", Dealers.Describe(TradeGoods.Weapons));
            Assert.AreEqual("materials and valuables", Dealers.Describe(TradeGoods.Materials | TradeGoods.Valuables));
        }
    }
}
