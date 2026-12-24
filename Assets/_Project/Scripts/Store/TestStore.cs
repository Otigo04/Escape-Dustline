#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Dustline.Store
{
    // A store without money, for the editor and development builds. Not compiled into release builds, and CrystalStore
    // refuses it there as well. The shop asks which answer the store should give (Next).
    public sealed class TestStore : IStoreProvider
    {
        public enum Answer { Pay, Cancel, Decline, Defer }

        public static Answer Next = Answer.Pay;

        IStoreEvents events;

        public bool IsTest => true;

        public void Connect(IReadOnlyList<CrystalPack> packs, IStoreEvents target)
        {
            events = target;
            var prices = new Dictionary<string, string>();
            foreach (CrystalPack pack in packs)
                prices[pack.Sku] = pack.FallbackPrice.ToString("0.00", CultureInfo.InvariantCulture) + " EUR";
            events.OnReady(prices);
        }

        public void Buy(string sku)
        {
            Answer answer = Next;
            Next = Answer.Pay;
            switch (answer)
            {
                case Answer.Cancel: events.OnFailed(sku, StoreFailure.Cancelled); break;
                case Answer.Decline: events.OnFailed(sku, StoreFailure.Declined); break;
                case Answer.Defer: events.OnDeferred(sku); break;
                default: events.OnPending(new StorePurchase { Sku = sku, TransactionId = "test-" + Guid.NewGuid().ToString("N") }); break;
            }
        }

        public void Confirm(string transactionId) { }
    }

    // Development builds on a phone: the real store first (sandbox accounts), the test store when it has nothing to sell.
    public sealed class RealThenTestStore : IStoreProvider, IStoreEvents
    {
        readonly IStoreProvider real;
        readonly TestStore test = new TestStore();
        IReadOnlyList<CrystalPack> packs;
        IStoreEvents events;
        bool useTest;

        public RealThenTestStore(IStoreProvider real) => this.real = real;

        public bool IsTest => useTest || real.IsTest;

        public void Connect(IReadOnlyList<CrystalPack> all, IStoreEvents target)
        {
            packs = all;
            events = target;
            useTest = false;
            real.Connect(all, this);
        }

        public void Buy(string sku)
        {
            if (useTest)
                test.Buy(sku);
            else
                real.Buy(sku);
        }

        public void Confirm(string transactionId)
        {
            if (transactionId.StartsWith("test-", StringComparison.Ordinal))
                test.Confirm(transactionId);
            else
                real.Confirm(transactionId);
        }

        void IStoreEvents.OnReady(IReadOnlyDictionary<string, string> prices)
        {
            useTest = false;
            events.OnReady(prices);
        }

        void IStoreEvents.OnUnavailable(string reason)
        {
            useTest = true;
            test.Connect(packs, events);
        }

        void IStoreEvents.OnPending(StorePurchase purchase) => events.OnPending(purchase);
        void IStoreEvents.OnFailed(string sku, StoreFailure failure) => events.OnFailed(sku, failure);
        void IStoreEvents.OnDeferred(string sku) => events.OnDeferred(sku);
    }
}
#endif
