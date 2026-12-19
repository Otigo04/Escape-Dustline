using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // "Tap here": a bouncing arrow and a pulsing ring around a button, or an arrow at the edge of the screen that shows
    // the way to something out of view. Used by the tutorial and the first steps in the base.
    public class GuidePointer : VisualElement
    {
        static readonly Color Yellow = new Color(1f, 0.83f, 0.2f);

        Vector2 ring;    // half size of the frame around the target, zero = none
        float angle;     // direction the arrow points to, degrees, 0 = right, 90 = down
        Vector2 offset;  // arrow tip relative to the middle of this element
        bool arrow = true;

        public GuidePointer()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.width = 0f;
            style.height = 0f;
            style.display = DisplayStyle.None;
            generateVisualContent += Draw;
        }

        public void Hide() => style.display = DisplayStyle.None;

        // Points at a button or any other element.
        public void PointAt(VisualElement target)
        {
            if (target == null || parent == null || !IsShown(target))
            {
                Hide();
                return;
            }

            Vector2 center = parent.WorldToLocal(target.worldBound.center);
            Vector2 size = parent.WorldToLocal(target.worldBound.max) - parent.WorldToLocal(target.worldBound.min);
            float radius = size.y * 0.5f;
            // the arrow comes from the side that has room
            bool fromAbove = center.y > parent.layout.height * 0.35f;
            float bounce = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 22f;
            ring = size * 0.5f + Vector2.one * (10f + Mathf.Sin(Time.unscaledTime * 6f) * 6f);
            // inside a window the arrow would cover texts, the pulsing frame is enough there
            arrow = !InWindow(target);
            angle = fromAbove ? 90f : -90f;
            offset = new Vector2(0f, fromAbove ? -(radius + 26f + bounce) : radius + 26f + bounce);
            Show(center);
        }

        // Shows the way to a point given in the parent's coordinates, but only while it is out of view.
        public bool PointOffScreen(Vector2 target, float margin = 90f, float topMargin = 90f)
        {
            if (parent == null)
                return false;

            float w = parent.layout.width, h = parent.layout.height;
            if (target.x > margin && target.x < w - margin && target.y > topMargin && target.y < h - margin)
            {
                Hide();
                return false;
            }

            var middle = new Vector2(w * 0.5f, (topMargin + h - margin) * 0.5f);
            Vector2 direction = target - middle;
            float scale = Mathf.Min((w * 0.5f - margin) / Mathf.Max(1f, Mathf.Abs(direction.x)),
                (h - margin - middle.y) / Mathf.Max(1f, Mathf.Abs(direction.y)));
            ring = Vector2.zero;
            arrow = true;
            angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            offset = direction.normalized * (Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 18f);
            Show(middle + direction * scale);
            return true;
        }

        // False for a target that is not really on screen: hidden (itself or a parent), faded out, not laid out yet, or
        // scrolled out of the visible part of a scroll view. Pointing at those drew the ring and arrow into empty space.
        static bool IsShown(VisualElement target)
        {
            Rect box = target.worldBound;
            if (float.IsNaN(box.width) || float.IsNaN(box.x) || box.width <= 1f || box.height <= 1f || target.panel == null)
                return false;

            for (VisualElement e = target; e != null; e = e.parent)
            {
                IResolvedStyle style = e.resolvedStyle;
                if (style.display == DisplayStyle.None || style.visibility == Visibility.Hidden || style.opacity < 0.05f)
                    return false;

                if (e != target && e is ScrollView scroll && !scroll.contentViewport.worldBound.Contains(box.center))
                    return false;
            }

            return true;
        }

        static bool InWindow(VisualElement element)
        {
            for (VisualElement e = element; e != null; e = e.parent)
                if (e.ClassListContains("window"))
                    return true;
            return false;
        }

        void Show(Vector2 position)
        {
            style.left = position.x;
            style.top = position.y;
            style.display = DisplayStyle.Flex;
            BringToFront();
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            if (ring.x > 0f)
            {
                // a pill around the target: round for round buttons, long for wide ones
                float corner = Mathf.Min(ring.x, ring.y);
                float ix = ring.x - corner, iy = ring.y - corner;
                p.strokeColor = Yellow;
                p.lineWidth = 7f;
                p.BeginPath();
                p.Arc(new Vector2(ix, -iy), corner, -90f, 0f);
                p.Arc(new Vector2(ix, iy), corner, 0f, 90f);
                p.Arc(new Vector2(-ix, iy), corner, 90f, 180f);
                p.Arc(new Vector2(-ix, -iy), corner, 180f, 270f);
                p.ClosePath();
                p.Stroke();
            }

            if (!arrow)
                return;

            float r = angle * Mathf.Deg2Rad;
            var forward = new Vector2(Mathf.Cos(r), Mathf.Sin(r));
            var side = new Vector2(-forward.y, forward.x);
            Vector2 tip = offset;

            p.fillColor = Yellow;
            p.strokeColor = new Color(0.12f, 0.08f, 0.02f);
            p.lineWidth = 5f;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(tip);
            p.LineTo(tip - forward * 40f + side * 36f);
            p.LineTo(tip - forward * 40f + side * 15f);
            p.LineTo(tip - forward * 78f + side * 15f);
            p.LineTo(tip - forward * 78f - side * 15f);
            p.LineTo(tip - forward * 40f - side * 15f);
            p.LineTo(tip - forward * 40f - side * 36f);
            p.ClosePath();
            p.Fill();
            p.Stroke();
        }
    }
}
