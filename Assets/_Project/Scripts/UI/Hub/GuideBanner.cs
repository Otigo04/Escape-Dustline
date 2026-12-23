using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // What to do next, told by Mara: a small card with her face at the left edge, out of the way of the action in the
    // middle of the screen. Inside windows the same words go into the window itself (ModalHost.SetHint), so nothing lies
    // on top of other texts.
    //
    // Solid banners (the camp) take every touch on the face and the text, so a tap there never reaches the stick below.
    // With an action they also look like a button (chevron, press feedback) and the tap runs it. In the raid tutorial the
    // banner stays see-through for touches: the sticks under it matter more there.
    public class GuideBanner : VisualElement
    {
        // Extra touch area around face and text (see HitArea): a thumb that lands just beside the card still hits it.
        public const float HitPadding = 26f;

        readonly VisualElement face;
        readonly VisualElement textRow;
        readonly VisualElement hitPad;
        readonly Label step;
        readonly Label text;
        readonly Label close;
        System.Action onTap;
        System.Action onDismiss;

        // Takes the touches on its parts (see above).
        public bool Solid { get; set; }

        public GuideBanner()
        {
            AddToClassList("guide-banner");
            pickingMode = PickingMode.Ignore;

            face = UiKit.Div("guide-face");
            face.pickingMode = PickingMode.Ignore;
            Portraits.Apply(face, "Mara");
            Add(face);

            var box = UiKit.Div("guide-box");
            box.pickingMode = PickingMode.Ignore;
            step = UiKit.Text("", "guide-step");
            step.pickingMode = PickingMode.Ignore;
            textRow = UiKit.Div("guide-text");
            textRow.pickingMode = PickingMode.Ignore;
            text = UiKit.Text("", "guide-text-label");
            text.pickingMode = PickingMode.Ignore;
            var chevron = UiKit.Div("guide-chevron");
            chevron.pickingMode = PickingMode.Ignore;
            textRow.Add(text);
            textRow.Add(chevron);
            box.Add(step);
            box.Add(textRow);
            Add(box);
            close = CloseButton();
            Add(close);
            // behind face and text, a little larger than both
            hitPad = HitArea.Pad(this, HitPadding);
            hitPad.pickingMode = PickingMode.Ignore;
            style.display = DisplayStyle.None;

            // The finger is captured on the press, so the release comes back here even when it slid a bit (before, sliding
            // from the text onto the face or off the edge lost the press, and only a second tap worked).
            foreach (VisualElement part in new[] { face, textRow, hitPad })
            {
                part.RegisterCallback<PointerDownEvent>(OnDown);
                part.RegisterCallback<PointerUpEvent>(OnUp);
                part.RegisterCallback<PointerCancelEvent>(e => Release(e.pointerId, e.currentTarget as VisualElement));
            }
        }

        // The X right of the text, only there when the banner can be sent away.
        Label CloseButton()
        {
            Label x = UiKit.Text("X", "guide-text-label");
            x.name = "guide-close";
            x.pickingMode = PickingMode.Position;
            x.style.width = x.style.height = 72f;
            x.style.marginLeft = 12f;
            x.style.flexShrink = 0f;
            x.style.unityTextAlign = TextAnchor.MiddleCenter;
            x.style.backgroundColor = new Color(0.08f, 0.07f, 0.06f, 0.88f);
            x.style.borderTopLeftRadius = x.style.borderTopRightRadius = x.style.borderBottomLeftRadius = x.style.borderBottomRightRadius = 36f;
            x.style.display = DisplayStyle.None;
            x.RegisterCallback<PointerDownEvent>(e =>
            {
                e.StopPropagation();
                x.CapturePointer(e.pointerId);
            });
            x.RegisterCallback<PointerUpEvent>(e =>
            {
                e.StopPropagation();
                if (!x.HasPointerCapture(e.pointerId))
                    return;
                x.ReleasePointer(e.pointerId);
                if (x.worldBound.Contains((Vector2)e.position))
                    onDismiss?.Invoke();
            });
            return x;
        }

        // The words, the step chip, what a tap does (null: nothing, a solid banner still takes the touch) and what the X
        // does (null: no X).
        public void Show(string message, string stepText = null, System.Action tap = null, System.Action dismiss = null)
        {
            onDismiss = dismiss;
            close.style.display = dismiss != null ? DisplayStyle.Flex : DisplayStyle.None;
            text.text = message;
            step.text = stepText ?? string.Empty;
            step.style.display = string.IsNullOrEmpty(stepText) ? DisplayStyle.None : DisplayStyle.Flex;
            onTap = tap;
            EnableInClassList("tappable", tap != null);
            PickingMode picking = Solid ? PickingMode.Position : PickingMode.Ignore;
            face.pickingMode = textRow.pickingMode = hitPad.pickingMode = picking;
            style.display = DisplayStyle.Flex;
        }

        void OnDown(PointerDownEvent e)
        {
            e.StopPropagation();
            if (onTap == null)
                return;
            AddToClassList("pressed");
            (e.currentTarget as VisualElement)?.CapturePointer(e.pointerId);
        }

        void OnUp(PointerUpEvent e)
        {
            e.StopPropagation();
            bool pressed = ClassListContains("pressed");
            Release(e.pointerId, e.currentTarget as VisualElement);
            // let go somewhere on the card (or close to it): that is the tap
            if (pressed && Covers((Vector2)e.position))
                onTap?.Invoke();
        }

        void Release(int pointerId, VisualElement part)
        {
            RemoveFromClassList("pressed");
            if (part != null && part.HasPointerCapture(pointerId))
                part.ReleasePointer(pointerId);
        }

        // True if the panel point lies on the card or its extra touch area.
        bool Covers(Vector2 panelPoint)
        {
            Rect area = hitPad.worldBound;
            return float.IsNaN(area.width) || area.Contains(panelPoint);
        }

        public void Hide() => style.display = DisplayStyle.None;

        // Turns see-through while the thing the player has to look at is behind it. The point is in panel coordinates.
        public void KeepClear(Vector2? panelPoint)
        {
            bool covered = false;
            if (panelPoint.HasValue && !float.IsNaN(worldBound.width))
                foreach (VisualElement part in Children())
                {
                    if (part == hitPad)
                        continue;
                    Rect area = part.worldBound;
                    area.xMin -= 90f;
                    area.xMax += 90f;
                    area.yMin -= 90f;
                    area.yMax += 90f;
                    covered |= area.Contains(panelPoint.Value);
                }

            style.opacity = covered ? 0.18f : 1f;
        }
    }
}
