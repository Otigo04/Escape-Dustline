using System;
using System.Collections.Generic;
using Dustline.Store;
using UnityEngine;
using UnityEngine.Purchasing;

// keeps this assembly in the build although nothing refers to it (it registers itself)
[assembly: UnityEngine.Scripting.AlwaysLinkAssembly]

namespace Dustline.StoreSdk
{
    // The App Store and Google Play through Unity IAP 5. No rules in here: what is paid out and when is CrystalStore's job.
    // Its own assembly, so the game itself does not depend on the purchasing package.
    public sealed class UnityStore : IStoreProvider
    {
        readonly string storeName;
        readonly Dictionary<string, PendingOrder> open = new Dictionary<string, PendingOrder>();
        List<ProductDefinition> products;
        StoreController store;
        IStoreEvents events;
        bool connecting;

        UnityStore(string storeName) => this.storeName = storeName;

        public bool IsTest => false;

        // The store is named here, never left to the package: its default is a fake store with free purchases on every
        // platform it does not know, and on Android when Resources/BillingMode.json is missing.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            if (Application.platform == RuntimePlatform.IPhonePlayer)
                CrystalShop.UseSdk(() => new UnityStore(AppleAppStore.Name));
            else if (Application.platform == RuntimePlatform.Android)
                CrystalShop.UseSdk(() => new UnityStore(GooglePlay.Name));
        }

        public async void Connect(IReadOnlyList<CrystalPack> packs, IStoreEvents target)
        {
            events = target;
            if (connecting)
                return;
            connecting = true;
            try
            {
                if (store == null)
                {
                    products = new List<ProductDefinition>();
                    foreach (CrystalPack pack in packs)
                        products.Add(new ProductDefinition(pack.Sku, ProductType.Consumable));
                    store = UnityIAPServices.StoreController(storeName);
                    // all of them before Connect: an open purchase of the last session can come at once
                    store.OnStoreConnected += OnConnected;
                    store.OnStoreDisconnected += failure => events.OnUnavailable(failure.Message);
                    store.OnProductsFetched += _ => ReportPrices("no crystal pack is on sale");
                    store.OnProductsFetchFailed += failure => ReportPrices(failure.FailureReason);
                    store.OnPurchasesFetched += _ => { };
                    store.OnPurchasesFetchFailed += failure => Debug.LogWarning("Open purchases could not be read: " + failure.Message);
                    store.OnPurchasePending += OnPurchasePending;
                    store.OnPurchaseConfirmed += OnConfirmed;
                    store.OnPurchaseFailed += OnPurchaseFailed;
                    store.OnPurchaseDeferred += order => events.OnDeferred(SkuOf(order));
                    store.OnAuthAccountChanged += OnConnected;
                }
                await store.Connect();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                events.OnUnavailable(e.Message);
            }
            finally
            {
                connecting = false;
            }
        }

        void OnConnected() => store.FetchProducts(products);

        // One missing product does not take the others off sale, so both answers look at what the store has now.
        void ReportPrices(string problem)
        {
            var prices = new Dictionary<string, string>();
            foreach (Product product in store.GetProducts())
                if (product.availableToPurchase && product.metadata != null)
                    prices[product.definition.id] = product.metadata.localizedPriceString;
            if (prices.Count > 0)
                events.OnReady(prices);
            else
                events.OnUnavailable(problem);
            // purchases that were paid but never confirmed come back through OnPurchasePending
            store.FetchPurchases();
        }

        public void Buy(string sku) => store.PurchaseProduct(sku);

        public void Confirm(string transactionId)
        {
            if (open.TryGetValue(transactionId, out PendingOrder order))
                store.ConfirmPurchase(order);
        }

        void OnPurchasePending(PendingOrder order)
        {
            string id = order.Info.TransactionID;
            if (!string.IsNullOrEmpty(id))
                open[id] = order;
            events.OnPending(new StorePurchase
            {
                Sku = ProductId(order),
                TransactionId = id,
                Receipt = order.Info.Apple?.jwsRepresentation ?? order.Info.Receipt
            });
        }

        void OnConfirmed(Order order)
        {
            if (order is FailedOrder failed)
                // the store delivers it again at the next start, the known id is then only confirmed
                Debug.LogWarning($"Purchase not confirmed yet: {failed.FailureReason} {failed.Details}");
            else if (!string.IsNullOrEmpty(order.Info.TransactionID))
                open.Remove(order.Info.TransactionID);
        }

        void OnPurchaseFailed(FailedOrder order)
        {
            Debug.Log($"Purchase failed: {order.FailureReason} {order.Details}");
            StoreFailure failure = Translate(order.FailureReason);
            events.OnFailed(SkuOf(order), failure);
            // the pack is paid already but was never finished: ask for it
            if (failure == StoreFailure.AlreadyPending)
                store.FetchPurchases();
        }

        static StoreFailure Translate(PurchaseFailureReason reason)
        {
            switch (reason)
            {
                case PurchaseFailureReason.UserCancelled:
                case PurchaseFailureReason.OrderCancelled:
                    return StoreFailure.Cancelled;
                case PurchaseFailureReason.PaymentDeclined:
                    return StoreFailure.Declined;
                case PurchaseFailureReason.ExistingPurchasePending:
                case PurchaseFailureReason.DuplicateTransaction:
                    return StoreFailure.AlreadyPending;
                case PurchaseFailureReason.SignatureInvalid:
                case PurchaseFailureReason.ValidationFailure:
                    return StoreFailure.Invalid;
                case PurchaseFailureReason.PurchasingUnavailable:
                case PurchaseFailureReason.ProductUnavailable:
                case PurchaseFailureReason.StoreNotConnected:
                case PurchaseFailureReason.UserNotAuthenticated:
                case PurchaseFailureReason.NotSupported:
                    return StoreFailure.Unavailable;
                default:
                    return StoreFailure.Unknown;
            }
        }

        // null when the store does not say which product it was
        static string SkuOf(Order order)
        {
            string id = ProductId(order);
            return CrystalPacks.Get(id) != null ? id : null;
        }

        static string ProductId(Order order)
        {
            IReadOnlyList<CartItem> items = order.CartOrdered?.Items();
            return items != null && items.Count > 0 ? items[0].Product?.definition?.id : null;
        }
    }
}
