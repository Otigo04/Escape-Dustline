using Dustline.Economy;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Core
{
    // Provisional cheat mode for testing: a "Cheat Mode" object appears in the Hierarchy in the editor and in development
    // builds. Select it in Play Mode and use the buttons in the Inspector. Not in release builds.
    public class CheatMode : MonoBehaviour
    {
        public int amount = 1000;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (!Application.isEditor && !Debug.isDebugBuild)
                return;

            if (FindAnyObjectByType<CheatMode>() != null)
                return;

            var go = new GameObject("Cheat Mode");
            go.AddComponent<CheatMode>();
            DontDestroyOnLoad(go);
        }

        public void GiveGems() => Give(Currency.Crystals);
        public void GiveCoins() => Give(Currency.Coins);

        void Give(Currency currency)
        {
            GameState state = GameSession.Current;
            if (state == null)
            {
                Debug.LogWarning("Cheat Mode: no game state yet.");
                return;
            }

            state.Wallet.Add(currency, Mathf.Max(1, amount));
            Debug.Log($"Cheat Mode: +{amount} {currency}. Now {state.Wallet.Coins} coins, {state.Wallet.Crystals} crystals.");
        }
    }
}
