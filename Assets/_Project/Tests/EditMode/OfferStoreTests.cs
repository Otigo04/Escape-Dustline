using System;
using System.Collections.Generic;
using Dustline.Store;
using NUnit.Framework;

namespace Dustline.Tests
{
    // The rules of buying for real money, with a scripted store and a plain ledger instead of the save. "Restart" always
    // means: a new OfferStore, the same shop account, and of the ledger only what was written to disk.
    public class OfferStoreTests
    {
        // Like the real stores: keeps a paid purchase open and delivers it again until it is confirmed.
        sealed class ScriptedStore : IStoreProvider
        {
            public bool Online = true;
            public bool Test;
            public bool RestoreWorks = true;
            public readonly List<StorePurchase> Open = new List<StorePurchase>();
            public readonly List<StorePurchase> Finished = new List<StorePurchase>();
            public readonly List<string> Asked = new List<string>();
            public readonly List<string> Confirmed = new List<string>();
            public Action<string> OnConfirm;
            public IStoreEvents Events;
            int next = 1;

            public bool IsTest => Test;

            public void Connect(IReadOnlyList<StoreOffer> offers, IStoreEvents events)
            {
                Events = events;
                if (!Online)
                {
                    events.OnUnavailable("offline");
                    return;
                }
                var prices = new Dictionary<string, string>();
                foreach (StoreOffer offer in offers)
                    prices[offer.Sku] = offer.FallbackPrice + " X";
                events.OnReady(prices);
                foreach (StorePurchase p in Open.ToArray())
                    events.OnPending(p);
            }

            public void Buy(string sku) => Asked.Add(sku);

            public string Pay(string sku)
            {
                var p = new StorePurchase { Sku = sku, TransactionId = "t" + next++ };
                Open.Add(p);
                Events.OnPending(p);
                return p.TransactionId;
            }

            public void Confirm(string id)
            {
                OnConfirm?.Invoke(id);
                Confirmed.Add(id);
                Finished.AddRange(Open.FindAll(p => p.TransactionId == id));
                Open.RemoveAll(p => p.TransactionId == id);
            }

            public void Restore(Action<bool> done)
            {
                if (RestoreWorks)
                    foreach (StorePurchase p in Finished.ToArray())
                        if (StoreOffers.Get(p.Sku).OneTime)
                            Events.OnPending(new StorePurchase { Sku = p.Sku, TransactionId = p.TransactionId + "-again", Restored = true });
                done(RestoreWorks);
            }
        }

        sealed class FakeLedger : IPurchaseLedger
        {
            public bool CanSave { get; set; } = true;
            public bool DiskWorks = true;
            public int Crystals;
            public List<(string id, string sku, bool restored)> Booked = new List<(string, string, bool)>();
            public int SavedCrystals;
            public List<(string id, string sku, bool restored)> SavedBooked = new List<(string, string, bool)>();

            public bool Knows(string id, StoreOffer offer) => Booked.Exists(b => b.id == id || (offer.OneTime && b.sku == offer.Sku));

            public bool Owns(StoreOffer offer) => Booked.Exists(b => b.sku == offer.Sku);

            public void Book(string id, StoreOffer offer, bool restored)
            {
                Booked.Add((id, offer.Sku, restored));
                if (!restored)
                    Crystals += offer.CrystalTotal;
            }

            public bool Save()
            {
                if (!DiskWorks)
                    return false;
                SavedCrystals = Crystals;
                SavedBooked = new List<(string, string, bool)>(Booked);
                return true;
            }

            public FakeLedger Restarted() => new FakeLedger
            {
                Crystals = SavedCrystals, SavedCrystals = SavedCrystals,
                Booked = new List<(string, string, bool)>(SavedBooked), SavedBooked = new List<(string, string, bool)>(SavedBooked)
            };
        }

        sealed class ScriptedValidator : IReceiptValidator
        {
            public ReceiptVerdict Verdict;
            public int Asked;

            public void Check(StorePurchase purchase, Action<ReceiptVerdict> done)
            {
                Asked++;
                done(Verdict);
            }
        }

        static readonly CrystalPack Small = CrystalPacks.All[0];
        static readonly CrystalPack Second = CrystalPacks.All[1];
        static StoreBundle Founder => StoreBundles.Founder;

        static OfferStore Connected(FakeLedger ledger, ScriptedStore shop, IReceiptValidator validator = null)
        {
            var store = new OfferStore(ledger, shop, validator);
            store.Connect();
            return store;
        }

        static List<string> Notices(OfferStore store)
        {
            var all = new List<string>();
            for (string n = store.TakeNotice(); n != null; n = store.TakeNotice())
                all.Add(n);
            return all;
        }

