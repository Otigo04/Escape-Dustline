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
        const float BannerSeconds = 3.5f, EventSeconds = 6f;
        // a soft bell: something happens on the map
        const string EventSound = "harbor_buoy_bell";

        static readonly Color Calm = new Color(0.93f, 0.91f, 0.84f);
        static readonly Color Warm = new Color(1f, 0.68f, 0.28f);
        static readonly Color Storm = new Color(1f, 0.36f, 0.3f);

        readonly VisualElement pill;
        readonly Label time;
        readonly Label banner;
        // one line of the map under the clock: the next trains (Tungelheim Depot), what is about to end (Old Tungelheim, Checkpoint Zero, Rust Harbor)
        readonly Label trains;
        // the big banner of an event: what happens, and that the maps show where
        readonly VisualElement eventBanner;
        readonly Label eventText, eventHint;
        readonly VisualElement eventIcon;
        float bannerUntil, eventUntil;

        // the running event and how far it is (MinimapView), the last line under the clock
        public string EventLine { get; set; } = "";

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
            trains.style.fontSize = 24f;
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

            eventBanner = new VisualElement { name = "raid-event-banner", pickingMode = PickingMode.Ignore };
            IStyle e = eventBanner.style;
            e.position = Position.Absolute;
            e.top = BannerTop;
            e.left = new Length(50f, LengthUnit.Percent);
            e.translate = new Translate(new Length(-50f, LengthUnit.Percent), 0f);
            e.maxWidth = 860f;
            e.flexDirection = FlexDirection.Row;
            e.alignItems = Align.Center;
            e.backgroundColor = new Color(0.08f, 0.06f, 0.05f, 0.88f);
            e.paddingLeft = 20f;
            e.paddingRight = 34f;
            e.paddingTop = e.paddingBottom = 10f;
            SetRadius(e, 18f);
            SetBorder(e, 4f, Warm);
            eventText = BannerLabel(44f, Warm);
            eventIcon = UiKit.Icon(null);
            eventIcon.style.width = eventIcon.style.height = 104f;
            eventIcon.style.marginRight = 18f;
            eventIcon.style.flexShrink = 0f;
            eventIcon.style.unityBackgroundScaleMode = ScaleMode.ScaleToFit;
            eventBanner.Add(eventIcon);
            var words = new VisualElement { pickingMode = PickingMode.Ignore };
            words.style.flexShrink = 1f;
            words.style.alignItems = Align.Center;
            eventBanner.Add(words);
            words.Add(eventText);
            eventHint = BannerLabel(24f, Calm);
            words.Add(eventHint);
            e.display = DisplayStyle.None;
            parent.Add(eventBanner);

            RaidEscalation.Banner += Show;
            RaidEscalation.EventBanner += ShowEvent;
        }

        static Label BannerLabel(float size, Color color, string text = "")
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.style.fontSize = size;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.color = color;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.marginLeft = label.style.marginRight = label.style.marginTop = label.style.marginBottom = 0f;
            label.style.paddingLeft = label.style.paddingRight = label.style.paddingTop = label.style.paddingBottom = 0f;
            return label;
        }

        public void Dispose()
        {
            RaidEscalation.Banner -= Show;
            RaidEscalation.EventBanner -= ShowEvent;
        }

        // The line of the map and the running event under it. When the first one names the event already, only the distance.
        public static string WithEvent(string line, string mark)
        {
            if (line == "")
                return mark;
            int gap = mark.LastIndexOf("  ", System.StringComparison.Ordinal);
            string name = (gap < 0 ? mark : mark.Substring(0, gap)).TrimStart('!', ' ');
            if (line.IndexOf(name, System.StringComparison.OrdinalIgnoreCase) < 0)
                return line + "\n" + mark;
            return gap < 0 ? line : line + ", " + mark.Substring(gap + 2);
        }

        public void ShowEvent(string text, string icon)
        {
            eventText.text = text;
            Sprite picture = UiKit.UiIcon(icon);
            eventIcon.style.backgroundImage = new StyleBackground(picture);
            eventIcon.style.display = picture != null ? DisplayStyle.Flex : DisplayStyle.None;
            eventBanner.style.display = DisplayStyle.Flex;
            // both banners have the same place
            banner.style.display = DisplayStyle.None;
            eventUntil = Time.unscaledTime + EventSeconds;
            Audio.Sfx.PlayFlat(EventSound, 0.5f);
        }

        public void Show(string text)
        {
            banner.text = text;
            eventBanner.style.display = DisplayStyle.None;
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
            else if (EventLine != "")
                line = WithEvent(line, EventLine);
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
            // a storm or a blackout is everywhere: there is no mark to follow
            eventHint.text = EventLine != "" ? "MAP EVENT, FOLLOW THE ! ON THE MAP" : "MAP EVENT";
            if (eventBanner.style.display == DisplayStyle.Flex && (Time.unscaledTime > eventUntil || !visible))
                eventBanner.style.display = DisplayStyle.None;
        }

        static void SetRadius(IStyle s, float r) => s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = r;

        static void SetBorder(IStyle s, float w, Color c)
        {
            s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = w;
            s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = c;
        }
    }
}
