using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The drawn pieces of the raid HUD (Painter2D, no textures needed).

    // A segmented, slanted bar. When the value drops, a light trail stays for a moment and then catches up.
    public class SegmentBar : VisualElement
    {
        readonly int segments;
        float value = 1f, trail = 1f, holdTrail;

        public Color Fill = new Color(0.37f, 0.85f, 0.48f);
        // Area of the bar inside the element.
        public Rect Area;

        public SegmentBar(int segments)
        {
            this.segments = segments;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public float Value => value;

        public void Set(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            if (fraction < value)
                holdTrail = 0.35f;
            else
                trail = fraction;
            value = fraction;
            MarkDirtyRepaint();
        }

        public void Tick(float dt)
        {
            if (trail <= value)
                return;

            holdTrail -= dt;
            if (holdTrail > 0f)
                return;

            trail = Mathf.MoveTowards(trail, value, dt * 0.7f);
            MarkDirtyRepaint();
        }

        protected virtual void Draw(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            Rect r = Area.width > 0f ? Area : contentRect;
            float skew = r.height * 0.45f;

            // frame
            Quad(p, r.x - 6f, r.y - 5f, r.width + 12f, r.height + 10f, skew * 1.2f, new Color(0.09f, 0.08f, 0.07f, 0.92f));

            const float Gap = 4f;
            float w = (r.width - Gap * (segments - 1)) / segments;
            for (int i = 0; i < segments; i++)
            {
                float x = r.x + i * (w + Gap);
                Quad(p, x, r.y, w, r.height, skew, new Color(1f, 1f, 1f, 0.09f));

                float filled = Mathf.Clamp01(value * segments - i);
                float behind = Mathf.Clamp01(trail * segments - i);
                if (behind > filled)
                    Quad(p, x, r.y, w * behind, r.height, skew, new Color(1f, 0.93f, 0.75f, 0.85f));
                if (filled > 0f)
                {
                    Quad(p, x, r.y, w * filled, r.height, skew, Fill);
                    // light upper edge
                    Quad(p, x + skew * 0.62f, r.y, w * filled, r.height * 0.36f, skew * 0.36f, new Color(1f, 1f, 1f, 0.25f));
                }
            }
        }

        static void Quad(Painter2D p, float x, float y, float w, float h, float skew, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.MoveTo(new Vector2(x + skew, y));
            p.LineTo(new Vector2(x + skew + w, y));
            p.LineTo(new Vector2(x + w, y + h));
            p.LineTo(new Vector2(x, y + h));
            p.ClosePath();
            p.Fill();
        }
    }

    // The health display: a round emblem with a medical cross, the number and the segmented bar. Pulses when health is low.
    public class HealthDisplay : VisualElement
    {
        readonly SegmentBar bar;
        readonly VisualElement emblem;
        readonly Label number, armor;
        Color accent;

        public HealthDisplay()
        {
            AddToClassList("hud-hp");
            pickingMode = PickingMode.Ignore;

            bar = new SegmentBar(12) { Area = new Rect(98f, 62f, 420f, 30f) };
            bar.style.position = Position.Absolute;
            bar.style.width = 560;
            bar.style.height = 108;
            Add(bar);

            emblem = new VisualElement { pickingMode = PickingMode.Ignore };
            emblem.style.position = Position.Absolute;
            emblem.style.width = 104;
            emblem.style.height = 104;
            emblem.generateVisualContent += DrawEmblem;
            Add(emblem);

            number = UiKit.Text("", "hud-hp-value");
            number.enableRichText = true;
            Add(number);
            armor = UiKit.Text("", "hud-hp-armor");
            Add(armor);
        }

        public void SetArmor(float share) => armor.text = share > 0.001f ? $"ARMOR {Mathf.RoundToInt(share * 100f)}%" : string.Empty;

        public void Set(float current, float max)
        {
            float fraction = max > 0f ? current / max : 0f;
            accent = fraction > 0.55f ? new Color(0.37f, 0.85f, 0.48f)
                : fraction > 0.28f ? new Color(0.95f, 0.64f, 0.23f)
                : new Color(0.9f, 0.3f, 0.27f);
            bar.Fill = accent;
            bar.Set(fraction);
            number.text = $"{Mathf.CeilToInt(current)}<size=26><color=#AAB0C2> / {Mathf.CeilToInt(max)}</color></size>";
            emblem.MarkDirtyRepaint();
        }

        public void Tick(float dt)
        {
            bar.Tick(dt);
            bool low = bar.Value > 0f && bar.Value <= 0.28f;
            float scale = low ? 1f + 0.09f * Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 8f)) : 1f;
            emblem.style.scale = new Scale(new Vector2(scale, scale));
        }

        void DrawEmblem(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            var c = new Vector2(52f, 52f);
            Disc(p, c + new Vector2(0f, 4f), 50f, new Color(0f, 0f, 0f, 0.35f));
            Disc(p, c, 50f, new Color(0.12f, 0.1f, 0.09f, 0.96f));
            p.strokeColor = accent;
            p.lineWidth = 6f;
            p.BeginPath();
            p.Arc(c, 44f, 0f, 360f);
            p.Stroke();

            // cross
            const float A = 10f, B = 27f;
            p.fillColor = accent;
            p.BeginPath();
            p.MoveTo(c + new Vector2(-A, -B));
            p.LineTo(c + new Vector2(A, -B));
            p.LineTo(c + new Vector2(A, -A));
            p.LineTo(c + new Vector2(B, -A));
            p.LineTo(c + new Vector2(B, A));
            p.LineTo(c + new Vector2(A, A));
            p.LineTo(c + new Vector2(A, B));
            p.LineTo(c + new Vector2(-A, B));
            p.LineTo(c + new Vector2(-A, A));
            p.LineTo(c + new Vector2(-B, A));
            p.LineTo(c + new Vector2(-B, -A));
            p.LineTo(c + new Vector2(-A, -A));
            p.ClosePath();
            p.Fill();
        }

        static void Disc(Painter2D p, Vector2 c, float r, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.Arc(c, r, 0f, 360f);
            p.Fill();
        }
    }

    public enum HudIcon
    {
        Dodge,
        Grenade,
        Reload,
        Heal,
        Flashlight
    }

    // A round touch button with a drawn icon, a cooldown sweep and an optional count. Reacts on press, not on release.
    public class HudButton : VisualElement
    {
        readonly HudIcon icon;
        readonly float size;
        readonly Color accent;
        readonly Label count;
        float cooldown;
        int shownCount = -1;

        public HudButton(HudIcon icon, float size, Color accent, Action pressed)
        {
            this.icon = icon;
            this.size = size;
            this.accent = accent;
            AddToClassList("hud-button");
            style.width = size;
            style.height = size;
            generateVisualContent += Draw;
            RegisterCallback<PointerDownEvent>(e =>
            {
                pressed?.Invoke();
                e.StopPropagation();
            });

            count = UiKit.Text("", "hud-button-count");
            count.style.display = DisplayStyle.None;
            Add(count);
        }

        // 1 = just used, 0 = ready.
        public void SetCooldown(float share)
        {
            if (Mathf.Approximately(share, cooldown))
                return;

            cooldown = share;
            MarkDirtyRepaint();
        }

        public void SetCount(int value)
        {
            if (value == shownCount)
                return;

            shownCount = value;
            count.style.display = DisplayStyle.Flex;
            count.text = value.ToString();
            style.opacity = value > 0 ? 1f : 0.45f;
        }

        void Draw(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            float r = size * 0.5f;
            var c = new Vector2(r, r);

            p.fillColor = new Color(0.12f, 0.1f, 0.09f, 0.82f);
            p.BeginPath();
            p.Arc(c, r - 2f, 0f, 360f);
            p.Fill();
            p.strokeColor = accent;
            p.lineWidth = 6f;
            p.BeginPath();
            p.Arc(c, r - 5f, 0f, 360f);
            p.Stroke();

            p.strokeColor = p.fillColor = new Color(0.96f, 0.92f, 0.82f);
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            float u = size / 100f;
            switch (icon)
            {
                case HudIcon.Dodge:
                    p.lineWidth = 8f * u;
                    for (int i = 0; i < 2; i++)
                    {
                        float x = c.x + (i * 22f - 16f) * u;
                        p.BeginPath();
                        p.MoveTo(new Vector2(x, c.y - 20f * u));
                        p.LineTo(new Vector2(x + 20f * u, c.y));
                        p.LineTo(new Vector2(x, c.y + 20f * u));
                        p.Stroke();
                    }

                    break;
                case HudIcon.Grenade:
                    p.BeginPath();
                    p.Arc(c + new Vector2(-2f, 8f) * u, 21f * u, 0f, 360f);
                    p.Fill();
                    p.lineWidth = 9f * u;
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-2f, -14f) * u);
                    p.LineTo(c + new Vector2(-2f, -24f) * u);
                    p.Stroke();
                    p.lineWidth = 6f * u;
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(0f, -24f) * u);
                    p.LineTo(c + new Vector2(17f, -20f) * u);
                    p.LineTo(c + new Vector2(22f, -2f) * u);
                    p.Stroke();
                    break;
                case HudIcon.Reload:
                    p.lineWidth = 8f * u;
                    p.BeginPath();
                    p.Arc(c, 22f * u, -20f, 275f);
                    p.Stroke();
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(1f, -34f) * u);
                    p.LineTo(c + new Vector2(21f, -22f) * u);
                    p.LineTo(c + new Vector2(1f, -10f) * u);
                    p.ClosePath();
                    p.Fill();
                    break;
                case HudIcon.Heal:
                    p.fillColor = new Color(0.45f, 0.95f, 0.55f);
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-9f, -27f) * u);
                    p.LineTo(c + new Vector2(9f, -27f) * u);
                    p.LineTo(c + new Vector2(9f, -9f) * u);
                    p.LineTo(c + new Vector2(27f, -9f) * u);
                    p.LineTo(c + new Vector2(27f, 9f) * u);
                    p.LineTo(c + new Vector2(9f, 9f) * u);
                    p.LineTo(c + new Vector2(9f, 27f) * u);
                    p.LineTo(c + new Vector2(-9f, 27f) * u);
                    p.LineTo(c + new Vector2(-9f, 9f) * u);
                    p.LineTo(c + new Vector2(-27f, 9f) * u);
                    p.LineTo(c + new Vector2(-27f, -9f) * u);
                    p.LineTo(c + new Vector2(-9f, -9f) * u);
                    p.ClosePath();
                    p.Fill();
                    break;
                case HudIcon.Flashlight:
                {
                    // a torch held upwards to the right: slim grip, wide head, a beam that opens
                    void Shape(params Vector2[] points)
                    {
                        p.BeginPath();
                        for (int i = 0; i < points.Length; i++)
                        {
                            Vector2 at = c + new Vector2(points[i].x + points[i].y, points[i].y - points[i].x) * (0.7071f * u);
                            if (i == 0)
                                p.MoveTo(at);
                            else
                                p.LineTo(at);
                        }

                        p.ClosePath();
                        p.Fill();
                    }

                    Color solid = p.fillColor;
                    Shape(new Vector2(-36f, -6f), new Vector2(-10f, -6f), new Vector2(-10f, 6f), new Vector2(-36f, 6f));
                    Shape(new Vector2(-7f, -7f), new Vector2(3f, -14f), new Vector2(8f, -14f), new Vector2(8f, 14f), new Vector2(3f, 14f), new Vector2(-7f, 7f));
                    p.fillColor = new Color(1f, 0.88f, 0.45f, 0.75f);
                    Shape(new Vector2(12f, -12f), new Vector2(36f, -24f), new Vector2(36f, 24f), new Vector2(12f, 12f));
                    p.fillColor = solid;
                    break;
                }
            }

            if (cooldown > 0.001f)
            {
                p.fillColor = new Color(0f, 0f, 0f, 0.6f);
                p.BeginPath();
                p.MoveTo(c);
                p.Arc(c, r - 8f, -90f, -90f + 360f * Mathf.Clamp01(cooldown));
                p.ClosePath();
                p.Fill();
            }
        }
    }
}