        // ----- what is on sale -----

        [Test]
        public void Ladder_IsTheAgreedOne_AndBiggerPacksAreNeverWorse()
        {
            var expected = new (int amount, int bonus, decimal price)[]
                { (500, 0, 4.99m), (1000, 100, 9.99m), (2000, 300, 19.99m), (5000, 1000, 49.99m), (10000, 2500, 99.99m) };
            Assert.AreEqual(expected.Length, CrystalPacks.All.Length);
            decimal before = 0m;
            for (int i = 0; i < expected.Length; i++)
            {
                CrystalPack p = CrystalPacks.All[i];
                Assert.AreEqual(expected[i], (p.Amount, p.Bonus, p.FallbackPrice));
                Assert.AreEqual("com.otigo.dustline.crystals_" + p.Amount, p.Sku);
                Assert.Greater(p.CrystalTotal / p.FallbackPrice, before);
                before = p.CrystalTotal / p.FallbackPrice;
            }
        }

        [Test]
        public void Offers_HaveTheirOwnIds()
        {
            var seen = new HashSet<string>();
            foreach (StoreOffer offer in StoreOffers.All)
            {
                Assert.IsTrue(seen.Add(offer.Sku), offer.Sku);
                Assert.AreSame(offer, StoreOffers.Get(offer.Sku));
                StringAssert.IsMatch("^[a-z0-9_.]+$", offer.Sku);
                Assert.Greater(offer.FallbackPrice, 0m);
            }
            Assert.AreEqual(CrystalPacks.All.Length + StoreBundles.All.Length, seen.Count);
            Assert.IsNull(StoreOffers.Get("com.otigo.dustline.nothing"));
        }

        // ----- paid once -----

        [Test]
        public void Purchase_IsWrittenToDisk_BeforeItIsConfirmed()
        {
            var ledger = new FakeLedger();
            var shop = new ScriptedStore();
            int onDisk = -1;
            shop.OnConfirm = _ => onDisk = ledger.SavedCrystals;
            OfferStore store = Connected(ledger, shop);

            Assert.AreEqual(BuyResult.Started, store.Buy(Second));
            Assert.AreEqual(0, ledger.Crystals, "nothing before the store says it is paid");
            shop.Pay(Second.Sku);

            Assert.AreEqual(1100, onDisk);
            Assert.AreEqual(0, shop.Open.Count);
            Assert.IsNull(store.Buying);
        }

        [Test]
        public void SameTransaction_PaysOnce_AnotherPaysAgain()
        {
            var ledger = new FakeLedger();
            var shop = new ScriptedStore();
            Connected(ledger, shop);
            string id = shop.Pay(Small.Sku);
            shop.Events.OnPending(new StorePurchase { Sku = Small.Sku, TransactionId = id });
            Assert.AreEqual(500, ledger.Crystals);
            shop.Pay(Small.Sku);
            Assert.AreEqual(1000, ledger.Crystals);
        }

        [Test]
        public void ClosedBeforeBooking_IsPaidAtTheNextStart()
        {
            var ledger = new FakeLedger { CanSave = false };
            var shop = new ScriptedStore();
            Connected(ledger, shop);
            shop.Pay(Small.Sku);
            Assert.AreEqual(1, shop.Open.Count);

            FakeLedger after = ledger.Restarted();
            Connected(after, shop);
            Assert.AreEqual(500, after.SavedCrystals);
            Assert.AreEqual(0, shop.Open.Count);
        }

        [Test]
        public void CrashBetweenSaveAndConfirm_DoesNotPayTwice()
        {
            var ledger = new FakeLedger();
            var shop = new ScriptedStore { OnConfirm = _ => throw new InvalidOperationException("crash") };
            Connected(ledger, shop);
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Exception, new System.Text.RegularExpressions.Regex("crash"));
            shop.Pay(Small.Sku);
            Assert.AreEqual(500, ledger.SavedCrystals);
            Assert.AreEqual(1, shop.Open.Count);

            shop.OnConfirm = null;
            FakeLedger after = ledger.Restarted();
            Connected(after, shop);
            Assert.AreEqual(500, after.Crystals);
            Assert.AreEqual(0, shop.Open.Count);
        }

        [Test]
        public void FailedWrite_IsTriedAgain_AndNotConfirmedBefore()
        {
            var ledger = new FakeLedger { DiskWorks = false };
            var shop = new ScriptedStore();
            OfferStore store = Connected(ledger, shop);
            shop.Pay(Small.Sku);
            store.Tick(OfferStore.RetrySeconds);
            Assert.AreEqual(0, shop.Confirmed.Count);

            ledger.DiskWorks = true;
            store.Tick(OfferStore.RetrySeconds * 3);
            Assert.AreEqual(1, shop.Confirmed.Count);
            Assert.AreEqual(500, ledger.SavedCrystals);
        }

