using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Store
{
    public enum StoreState
    {
        // no store in this build
        Off,
        Connecting,
        Ready,
        Unavailable
    }

    public enum BuyResult
    {
        Started,
        Unavailable,
        // another purchase is still open
        Busy,
        AlreadyOwned
    }

    // Selling crystals and bundles for real money. The order that must never change:
    //   store reports a paid purchase -> receipt check -> goods and transaction id into the save, written to disk ->
    //   only then confirm at the store.
    // Closed or crashed in between: the store delivers the purchase again at the next start. If the id is already in the
    // save it is only confirmed, so nobody is paid twice and nobody loses what he paid for. Plain C#, tested without a scene.
    public sealed class OfferStore : IStoreEvents
    {
        // after this long without an answer another purchase may be started; a late answer still counts
        public const double AnswerSeconds = 120;
        public const double RetrySeconds = 5;

        enum Check { Open, Running, Valid }

        sealed class Waiting
        {
            public StorePurchase Purchase;
            public StoreOffer Offer;
            public Check Check;
            // booked in memory, but the file could not be written yet
            public bool Unsaved;
            public double RetryAt;
        }

        readonly IPurchaseLedger ledger;
        readonly IStoreProvider provider;
        readonly IReceiptValidator validator;
        readonly List<Waiting> waiting = new List<Waiting>();
        readonly Dictionary<string, string> prices = new Dictionary<string, string>();
        readonly HashSet<string> deferred = new HashSet<string>();
        readonly Queue<string> notices = new Queue<string>();
        double now;
        double buyingSince;
        double restoringSince;

        public OfferStore(IPurchaseLedger ledger, IStoreProvider provider, IReceiptValidator validator = null, bool allowTestStore = false)
        {
            this.ledger = ledger;
            this.validator = validator ?? new DeviceOnlyValidator();
            // a store without real money must never reach players
            if (provider != null && provider.IsTest && !allowTestStore)
            {
                Debug.LogError("The test store is not allowed in this build. Nothing is sold.");
                provider = null;
            }
            this.provider = provider;
        }

        public StoreState State { get; private set; } = StoreState.Off;
        public bool IsTest => provider != null && provider.IsTest;

        // the offer whose payment is open right now, or null
        public string Buying { get; private set; }

        // paid purchases whose goods are not booked yet (a raid is running, the check has no connection)
        public int WaitingCount
        {
            get
            {
                int n = 0;
                foreach (Waiting w in waiting)
                    if (!ledger.Knows(w.Purchase.TransactionId, w.Offer))
                        n++;
                return n;
            }
        }

        // The state, a price or an open purchase changed.
        public event Action Changed;

        // The price text of the store. Null: this offer cannot be bought now.
        public string Price(StoreOffer offer) =>
            State == StoreState.Ready && prices.TryGetValue(offer.Sku, out string price) ? price : null;

        public bool IsDeferred(StoreOffer offer) => deferred.Contains(offer.Sku);

        // An offer with a limit that cannot be bought again: handed out, or paid and on its way. Only new purchases are
        // refused: what was paid is always handed out, even if a slow answer lets a second payment through.
        public bool Owns(StoreOffer offer) => offer.Limited && (ledger.Owns(offer) || waiting.Exists(w => w.Offer == offer));

        // Restore purchases is running
        public bool Restoring { get; private set; }

        // The next message for the player, or null.
        public string TakeNotice() => notices.Count > 0 ? notices.Dequeue() : null;

        public void Connect()
        {
            if (provider == null || State == StoreState.Connecting || State == StoreState.Ready)
                return;
            State = StoreState.Connecting;
            Changed?.Invoke();
            try
            {
                provider.Connect(StoreOffers.All, this);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                OnUnavailable(e.Message);
            }
        }

        public BuyResult Buy(StoreOffer offer)
        {
            // without a save file the goods could not be kept: do not take money for them
            if (provider == null || offer == null || Price(offer) == null || !ledger.CanSave)
                return BuyResult.Unavailable;
            if (Owns(offer) || (offer.Limited && IsDeferred(offer)))
                return BuyResult.AlreadyOwned;
            if (Buying != null)
                return BuyResult.Busy;

            Buying = offer.Sku;
            buyingSince = now;
            Changed?.Invoke();
            try
            {
                provider.Buy(offer.Sku);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                OnFailed(offer.Sku, StoreFailure.Unknown);
            }
            return BuyResult.Started;
        }

        // For a new phone or a new game: brings the one-time purchases back.
        public void Restore()
        {
            if (State != StoreState.Ready || Restoring)
                return;
            Restoring = true;
            restoringSince = now;
            Changed?.Invoke();
            try
            {
                provider.Restore(ok => EndRestore(ok ? "Restore finished" : "The purchases could not be restored"));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EndRestore("The purchases could not be restored");
            }
        }

        void EndRestore(string notice)
        {
            // answered twice, or after the time was up
            if (!Restoring)
                return;
            Restoring = false;
            notices.Enqueue(notice);
            Changed?.Invoke();
        }

        // Call about once a second: tries again what could not be finished.
        public void Tick(double time)
        {
            now = time;
            if (Buying != null && now - buyingSince >= AnswerSeconds)
            {
                Buying = null;
                Changed?.Invoke();
            }
            if (Restoring && now - restoringSince >= AnswerSeconds)
                EndRestore("The purchases could not be restored");
            Work();
        }

        // ----- answers of the store -----

        void IStoreEvents.OnReady(IReadOnlyDictionary<string, string> offered)
        {
            prices.Clear();
            foreach (KeyValuePair<string, string> offer in offered)
                if (!string.IsNullOrEmpty(offer.Value) && StoreOffers.Get(offer.Key) != null)
                    prices[offer.Key] = offer.Value;
            State = prices.Count > 0 ? StoreState.Ready : StoreState.Unavailable;
            Changed?.Invoke();
        }

        void IStoreEvents.OnUnavailable(string reason) => OnUnavailable(reason);

        void OnUnavailable(string reason)
        {
            Debug.Log("The store is not available: " + reason);
            State = StoreState.Unavailable;
            prices.Clear();
            Buying = null;
            Restoring = false;
            Changed?.Invoke();
        }

        void IStoreEvents.OnPending(StorePurchase purchase)
        {
            if (purchase == null)
                return;
            Answered(purchase.Sku);

            StoreOffer offer = StoreOffers.Get(purchase.Sku);
            // Left open on purpose: an unknown offer may be known to a newer version, and without an id the goods could
            // be paid twice. The store keeps the purchase.
            if (offer == null || string.IsNullOrEmpty(purchase.TransactionId))
            {
                Debug.LogError($"Purchase of '{purchase.Sku}' cannot be booked (transaction '{purchase.TransactionId}').");
                notices.Enqueue("Your purchase could not be booked yet. It stays open at the store");
                Changed?.Invoke();
                return;
            }

            if (!waiting.Exists(w => w.Purchase.TransactionId == purchase.TransactionId))
            {
                waiting.Add(new Waiting { Purchase = purchase, Offer = offer });
                if (!ledger.CanSave && !ledger.Knows(purchase.TransactionId, offer))
                    notices.Enqueue("Purchase received. It arrives when you are back in the camp");
            }
            Work();
            Changed?.Invoke();
        }

        void IStoreEvents.OnFailed(string sku, StoreFailure failure) => OnFailed(sku, failure);

        void OnFailed(string sku, StoreFailure failure)
        {
            // nobody is waiting for the answer to an old purchase
            bool asked = Buying != null && (sku == null || sku == Buying);
            Answered(sku);
            if (asked)
                notices.Enqueue(Describe(failure));
            Changed?.Invoke();
        }

        void IStoreEvents.OnDeferred(string sku)
        {
            Answered(sku);
            if (sku != null)
                deferred.Add(sku);
            notices.Enqueue("Waiting for approval. Your purchase arrives once the payment is approved");
            Changed?.Invoke();
        }

        void Answered(string sku)
        {
            if (sku == null || sku == Buying)
                Buying = null;
        }

        // ----- booking -----

        void Work()
        {
            for (int i = waiting.Count - 1; i >= 0; i--)
                // a check or a save may answer at once and shorten the list
                if (i < waiting.Count)
                    Work(waiting[i]);
        }

        void Work(Waiting w)
        {
            if (now < w.RetryAt)
                return;

            string id = w.Purchase.TransactionId;
            bool booked = ledger.Knows(id, w.Offer);
            if (booked && !w.Unsaved)
            {
                Confirm(w);
                return;
            }

            if (!booked)
            {
                if (w.Check == Check.Open)
                {
                    w.Check = Check.Running;
                    validator.Check(w.Purchase, verdict => OnChecked(w, verdict));
                    return;
                }
                if (w.Check == Check.Running || !ledger.CanSave)
                    return;

                ledger.Book(id, w.Offer, w.Purchase.Restored && w.Offer.OneTime);
                w.Unsaved = true;
            }

            if (!ledger.CanSave || !ledger.Save())
            {
                w.RetryAt = now + RetrySeconds;
                return;
            }

            w.Unsaved = false;
            deferred.Remove(w.Offer.Sku);
            notices.Enqueue(w.Purchase.Restored ? $"{w.Offer.Title} restored" : Thanks(w.Offer));
            Confirm(w);
            Changed?.Invoke();
        }

        void OnChecked(Waiting w, ReceiptVerdict verdict)
        {
            // answered twice
            if (w.Check != Check.Running)
                return;

            switch (verdict)
            {
                case ReceiptVerdict.Valid:
                    w.Check = Check.Valid;
                    Work(w);
                    break;
                case ReceiptVerdict.Later:
                    w.Check = Check.Open;
                    w.RetryAt = now + RetrySeconds;
                    break;
                default:
                    // not confirmed either: if the check was wrong, the store gives the money back or delivers again
                    waiting.Remove(w);
                    notices.Enqueue(Describe(StoreFailure.Invalid));
                    Changed?.Invoke();
                    break;
            }
        }

        void Confirm(Waiting w)
        {
            waiting.Remove(w);
            try
            {
                provider.Confirm(w.Purchase.TransactionId);
            }
            catch (Exception e)
            {
                // the store delivers it again, then the known id is only confirmed
                Debug.LogException(e);
            }
        }

        static string Thanks(StoreOffer offer) => offer is StoreBundle bundle && bundle.Parcels.Length > 0
            ? $"{offer.Title}: thank you! The items are in your mailbox"
            : $"+{offer.Title}. Thank you!";

        public static string Describe(StoreFailure failure)
        {
            switch (failure)
            {
                case StoreFailure.Cancelled: return "Purchase cancelled";
                case StoreFailure.Declined: return "The store declined the payment";
                case StoreFailure.Unavailable: return "The store is not available right now";
                case StoreFailure.AlreadyPending: return "An earlier purchase is still being processed";
                case StoreFailure.AlreadyOwned: return "You have bought this already";
                case StoreFailure.Invalid: return "The purchase could not be verified";
                default: return "The purchase did not go through";
            }
        }
    }
}
