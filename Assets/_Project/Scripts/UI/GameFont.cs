using UnityEngine;

namespace Dustline.UI
{
    // The game's font, Bebas Neue (SIL Open Font License 1.1), for legacy texts outside UI Toolkit (TextMesh labels,
    // floating numbers, uGUI banners). UI Toolkit gets it from the theme. Falls back to Unity's built-in font.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GameFont
    {
        public const string ResourcePath = "UI/BebasNeue-Regular";
        static Font font;

        public static Font Legacy
        {
            get
            {
                if (font == null)
                    font = Resources.Load<Font>(ResourcePath);
                if (font == null)
                    font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }
    }
}
