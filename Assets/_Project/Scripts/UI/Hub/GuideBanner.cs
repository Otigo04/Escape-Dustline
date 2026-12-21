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
        readonly VisualElement face;
        readonly VisualElement textRow;
        readonly Label step;
        readonly Label text;
        System.Action onTap;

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
            style.display = DisplayStyle.None;

            face.RegisterCallback<PointerDownEvent>(OnDown);
            textRow.RegisterCallback<PointerDownEvent>(OnDown);
            face.RegisterCallback<PointerUpEvent>(OnUp);
            textRow.RegisterCallback<PointerUpEvent>(OnUp);
            face.RegisterCallback<PointerLeaveEvent>(e => RemoveFromClassList("pressed"));
            textRow.RegisterCallback<PointerLeaveEvent>(e => RemoveFromClassList("pressed"));
        }

        // The words, the step chip and what a tap does (null: nothing, a solid banner still takes the touch).
        public void Show(string message, string stepText = null, System.Action tap = null)
        {
            text.text = message;
            step.text = stepText ?? string.Empty;
            step.style.display = string.IsNullOrEmpty(stepText) ? DisplayStyle.None : DisplayStyle.Flex;
            onTap = tap;
            EnableInClassList("tappable", tap != null);
            PickingMode picking = Solid ? PickingMode.Position : PickingMode.Ignore;
            face.pickingMode = textRow.pickingMode = picking;
            style.display = DisplayStyle.Flex;
        }

        void OnDown(PointerDownEvent e)
        {
            e.StopPropagation();
            if (onTap != null)
                AddToClassList("pressed");
        }

        void OnUp(PointerUpEvent e)
        {
            e.StopPropagation();
            bool pressed = ClassListContains("pressed");
            RemoveFromClassList("pressed");
            if (pressed)
                onTap?.Invoke();
        }

        public void Hide() => style.display = DisplayStyle.None;

        // Turns see-through while the thing the player has to look at is behind it. The point is in panel coordinates.
        public void KeepClear(Vector2? panelPoint)
        {
            bool covered = false;
            if (panelPoint.HasValue && !float.IsNaN(worldBound.width))
                foreach (VisualElement part in Children())
                {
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
