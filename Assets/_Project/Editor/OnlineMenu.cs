using Dustline.Online;
using UnityEditor;

namespace Dustline.EditorTools
{
    // Dustline > Online: play against the server in memory, to see the screens without a real one. It forgets everything
    // when play mode ends, the save on this computer stays.
    public static class OnlineMenu
    {
        const string Path = "Dustline/Online/Play with a fake server";

        [MenuItem(Path)]
        static void Toggle() => EditorPrefs.SetBool(ServerConfig.FakeKey, !EditorPrefs.GetBool(ServerConfig.FakeKey, false));

        [MenuItem(Path, true)]
        static bool Check()
        {
            Menu.SetChecked(Path, EditorPrefs.GetBool(ServerConfig.FakeKey, false));
            return true;
        }
    }
}
