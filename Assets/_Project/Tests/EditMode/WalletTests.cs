using Dustline.Economy;
using NUnit.Framework;

namespace Dustline.Tests
{
    public class WalletTests
    {
        [Test]
        public void Constructor_ClampsNegativeStartValues()
        {
            var wallet = new Wallet(-5, -1);

            Assert.AreEqual(0, wallet.Coins);
            Assert.AreEqual(0, wallet.Crystals);
        }

        [Test]
        public void Add_IncreasesOnlyThatCurrencyAndFiresChanged()
        {
            var wallet = new Wallet(10, 5);
            int changed = 0;
            wallet.Changed += () => changed++;

            wallet.Add(Currency.Coins, 15);

            Assert.AreEqual(25, wallet.Coins);
            Assert.AreEqual(5, wallet.Crystals);
            Assert.AreEqual(1, changed);
        }

        [Test]
        public void Add_ZeroOrNegative_IsIgnored()
        {
            var wallet = new Wallet(10, 5);
            int changed = 0;
            wallet.Changed += () => changed++;

            wallet.Add(Currency.Coins, 0);
            wallet.Add(Currency.Coins, -4);

            Assert.AreEqual(10, wallet.Coins);
            Assert.AreEqual(0, changed);
        }

        [Test]
        public void Add_CapsAtMaxInsteadOfOverflowing()
        {
            var wallet = new Wallet(int.MaxValue - 1, 0);

            wallet.Add(Currency.Coins, 100);

            Assert.AreEqual(int.MaxValue, wallet.Coins);
        }

        [Test]
        public void TrySpend_WithEnough_TakesTheAmount()
        {
            var wallet = new Wallet(100, 0);

            bool spent = wallet.TrySpend(Currency.Coins, 40);

            Assert.IsTrue(spent);
            Assert.AreEqual(60, wallet.Coins);
        }

        [Test]
        public void TrySpend_WithTooLittle_ChangesNothing()
        {
            var wallet = new Wallet(30, 0);
            int changed = 0;
            wallet.Changed += () => changed++;

            bool spent = wallet.TrySpend(Currency.Coins, 31);

            Assert.IsFalse(spent);
            Assert.AreEqual(30, wallet.Coins);
            Assert.AreEqual(0, changed);
        }

        [Test]
        public void TrySpend_ExactBalance_LeavesZero()
        {
            var wallet = new Wallet(30, 0);

            Assert.IsTrue(wallet.TrySpend(Currency.Coins, 30));
            Assert.AreEqual(0, wallet.Coins);
        }

        [Test]
        public void TrySpend_NegativeIsRejected_ZeroAlwaysWorks()
        {
            var wallet = new Wallet(30, 0);

            Assert.IsFalse(wallet.TrySpend(Currency.Coins, -5));
            Assert.IsTrue(wallet.TrySpend(Currency.Crystals, 0));
            Assert.AreEqual(30, wallet.Coins);
        }

        [Test]
        public void CanAfford_ComparesAgainstTheRightCurrency()
        {
            var wallet = new Wallet(50, 3);

            Assert.IsTrue(wallet.CanAfford(Currency.Coins, 50));
            Assert.IsFalse(wallet.CanAfford(Currency.Coins, 51));
            Assert.IsTrue(wallet.CanAfford(Currency.Crystals, 3));
            Assert.IsFalse(wallet.CanAfford(Currency.Crystals, 4));
        }
    }
}
