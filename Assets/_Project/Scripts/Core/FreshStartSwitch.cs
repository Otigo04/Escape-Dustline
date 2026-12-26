using System.IO;
using UnityEngine;

namespace Dustline.Core
{
    // Test switches on the player. The first: while it is ticked in the Inspector, every Play starts a completely new game
    // (the save is deleted before anything loads). The tick is kept per computer, not in the scene, so it works
    // from either scene and never shows up in git. Editor only, a built game is not affected.
    // The second: "skip the tutorial" keeps the save but marks the tutorial, the arrival story and the guided camp as done,
    // so every Play starts straight in the camp (also with Dustline > Skip Tutorial).
    public class FreshStartSwitch : MonoBehaviour
    {
        public const string Key = "Dustline.FreshStart";
        public const string SkipKey = "Dustline.SkipTutorial";

        static readonly string[] SaveFiles = { "save.json", "save.bak", "save.tmp" };

        // Called when the game state is loaded: skips the tutorial if the switch asks for it. The save is kept.
        public static void SkipTutorialIfAsked(Dustline.Save.GameState state)
        {
#if UNITY_EDITOR
            if (state == null || !UnityEditor.EditorPrefs.GetBool(SkipKey, false))
                return;

            state.FinishTutorial();
            state.MarkArrivalSeen();
            state.MarkSkillTipSeen();
            state.MarkNameAsked();
            state.SetCampStep((int)Dustline.Hub.CampStep.Done);
            state.SetCampTold((int)Dustline.Hub.CampStep.Done + 1);
#endif
        }

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void WipeIfAsked()
        {
            if (!UnityEditor.EditorPrefs.GetBool(Key, false) || GameFolder.Test != null)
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
