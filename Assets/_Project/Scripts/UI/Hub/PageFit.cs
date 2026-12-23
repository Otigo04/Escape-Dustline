using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Makes the last part of a page as tall as the room the window has left for it, so a long list scrolls instead of the
    // window shrinking the whole page (ModalHost scales content that is too tall).
    public static class PageFit
    {
        // marks such a part: ModalHost leaves the page at full size, since it takes the height it gets
        public const string Class = "page-fit";
        public const float Least = 300f;

        // above: a guess of what sits above the part, used until the page is laid out; margin: the header of the window
        public static void Fill(VisualElement body, VisualElement root, float above, float margin = 60f)
        {
            VisualElement window = WindowOf(body);
            float room = window != null ? window.layout.height : float.NaN;
            if (float.IsNaN(room) || room <= 0f)
            {
                float panel = body.panel != null ? body.panel.visualTree.layout.height : float.NaN;
                room = float.IsNaN(panel) || panel <= 0f ? 0f : panel * 0.97f - margin;
            }
            if (room <= 0f)
                return;
            root.AddToClassList(Class);
            root.style.height = Mathf.Max(Least, room - above);
            root.style.flexGrow = 0f;
            root.style.flexShrink = 0f;
            // once laid out: exactly the room below where the page really starts (the guess above stays on the safe side)
            VisualElement watched = null;
            void FitAgain(GeometryChangedEvent e) => Exact();
            void Exact()
            {
                // a page can be built before it hangs in its window
                window = window ?? WindowOf(root);
                if (window == null || root.parent == null)
                    return;
                // the window gets lower when a line of guidance appears above the page
                if (watched == null)
                {
                    watched = window;
                    watched.RegisterCallback<GeometryChangedEvent>(FitAgain);
                }
                float exact = window.layout.height - root.layout.y - 6f;
                if (!float.IsNaN(exact) && exact > Least && Mathf.Abs(exact - root.layout.height) > 2f)
                    root.style.height = exact;
            }
            root.RegisterCallback<GeometryChangedEvent>(FitAgain);
            root.RegisterCallback<DetachFromPanelEvent>(e =>
            {
                watched?.UnregisterCallback<GeometryChangedEvent>(FitAgain);
                watched = null;
            });
        }

        static VisualElement WindowOf(VisualElement e)
        {
            while (e != null && !e.ClassListContains("window-body"))
                e = e.parent;
            return e;
        }
    }
}
