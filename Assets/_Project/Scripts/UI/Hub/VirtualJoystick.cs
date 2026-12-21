using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // An on-screen stick for UI Toolkit. Press anywhere in its zone: the stick appears there (floating)
    // or stays at its fixed spot, depending on the setting. Value is the stick direction, length 0..1.
    public class VirtualJoystick : VisualElement
    {
        // bigger and further from the screen edge after the first phone test (POCO X3)
        const float Radius = 130f;
        const float EdgeGap = 90f;

        readonly VisualElement ring;
        readonly VisualElement knob;
        int pointerId = -1;
        Vector2 center;
        bool floating;
        Vector2 restPosition;

        public Vector2 Value { get; private set; }

        // The visible circle, for guidance that points at the stick.
        public VisualElement Ring => ring;

        // Rest place in the lower right corner of the zone (the aim stick of the raid).
        public bool RightSide { get; set; }

        static readonly Color Sand = new Color(0.95f, 0.85f, 0.64f);
        // Accent of the ring: amber for walking, red for aiming.
        public Color Accent { get; set; } = new Color(0.95f, 0.64f, 0.23f);
        bool held;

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
            ring.generateVisualContent += DrawRing;
            knob.generateVisualContent += DrawKnob;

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

            restPosition = new Vector2(RightSide ? layout.width - Radius - EdgeGap : Radius + EdgeGap, layout.height - Radius - EdgeGap);
            if (float.IsNaN(restPosition.y))
                restPosition = new Vector2(Radius + EdgeGap, 300f);
            Place(restPosition);
            knob.style.translate = new Translate(0, 0);
            SetHeld(false);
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
            SetHeld(true);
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
            ring.MarkDirtyRepaint();
        }

        void SetHeld(bool value)
        {
            held = value;
            ring.EnableInClassList("held", value);
            ring.MarkDirtyRepaint();
            knob.MarkDirtyRepaint();
        }

        static void Circle(Painter2D p, Vector2 c, float r, Color fill)
        {
            p.fillColor = fill;
            p.BeginPath();
            p.Arc(c, r, 0f, 360f);
            p.Fill();
        }

        static void Arc(Painter2D p, Vector2 c, float r, float from, float to, float width, Color color)
        {
            p.strokeColor = color;
            p.lineWidth = width;
            p.BeginPath();
            p.Arc(c, r, from, to);
            p.Stroke();
        }

        // A dark dial with a thin sand rim, four direction marks and, while held, an accent arc that points where you push.
        void DrawRing(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            var c = new Vector2(Radius, Radius);
            Circle(p, c, Radius, new Color(0.09f, 0.1f, 0.15f, held ? 0.55f : 0.4f));
            Arc(p, c, Radius - 3f, 0f, 360f, 6f, new Color(Sand.r, Sand.g, Sand.b, held ? 0.75f : 0.5f));
            Arc(p, c, Radius - 16f, 0f, 360f, 2f, new Color(1f, 1f, 1f, 0.12f));

            // direction marks
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.strokeColor = new Color(Sand.r, Sand.g, Sand.b, 0.65f);
            p.lineWidth = 5f;
            for (int i = 0; i < 4; i++)
            {
                Vector2 dir = i == 0 ? Vector2.up : i == 1 ? Vector2.right : i == 2 ? Vector2.down : Vector2.left;
                var side = new Vector2(-dir.y, dir.x);
                Vector2 tip = c + dir * (Radius - 17f);
                p.BeginPath();
                p.MoveTo(tip - dir * 10f + side * 12f);
                p.LineTo(tip);
                p.LineTo(tip - dir * 10f - side * 12f);
                p.Stroke();
            }

            if (held && Value.sqrMagnitude > 0.02f)
            {
                float angle = Mathf.Atan2(-Value.y, Value.x) * Mathf.Rad2Deg;
                Arc(p, c, Radius - 3f, angle - 32f, angle + 32f, 10f, Accent);
            }
        }

        // A raised cap: soft shadow, dark rim, sand face with a highlight and an accent dot.
        void DrawKnob(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            var c = new Vector2(50f, 50f);
            Circle(p, c + new Vector2(0f, 7f), 52f, new Color(0f, 0f, 0f, 0.3f));
            Circle(p, c, 50f, new Color(0.2f, 0.22f, 0.3f));
            Circle(p, c, 43f, held ? Sand : new Color(0.86f, 0.78f, 0.6f));
            Circle(p, c + new Vector2(0f, 3f), 30f, new Color(0.72f, 0.62f, 0.45f));
            Circle(p, c, 28f, new Color(0.82f, 0.73f, 0.55f));
            p.lineCap = LineCap.Round;
            Arc(p, c, 37f, 205f, 300f, 5f, new Color(1f, 1f, 1f, 0.65f));
            Circle(p, c, 9f, Accent);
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
