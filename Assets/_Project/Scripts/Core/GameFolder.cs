using UnityEngine;

namespace Dustline.Core
{
    // Where this device keeps its files. In the editor a switch can point to another folder: two copies of the editor then
    // are two players with their own save and their own account, and the real save is neither read nor written.
    public static class GameFolder
    {
        // editor only, see Editor/CoopTestStart: the folder that holds "host" and "guest"; a copy of the editor is the guest
        public const string TestKey = "Dustline.TestPlayers";

        public static string Path => Test ?? Application.persistentDataPath;

        // PlayerPrefs are the same for all copies of the editor
        public static string Key(string key) => Test == null ? key : key + "." + System.IO.Path.GetFileName(Test);

        // null: the real player
        public static string Test
        {
            get
            {
#if UNITY_EDITOR
                string root = UnityEditor.EditorPrefs.GetString(TestKey, "");
                if (root.Length > 0)
                    return System.IO.Path.Combine(root, Application.dataPath.Replace('\\', '/').Contains("/Library/VP/") ? "guest" : "host");
#endif
                return null;
            }
        }
    }
}
