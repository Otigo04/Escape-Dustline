using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Lets a ScrollView be dragged with the mouse (touch already works in UI Toolkit).
    // A press that moves past a small threshold turns into a scroll with a bit of momentum.
    // Presses that stay put still reach the buttons inside.
    public class DragScroll : PointerManipulator
    {
        const float Threshold = 9f;
        const float Friction = 4.5f;

        readonly ScrollView view;
        bool pressed;
        bool dragging;
        int pointerId;
        Vector2 startPosition;
        Vector2 lastPosition;
        Vector2 velocity;
        IVisualElementScheduledItem inertia;

        public DragScroll(ScrollView view)
        {
            this.view = view;
            target = view;
        }

        // Every ScrollView of the game goes through here, so all of them look alike (ScrollLook).
        public static void Enable(ScrollView view)
        {
            ScrollLook.Apply(view);
            view.AddManipulator(new DragScroll(view));
        }

        public const string KeepClass = "keep-scroll";

        // A list that keeps its scroll position when the window is rebuilt (picking an entry rebuilds the page).
        // The key tells lists apart: a list of another tab or mode starts at the top.
        public static void Keep(ScrollView view, string key)
        {
            view.name = key;
            view.AddToClassList(KeepClass);
        }

        // A row of cards that is swiped from left to right. The name keeps its place when the window is rebuilt.
        public static ScrollView Carousel(string name)
        {
            var row = new ScrollView(ScrollViewMode.Horizontal) { name = name };
            row.AddToClassList("carousel");
            row.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            row.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            row.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            row.nestedInteractionKind = ScrollView.NestedInteractionKind.ForwardScrolling;
            Enable(row);
            return row;
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(OnDown, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerMoveEvent>(OnMove, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerCaptureOutEvent>(OnCaptureOut);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(OnDown, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerMoveEvent>(OnMove, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerCaptureOutEvent>(OnCaptureOut);
        }

        void OnDown(PointerDownEvent evt)
        {
            if (evt.pointerType != UnityEngine.UIElements.PointerType.mouse || evt.button != 0)
                return;

            // a release that never arrived (finger or mouse left the screen) must not keep the pointer
            if (target.HasPointerCapture(evt.pointerId))
                target.ReleasePointer(evt.pointerId);

            inertia?.Pause();
            pressed = true;
            dragging = false;
            pointerId = evt.pointerId;
            startPosition = lastPosition = evt.position;
            velocity = Vector2.zero;
        }

        void OnMove(PointerMoveEvent evt)
        {
            if (!pressed || evt.pointerId != pointerId)
                return;

            Vector2 position = evt.position;
            if (!dragging)
            {
                Vector2 moved = position - startPosition;
                bool vertical = view.mode != ScrollViewMode.Horizontal;
                bool horizontal = view.mode != ScrollViewMode.Vertical;
                // a row inside a page: each only takes the drag that goes its own way
                bool ours = vertical && horizontal || (vertical ? Mathf.Abs(moved.y) >= Mathf.Abs(moved.x) : Mathf.Abs(moved.x) >= Mathf.Abs(moved.y));
                float along = Mathf.Max(vertical ? Mathf.Abs(moved.y) : 0f, horizontal ? Mathf.Abs(moved.x) : 0f);
                if (!ours || along < Threshold)
                    return;

                dragging = true;
                target.CapturePointer(pointerId);
            }

            Vector2 delta = position - lastPosition;
            lastPosition = position;
            Scroll(-delta);
            velocity = Vector2.Lerp(velocity, -delta / Mathf.Max(Time.unscaledDeltaTime, 0.008f), 0.4f);
            evt.StopPropagation();
        }

        void OnUp(PointerUpEvent evt)
        {
            if (!pressed || evt.pointerId != pointerId)
                return;

            pressed = false;
            if (target.HasPointerCapture(pointerId))
                target.ReleasePointer(pointerId);
            if (!dragging)
                return;

            dragging = false;
            evt.StopPropagation();

            if (velocity.sqrMagnitude > 400f)
            {
                inertia?.Pause();
                inertia = view.schedule.Execute(StepInertia).Every(16);
            }
        }

        void OnCaptureOut(PointerCaptureOutEvent evt)
        {
            pressed = false;
            dragging = false;
        }

        void StepInertia()
        {
            float dt = 0.016f;
            Scroll(velocity * dt);
            velocity *= Mathf.Exp(-Friction * dt);
            if (velocity.sqrMagnitude < 100f)
                inertia.Pause();
        }

        void Scroll(Vector2 delta)
        {
            Vector2 offset = view.scrollOffset;
            if (view.mode != ScrollViewMode.Horizontal)
                offset.y = Mathf.Clamp(offset.y + delta.y, 0f, Mathf.Max(0f, view.contentContainer.layout.height - view.contentViewport.layout.height));
            if (view.mode != ScrollViewMode.Vertical)
                offset.x = Mathf.Clamp(offset.x + delta.x, 0f, Mathf.Max(0f, view.contentContainer.layout.width - view.contentViewport.layout.width));
            view.scrollOffset = offset;
        }
    }
}
