using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The one look of everything that scrolls (style in Resources/UI/Scroll.uss). DragScroll.Enable calls it, so every list
    // gets it: the scrollers of UI Toolkit are hidden, a thin pale thumb shows the place, and the content darkens softly at
    // the edge where it goes on. None of it takes touches.
    public static class ScrollLook
    {
        public const string Class = "soft-scroll";
        // lists that end with a whole row or line at the edge, and item grids, are not darkened there
        public const string NoFadeClass = "no-fade";
        // right of the content, kept free for the thumb (Scroll.uss)
        public const float Gutter = 14f;
        const float LeastThumb = 44f, FadeLength = 30f, FadeStrength = 0.6f;
        const long RestAfter = 700;

        static StyleSheet style;

        // Size and place of the thumb, both as a part of the track. A long list keeps a thumb that can be seen.
        public static (float size, float top) Thumb(float room, float all, float offset, float track)
        {
            if (room <= 0f || all <= room)
                return (1f, 0f);
            float size = Mathf.Clamp(Mathf.Max(room / all, LeastThumb / Mathf.Max(1f, track)), 0f, 1f);
            return (size, Mathf.Clamp01(offset / (all - room)) * (1f - size));
        }

        // How dark the two edges are, 0 to 1: grows with what is hidden behind them.
        public static (float start, float end) Edges(float room, float all, float offset) =>
            room <= 0f || all <= room + 2f ? (0f, 0f) : (Mathf.Clamp01(offset / FadeLength), Mathf.Clamp01((all - room - offset) / FadeLength));

        public static void Apply(ScrollView view)
        {
            if (view.ClassListContains(Class))
                return;
            view.AddToClassList(Class);
            bool vertical = view.mode != ScrollViewMode.Horizontal;
            view.EnableInClassList("soft-vertical", vertical);
            if (style == null)
                style = Resources.Load<StyleSheet>("UI/Scroll");
            if (style != null)
                view.styleSheets.Add(style);
            view.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            view.verticalScrollerVisibility = ScrollerVisibility.Hidden;

            float start = 0f, end = 0f;
            var fade = UiKit.Div("soft-fade");
            fade.pickingMode = PickingMode.Ignore;
            fade.generateVisualContent += context => PaintEdges(context, vertical, start, end);
            view.contentViewport.Add(fade);

            // a row that is swiped sideways shows with its cut card that there is more, it needs no thumb
            VisualElement bar = null, thumb = null;
            IVisualElementScheduledItem rest = null;
            if (vertical)
            {
                bar = UiKit.Div("soft-bar");
                thumb = UiKit.Div("soft-thumb");
                bar.pickingMode = thumb.pickingMode = PickingMode.Ignore;
                bar.style.display = DisplayStyle.None;
                bar.Add(thumb);
                view.hierarchy.Add(bar);
                rest = bar.schedule.Execute(() => bar.RemoveFromClassList("moving"));
                rest.Pause();
            }

            void Show()
            {
                Rect window = view.contentViewport.layout, content = view.contentContainer.layout;
                float room = vertical ? window.height : window.width, all = vertical ? content.height : content.width;
                if (float.IsNaN(room) || float.IsNaN(all))
                    return;
                float offset = vertical ? view.scrollOffset.y : view.scrollOffset.x;

                (float a, float b) = view.ClassListContains(NoFadeClass) || view.ClassListContains("gv-scroll") ? (0f, 0f) : Edges(room, all, offset);
                if (!Mathf.Approximately(a, start) || !Mathf.Approximately(b, end))
                {
                    start = a;
                    end = b;
                    fade.MarkDirtyRepaint();
                }

                if (bar == null)
                    return;
                bool more = room > 0f && all > room + 2f;
                bar.style.display = more ? DisplayStyle.Flex : DisplayStyle.None;
                if (!more)
                    return;
                (float size, float top) = Thumb(room, all, offset, room);
                thumb.style.height = Length.Percent(size * 100f);
                thumb.style.top = Length.Percent(top * 100f);
            }

            void Moved(float value)
            {
                Show();
                if (bar == null)
                    return;
                bar.AddToClassList("moving");
                rest.ExecuteLater(RestAfter);
            }

            (vertical ? view.verticalScroller : view.horizontalScroller).valueChanged += Moved;
            view.contentContainer.RegisterCallback<GeometryChangedEvent>(e => Show());
            view.contentViewport.RegisterCallback<GeometryChangedEvent>(e => Show());
        }

        static void PaintEdges(MeshGenerationContext context, bool vertical, float start, float end)
        {
            Rect r = context.visualElement.contentRect;
            float length = Mathf.Min(FadeLength, (vertical ? r.height : r.width) * 0.5f);
            if (!(length > 1f))
                return;
            Color Dark(float share) => new Color(0.07f, 0.055f, 0.045f, FadeStrength * share);
            Color clear = Dark(0f);
            if (start > 0f)
            {
                if (vertical)
                    Quad(context, new Rect(r.x, r.y, r.width, length), Dark(start), Dark(start), clear, clear);
                else
                    Quad(context, new Rect(r.x, r.y, length, r.height), Dark(start), clear, clear, Dark(start));
            }
            if (end > 0f)
            {
                if (vertical)
                    Quad(context, new Rect(r.x, r.yMax - length, r.width, length), clear, clear, Dark(end), Dark(end));
                else
                    Quad(context, new Rect(r.xMax - length, r.y, length, r.height), clear, Dark(end), Dark(end), clear);
            }
        }

        // The colours go around from the top left corner. Coloured corners need no texture, so it costs no draw call.
        static void Quad(MeshGenerationContext context, Rect r, Color topLeft, Color topRight, Color bottomRight, Color bottomLeft)
        {
            MeshWriteData mesh = context.Allocate(4, 6);
            mesh.SetNextVertex(new Vertex { position = new Vector3(r.xMin, r.yMin, Vertex.nearZ), tint = topLeft });
            mesh.SetNextVertex(new Vertex { position = new Vector3(r.xMax, r.yMin, Vertex.nearZ), tint = topRight });
            mesh.SetNextVertex(new Vertex { position = new Vector3(r.xMax, r.yMax, Vertex.nearZ), tint = bottomRight });
            mesh.SetNextVertex(new Vertex { position = new Vector3(r.xMin, r.yMax, Vertex.nearZ), tint = bottomLeft });
            foreach (ushort i in quad)
                mesh.SetNextIndex(i);
        }

        static readonly ushort[] quad = { 0, 1, 2, 2, 3, 0 };
    }
}
