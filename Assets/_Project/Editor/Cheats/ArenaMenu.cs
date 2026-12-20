using Dustline.Cheats;
using Dustline.Core;
using UnityEditor;

namespace Dustline.EditorTools.Cheats
{
    // Dustline > Open Arena: starts the combat sandbox (cheat menu, Arena tab) with the default settings.
    // Outside Play Mode it enters Play Mode first. The arena runs on a copy of the save and never writes it.
    public static class ArenaMenu
    {
        [MenuItem("Dustline/Open Arena")]
        static void OpenArena()
        {
            if (EditorApplication.isPlaying)
            {
                ArenaSession.Start(new ArenaConfig());
                return;
            }

            SessionState.SetBool(CheatMode.OpenArenaKey, true);
            EditorApplication.isPlaying = true;
        }
    }
}