        [Test]
        public void DuringARaid_ThePurchaseWaits()
        {
            var ledger = new FakeLedger { CanSave = false };
            var shop = new ScriptedStore();
            OfferStore store = Connected(ledger, shop);
            Assert.AreEqual(BuyResult.Unavailable, store.Buy(Small));
            shop.Pay(Small.Sku);
            Assert.AreEqual(0, ledger.Crystals);
            Assert.AreEqual(1, store.WaitingCount);

            ledger.CanSave = true;
            store.Tick(1);
            Assert.AreEqual(500, ledger.SavedCrystals);
            Assert.AreEqual(0, store.WaitingCount);
        }

        [Test]
        public void UnknownOffer_OrMissingId_StaysOpenAtTheStore()
        {
            var ledger = new FakeLedger();
            var shop = new ScriptedStore();
            Connected(ledger, shop);
            var error = new System.Text.RegularExpressions.Regex("cannot be booked");
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Error, error);
            shop.Pay("com.otigo.dustline.of_a_newer_version");
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Error, error);
            shop.Events.OnPending(new StorePurchase { Sku = Small.Sku, TransactionId = "" });
            Assert.AreEqual(0, ledger.Booked.Count);
            Assert.AreEqual(0, shop.Confirmed.Count);
        }

        // ----- not paid -----

        [TestCase(StoreFailure.Cancelled)]
        [TestCase(StoreFailure.Declined)]
        [TestCase(StoreFailure.Unknown)]
        public void FailedPurchase_GivesNothing_AndFreesTheShop(StoreFailure failure)
        {
            var ledger = new FakeLedger();
            var shop = new ScriptedStore();
            OfferStore store = Connected(ledger, shop);
            store.Buy(Small);
            shop.Events.OnFailed(Small.Sku, failure);
            Assert.AreEqual(0, ledger.Booked.Count);
            Assert.IsNull(store.Buying);
            CollectionAssert.Contains(Notices(store), OfferStore.Describe(failure));
            Assert.AreEqual(BuyResult.Started, store.Buy(Small));
        }

        [Test]
        public void Deferred_GivesNothing_UntilItIsApproved()
        {
            var ledger = new FakeLedger();
            var shop = new ScriptedStore();
            OfferStore store = Connected(ledger, shop);
            store.Buy(Small);
            shop.Events.OnDeferred(Small.Sku);
            Assert.AreEqual(0, ledger.Crystals);
            Assert.IsTrue(store.IsDeferred(Small));
            shop.Pay(Small.Sku);
            Assert.AreEqual(500, ledger.Crystals);
            Assert.IsFalse(store.IsDeferred(Small));
        }

        [Test]
        public void OnlyOnePurchaseAtATime_ButNoAnswerDoesNotBlockForever()
        {
            var shop = new ScriptedStore();
            OfferStore store = Connected(new FakeLedger(), shop);
            Assert.AreEqual(BuyResult.Started, store.Buy(Small));
            Assert.AreEqual(BuyResult.Busy, store.Buy(Second));
            store.Tick(OfferStore.AnswerSeconds + 1);
            Assert.AreEqual(BuyResult.Started, store.Buy(Second));
            Assert.AreEqual(2, shop.Asked.Count);
        }

        // ----- no store -----

        [Test]
        public void Offline_ShowsNoPrice_AndCanConnectLater()
        {
            var shop = new ScriptedStore { Online = false };
            OfferStore store = Connected(new FakeLedger(), shop);
            Assert.AreEqual(StoreState.Unavailable, store.State);
            Assert.IsNull(store.Price(Small));
            Assert.AreEqual(BuyResult.Unavailable, store.Buy(Small));
            shop.Online = true;
            store.Connect();
            Assert.IsNotNull(store.Price(Small));
        }

        [Test]
        public void BuildWithoutAStore_SellsAndGivesNothing()
        {
            var ledger = new FakeLedger();
            var store = new OfferStore(ledger, null);
            store.Connect();
            store.Restore();
            store.Tick(10);
            foreach (StoreOffer offer in StoreOffers.All)
            {
                Assert.IsNull(store.Price(offer));
                Assert.AreEqual(BuyResult.Unavailable, store.Buy(offer));
            }
            Assert.AreEqual(StoreState.Off, store.State);
            Assert.AreEqual(0, ledger.Booked.Count);
        }

        [Test]
        public void TestStore_IsRefused_UnlessAllowed()
        {
            var shop = new ScriptedStore { Test = true };
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Error, new System.Text.RegularExpressions.Regex("not allowed in this build"));
            var release = new OfferStore(new FakeLedger(), shop);
            release.Connect();
            Assert.IsNull(shop.Events);
            Assert.AreEqual(BuyResult.Unavailable, release.Buy(Founder));

            var development = new OfferStore(new FakeLedger(), shop, null, true);
            development.Connect();
            Assert.AreEqual(BuyResult.Started, development.Buy(Founder));
        }

        // ----- receipt check -----

        [Test]
        public void ReceiptCheck_DecidesBeforeAnythingIsBooked()
        {
            var ledger = new FakeLedger();
            var shop = new ScriptedStore();
            var check = new ScriptedValidator { Verdict = ReceiptVerdict.Later };
            OfferStore store = Connected(ledger, shop, check);
            shop.Pay(Small.Sku);
            Assert.AreEqual(0, ledger.Crystals);
            check.Verdict = ReceiptVerdict.Valid;
            store.Tick(OfferStore.RetrySeconds + 1);
            Assert.AreEqual(500, ledger.Crystals);
            Assert.AreEqual(2, check.Asked);

            check.Verdict = ReceiptVerdict.Invalid;
            shop.Pay(Small.Sku);
            store.Tick(100);
            Assert.AreEqual(500, ledger.Crystals);
            Assert.AreEqual(1, shop.Open.Count);
        }

        // ----- the one-time bundle -----

        [Test]
        public void Founder_CanBeBoughtOnce()
        {
            var ledger = new FakeLedger();
            var shop = new ScriptedStore();
            OfferStore store = Connected(ledger, shop);
            Assert.IsFalse(store.Owns(Founder));
            store.Buy(Founder);
            shop.Pay(Founder.Sku);
            Assert.IsTrue(store.Owns(Founder));
            Assert.AreEqual(BuyResult.AlreadyOwned, store.Buy(Founder));

            store.Restore();
            Assert.AreEqual(1, ledger.Booked.Count, "restoring what is there changes nothing");
            Assert.IsFalse(store.Owns(Small));
        }

        [Test]
        public void Starter_IsSoldOncePerSave_ButEveryPaymentIsHandedOut()
        {
            StoreBundle starter = Array.Find(StoreBundles.All, b => b.OncePerSave);
            Assert.IsFalse(starter.OneTime, "an ordinary consumable for the stores");
            var ledger = new FakeLedger();
            var shop = new ScriptedStore();
            OfferStore store = Connected(ledger, shop);

            store.Buy(starter);
            shop.Events.OnDeferred(starter.Sku);
            Assert.AreEqual(BuyResult.AlreadyOwned, store.Buy(starter), "waiting for approval");
            shop.Pay(starter.Sku);
            Assert.AreEqual(BuyResult.AlreadyOwned, store.Buy(starter));

            // a second payment that slipped through is paid money
            shop.Pay(starter.Sku);
            Assert.AreEqual(2, ledger.SavedBooked.Count);

            // a new save: nothing comes back, but it is for sale again
            var fresh = new FakeLedger();
            store = Connected(fresh, shop);
            store.Restore();
            Assert.AreEqual(0, fresh.Booked.Count);
            Assert.AreEqual(BuyResult.Started, store.Buy(starter));
        }

        [Test]
        public void Starter_PaidButNotBookedYet_CannotBeBoughtAgain()
        {
            StoreBundle starter = Array.Find(StoreBundles.All, b => b.OncePerSave);
            var ledger = new FakeLedger { DiskWorks = false };
            var shop = new ScriptedStore();
            OfferStore store = Connected(ledger, shop);
            shop.Pay(starter.Sku);
            Assert.AreEqual(BuyResult.AlreadyOwned, store.Buy(starter));
        }

        [Test]
        public void Founder_IsRestored_OnANewSave()
        {
            var shop = new ScriptedStore();
            Connected(new FakeLedger(), shop);
            shop.Pay(Founder.Sku);
            shop.Pay(Small.Sku);

            var fresh = new FakeLedger();
            OfferStore store = Connected(fresh, shop);
            store.Restore();
            store.Restore();
            Assert.AreEqual(1, fresh.SavedBooked.Count);
            Assert.IsTrue(fresh.SavedBooked[0].restored);
            Assert.AreEqual(0, fresh.Crystals, "crystals are handed out once");
            Assert.IsFalse(store.Restoring);
        }

        [Test]
        public void FailedRestore_SaysSo()
        {
            var shop = new ScriptedStore { RestoreWorks = false };
            OfferStore store = Connected(new FakeLedger(), shop);
            store.Restore();
            Assert.IsFalse(store.Restoring);
            CollectionAssert.Contains(Notices(store), "The purchases could not be restored");
        }
    }
}
