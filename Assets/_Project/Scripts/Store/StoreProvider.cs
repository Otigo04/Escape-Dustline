using System;
using System.Collections.Generic;

namespace Dustline.Store
{
    public enum StoreFailure
    {
        // the player closed the payment sheet
        Cancelled,
        Declined,
        Unavailable,
        // an older purchase of the same offer is not finished yet
        AlreadyPending,
        // an offer with a limit that was bought before
        AlreadyOwned,
        // the receipt check said no
        Invalid,
        Unknown
    }

    // A paid purchase that the store wants to have confirmed.
    public sealed class StorePurchase
    {
        public string Sku;
        public string TransactionId;
        // for the receipt check: the store's receipt, or the signed transaction (JWS) of Apple
        public string Receipt;
        // bought and finished earlier, reported again by the store (reinstalled, new phone)
        public bool Restored;
    }

    // One store. OfferStore holds the rules, the provider only talks to the store: Google Play and the App Store
    // (Dustline.StoreSdk), the test store of the editor, or a scripted one in the tests.
    public interface IStoreProvider
    {
        // true: no real money flows. Refused outside the editor and development builds.
        bool IsTest { get; }

        // Connects and asks for prices. May be called again after OnUnavailable.
        void Connect(IReadOnlyList<StoreOffer> offers, IStoreEvents events);
        void Buy(string sku);
        // Finishes a purchase at the store. Only called when the goods are in the save file.
        void Confirm(string transactionId);
        // Asks for the one-time purchases of this store account; they come through OnPending. done(false): it did not work.
        void Restore(Action<bool> done);
    }

    // What a provider reports, always on the main thread.
    public interface IStoreEvents
    {
        // the localized price text of every offer that can be bought
        void OnReady(IReadOnlyDictionary<string, string> prices);
        void OnUnavailable(string reason);
        // paid; also comes on its own after a restart, or when a deferred purchase was approved
        void OnPending(StorePurchase purchase);
        // sku may be null when the store does not say
        void OnFailed(string sku, StoreFailure failure);
        // waits for somebody else (Ask to Buy, cash payment): nothing is paid yet
        void OnDeferred(string sku);
    }

    public enum ReceiptVerdict
    {
        Valid,
        // forged: no goods
        Invalid,
        // could not be checked now (no connection): ask again later
        Later
    }

    // The hook for checking receipts. A real check needs a server that asks Apple and Google.
    public interface IReceiptValidator
    {
        // must answer exactly once, on the main thread, now or later
        void Check(StorePurchase purchase, Action<ReceiptVerdict> done);
    }

    // Without a server: takes what the store SDK of the device reports. A manipulated device can fool this.
    public sealed class DeviceOnlyValidator : IReceiptValidator
    {
        public void Check(StorePurchase purchase, Action<ReceiptVerdict> done) => done(ReceiptVerdict.Valid);
    }

    // Where bought goods go. The game passes the save, tests a plain fake.
    public interface IPurchaseLedger
    {
        // false while nothing may be written: during a raid, or in a session without a save file
        bool CanSave { get; }
        // this transaction was handed out, or a one-time offer is owned already
        bool Knows(string transactionId, StoreOffer offer);
        // this offer was handed out before, whatever the transaction
        bool Owns(StoreOffer offer);
        // hands out the goods and remembers the transaction
        void Book(string transactionId, StoreOffer offer, bool restored);
        // writes the save file now; false if that failed
        bool Save();
    }
}
