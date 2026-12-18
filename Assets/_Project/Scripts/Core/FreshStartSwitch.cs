using System.IO;
using UnityEngine;

namespace Dustline.Core
{
    // Test switch on the player: while it is ticked in the Inspector, every Play starts a completely new game
    // (the save is deleted before anything loads). The tick is kept per computer, not in the scene, so it works
    // from either scene and never shows up in git. Editor only, a built game is not affected.
    public class FreshStartSwitch : MonoBehaviour
    {
        public const string Key = "Dustline.FreshStart";

        static readonly string[] SaveFiles = { "save.json", "save.bak", "save.tmp" };

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void WipeIfAsked()
        {
            if (!UnityEditor.EditorPrefs.GetBool(Key, false))
                return;

            foreach (string name in SaveFiles)
            {
                string path = Path.Combine(Application.persistentDataPath, name);
                if (File.Exists(path))
                    File.Delete(path);
            }

            Debug.Log("Fresh start: the save was deleted (untick 'Start fresh' on the Player to keep your progress).");
        }
#endif
    }
}
