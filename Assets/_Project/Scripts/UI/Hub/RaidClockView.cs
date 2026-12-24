using Dustline.Raid;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The raid clock in the HUD: a small pill left of the minimap (top right) with the time to the storm, turning orange
    // in the last two minutes and red in the storm, and a short banner under the top edge for what the clock brings.
    // Fixed sizes, inline styles. Hidden when the raid has no clock (tutorial, arena).
    public sealed class RaidClockView
    {
        // the minimap sits at right 150, 180 wide (MinimapView)
        internal const float Right = 346f;
        // the line of the map below the clock; the town clock of Old Tungelheim stands between them (TownClockBadge)
        internal const float LineTop = 58f, LineTopTown = 106f;
        // under the health bar (108 high, top left) and the toast line (top 110, 40 px): a long banner reaches the bar
        const float BannerTop = 170f;
        const float BannerSeconds = 3.5f;

        static readonly Color Calm = new Color(0.93f, 0.91f, 0.84f);
        static readonly Color Warm = new Color(1f, 0.68f, 0.28f);
        static readonly Color Storm = new Color(1f, 0.36f, 0.3f);

        readonly VisualElement pill;
        readonly Label time;
        readonly Label banner;
        // one line of the map under the clock: the next trains (Tungelheim Depot), what is about to end (Old Tungelheim, Checkpoint Zero, Rust Harbor)
        readonly Label trains;
        float bannerUntil;

        public RaidClockView(VisualElement parent)
        {
            pill = new VisualElement { name = "raid-clock", pickingMode = PickingMode.Ignore };
            pill.style.position = Position.Absolute;
            pill.style.right = Right;
            pill.style.top = 0f;
            pill.style.height = 52f;
            pill.style.minWidth = 140f;
            pill.style.paddingLeft = pill.style.paddingRight = 16f;
            pill.style.justifyContent = Justify.Center;
            pill.style.alignItems = Align.Center;
            pill.style.backgroundColor = new Color(0.1f, 0.09f, 0.08f, 0.78f);
            SetRadius(pill.style, 18f);
            SetBorder(pill.style, 3f, new Color(1f, 1f, 1f, 0.18f));
            time = new Label("") { pickingMode = PickingMode.Ignore };
            time.style.fontSize = 30f;
            time.style.unityFontStyleAndWeight = FontStyle.Bold;
            time.style.marginLeft = time.style.marginRight = time.style.marginTop = time.style.marginBottom = 0f;
            time.style.paddingLeft = time.style.paddingRight = time.style.paddingTop = time.style.paddingBottom = 0f;
            time.style.unityTextAlign = TextAnchor.MiddleCenter;
            pill.Add(time);
            pill.style.display = DisplayStyle.None;
            parent.Add(pill);

            trains = new Label("") { name = "raid-trains", pickingMode = PickingMode.Ignore };
            trains.style.position = Position.Absolute;
            trains.style.right = Right;
            trains.style.top = LineTop;
            trains.style.fontSize = 20f;
            trains.style.unityFontStyleAndWeight = FontStyle.Bold;
            trains.style.color = Calm;
            trains.style.backgroundColor = new Color(0.1f, 0.09f, 0.08f, 0.7f);
            trains.style.paddingLeft = trains.style.paddingRight = 12f;
            trains.style.paddingTop = trains.style.paddingBottom = 3f;
            trains.style.marginLeft = trains.style.marginRight = trains.style.marginTop = trains.style.marginBottom = 0f;
            trains.style.unityTextAlign = TextAnchor.MiddleRight;
            trains.style.whiteSpace = WhiteSpace.NoWrap;
            SetRadius(trains.style, 10f);
            trains.style.display = DisplayStyle.None;
            parent.Add(trains);

            banner = new Label("") { name = "raid-clock-banner", pickingMode = PickingMode.Ignore };
            banner.style.position = Position.Absolute;
            banner.style.top = BannerTop;
            banner.style.alignSelf = Align.Center;
            banner.style.left = new Length(50f, LengthUnit.Percent);
            banner.style.translate = new Translate(new Length(-50f, LengthUnit.Percent), 0f);
            banner.style.fontSize = 30f;
            banner.style.unityFontStyleAndWeight = FontStyle.Bold;
            banner.style.color = Warm;
            banner.style.backgroundColor = new Color(0.08f, 0.06f, 0.05f, 0.8f);
            banner.style.paddingLeft = banner.style.paddingRight = 24f;
            banner.style.paddingTop = banner.style.paddingBottom = 6f;
            banner.style.unityTextAlign = TextAnchor.MiddleCenter;
            banner.style.whiteSpace = WhiteSpace.NoWrap;
            SetRadius(banner.style, 14f);
            banner.style.display = DisplayStyle.None;
            parent.Add(banner);

            RaidEscalation.Banner += Show;
        }

        public void Dispose() => RaidEscalation.Banner -= Show;

        public void Show(string text)
        {
            banner.text = text;
            banner.style.display = DisplayStyle.Flex;
            bannerUntil = Time.unscaledTime + BannerSeconds;
        }

        public void Tick(bool visible)
        {
            RaidClock clock = RaidEscalation.Current != null ? RaidEscalation.Current.Clock : null;
            bool show = visible && clock != null;
            pill.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (show)
            {
                time.text = clock.Display();
                Color color = clock.Phase >= RaidPhase.LastCall ? Storm : clock.Phase == RaidPhase.Reinforcements || clock.Remaining <= 120f ? Warm : Calm;
                // the storm pulses a little
                if (clock.Phase >= RaidPhase.LastCall)
                    color.a = 0.7f + 0.3f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f));
                time.style.color = color;
            }

            DepotDirector depot = DepotDirector.Current;
            ForestDirector forest = ForestDirector.Current;
            QuarryDirector quarry = QuarryDirector.Current;
            OldTownDirector town = OldTownDirector.Current;
            CheckpointDirector checkpoint = CheckpointDirector.Current;
            HarborDirector harbor = HarborDirector.Current;
            PlaceDirector place = PlaceDirector.Current;
            string line = depot != null ? depot.HudLine : forest != null ? forest.HudLine : quarry != null ? quarry.HudLine : town != null ? town.HudLine : checkpoint != null ? checkpoint.HudLine : harbor != null ? harbor.HudLine : place != null ? place.HudLine : "";
            // when the storm takes health nothing else matters
            string storm = StormToll.Current != null ? StormToll.Current.Line : "";
            if (storm != "")
                line = storm;
            bool timetable = show && line != "";
            trains.style.display = timetable ? DisplayStyle.Flex : DisplayStyle.None;
            if (timetable)
            {
                // written a few times a second by the director of the map
                trains.text = line;
                trains.style.top = town != null ? LineTopTown : LineTop;
                trains.style.color = (storm != "" || (depot != null ? depot.HudAlarm : forest != null ? forest.HudAlarm : quarry != null ? quarry.HudAlarm : town != null ? town.HudAlarm : checkpoint != null ? checkpoint.HudAlarm : harbor != null ? harbor.HudAlarm : place != null && place.HudAlarm)) ? Storm : Calm;
            }

            if (banner.style.display == DisplayStyle.Flex && (Time.unscaledTime > bannerUntil || !visible))
                banner.style.display = DisplayStyle.None;
        }

        static void SetRadius(IStyle s, float r) => s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = r;

        static void SetBorder(IStyle s, float w, Color c)
        {
            s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = w;
            s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = c;
        }
    }
}
