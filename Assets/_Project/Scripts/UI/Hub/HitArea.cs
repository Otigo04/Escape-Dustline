using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Bigger touch targets than the drawn shape: small hints (the goal pill, toasts, Mara's banner) are hard to hit
    // with a thumb, and a near miss used to land on the stick below and walk the player off (phone test 21.12.).
    public static class HitArea
    {
        // Fingers want about 120 reference pixels; a hint is often only 58 high.
        public const float MinSize = 120f;

        // Pixels to add on each side so the target is at least MinSize, but never less than `min`.
        public static float PadFor(float width, float height, float min = 24f)
        {
            float shortest = Mathf.Min(width, height);
            return Mathf.Max(min, (MinSize - shortest) * 0.5f);
        }

        // An invisible child that reaches `pad` pixels beyond the element on every side. It takes the touches there
        // (picking Position) and passes them on to the element (events bubble up). Placed first, so the element's own
        // parts lie on top of it.
        public static VisualElement Pad(VisualElement element, float pad)
        {
            var area = new VisualElement { name = "hit-pad", pickingMode = PickingMode.Position };
            area.AddToClassList("hit-pad");
            area.style.position = Position.Absolute;
            area.style.left = -pad;
            area.style.right = -pad;
            area.style.top = -pad;
            area.style.bottom = -pad;
            element.Insert(0, area);
            return area;
        }
    }

    // A button that also counts touches a little outside its drawn shape (see HitArea). The click is decided on release
    // with ContainsPoint, so that has to grow too, not only the picking area.
    public class PaddedButton : Button
    {
        public float HitPadding { get; }

        public PaddedButton(System.Action onClick, float padding) : base(onClick)
        {
            HitPadding = padding;
            // grows the bounding box, so the panel looks for touches out there at all (the button itself answers them)
            VisualElement area = HitArea.Pad(this, padding);
            area.pickingMode = PickingMode.Ignore;
        }

        public override bool ContainsPoint(Vector2 localPoint) => Contains(new Rect(Vector2.zero, layout.size), HitPadding, localPoint);

        public static bool Contains(Rect shape, float padding, Vector2 point)
        {
            if (float.IsNaN(shape.width) || float.IsNaN(shape.height))
                return false;
            shape.xMin -= padding;
            shape.yMin -= padding;
            shape.xMax += padding;
            shape.yMax += padding;
            return shape.Contains(point);
        }
    }
}
