using System;
using System.IO;
using Dustline.Save;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Starts over (tutorial, empty camp) without losing the old save: its files are moved into a backup folder.
    public static class NewGameMenu
    {
        [MenuItem("Dustline/New Game (keeps a backup)")]
        static void NewGame()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Stop play mode first, then start a new game.");
                return;
            }

            string root = Application.persistentDataPath;
            string backup = Path.Combine(root, "backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            int moved = 0;
            foreach (string name in new[] { SaveService.FileName, SaveService.TempFileName, SaveService.BackupFileName })
            {
                string source = Path.Combine(root, name);
                if (!File.Exists(source))
                    continue;
                Directory.CreateDirectory(backup);
                File.Move(source, Path.Combine(backup, name));
                moved++;
            }

            GameSession.Reset();
            Debug.Log(moved > 0
                ? "New game: the old save is in " + backup
                : "New game: there was no save to move.");
        }
    }
}
