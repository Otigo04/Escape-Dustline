using System.Collections.Generic;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The raid minimap (UI Toolkit, styles in code): a small player-centered window at the top right and, on a tap,
    // the whole map large in the middle. Shows the player, where he looks, the exits (grey while closed) and where the
    // bosses are (a skull at their home, red while the player sees the boss, grey otherwise, BossMark) and the open spots of the tracked quests (a yellow "!",
    // QuestRaidDirector.Waypoints) and the locked rooms (LockMark: on the small map only those he has the key for); never other enemies or loot.
    // The picture is baked in the editor (Dustline > Bake Minimaps), so the map costs no extra camera at runtime.
    public class MinimapView
    {
        const float SmallSize = 180f;
        const float SmallMeters = 60f;
        const float BigSize = 680f;
        const float Dot = 18f;
        const float Border = 3f;
        // the inside of the frames, where children are placed
        const float SmallInner = SmallSize - 2f * Border;
        const float BigInner = BigSize - 2f * Border;
        static readonly Color Frame = new Color(0.95f, 0.79f, 0.3f, 0.8f);
        static readonly Color Back = new Color(0.1f, 0.09f, 0.08f, 0.9f);
        static readonly Color ExitColor = new Color(0.35f, 0.95f, 0.45f);
        static readonly Color LockedColor = new Color(0.55f, 0.57f, 0.62f);
        static readonly Color PlayerColor = new Color(1f, 0.85f, 0.25f);
        static readonly Color BossColor = new Color(0.92f, 0.2f, 0.16f);
        const float Skull = 26f;
        // quest spots: a yellow "!" like a quest giver, refreshed a few times a second
        static readonly Color QuestColor = new Color(1f, 0.82f, 0.1f);
        const float QuestMark = 30f;
        // the one to go to first is bigger, the others step back
        const float MainQuestScale = 1.45f, OtherQuestScale = 0.8f, OtherQuestOpacity = 0.6f;
        const float QuestScanSeconds = 0.25f;

        readonly MinimapData data;
        readonly Transform player;
        readonly ExtractionZone[] zones;
        readonly VisualElement small, smallMap, smallArrow, big, bigArrow;
        readonly List<VisualElement> smallDots = new List<VisualElement>();
        readonly List<VisualElement> bigDots = new List<VisualElement>();
        readonly List<Label> bigLabels = new List<Label>();
        BossMark[] bossMarks = new BossMark[0];
        readonly List<Dustline.Enemies.RangedEnemy> bosses = new List<Dustline.Enemies.RangedEnemy>();
        const float BossScanSeconds = 0.25f;
        float nextBossScan;
        static readonly RaycastHit[] sightHits = new RaycastHit[16];
        readonly List<VisualElement> smallBosses = new List<VisualElement>();
        readonly List<VisualElement> bigBosses = new List<VisualElement>();
        // the picture that shows: the baked one, or the tunnel of Old Tungelheim
        Vector2 center;
        float size, smallMapPx;
        readonly bool town;
        // Checkpoint Zero: longer than wide, with storeys only in its wall and in The Eye
        readonly bool border;
        // Rust Harbor: the same, with storeys in the freighter, the lighthouse and Boxtown
        readonly bool harbor;
        bool below;
        readonly TunnelMap smallTunnel, bigTunnel;
        readonly VisualElement bigMap;
        readonly TownClockBadge townClock;
        readonly List<VisualElement> smallQuests = new List<VisualElement>();
        readonly List<VisualElement> bigQuests = new List<VisualElement>();
        readonly List<Label> bigQuestLabels = new List<Label>();
        List<Dustline.Quests.QuestRaidDirector.Waypoint> quests = new List<Dustline.Quests.QuestRaidDirector.Waypoint>();
        float nextQuestScan;

        // the locked rooms, one mark each at its first door
        sealed class LockedPlace
        {
            public LockedDoor Door;
            public KeyPlace Key;
            public LockMark Small, Big;
            public Label Name;
        }

        readonly List<LockedPlace> locks = new List<LockedPlace>();
        // under all other marks
        readonly VisualElement smallLocks, bigLocks;
        const float LockScanSeconds = 0.25f;
        float nextLockScan;

        // the storm is everywhere and has no mark
        // an event with a place: its name on the big map, whether it runs and where
        readonly struct EventMark
        {
            public readonly string Label;
            public readonly System.Func<bool> Running;
            public readonly System.Func<Vector3> Place;

            // a way that is open (Kestrel Quarry): another sign and color, and not shown at the edge when it is far away
            public readonly bool Way;

            public EventMark(string label, System.Func<bool> running, System.Func<Vector3> place, bool way = false)
            {
                Label = label;
                Running = running;
                Place = place;
                Way = way;
            }
        }

        // more called crates than this are never full at once
        const int CalledCrates = 4;
        List<EventMark> events;
        static readonly Color EventColor = new Color(1f, 0.5f, 0.15f), WayColor = new Color(0.9f, 0.86f, 0.76f);
        VisualElement[] smallEvents, bigEvents;
        readonly List<Label> bigEventLabels = new List<Label>();

        // maps with upper floors: marks on another storey are faint, a badge shows the player's own (hidden on the ground)
        const float OtherStorey = 0.35f;
        readonly Label floorBadge;
        readonly Label caption, hint;
        int shownFloor;

        public VisualElement Root => small;
        public bool BigOpen => big.style.display == DisplayStyle.Flex;

        // null if the scene has no baked map
        public static MinimapView Create(VisualElement parent, string sceneName, Transform player, ExtractionZone[] zones)
        {
            MinimapData data = MinimapData.Load(sceneName);
            if (data == null || data.Map == null || player == null)
                return null;
            return new MinimapView(parent, data, player, zones, sceneName);
        }

        MinimapView(VisualElement parent, MinimapData data, Transform player, ExtractionZone[] zones, string sceneName)
        {
            this.data = data;
            this.player = player;
            this.zones = zones ?? new ExtractionZone[0];
            FindBosses(sceneName);
            // a small map fits the window whole
            center = data.Center;
            size = data.Size;
            smallMapPx = PxFor(size);
            town = sceneName == OldTownPlan.SceneName;
            border = sceneName == CheckpointPlan.SceneName;
            harbor = sceneName == HarborPlan.SceneName;

            // small: left of the backpack button (132 wide at right 0, top 0)
            small = Panel(SmallSize);
            small.name = "minimap";
            small.style.right = 150f;
            small.style.top = 0f;
            small.style.overflow = Overflow.Hidden;
            small.RegisterCallback<PointerDownEvent>(e =>
            {
                SetBig(true);
                e.StopPropagation();
            });

            smallMap = MapImage(smallMapPx);
            small.Add(smallMap);
            if (town)
            {
                smallTunnel = new TunnelMap(PxFor(TunnelMap.SizeFor(data.Yaw)), data.Yaw);
                smallTunnel.style.display = DisplayStyle.None;
                small.Add(smallTunnel);
            }
            small.Add(smallLocks = Sheet());
            foreach (ExtractionZone _ in this.zones)
                smallDots.Add(AddDot(small));
            foreach (BossMark _ in bossMarks)
                smallBosses.Add(AddSkull(small));
            smallArrow = new Arrow(PlayerColor);
            Center(smallArrow, 30f, SmallInner * 0.5f, SmallInner * 0.5f);
            small.Add(smallArrow);
            floorBadge = FloorBadge();
            small.Add(floorBadge);
            parent.Add(small);
            if (town)
                parent.Add(townClock = new TownClockBadge(RaidClockView.Right, RaidClockView.LineTop, 140f));

            // big: the whole map in the middle, the game goes on underneath
            big = Panel(BigSize);
            big.name = "minimap-big";
            big.style.left = new Length(50f, LengthUnit.Percent);
            big.style.top = new Length(50f, LengthUnit.Percent);
            big.style.marginLeft = -BigSize * 0.5f;
            big.style.marginTop = -BigSize * 0.5f;
            big.style.display = DisplayStyle.None;
            big.RegisterCallback<PointerDownEvent>(e =>
            {
                SetBig(false);
                e.StopPropagation();
            });
            big.Add(bigMap = MapImage(BigInner));
            if (town)
            {
                bigTunnel = new TunnelMap(BigInner, data.Yaw);
                bigTunnel.style.display = DisplayStyle.None;
                big.Add(bigTunnel);
            }
            big.Add(bigLocks = Sheet());
            foreach (ExtractionZone zone in this.zones)
            {
                VisualElement dot = AddDot(big);
                var label = new Label(ExitName(zone)) { pickingMode = PickingMode.Ignore };
                label.style.position = Position.Absolute;
                label.style.left = Dot + 4f;
                label.style.top = -8f;
                label.style.fontSize = 22f;
                label.style.unityFontStyleAndWeight = FontStyle.Bold;
                label.style.color = new Color(0.9f, 1f, 0.9f);
                label.style.textShadow = new TextShadow { offset = new Vector2(2f, 2f), color = new Color(0f, 0f, 0f, 0.8f) };
                label.style.whiteSpace = WhiteSpace.NoWrap;
                Plate(label);
                dot.Add(label);
                bigDots.Add(dot);
                bigLabels.Add(label);
            }

            foreach (BossMark _ in bossMarks)
                bigBosses.Add(AddSkull(big));

            bigArrow = new Arrow(PlayerColor);
            Center(bigArrow, 34f, 0f, 0f);
            big.Add(bigArrow);
            hint = new Label("Tap to close") { pickingMode = PickingMode.Ignore };
            hint.style.position = Position.Absolute;
            hint.style.bottom = 8f;
            hint.style.right = 14f;
            hint.style.fontSize = 22f;
            hint.style.color = new Color(1f, 1f, 1f, 0.7f);
            big.Add(hint);
            big.Add(caption = Caption());
            parent.Add(big);

            PlaceBigDots();
        }

        static float PxFor(float meters) => SmallInner * meters / Mathf.Min(SmallMeters, meters);

        // Down into the tunnel of Old Tungelheim or up again: another picture with other marks.
        void ShowTunnel(bool on)
        {
            below = on;
            center = on ? TunnelMap.Center : data.Center;
            size = on ? TunnelMap.SizeFor(data.Yaw) : data.Size;
            smallMapPx = PxFor(size);
            smallMap.style.display = bigMap.style.display = on ? DisplayStyle.None : DisplayStyle.Flex;
            smallTunnel.style.display = bigTunnel.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            PlaceBigDots();
        }

        // Where a mark is shown. On every map but Old Tungelheim simply at its place; there one in the other world is left
        // out, or (through) shown at the stair that leads to it.
        bool MarkAt(Vector3 mark, bool through, out Vector3 at)
        {
            at = mark;
            return !town || OldTownPathsMath.Mark(mark, player.position, through, out at);
        }

        // The exit in the tunnel is shown at a stair, those of the town are not shown down there.
        bool ZoneAt(ExtractionZone zone, out Vector3 at) => MarkAt(zone.transform.position, !below, out at);

        public void SetVisible(bool visible)
        {
            small.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            townClock?.Tick(visible);
            if (!visible)
                SetBig(false);
        }

        // Words on the big map itself, at its lower edge (null: none). It covers the left side of the screen, where the
        // tutorial talks otherwise.
        public void SetCaption(string words)
        {
            caption.text = words ?? string.Empty;
            caption.style.display = string.IsNullOrEmpty(words) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        static Label Caption()
        {
            var label = new Label { name = "minimap-caption", pickingMode = PickingMode.Ignore };
            label.AddToClassList("guide-text-label");
            label.style.position = Position.Absolute;
            label.style.left = label.style.right = label.style.bottom = 0f;
            label.style.paddingLeft = label.style.paddingRight = 20f;
            label.style.paddingTop = label.style.paddingBottom = 10f;
            label.style.backgroundColor = new Color(0.08f, 0.07f, 0.06f, 1f);
            label.style.display = DisplayStyle.None;
            return label;
        }

        public void SetBig(bool open)
        {
            big.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            if (!open)
                return;
            big.BringToFront();
            // the marks that move are in place from the first frame on
            Tick();
        }

        public void Tick()
        {
            if (player == null)
                return;

            if (town && OldTownPlan.InTunnel(player.position) != below)
                ShowTunnel(!below);
            Vector2 p = MinimapMath.WorldToMap(player.position, center, size, data.Yaw);
            float heading = MinimapMath.Heading(player.forward, data.Yaw);

            // the relay hall of Signal Mountain jams it: hardly anything to see, and it flickers
            SignalDirector signal = SignalDirector.Current;
            if (signal != null)
                small.style.opacity = signal.Jams ? 0.16f + 0.14f * Mathf.PerlinNoise(Time.unscaledTime * 7f, 0.3f) : 1f;

            // the map slides under the arrow in the middle of the small window
            float half = SmallInner * 0.5f;
            (below ? smallTunnel : smallMap).style.translate = new Translate(half - p.x * smallMapPx, half - (1f - p.y) * smallMapPx);
            smallArrow.style.rotate = new Rotate(heading);

            for (int i = 0; i < zones.Length; i++)
            {
                ExtractionZone zone = zones[i];
                VisualElement dot = smallDots[i];
                Vector3 zoneAt = default;
                if (zone == null || !ZoneAt(zone, out zoneAt))
                {
                    dot.style.display = DisplayStyle.None;
                    continue;
                }
                if (town)
                    dot.style.display = DisplayStyle.Flex;

                Vector2 z = MinimapMath.WorldToMap(zoneAt, center, size, data.Yaw);
                var offset = new Vector2((z.x - p.x) * smallMapPx, -(z.y - p.y) * smallMapPx);
                offset = MinimapMath.ClampToSquare(offset, half - Dot * 0.5f - 2f, out bool clamped);
                dot.style.translate = new Translate(half + offset.x - Dot * 0.5f, half + offset.y - Dot * 0.5f);
                dot.style.backgroundColor = zone.IsOpen ? ExitColor : LockedColor;
                dot.style.opacity = (clamped ? 0.75f : 1f) * StoreyOpacity(zoneAt);
            }

            LookForBosses();
            for (int i = 0; i < bossMarks.Length; i++)
            {
                VisualElement skull = smallBosses[i];
                bool alive = BossShown(i, out Vector3 bossAt);
                skull.style.display = bigBosses[i].style.display = alive ? DisplayStyle.Flex : DisplayStyle.None;
                if (!alive)
                    continue;
                ((SkullMark)skull).Show(bossMarks[i].Seen);
                ((SkullMark)bigBosses[i]).Show(bossMarks[i].Seen);
                Vector2 b = MinimapMath.WorldToMap(bossAt, center, size, data.Yaw);
                var offset = new Vector2((b.x - p.x) * smallMapPx, -(b.y - p.y) * smallMapPx);
                offset = MinimapMath.ClampToSquare(offset, half - Skull * 0.5f - 2f, out bool clamped);
                skull.style.translate = new Translate(half + offset.x - Skull * 0.5f, half + offset.y - Skull * 0.5f);
                skull.style.opacity = (clamped ? 0.75f : 1f) * StoreyOpacity(bossAt);
                if (BigOpen)
                    bigBosses[i].style.translate = new Translate(b.x * BigInner - Skull * 0.5f, (1f - b.y) * BigInner - Skull * 0.5f);
            }

            TickQuests(p, half);
            TickEvents(p, half);
            TickLocks(p, half);
            TickFloor();

            if (BigOpen)
            {
                bigArrow.style.translate = new Translate(p.x * BigInner, (1f - p.y) * BigInner);
                bigArrow.style.rotate = new Rotate(heading);
                for (int i = 0; i < zones.Length; i++)
                {
                    if (zones[i] == null)
                        continue;
                    bigDots[i].style.backgroundColor = zones[i].IsOpen ? ExitColor : LockedColor;
                    string status = zones[i].Status;
                    bigLabels[i].text = string.IsNullOrEmpty(status) ? ExitName(zones[i]) : $"{ExitName(zones[i])} ({status})";
                }
                PlaceNames();
            }
        }

        bool BossShown(int i, out Vector3 at)
        {
            at = default;
            Dustline.Enemies.RangedEnemy boss = bosses[i];
            if (boss == null || boss.Health == null || boss.Health.IsDead)
                return false;
            return MarkAt(bossMarks[i].Home, false, out at);
        }

        void LookForBosses()
        {
            if (Time.unscaledTime < nextBossScan)
                return;
            nextBossScan = Time.unscaledTime + BossScanSeconds;
            for (int i = 0; i < bossMarks.Length; i++)
            {
                Dustline.Enemies.RangedEnemy boss = bosses[i];
                // whoever has dived or vanished switches his Health off
                bossMarks[i].Seen = boss != null && boss.Health != null && boss.Health.enabled && !boss.Health.IsDead && InSight(boss);
            }
        }

        // On the screen, and nothing but people between him and the player.
        bool InSight(Dustline.Enemies.RangedEnemy boss)
        {
            Vector3 way = boss.transform.position - player.position;
            float far = way.magnitude;
            if (far < 0.01f)
                return true;
            Camera camera = Camera.main;
            if (camera == null || !boss.InPicture(camera))
                return false;
            int count = Physics.RaycastNonAlloc(player.position, way / far, sightHits, far, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (sightHits[i].collider.GetComponentInParent<Dustline.Combat.Health>() == null)
                    return false;
            return true;
        }

        // 1 on the player's storey (and always on flat maps), faint above and below. Marks lie on the ground.
        float StoreyOpacity(Vector3 mark) => Storeys.Same(mark.y, Storeys.Feet(player)) ? 1f : OtherStorey;

        void TickFloor()
        {
            int floor = FloorTracker.Current != null ? FloorTracker.Current.Floor : 0;
            if (floor == shownFloor)
                return;
            shownFloor = floor;
            floorBadge.text = border ? BorderFloor(player.position, floor) : harbor ? HarborFloor(player.position, floor) : "F" + floor;
            floorBadge.style.display = floor > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Checkpoint Zero: the badge says what one is in, the top of the wall has a name of its own.
        public static string BorderFloor(Vector3 at, int floor) =>
            floor <= 0 ? "" : CheckpointPlan.SectionAt(at.x, at.z) == null ? "EYE F" + floor : floor >= 2 ? "WALL TOP" : "WALL F" + floor;

        // Checkpoint Zero, behind the name of a mark on the big map: it does not lie on the ground.
        public static string BorderStorey(Vector3 mark)
        {
            int floor = Mathf.RoundToInt(mark.y / Storeys.Height);
            return floor <= 0 ? "" : floor == 1 ? " (upstairs)" : " (wall top)";
        }

        // Rust Harbor: what one is in and how high.
        public static string HarborFloor(Vector3 at, int floor)
        {
            if (floor <= 0)
                return "";
            if (HarborPlan.Freighter.Contains(new Vector2(at.x, at.z)))
                return floor == 1 ? "DECK" : "BRIDGE";
            return InLighthouse(at) ? floor == 1 ? "WATCH ROOM" : "LAMP ROOM" : "UPSTAIRS";
        }

        public static string HarborStorey(Vector3 mark)
        {
            string floor = HarborFloor(mark, Mathf.RoundToInt(mark.y / Storeys.Height));
            return floor == "" ? "" : " (" + floor.ToLowerInvariant() + ")";
        }

        static bool InLighthouse(Vector3 at)
        {
            float x = at.x - HarborPlan.LighthouseAt.x, z = at.z - HarborPlan.LighthouseAt.z, r = HarborPlan.LighthouseRadius + 1f;
            return x * x + z * z < r * r;
        }

        string StoreyName(Vector3 mark) => border ? BorderStorey(mark) : harbor ? HarborStorey(mark) : "";

        // A name beside a mark on the right half of the map starts on its left. x: the mark on the map, 0 to 1.
        const float NamesTurn = 0.6f;

        // The rooms KeyDirector has really shut. It makes the doors when the scene has loaded, maybe after this view.
        void TickLocks(Vector2 p, float half)
        {
            if (Time.unscaledTime >= nextLockScan)
            {
                nextLockScan = Time.unscaledTime + LockScanSeconds;
                ScanLocks();
            }

            foreach (LockedPlace place in locks)
            {
                bool shut = place.Door != null && place.Door.IsLocked && MarkAt(place.Door.Place, false, out _);
                LockLook near = LockMark.For(shut, place.Key, false);
                if (near != LockLook.None || BigOpen && shut)
                {
                    Vector3 at = place.Door.Place;
                    Vector2 q = MinimapMath.WorldToMap(at, center, size, data.Yaw);
                    // never at the edge of the small map, that belongs to the exits, quests and bosses
                    var offset = new Vector2((q.x - p.x) * smallMapPx, -(q.y - p.y) * smallMapPx);
                    MinimapMath.ClampToSquare(offset, half - LockMark.Size * 0.5f, out bool away);
                    if (away)
                        near = LockLook.None;
                    place.Small.style.translate = new Translate(half + offset.x - LockMark.Size * 0.5f, half + offset.y - LockMark.Size * 0.5f);
                    place.Small.style.opacity = StoreyOpacity(at);
                    if (BigOpen)
                    {
                        place.Big.style.translate = new Translate(q.x * BigInner - LockMark.Size * 0.5f, (1f - q.y) * BigInner - LockMark.Size * 0.5f);
                        place.Name.style.color = place.Key != KeyPlace.None ? LockMark.KeyColor : LockMark.LockColor;
                    }
                }
                place.Small.Show(near);
                place.Big.Show(LockMark.For(shut, place.Key, true));
            }

        }

        // what no name may lie on: names that have their place, and with them the marks
        readonly List<Rect> names = new List<Rect>(), taken = new List<Rect>();
        readonly Dictionary<Label, int> sides = new Dictionary<Label, int>();

        // All names of the big map share the room. The exits choose first, then quests, events and the locked rooms. A name
        // stays on its side as long as that is free, so nothing jumps while a countdown runs.
        void PlaceNames()
        {
            names.Clear();
            taken.Clear();
            Block(hint);
            Block(caption);
            for (int i = 0; i < zones.Length; i++)
                if (zones[i] != null)
                    TakeMark(bigDots[i], Dot);
            foreach (VisualElement mark in bigQuests)
                TakeMark(mark, QuestMark);
            if (bigEvents != null)
                foreach (VisualElement mark in bigEvents)
                    TakeMark(mark, QuestMark);
            foreach (VisualElement mark in bigBosses)
                TakeMark(mark, Skull);
            foreach (LockedPlace place in locks)
                TakeMark(place.Big, LockMark.Size);

            for (int i = 0; i < zones.Length; i++)
                if (zones[i] != null)
                    PlaceName(bigLabels[i], bigDots[i], Dot, true);
            for (int i = 0; i < bigQuests.Count; i++)
                PlaceName(bigQuestLabels[i], bigQuests[i], QuestMark, true);
            if (bigEvents != null)
                for (int i = 0; i < bigEvents.Length; i++)
                    PlaceName(bigEventLabels[i], bigEvents[i], QuestMark, true);
            foreach (LockedPlace place in locks)
                PlaceName(place.Name, place.Big, LockMark.Size, false);
        }

        void Block(VisualElement words)
        {
            Rect at = words.layout;
            if (words.style.display == DisplayStyle.None || float.IsNaN(at.width) || at.width <= 0f)
                return;
            names.Add(at);
            taken.Add(at);
        }

        static bool Shown(VisualElement mark) => mark.style.display != DisplayStyle.None;

        // The square of a mark on the map, its scale included.
        static Rect SquareOf(VisualElement mark, float size, out float scale)
        {
            Translate moved = mark.style.translate.value;
            scale = mark.style.scale.keyword == StyleKeyword.Undefined ? mark.style.scale.value.value.x : 1f;
            float side = size * scale;
            return new Rect(moved.x.value + (size - side) * 0.5f, moved.y.value + (size - side) * 0.5f, side, side);
        }

        void TakeMark(VisualElement mark, float size)
        {
            if (!Shown(mark))
                return;
            Rect at = SquareOf(mark, size, out _);
            // a little smaller than drawn, so its own name may touch it
            taken.Add(new Rect(at.x + 1f, at.y + 1f, at.width - 2f, at.height - 2f));
        }

        // must: the name shows even where there is no room, the others stay away then.
        void PlaceName(Label label, VisualElement mark, float size, bool must)
        {
            Rect layout = label.layout;
            if (!Shown(mark) || label.text.Length == 0 || float.IsNaN(layout.width) || layout.width <= 0f)
                return;
            Rect at = SquareOf(mark, size, out float scale);
            // as wide as the widest mark: an exit and a stair can share one spot
            float around = Mathf.Max(at.width, QuestMark);
            Vector2 corner = at.center - new Vector2(around, around) * 0.5f, words = layout.size * scale;
            if (!sides.TryGetValue(label, out int side))
                side = at.center.x > NamesTurn * BigInner ? MinimapMath.LeftSide : MinimapMath.RightSide;
            var frame = new Rect(0f, 0f, BigInner, BigInner);
            int free = MinimapMath.FreeSide(corner, around, words, side, taken, frame, out Rect rect);
            // rather on a mark than on another name
            if (free < 0 && must)
                free = MinimapMath.FreeSide(corner, around, words, side, names, frame, out rect);
            label.style.visibility = free < 0 && !must ? Visibility.Hidden : Visibility.Visible;
            if (free < 0 && !must)
                return;
            if (free < 0)
                rect = new Rect(MinimapMath.Corner(corner, around, words, free = side), words);
            sides[label] = free;
            label.style.left = (rect.x - at.x) / scale;
            label.style.top = (rect.y - at.y) / scale;
            names.Add(rect);
            taken.Add(rect);
        }

        void ScanLocks()
        {
            foreach (LockedDoor door in LockedDoor.Active)
            {
                if (!door.IsLocked || door.Room == null || locks.Exists(l => l.Door != null && l.Door.Room == door.Room))
                    continue;
                var place = new LockedPlace { Door = door, Small = new LockMark(), Big = new LockMark(), Name = MarkLabel(door.Room.KeyName + StoreyName(door.Place), LockMark.LockColor) };
                place.Name.style.fontSize = 18f;
                place.Big.Add(place.Name);
                smallLocks.Add(place.Small);
                bigLocks.Add(place.Big);
                locks.Add(place);
            }

            RaidManager manager = RaidManager.Instance;
            if (locks.Count == 0 || manager == null || manager.PlayerInventory == null || Dustline.Save.GameSession.Current == null)
                return;
            foreach (LockedPlace place in locks)
                if (place.Door != null)
                    place.Key = LockRules.Find(place.Door.Room.Key, Dustline.Save.GameSession.Current.Keys, manager.PlayerInventory.Inventory, manager.Safe);
        }

        // An empty layer over the whole map.
        static VisualElement Sheet()
        {
            var sheet = new VisualElement { pickingMode = PickingMode.Ignore };
            sheet.style.position = Position.Absolute;
            sheet.style.left = sheet.style.top = sheet.style.right = sheet.style.bottom = 0f;
            return sheet;
        }

        static Label FloorBadge()
        {
            var badge = new Label { pickingMode = PickingMode.Ignore };
            badge.style.position = Position.Absolute;
            badge.style.left = 8f;
            badge.style.bottom = 8f;
            badge.style.paddingLeft = badge.style.paddingRight = 10f;
            badge.style.paddingTop = badge.style.paddingBottom = 2f;
            badge.style.fontSize = 24f;
            badge.style.unityFontStyleAndWeight = FontStyle.Bold;
            badge.style.color = PlayerColor;
            badge.style.backgroundColor = Back;
            SetBorder(badge, 2f, Frame, 8f);
            badge.style.display = DisplayStyle.None;
            return badge;
        }

        // The yellow "!" marks of the tracked quests' open spots, on both maps (the big one with the quest name).
        void TickQuests(Vector2 p, float half)
        {
            if (Time.unscaledTime >= nextQuestScan)
            {
                nextQuestScan = Time.unscaledTime + QuestScanSeconds;
                var director = Dustline.Quests.QuestRaidDirector.Current;
                quests = director != null ? director.Waypoints : new List<Dustline.Quests.QuestRaidDirector.Waypoint>();
                while (smallQuests.Count < quests.Count)
                {
                    smallQuests.Add(AddQuestMark(small, smallArrow, QuestColor));
                    VisualElement mark = AddQuestMark(big, bigArrow, QuestColor);
                    Label label = MarkLabel("", QuestColor);
                    mark.Add(label);
                    bigQuests.Add(mark);
                    bigQuestLabels.Add(label);
                }
                for (int i = 0; i < quests.Count; i++)
                {
                    float scale = quests[i].Main ? MainQuestScale : OtherQuestScale;
                    smallQuests[i].style.scale = bigQuests[i].style.scale = new Scale(new Vector2(scale, scale));
                    bigQuests[i].style.opacity = quests[i].Main ? 1f : OtherQuestOpacity;
                }
            }

            for (int i = 0; i < smallQuests.Count; i++)
            {
                bool shown = i < quests.Count;
                smallQuests[i].style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
                bigQuests[i].style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
                if (!shown)
                    continue;

                MarkAt(quests[i].Position, true, out Vector3 questAt);
                Vector2 q = MinimapMath.WorldToMap(questAt, center, size, data.Yaw);
                var offset = new Vector2((q.x - p.x) * smallMapPx, -(q.y - p.y) * smallMapPx);
                offset = MinimapMath.ClampToSquare(offset, half - QuestMark * 0.5f * (quests[i].Main ? MainQuestScale : 1f) - 2f, out bool clamped);
                smallQuests[i].style.translate = new Translate(half + offset.x - QuestMark * 0.5f, half + offset.y - QuestMark * 0.5f);
                // pulses at the edge, so the way out of the small window is easy to spot
                smallQuests[i].style.opacity = !quests[i].Main ? OtherQuestOpacity
                    : clamped ? 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) : StoreyOpacity(questAt);

                if (BigOpen)
                {
                    bigQuests[i].style.translate = new Translate(q.x * BigInner - QuestMark * 0.5f, (1f - q.y) * BigInner - QuestMark * 0.5f);
                    bigQuestLabels[i].text = quests[i].Label + StoreyName(questAt);
                }
            }
        }

        // The events of the map that have a place. Empty on a map without events of its own.
        static List<EventMark> EventsHere()
        {
            var marks = new List<EventMark>();
            HarvestDirector harvest = HarvestDirector.Current;
            if (harvest != null)
                foreach (HarvestEvent kind in System.Enum.GetValues(typeof(HarvestEvent)))
                    if (HarvestEventPlan.MapLabel(kind) != "")
                        marks.Add(new EventMark(HarvestEventPlan.MapLabel(kind), () => harvest.IsRunning(kind), () => harvest.PlaceOf(kind)));
            IndustrialDirector industrial = IndustrialDirector.Current;
            if (industrial != null)
                foreach (IndustrialEvent kind in System.Enum.GetValues(typeof(IndustrialEvent)))
                    if (IndustrialEventPlan.MapLabel(kind) != "")
                        marks.Add(new EventMark(IndustrialEventPlan.MapLabel(kind), () => industrial.IsRunning(kind), () => IndustrialDirector.PlaceOf(kind)));
            DepotDirector depot = DepotDirector.Current;
            if (depot != null)
                foreach (DepotEvent kind in System.Enum.GetValues(typeof(DepotEvent)))
                    if (DepotEventPlan.MapLabel(kind) != "")
                        marks.Add(new EventMark(DepotEventPlan.MapLabel(kind), () => depot.IsRunning(kind), () => depot.PlaceOf(kind)));
            ForestDirector forest = ForestDirector.Current;
            if (forest != null)
                foreach (ForestEvent kind in System.Enum.GetValues(typeof(ForestEvent)))
                    if (ForestEventPlan.MapLabel(kind) != "")
                        marks.Add(new EventMark(ForestEventPlan.MapLabel(kind), () => forest.IsRunning(kind), () => forest.PlaceOf(kind)));
            QuarryDirector quarry = QuarryDirector.Current;
            if (quarry != null)
            {
                foreach (QuarryEvent kind in System.Enum.GetValues(typeof(QuarryEvent)))
                    marks.Add(new EventMark(QuarryEventPlan.MapLabel(kind), () => quarry.IsRunning(kind), () => quarry.PlaceOf(kind)));
                QuarryBlasts blasts = quarry.Blasts;
                for (int i = 0; i < blasts.Count; i++)
                {
                    int site = i;
                    marks.Add(new EventMark("Blast", () => blasts.StateOf(site) == BlastState.Counting, () => blasts.PlaceOf(site)));
                    marks.Add(new EventMark("Open way", () => blasts.StateOf(site) == BlastState.Open, () => blasts.PlaceOf(site), true));
                }
            }
            OldTownDirector oldTown = OldTownDirector.Current;
            if (oldTown != null)
            {
                foreach (OldTownEvent kind in System.Enum.GetValues(typeof(OldTownEvent)))
                    marks.Add(new EventMark(OldTownEventPlan.MapLabel(kind), () => oldTown.IsRunning(kind), () => oldTown.PlaceOf(kind)));
                foreach (HourDoor door in OldTownPaths.Current.Doors)
                    marks.Add(new EventMark("Hour door", () => door.InTime, () => door.Place));
                // both ends of the tunnel stairs; the one in the other world does not show
                foreach (OldTownPlan.TunnelStair stair in OldTownPlan.Stairs)
                {
                    marks.Add(new EventMark(stair.Name, () => true, () => stair.Town, true));
                    marks.Add(new EventMark(stair.Name, () => true, () => stair.Below, true));
                }
            }
            CheckpointDirector checkpoint = CheckpointDirector.Current;
            if (checkpoint != null)
            {
                foreach (CheckpointEvent kind in System.Enum.GetValues(typeof(CheckpointEvent)))
                    marks.Add(new EventMark(CheckpointEventPlan.MapLabel(kind), () => checkpoint.IsRunning(kind), () => checkpoint.PlaceOf(kind)));
                // the offices that stamp a visa, as long as he needs one
                foreach (Vector3 desk in CheckpointPlan.VisaDesks)
                    marks.Add(new EventMark("Exit visa" + BorderStorey(desk), () => !VisaDesk.Granted, () => desk, true));
            }
            MineDirector mine = MineDirector.Current;
            if (mine != null)
                foreach (MineEvent kind in System.Enum.GetValues(typeof(MineEvent)))
                    if (MineEventPlan.MapLabel(kind) != "")
                        marks.Add(new EventMark(MineEventPlan.MapLabel(kind), () => mine.IsRunning(kind), () => mine.PlaceOf(kind)));
            // Valeria and the Suburbs
            PlaceDirector place = PlaceDirector.Current;
            if (place != null)
                for (int i = 0; i < place.Count; i++)
                {
                    int kind = i;
                    marks.Add(new EventMark(place.MapLabel(kind), () => place.IsRunning(kind), () => place.PlaceOf(kind)));
                }
            HarborDirector docks = HarborDirector.Current;
            if (docks != null)
            {
                foreach (HarborEvent kind in System.Enum.GetValues(typeof(HarborEvent)))
                    marks.Add(new EventMark(HarborEventPlan.MapLabel(kind), () => docks.IsRunning(kind), () => docks.PlaceOf(kind)));
                // the boats to drive, where they lie now
                for (int i = 0; i < HarborPlan.BoatsAt.Length; i++)
                {
                    int number = i;
                    marks.Add(new EventMark("Boat", () => BoatOf(number) is HarborBoat lies && !lies.Ridden, () => BoatOf(number).transform.position, true));
                }
                // what brings the pilot boat, as long as it is dark
                marks.Add(new EventMark("Light the lamp" + HarborStorey(HarborPlan.LampSwitch), () => !LighthouseLamp.Lit, () => HarborPlan.LampSwitch, true));
            }
            // crates the player called with a radio, until they are empty
            for (int i = 0; i < CalledCrates; i++)
            {
                int number = i;
                marks.Add(new EventMark("Your drop", () => SupplyPlane.CalledAt(number, out _), () => SupplyPlane.CalledAt(number, out Vector3 at) ? at : default));
            }
            return marks;
        }

        static HarborBoat BoatOf(int number)
        {
            HarborBoats boats = HarborPaths.Current != null ? HarborPaths.Current.Boats : null;
            return boats != null && number < boats.Boats.Count ? boats.Boats[number] : null;
        }

        // The running event closest to the player with its distance, for the line under the raid clock. Empty: nothing runs.
        public string EventLine { get; private set; } = "";
        float nextEventLine;

        void WriteEventLine()
        {
            if (Time.unscaledTime < nextEventLine)
                return;
            nextEventLine = Time.unscaledTime + 0.25f;
            EventLine = "";
            RaidManager manager = RaidManager.Instance;
            if (manager == null || manager.Player == null)
                return;
            Vector3 here = manager.Player.transform.position;
            float best = float.MaxValue;
            foreach (EventMark mark in events)
            {
                if (mark.Way || !mark.Running())
                    continue;
                Vector3 to = mark.Place() - here;
                to.y = 0f;
                if (to.magnitude >= best)
                    continue;
                best = to.magnitude;
                EventLine = EventText(mark.Label, best);
            }
        }

        // "! Hay cart  84 m", without a distance for one that stands next to it
        public static string EventText(string label, float meters) => meters < 8f ? "! " + label : $"! {label}  {Mathf.RoundToInt(meters)} m";

        // An orange "!" on both maps for every running event. Asked every frame: the combine drives.
        void TickEvents(Vector2 p, float half)
        {
            if (events == null)
            {
                // the directors create themselves when the scene has loaded, maybe after this view
                if ((PlaceDirector.Current == null || PlaceDirector.Current.Count == 0) && HarvestDirector.Current == null && IndustrialDirector.Current == null && DepotDirector.Current == null && ForestDirector.Current == null &&
                    (QuarryDirector.Current == null || QuarryDirector.Current.Blasts == null) &&
                    CheckpointDirector.Current == null && MineDirector.Current == null && (HarborDirector.Current == null || HarborPaths.Current == null) &&
                    (OldTownDirector.Current == null || OldTownPaths.Current == null || OldTownPaths.Current.Doors.Count == 0))
                    return;
                events = EventsHere();
                smallEvents = new VisualElement[events.Count];
                bigEvents = new VisualElement[events.Count];
                for (int i = 0; i < events.Count; i++)
                {
                    Color color = events[i].Way ? WayColor : EventColor;
                    string sign = events[i].Way ? "^" : "!";
                    smallEvents[i] = AddQuestMark(small, smallArrow, color, sign);
                    bigEvents[i] = AddQuestMark(big, bigArrow, color, sign);
                    Label name = MarkLabel(events[i].Label, color);
                    bigEvents[i].Add(name);
                    bigEventLabels.Add(name);
                }
            }

            WriteEventLine();
            for (int i = 0; i < events.Count; i++)
            {
                bool shown = events[i].Running() && MarkAt(events[i].Place(), false, out _);
                smallEvents[i].style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
                bigEvents[i].style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
                if (!shown)
                    continue;
                Vector2 q = MinimapMath.WorldToMap(events[i].Place(), center, size, data.Yaw);
                var offset = new Vector2((q.x - p.x) * smallMapPx, -(q.y - p.y) * smallMapPx);
                offset = MinimapMath.ClampToSquare(offset, half - QuestMark * 0.5f - 2f, out bool clamped);
                smallEvents[i].style.translate = new Translate(half + offset.x - QuestMark * 0.5f, half + offset.y - QuestMark * 0.5f);
                if (clamped && events[i].Way)
                    smallEvents[i].style.display = DisplayStyle.None;
                smallEvents[i].style.opacity = clamped ? 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) : border || harbor ? StoreyOpacity(events[i].Place()) : 1f;
                if (BigOpen)
                {
                    bigEvents[i].style.translate = new Translate(q.x * BigInner - QuestMark * 0.5f, (1f - q.y) * BigInner - QuestMark * 0.5f);
                }
            }
        }

        static Label MarkLabel(string text, Color color)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.style.position = Position.Absolute;
            label.style.left = QuestMark + 4f;
            label.style.top = -2f;
            label.style.fontSize = 22f;
            label.style.color = color;
            label.style.textShadow = new TextShadow { offset = new Vector2(2f, 2f), color = new Color(0f, 0f, 0f, 0.8f) };
            label.style.whiteSpace = WhiteSpace.NoWrap;
            Plate(label);
            return label;
        }

        // A dark plate under a name: the pictures of the maps go from night streets to bright snow (Blackpine Forest), where
        // light words with a shadow alone could not be read.
        public static readonly Color PlateColor = new Color(0.05f, 0.06f, 0.08f, 0.78f);

        static void Plate(Label label)
        {
            label.style.backgroundColor = PlateColor;
            label.style.paddingLeft = label.style.paddingRight = 6f;
            label.style.paddingTop = label.style.paddingBottom = 1f;
            label.style.marginLeft = label.style.marginRight = label.style.marginTop = label.style.marginBottom = 0f;
            label.style.borderTopLeftRadius = label.style.borderTopRightRadius = label.style.borderBottomLeftRadius = label.style.borderBottomRightRadius = 5f;
        }

        // under the player arrow, so the arrow stays on top when the player stands on the spot
        static VisualElement AddQuestMark(VisualElement parent, VisualElement below, Color color, string sign = "!")
        {
            var mark = new VisualElement { pickingMode = PickingMode.Ignore };
            mark.style.position = Position.Absolute;
            mark.style.left = 0f;
            mark.style.top = 0f;
            mark.style.width = QuestMark;
            mark.style.height = QuestMark;
            mark.style.backgroundColor = color;
            mark.style.alignItems = Align.Center;
            mark.style.justifyContent = Justify.Center;
            SetBorder(mark, 3f, new Color(0.25f, 0.16f, 0f), QuestMark * 0.5f);
            var bang = new Label(sign) { pickingMode = PickingMode.Ignore };
            bang.style.fontSize = 24f;
            bang.style.unityFontStyleAndWeight = FontStyle.Bold;
            bang.style.color = new Color(0.15f, 0.1f, 0f);
            bang.style.marginLeft = 0f;
            bang.style.marginRight = 0f;
            bang.style.marginTop = 0f;
            bang.style.marginBottom = 0f;
            bang.style.paddingLeft = 0f;
            bang.style.paddingRight = 0f;
            bang.style.paddingTop = 0f;
            bang.style.paddingBottom = 0f;
            bang.style.unityTextAlign = TextAnchor.MiddleCenter;
            mark.Add(bang);
            int index = below != null && below.parent == parent ? parent.IndexOf(below) : parent.childCount;
            parent.Insert(index, mark);
            return mark;
        }

        void PlaceBigDots()
        {
            for (int i = 0; i < zones.Length; i++)
            {
                if (zones[i] == null)
                    continue;
                bool shown = ZoneAt(zones[i], out Vector3 at);
                if (town)
                    bigDots[i].style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
                Vector2 z = MinimapMath.WorldToMap(at, center, size, data.Yaw);
                bigDots[i].style.translate = new Translate(z.x * BigInner - Dot * 0.5f, (1f - z.y) * BigInner - Dot * 0.5f);
            }
        }

        // The homes from the layout, each with the boss standing there at the start. A home without its boss shows nothing.
        void FindBosses(string sceneName)
        {
            var found = new List<Dustline.Enemies.RangedEnemy>();
            foreach (var enemy in Object.FindObjectsByType<Dustline.Enemies.RangedEnemy>())
                if (enemy.Definition != null && enemy.Definition.Rank == Dustline.Enemies.EnemyRank.Boss && enemy.Health != null && !enemy.Health.IsDead)
                    found.Add(enemy);
            var positions = new List<Vector3>();
            foreach (var boss in found)
                positions.Add(boss.transform.position);

            List<Vector3> homes = MapBosses.HomesFor(sceneName);
            int[] match = MapBosses.Match(homes, positions);
            var marks = new List<BossMark>();
            for (int i = 0; i < homes.Count; i++)
            {
                if (match[i] < 0)
                    continue;
                marks.Add(new BossMark { Home = homes[i] });
                bosses.Add(found[match[i]]);
            }
            bossMarks = marks.ToArray();
        }

        static VisualElement AddSkull(VisualElement parent)
        {
            var skull = new SkullMark();
            skull.pickingMode = PickingMode.Ignore;
            skull.style.position = Position.Absolute;
            skull.style.left = 0f;
            skull.style.top = 0f;
            skull.style.width = Skull;
            skull.style.height = Skull;
            parent.Add(skull);
            return skull;
        }

        static bool OnRoof(Vector3 at)
        {
            StoreyBuilding building = StoreyBuilding.At(at);
            return building != null && building.Storeys > 1 && Storeys.FloorOf(at.y) == building.Storeys - 1;
        }

        static string ExitName(ExtractionZone zone)
        {
            if (zone != null && !string.IsNullOrEmpty(zone.DisplayName))
                return zone.DisplayName + (OnRoof(zone.transform.position) ? " (Roof)" : "");
            string name = zone != null ? zone.gameObject.name.Replace("Extraction Zone", "").Trim() : "";
            return string.IsNullOrEmpty(name) ? "Exit" : name;
        }

        static VisualElement Panel(float size)
        {
            var e = new VisualElement();
            e.style.position = Position.Absolute;
            e.style.width = size;
            e.style.height = size;
            e.style.backgroundColor = Back;
            SetBorder(e, Border, Frame, 16f);
            return e;
        }

        VisualElement MapImage(float px)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.style.position = Position.Absolute;
            e.style.left = 0f;
            e.style.top = 0f;
            e.style.width = px;
            e.style.height = px;
            e.style.backgroundImage = new StyleBackground(data.Map);
            return e;
        }

        static VisualElement AddDot(VisualElement parent)
        {
            var dot = new VisualElement { pickingMode = PickingMode.Ignore };
            dot.style.position = Position.Absolute;
            dot.style.left = 0f;
            dot.style.top = 0f;
            dot.style.width = Dot;
            dot.style.height = Dot;
            dot.style.backgroundColor = ExitColor;
            SetBorder(dot, 2f, new Color(0.05f, 0.2f, 0.08f), Dot * 0.5f);
            parent.Add(dot);
            return dot;
        }

        static void Center(VisualElement e, float size, float x, float y)
        {
            e.pickingMode = PickingMode.Ignore;
            e.style.position = Position.Absolute;
            e.style.width = size;
            e.style.height = size;
            e.style.left = x - size * 0.5f;
            e.style.top = y - size * 0.5f;
        }

        static void SetBorder(VisualElement e, float width, Color color, float radius)
        {
            e.style.borderTopWidth = e.style.borderBottomWidth = e.style.borderLeftWidth = e.style.borderRightWidth = width;
            e.style.borderTopColor = e.style.borderBottomColor = e.style.borderLeftColor = e.style.borderRightColor = color;
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = radius;
        }

        static readonly Color BossUnseen = new Color(0.68f, 0.68f, 0.7f);

        public static Color SkullColor(bool seen) => seen ? BossColor : BossUnseen;

        // A small skull: round head, jaw, two dark eyes. Red while the player has the boss in view, grey otherwise.
        sealed class SkullMark : VisualElement
        {
            bool seen;

            public SkullMark() => generateVisualContent += Draw;

            public void Show(bool inView)
            {
                if (inView == seen)
                    return;
                seen = inView;
                MarkDirtyRepaint();
            }

            void Draw(MeshGenerationContext ctx)
            {
                Rect r = contentRect;
                float w = r.width, h = r.height;
                Painter2D p = ctx.painter2D;
                p.fillColor = SkullColor(seen);
                p.strokeColor = new Color(0.15f, 0.02f, 0.02f);
                p.lineWidth = 2f;
                p.BeginPath();
                p.Arc(new Vector2(w * 0.5f, h * 0.42f), w * 0.4f, 0f, 360f);
                p.Fill();
                p.Stroke();
                p.BeginPath();
                p.MoveTo(new Vector2(w * 0.3f, h * 0.7f));
                p.LineTo(new Vector2(w * 0.7f, h * 0.7f));
                p.LineTo(new Vector2(w * 0.66f, h * 0.95f));
                p.LineTo(new Vector2(w * 0.34f, h * 0.95f));
                p.ClosePath();
                p.Fill();
                p.Stroke();
                p.fillColor = new Color(0.12f, 0.02f, 0.02f);
                foreach (float x in new[] { 0.34f, 0.66f })
                {
                    p.BeginPath();
                    p.Arc(new Vector2(w * x, h * 0.45f), w * 0.1f, 0f, 360f);
                    p.Fill();
                }
            }
        }

        // An arrow pointing up, turned by style.rotate around its center.
        sealed class Arrow : VisualElement
        {
            readonly Color color;

            public Arrow(Color color)
            {
                this.color = color;
                generateVisualContent += Draw;
            }

            void Draw(MeshGenerationContext ctx)
            {
                Rect r = contentRect;
                float w = r.width, h = r.height;
                Painter2D p = ctx.painter2D;
                p.fillColor = color;
                p.strokeColor = new Color(0.1f, 0.08f, 0.02f);
                p.lineWidth = 2.5f;
                p.lineJoin = LineJoin.Round;
                p.BeginPath();
                p.MoveTo(new Vector2(w * 0.5f, h * 0.06f));
                p.LineTo(new Vector2(w * 0.9f, h * 0.92f));
                p.LineTo(new Vector2(w * 0.5f, h * 0.7f));
                p.LineTo(new Vector2(w * 0.1f, h * 0.92f));
                p.ClosePath();
                p.Fill();
                p.Stroke();
            }
        }
    }
}
