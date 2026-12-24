using Dustline.Economy;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // T8: renown, the endless coin sink.
    public class RenownTests
    {
        [Test]
        public void Cost_Grows12PercentPerLevel()
        {
            Assert.AreEqual(1500, Renown.CostFor(0));
            Assert.AreEqual(1680, Renown.CostFor(1));
            Assert.AreEqual((long)System.Math.Round(1500 * System.Math.Pow(1.12, 20)), Renown.CostFor(20));
        }

        [Test]
        public void Donate_TakesCoins_AndLevelsUpWithCarry()
        {
            var wallet = new Wallet(5000, 0);
            var renown = new Renown();
            int ups = 0;
            renown.LevelUp += _ => ups++;

            Assert.AreEqual(0, renown.Donate(wallet, 1000));
            Assert.AreEqual(4000, wallet.Coins);
            Assert.AreEqual(1000, renown.Progress);

            Assert.AreEqual(1, renown.Donate(wallet, 1000));
            Assert.AreEqual(1, renown.Level);
            Assert.AreEqual(500, renown.Progress);
            Assert.AreEqual(1, ups);

            // 1500 + 1680 fit in 3180: two levels at once
            var rich = new Renown();
            Assert.AreEqual(2, rich.Donate(new Wallet(3180, 0), 3180));
            Assert.AreEqual(0, rich.Progress);
            Assert.AreEqual(3180, rich.TotalDonated);
        }

        [Test]
        public void Donate_NeverTakesMoreThanTheWalletHas()
        {
            var wallet = new Wallet(300, 0);
            var renown = new Renown();
            renown.Donate(wallet, 1000);
            Assert.AreEqual(0, wallet.Coins);
            Assert.AreEqual(300, renown.Progress);
            Assert.AreEqual(0, renown.Donate(wallet, 100));
            Assert.AreEqual(0, renown.Donate(new Wallet(100, 0), -5));
        }

        [Test]
        public void SellBonus_SmallAndCapped()
        {
            Assert.AreEqual(0, Renown.SellBonusPermille(0));
            Assert.AreEqual(30, Renown.SellBonusPermille(10));
            Assert.AreEqual(150, Renown.SellBonusPermille(50));
            Assert.AreEqual(150, Renown.SellBonusPermille(200));

            var renown = new Renown();
            renown.Restore(10, 0, 0);
            Assert.AreEqual(1030, renown.ApplySellBonus(1000));
            Assert.AreEqual(10, renown.ApplySellBonus(10));
        }

        [Test]
        public void Rewards_DecorationEveryTenLevels_AndFrames()
        {
            Assert.IsNull(Renown.DecorationFor(9));
            Assert.AreEqual("banner", Renown.DecorationFor(10));
            Assert.AreEqual("campfire", Renown.DecorationFor(20));
            Assert.IsNull(Renown.FrameName(0));
            Assert.AreEqual("Rope", Renown.FrameName(1));
            Assert.AreEqual("Bronze", Renown.FrameName(10));
            Assert.AreEqual("Legend", Renown.FrameName(60));
            Assert.AreEqual(10, Renown.NextFrameLevel(5));
            Assert.AreEqual(0, Renown.NextFrameLevel(50));
        }

        [Test]
        public void GameState_SellsWithBonus_AndSavesRenown()
        {
            ItemDefinition gold = ItemDefinition.CreateRuntime("Gold", ItemCategory.Valuable, Rarity.Rare, 10, id: "gold", sellValue: 1000);
            var state = new GameState(0, 0);
            state.Renown.Restore(10, 200, 50_000);
            state.Storage.Add(gold, 1);
            state.SetRenownIntro(RenownIntroStep.Read);
            Assert.AreEqual(1030, state.SellFromStorage(gold, 1));

            GameState loaded = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(state.ToSaveData())), null);
            Assert.AreEqual(10, loaded.Renown.Level);
            Assert.AreEqual(200, loaded.Renown.Progress);
            Assert.AreEqual(50_000, loaded.Renown.TotalDonated);
            Assert.AreEqual(RenownIntroStep.Read, loaded.RenownIntro);
            Object.DestroyImmediate(gold);
        }

        [Test]
        public void Intro_ComesAtLevelFive_Once()
        {
            var none = new Renown();
            Assert.IsFalse(RenownIntro.Open(4, none));
            Assert.IsFalse(RenownIntro.Mention(RenownIntroStep.Hint, 4, none));
            Assert.IsTrue(RenownIntro.Open(5, none));
            Assert.IsTrue(RenownIntro.Mention(RenownIntroStep.Hint, 5, none));
            // the line is gone, the dot stays until the page was read
            Assert.IsFalse(RenownIntro.Mention(RenownIntroStep.Read, 5, none));
            Assert.IsTrue(RenownIntro.Waiting(RenownIntroStep.Read, 5, none));
            Assert.IsFalse(RenownIntro.Waiting(RenownIntroStep.Over, 5, none));
            Assert.IsFalse(RenownIntro.Explain(RenownIntroStep.Over));
            Assert.AreEqual(RenownIntroStep.Over, RenownIntro.Read(99));
        }

        [Test]
        public void Intro_TakesNothingFromWhoeverGaveBefore()
        {
            var renown = new Renown();
            renown.Restore(0, 100, 100);
            Assert.IsTrue(RenownIntro.Open(1, renown));
            Assert.IsFalse(RenownIntro.Mention(RenownIntroStep.Hint, 9, renown));
            Assert.IsFalse(RenownIntro.Waiting(RenownIntroStep.Hint, 9, renown));
            Assert.IsTrue(RenownIntro.Explain(RenownIntroStep.Hint), "the page still explains itself once");
        }
    }
}
