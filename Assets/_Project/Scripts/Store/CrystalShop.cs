using System;
using Dustline.Economy;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Store
{
    // The crystal store of the running game. It connects by itself once the save is loaded, so a purchase that was cut off
    // by a crash is finished without opening the shop.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CrystalShop
    {
        static Func<IStoreProvider> sdk;
        static CrystalStore current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            sdk = null;
            current = null;
        }

        // Dustline.StoreSdk registers the real store here before the first scene, on iOS and Android only.
        public static void UseSdk(Func<IStoreProvider> create) => sdk = create;

        public static CrystalStore Current =>
            current ??= new CrystalStore(new SaveLedger(), CreateProvider(), null, Application.isEditor || Debug.isDebugBuild);

        // Release build without a registered store: null, the packs are shown as not available.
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
            var go = new GameObject("CrystalShopRunner") { hideFlags = HideFlags.HideInHierarchy };
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<CrystalShopRunner>();
        }
    }

    public class CrystalShopRunner : MonoBehaviour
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
                CrystalShop.Current.Connect();
            }
            CrystalShop.Current.Tick(Time.unscaledTimeAsDouble);
        }
    }

    // Books into the save of the running game.
    public sealed class SaveLedger : ICrystalLedger
    {
        public bool CanSave => GameSession.CanSave;

        public bool Knows(string transactionId) => GameSession.IsLoaded && GameSession.Current.StoreSave.Knows(transactionId);

        public void Book(string transactionId, CrystalPack pack) => GameSession.Current.BookPurchase(transactionId, pack);

        public bool Save() => GameSession.SaveNow();
    }
}
