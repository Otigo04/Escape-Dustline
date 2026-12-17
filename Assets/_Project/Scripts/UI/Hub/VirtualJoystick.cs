using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // An on-screen stick for UI Toolkit. Press anywhere in its zone: the stick appears there (floating)
    // or stays at its fixed spot, depending on the setting. Value is the stick direction, length 0..1.
    public class VirtualJoystick : VisualElement
    {
        const float Radius = 110f;

        readonly VisualElement ring;
        readonly VisualElement knob;
        int pointerId = -1;
        Vector2 center;
        bool floating;
        Vector2 restPosition;

        public Vector2 Value { get; private set; }

        public VirtualJoystick()
        {
            AddToClassList("joystick-zone");
            pickingMode = PickingMode.Position;

            ring = new VisualElement { pickingMode = PickingMode.Ignore };
            ring.AddToClassList("joystick-ring");
            knob = new VisualElement { pickingMode = PickingMode.Ignore };
            knob.AddToClassList("joystick-knob");
            ring.Add(knob);
            Add(ring);

            RegisterCallback<PointerDownEvent>(OnDown);
            RegisterCallback<PointerMoveEvent>(OnMove);
            RegisterCallback<PointerUpEvent>(OnUp);
            RegisterCallback<PointerCancelEvent>(OnCancel);
            RegisterCallback<GeometryChangedEvent>(e => Rest());
        }

        public void Configure(bool floatingStick, float size, float opacity)
        {
            floating = floatingStick;
            ring.style.scale = new Scale(new Vector2(size, size));
            ring.style.opacity = opacity;
            Rest();
        }

        // Back to the fixed spot, with the knob in the middle.
        void Rest()
        {
            if (pointerId >= 0)
                return;

            restPosition = new Vector2(Radius + 70f, layout.height - Radius - 70f);
            if (float.IsNaN(restPosition.y))
                restPosition = new Vector2(Radius + 70f, 300f);
            Place(restPosition);
            knob.style.translate = new Translate(0, 0);
            ring.EnableInClassList("held", false);
        }

        void Place(Vector2 position)
        {
            ring.style.left = position.x - Radius;
            ring.style.top = position.y - Radius;
        }

        void OnDown(PointerDownEvent e)
        {
            if (pointerId >= 0)
                return;

            pointerId = e.pointerId;
            this.CapturePointer(pointerId);
            center = floating ? (Vector2)e.localPosition : restPosition;
            Place(center);
            ring.EnableInClassList("held", true);
            Update((Vector2)e.localPosition);
            e.StopPropagation();
        }

        void OnMove(PointerMoveEvent e)
        {
            if (e.pointerId != pointerId)
                return;

            Update((Vector2)e.localPosition);
            e.StopPropagation();
        }

        void OnUp(PointerUpEvent e)
        {
            if (e.pointerId != pointerId)
                return;

            Release();
            e.StopPropagation();
        }

        void OnCancel(PointerCancelEvent e)
        {
            if (e.pointerId == pointerId)
                Release();
        }

        void Release()
        {
            if (pointerId >= 0 && this.HasPointerCapture(pointerId))
                this.ReleasePointer(pointerId);

            pointerId = -1;
            Value = Vector2.zero;
            Rest();
        }

        void Update(Vector2 local)
        {
            Vector2 d = local - center;
            if (d.magnitude > Radius)
                d = d.normalized * Radius;

            knob.style.translate = new Translate(d.x, d.y);
            // screen y points down, the player's "up" is forward
            Value = new Vector2(d.x, -d.y) / Radius;
        }

        // Called when the screen closes or a window opens, so the player does not keep running.
        public void Cancel()
        {
            if (pointerId >= 0)
                Release();
            else
                Value = Vector2.zero;
        }
    }
}
