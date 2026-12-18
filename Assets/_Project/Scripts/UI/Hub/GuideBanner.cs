using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // What to do next, told by Mara: a small card with her face at the left edge, out of the way of the action in the
    // middle of the screen. Inside windows the same words go into the window itself (ModalHost.SetHint), so nothing lies
    // on top of other texts.
    public class GuideBanner : VisualElement
    {
        readonly Label step;
        readonly Label text;

        public GuideBanner()
        {
            AddToClassList("guide-banner");
            pickingMode = PickingMode.Ignore;

            var face = UiKit.Div("guide-face");
            face.pickingMode = PickingMode.Ignore;
            Portraits.Apply(face, "Mara");
            Add(face);

            var box = UiKit.Div("guide-box");
            box.pickingMode = PickingMode.Ignore;
            step = UiKit.Text("", "guide-step");
            text = UiKit.Text("", "guide-text");
            box.Add(step);
            box.Add(text);
            Add(box);
            style.display = DisplayStyle.None;
        }

        public void Show(string message, string stepText = null)
        {
            text.text = message;
            step.text = stepText ?? string.Empty;
            step.style.display = string.IsNullOrEmpty(stepText) ? DisplayStyle.None : DisplayStyle.Flex;
            style.display = DisplayStyle.Flex;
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
