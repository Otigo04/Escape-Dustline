using Dustline.Raid;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The small town clock under the raid clock: a dial that fills up to the next stroke, and the time until then. While it
    // rings it is golden and says for how long nobody hears a shot. Owned by MinimapView, only in Old Tungelheim.
    public sealed class TownClockBadge : VisualElement
    {
        const float DialSize = 30f;
        static readonly Color Calm = new Color(0.93f, 0.91f, 0.84f), Gold = new Color(1f, 0.82f, 0.35f), Back = new Color(0.1f, 0.09f, 0.08f, 0.8f);

        readonly VisualElement dial;
        readonly Label time;
        float share;
        int shownSeconds = -1;
        bool ringing;

        public TownClockBadge(float right, float top, float width)
        {
            name = "town-clock";
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.right = right;
            style.top = top;
            style.width = width;
            style.height = 42f;
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;
            style.backgroundColor = Back;
            style.borderTopLeftRadius = style.borderTopRightRadius = style.borderBottomLeftRadius = style.borderBottomRightRadius = 14f;
            dial = new VisualElement { pickingMode = PickingMode.Ignore };
            dial.style.width = dial.style.height = DialSize;
            dial.style.marginRight = 8f;
            dial.generateVisualContent += Draw;
            Add(dial);
            time = new Label("") { pickingMode = PickingMode.Ignore };
            time.style.fontSize = 24f;
            time.style.unityFontStyleAndWeight = FontStyle.Bold;
            time.style.color = Calm;
            time.style.marginLeft = time.style.marginRight = time.style.marginTop = time.style.marginBottom = 0f;
            time.style.paddingLeft = time.style.paddingRight = time.style.paddingTop = time.style.paddingBottom = 0f;
            time.style.whiteSpace = WhiteSpace.NoWrap;
            Add(time);
            style.display = DisplayStyle.None;
        }

        public void Tick(bool visible)
        {
            TownClock clock = TownClock.Current;
            bool show = visible && clock != null;
            style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show)
                return;
            float left = clock.Ringing ? clock.RingLeft : clock.NextIn;
            int seconds = Mathf.CeilToInt(left);
            if (seconds == shownSeconds && clock.Ringing == ringing)
                return;
            shownSeconds = seconds;
            ringing = clock.Ringing;
            share = ringing ? left / OldTownPlan.BellSeconds : 1f - Mathf.Clamp01(left / (clock.Strikes == 0 ? OldTownPlan.FirstBell : OldTownPlan.BellEvery));
            time.text = ringing ? "SILENT " + seconds : ExitRules.Clock(left);
            time.style.color = ringing ? Gold : Calm;
            dial.MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            Rect r = dial.contentRect;
            Painter2D p = ctx.painter2D;
            Vector2 middle = r.center;
            float radius = r.width * 0.5f - 2f;
            p.fillColor = ringing ? Gold : new Color(1f, 0.89f, 0.63f, 0.9f);
            p.BeginPath();
            p.Arc(middle, radius, 0f, 360f);
            p.Fill();
            // the long hand comes up to twelve at the stroke
            float angle = share * 360f * Mathf.Deg2Rad;
            p.strokeColor = new Color(0.16f, 0.11f, 0.06f);
            p.lineCap = LineCap.Round;
            p.lineWidth = 3f;
            p.BeginPath();
            p.MoveTo(middle);
            p.LineTo(middle + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * (radius - 3f));
            p.Stroke();
            p.lineWidth = 2f;
            p.BeginPath();
            p.Arc(middle, radius, 0f, 360f);
            p.Stroke();
        }
    }

    // The picture of the tunnel for the minimap, drawn from OldTownPlan: platforms, track and the stairs. The same square
    // and turn as a baked map (MinimapMath).
    public sealed class TunnelMap : VisualElement
    {
        const float Margin = 6f;
        static readonly Color Rock = new Color(0.12f, 0.13f, 0.12f), Platform = new Color(0.36f, 0.4f, 0.37f), Track = new Color(0.2f, 0.2f, 0.2f), Rail = new Color(0.55f, 0.52f, 0.46f), Steps = new Color(0.5f, 0.85f, 0.7f);

        readonly float yaw;

        public static Vector2 Center => OldTownPlan.Tunnel.center;

        public static float SizeFor(float yaw) => MinimapMath.FitSize(OldTownPlan.Tunnel.size * 0.5f, yaw) + Margin * 2f;

        public TunnelMap(float px, float yaw)
        {
            this.yaw = yaw;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = style.top = 0f;
            style.width = style.height = px;
            style.backgroundColor = Rock;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            Painter2D p = ctx.painter2D;
            Rect all = OldTownPlan.Tunnel;
            Box(p, all, Platform);
            const float half = OldTownPlan.TunnelTrackWidth * 0.5f, z = OldTownPlan.TunnelTrackZ;
            Box(p, Rect.MinMaxRect(all.xMin, z - half, all.xMax, z + half), Track);
            foreach (float side in new[] { -0.72f, 0.72f })
                Box(p, Rect.MinMaxRect(all.xMin, z + side - 0.2f, all.xMax, z + side + 0.2f), Rail);
            foreach (OldTownPlan.TunnelStair stair in OldTownPlan.Stairs)
            {
                bool north = stair.Below.z > z;
                float edge = north ? all.yMax : all.yMin;
                Box(p, Rect.MinMaxRect(stair.Below.x - 2f, Mathf.Min(edge, edge + (north ? -3f : 3f)), stair.Below.x + 2f, Mathf.Max(edge, edge + (north ? -3f : 3f))), Steps);
            }
        }

        void Box(Painter2D p, Rect area, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.MoveTo(At(area.xMin, area.yMin));
            p.LineTo(At(area.xMin, area.yMax));
            p.LineTo(At(area.xMax, area.yMax));
            p.LineTo(At(area.xMax, area.yMin));
            p.ClosePath();
            p.Fill();
        }

        Vector2 At(float x, float z)
        {
            Vector2 m = MinimapMath.WorldToMap(new Vector3(x, 0f, z), Center, SizeFor(yaw), yaw);
            return new Vector2(m.x * contentRect.width, (1f - m.y) * contentRect.height);
        }
    }
}
