using Dustline.Economy;
using Dustline.Loot;
using Dustline.Save;
using Dustline.Trading;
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
