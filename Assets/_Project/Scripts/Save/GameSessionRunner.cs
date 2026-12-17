using UnityEngine;

namespace Dustline.Save
{
    // Drives the delayed save and flushes when the app is paused or closed (mobile can end the app at any time).
    // Created automatically after the first scene loads.
    public class GameSessionRunner : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (FindAnyObjectByType<GameSessionRunner>() != null)
                return;

            var go = new GameObject("GameSessionRunner") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<GameSessionRunner>();
        }

        void Update() => GameSession.FlushIfDue();

        void OnApplicationPause(bool paused)
        {
            if (paused)
                GameSession.Flush();
        }

        void OnApplicationQuit() => GameSession.Flush();
    }
}
