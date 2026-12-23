using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Places the HUD of the raid and of the camp on the screen: clear of the notch and the corners, and drawn as large as the
    // screen allows. Everything inside is laid out for MinWidth x MinHeight, a bigger screen enlarges it as a whole (buttons,
    // sticks and texts alike), at most MaxScale.
    public static class HudFit
    {
        public const float MinWidth = 1420f, MinHeight = 690f, MaxScale = 1.15f;
        public const float EdgeX = 36f, EdgeY = 24f;

        // width, height: the free room in panel units
        public static float ScaleFor(float width, float height) =>
            Mathf.Clamp(Mathf.Min(width / MinWidth, height / MinHeight), 1f, MaxScale);

        // Places it now, when the screen changes size and when the phone is turned around (the notch changes sides).
        public static void Keep(VisualElement safe, VisualElement root)
        {
            Vector4 last = new Vector4(float.NaN, 0f, 0f, 0f);
            void Check()
            {
                if (!(root.resolvedStyle.width > 0f) || Screen.width <= 0)
                    return;
                ScreenInsets i = ScreenInsets.Current();
                var now = new Vector4(i.Left, i.Right, root.resolvedStyle.width, root.resolvedStyle.height);
                if (now == last)
                    return;
                last = now;
                Apply(safe, root);
            }
            root.RegisterCallback<GeometryChangedEvent>(e => Check());
            root.schedule.Execute(Check).Every(500);
        }

        // Places the element inside root and returns the room at the edges in panel units (without EdgeX and EdgeY).
        public static ScreenInsets Apply(VisualElement safe, VisualElement root)
        {
            float panelWidth = root.resolvedStyle.width, panelHeight = root.resolvedStyle.height;
            float k = panelWidth / Screen.width;
            ScreenInsets inset = ScreenInsets.Current();
            inset.Left *= k;
            inset.Right *= k;
            inset.Top *= k;
            inset.Bottom *= k;

            float width = panelWidth - inset.Left - inset.Right - EdgeX * 2f;
            float height = panelHeight - inset.Top - inset.Bottom - EdgeY * 2f;
            float scale = ScaleFor(width, height);
            safe.style.left = EdgeX + inset.Left;
            safe.style.top = EdgeY + inset.Top;
            safe.style.right = StyleKeyword.Auto;
            safe.style.bottom = StyleKeyword.Auto;
            safe.style.width = width / scale;
            safe.style.height = height / scale;
            safe.style.transformOrigin = new TransformOrigin(0f, 0f);
            safe.style.scale = new Scale(new Vector2(scale, scale));
            return inset;
        }
    }
}
