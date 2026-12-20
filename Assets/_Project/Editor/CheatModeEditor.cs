using Dustline.Core;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // The buttons of the provisional cheat mode (Play Mode only).
    [CustomEditor(typeof(CheatMode))]
    public class CheatModeEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                var cheat = (CheatMode)target;
                if (GUILayout.Button("Give Gems (crystals)", GUILayout.Height(32)))
                    cheat.GiveGems();
                if (GUILayout.Button("Give Coins", GUILayout.Height(24)))
                    cheat.GiveCoins();
                if (GUILayout.Button("Set Hour (raid clock)", GUILayout.Height(24)))
                    cheat.SetHour();
            }

            if (!Application.isPlaying)
                EditorGUILayout.HelpBox("Press Play, then use the buttons.", MessageType.Info);
        }
    }
}
