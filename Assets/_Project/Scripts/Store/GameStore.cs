using System;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Store
{
    // The real-money store of the running game. It connects by itself once the save is loaded, so a purchase that was cut off
    // by a crash is finished without opening the shop.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GameStore
    {
        static Func<IStoreProvider> sdk;
        static OfferStore current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            sdk = null;
            current = null;
        }

        // Dustline.StoreSdk registers the real store here before the first scene, on iOS and Android only.
        public static void UseSdk(Func<IStoreProvider> create) => sdk = create;

        public static OfferStore Current =>
            current ??= new OfferStore(new SaveLedger(), CreateProvider(), null, Application.isEditor || Debug.isDebugBuild);

        // Release build without a registered store: null, every offer is shown as not available.
        static IStoreProvider CreateProvider()
        {
#if UNITY_EDITOR
            return new TestStore();
#elif DEVELOPMENT_BUILD
            return sdk != null ? new RealThenTestStore(sdk()) : new TestStore();
#else
            return sdk?.Invoke();
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void CreateRunner()
        {
            var go = new GameObject("GameStoreRunner") { hideFlags = HideFlags.HideInHierarchy };
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<GameStoreRunner>();
        }
    }

    public class GameStoreRunner : MonoBehaviour
    {
        float next;
        bool connected;

        void Update()
        {
            if (Time.unscaledTime < next || !GameSession.IsLoaded)
                return;
            next = Time.unscaledTime + 1f;
            if (!connected)
            {
                connected = true;
                GameStore.Current.Connect();
            }
            GameStore.Current.Tick(Time.unscaledTimeAsDouble);
        }
    }

    // Books into the save of the running game.
    public sealed class SaveLedger : IPurchaseLedger
    {
        public bool CanSave => GameSession.CanSave;

        public bool Knows(string transactionId, StoreOffer offer) => GameSession.IsLoaded && StoreGoods.Knows(GameSession.Current, transactionId, offer);

        public bool Owns(StoreOffer offer) => GameSession.IsLoaded && GameSession.Current.StoreSave.Owns(offer.Sku);

        public void Book(string transactionId, StoreOffer offer, bool restored) => StoreGoods.Book(GameSession.Current, transactionId, offer, restored);

        public bool Save() => GameSession.SaveNow();
    }
}
