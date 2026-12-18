using System;
using System.IO;
using Dustline.Core;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    [CustomEditor(typeof(FreshStartSwitch))]
    public class FreshStartSwitchEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            bool on = EditorPrefs.GetBool(FreshStartSwitch.Key, false);
            bool wanted = EditorGUILayout.ToggleLeft("Start fresh on every Play (deletes the save)", on, EditorStyles.boldLabel);
            if (wanted != on)
            {
                // the progress from before the first fresh start stays safe in a backup folder
                if (wanted)
                    Backup();
                EditorPrefs.SetBool(FreshStartSwitch.Key, wanted);
            }

            if (wanted)
                EditorGUILayout.HelpBox("Every Play now begins a completely new game, starting with the tutorial.", MessageType.Warning);
        }

        static void Backup()
        {
            string folder = Application.persistentDataPath;
            string backup = Path.Combine(folder, "backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            foreach (string name in new[] { "save.json", "save.bak" })
            {
                string path = Path.Combine(folder, name);
                if (!File.Exists(path))
                    continue;

                Directory.CreateDirectory(backup);
                File.Copy(path, Path.Combine(backup, name), true);
            }

            if (Directory.Exists(backup))
                Debug.Log($"Your save was copied to {backup}");
        }
    }
}
