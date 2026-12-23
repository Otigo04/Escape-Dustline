using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.World;
using UnityEngine;
using Road = Dustline.Raid.SuburbsLayout.Road;
using Member = Dustline.Raid.SuburbsLayout.Member;
using Exit = Dustline.Raid.ValeriaLayout.Exit;
using Vault = Dustline.Raid.OldTownLayout.Vault;

namespace Dustline.Raid
{
    // Everything fixed about Rust Harbor, as plain data. The numbers shared with the mechanics and the models are in
    // HarborPlan; design and zone table: docs/superpowers/specs/2026-12-23-rust-harbor-design.md. Built by
    // Dustline > Build Rust Harbor, checked by HarborCheck. This part: zones, starts, exits, ways, what stands, what the
    // mechanics and events use, and the types of the lists in HarborLayout.Content.cs (Squads, Containers, Props, Variants,
    // LootTier, Difficulty).
    // The builder places Landmarks, Boardwalks, BoxDecks, BoxStairs, BoxBridges, the edge of the quay, Fences, Backdrop and
    // the ground: they do not belong into Props. Everything green (Wild_Tree, Wild_Fern ...), lamps, bollards, neon signs
    // and the clutter (Prop_*) are Props.
    // Boats to drive, harpoons, water cannons, fish nets, the water of the great tank and whatever an event brings are put
    // up at run time.
    // The lists are made when they are first asked for: nobody knows which part of this class C# sets up first.
    // Every position has its feet on its storey: y = 0, 4 or 8 (At). The map is not square: HalfX, HalfZ.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class HarborLayout
    {
        public const string MapId = HarborPlan.MapId;
        public const float HalfX = HarborPlan.HalfX, HalfZ = HarborPlan.HalfZ;
        public const float BossLeash = HarborPlan.BossLeash;

        static Vector2 V(float x, float z) => new Vector2(x, z);
        public static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
        public static Vector2 Turn(Vector2 v, float yaw) => HarvestLayout.Turn(v, yaw);
        static Rect Box(float x1, float z1, float x2, float z2) => Rect.MinMaxRect(x1, z1, x2, z2);
        public static Rect Grown(Rect r, float by) => Rect.MinMaxRect(r.xMin - by, r.yMin - by, r.xMax + by, r.yMax + by);

        // a place on a storey, 0 to 2
        public static Vector3 At(float x, float z, int level = 0) => new Vector3(x, level * Storeys.Height, z);
        public static int LevelOf(Vector3 p) => Storeys.FloorOf(p.y);

        // ----- types of the content -----

        // A squad keeps to its storey: the waypoints lie on the level of its post.
        public sealed class Squad
        {
            public readonly string Id;
            public readonly HarborZone Zone;
            public readonly Vector3 Position;
            public readonly bool Boss;
            public readonly Member[] Members;
            public SquadRoutine Routine { get; private set; } = SquadRoutine.Guard;
            public Vector3[] Waypoints { get; private set; } = new Vector3[0];
            // only in raids that roll this variant (RaidVariety), null = always there
            public string Variant { get; private set; }
            public int Level => LevelOf(Position);

            public Squad(string id, HarborZone zone, float x, float z, int level, bool boss, params Member[] members)
            {
                Id = id;
                Zone = zone;
                Position = At(x, z, level);
                Boss = boss;
                Members = members;
            }

            public Squad Camp()
            {
                Routine = SquadRoutine.Camp;
                return this;
            }

            public Squad Patrol(params float[] xz)
            {
                Routine = SquadRoutine.Patrol;
                Waypoints = new Vector3[xz.Length / 2];
                for (int i = 0; i < Waypoints.Length; i++)
                    Waypoints[i] = At(xz[i * 2], xz[i * 2 + 1], Level);
                return this;
            }

            public Squad Optional(string variant)
            {
                Variant = variant;
                return this;
            }
        }

        public readonly struct ContainerSpot
        {
            public readonly string Model;
            public readonly HarborZone Zone;
            public readonly float X, Z, Yaw;
            public readonly int Level;
            // only in raids that roll this variant (RaidVariety), null = always there
            public readonly string Variant;

            public ContainerSpot(string model, HarborZone zone, float x, float z, int level = 0, float yaw = 0f, string variant = null)
            {
                Model = model;
                Zone = zone;
                X = x;
                Z = z;
                Level = level;
                Yaw = yaw;
                Variant = variant;
            }

            public Vector3 Position => At(X, Z, Level);
        }

        // A piece of HarborKit (full name, "Prop_Bench"). Front -z, turned by Yaw. Lift: meters over the floor of its level.
        public readonly struct Prop
        {
            public readonly string Piece;
            public readonly float X, Z, Yaw, Lift;
            public readonly int Level;
            public readonly string Variant;

            public Prop(string piece, float x, float z, float yaw = 0f, int level = 0, string variant = null, float lift = 0f)
            {
                Piece = piece;
                X = x;
                Z = z;
                Yaw = yaw;
                Level = level;
                Variant = variant;
                Lift = lift;
            }

            public Vector3 Position => At(X, Z, Level) + Vector3.up * Lift;
        }

        public readonly struct QuestSpot
        {
            public readonly string Id;
            public readonly Vector2 Flat;
            public readonly float Radius;
            public readonly int Floor;

            public QuestSpot(string id, float x, float z, int floor, float radius)
            {
                Id = id;
                Flat = new Vector2(x, z);
                Floor = floor;
                Radius = radius;
            }

            public Vector3 Position => At(Flat.x, Flat.y, Floor);
        }

        // ----- zones -----

        public readonly struct ZoneArea
        {
            public readonly HarborZone Zone;
            public readonly Rect Area;

            public ZoneArea(HarborZone zone, Rect area)
            {
                Zone = zone;
                Area = area;
            }
        }

        // The first one that holds a point counts, the grove of the boss is asked before (ZoneAt). Larger than the areas of
        // HarborPlan: they take in the quay and the yards between them.
        static ZoneArea[] ownZones;
        public static ZoneArea[] Zones => ownZones ??= new ZoneArea[]
        {
            new ZoneArea(HarborZone.Barge, HarborPlan.Barge),
            new ZoneArea(HarborZone.Freighter, HarborPlan.Freighter),
            new ZoneArea(HarborZone.Lighthouse, Box(-HalfX, 14f, -66f, 24f)),
            new ZoneArea(HarborZone.StiltVillage, Box(-HalfX, 24f, -65f, HalfZ)),
            new ZoneArea(HarborZone.FishMarket, Box(-66f, 14f, -20f, HalfZ)),
            new ZoneArea(HarborZone.AnchorStreet, Box(-20f, 14f, 38f, HalfZ)),
            new ZoneArea(HarborZone.Aquarium, Box(38f, 46f, HalfX, HalfZ)),
            new ZoneArea(HarborZone.Boxtown, Box(24f, -18f, HalfX, 46f)),
            new ZoneArea(HarborZone.Jungle, Box(28f, -HalfZ, HalfX, -18f)),
            new ZoneArea(HarborZone.FishFactory, Box(-6f, -HalfZ, 28f, -44f)),
            new ZoneArea(HarborZone.Shipyard, Box(-60f, -HalfZ, 28f, -32f)),
            new ZoneArea(HarborZone.CuttersBeach, Box(-HalfX, -HalfZ, -60f, -44f)),
        };

        public static HarborZone ZoneAt(Vector3 p)
        {
            if (HarborPlan.InArena(p))
                return HarborZone.BossGrove;
            foreach (ZoneArea zone in Zones)
                if (zone.Area.Contains(Flat(p)))
                    return zone.Zone;
            return HarborZone.Basin;
        }

        // ----- starts and exits -----

        // One of these is rolled per raid (RaidSpawns), the first is PlayerStart. No enemy stands within StartClear of any.
        static Vector2[] ownPlayerStarts;
        public static Vector2[] PlayerStarts => ownPlayerStarts ??= new Vector2[] { V(-106f, 88f), V(-2f, 91f), V(108f, 50f), V(110f, -14f), V(-108f, -90f), V(-30f, -92f) };
        public static Vector3 PlayerStart => At(PlayerStarts[0].x, PlayerStarts[0].y);
        public const float StartClear = 28f;
        public static Vector3 BossHome => HarborPlan.BossHome;

        public const string HarborRoad = "harbor_road", NightSub = "night_sub", PilotBoat = "pilot_boat";

        static Exit[] ownExits;
        public static Exit[] Exits => ownExits ??= new Exit[]
        {
            new Exit(HarborRoad, "Harbor Road", 111f, 86f, ExitRule.Always, 0f, 0f, 90f),
            new Exit(NightSub, "Night Submarine", -107f, -48f, ExitRule.CallIn, 0f, 0f, 150f),
            new Exit(PilotBoat, "Pilot Boat", -92f, 20f, ExitRule.Lamp, 0f, 0f, 150f),
        };

        static QuestSpot[] ownQuestPlaces;
        public static QuestSpot[] QuestPlaces => ownQuestPlaces ??= new QuestSpot[]
        {
            new QuestSpot("b_stilts", -90f, 62f, 0, 7f), new QuestSpot("b_lamp", -103f, 19f, 2, 5f), new QuestSpot("b_market", -43f, 46f, 0, 8f),
            new QuestSpot("b_karaoke", 17f, 43f, 0, 6f), new QuestSpot("b_hotel", 17f, 66f, 0, 6f), new QuestSpot("b_church", 12f, 84f, 0, 6f),
            new QuestSpot("b_aquarium", 65f, 66f, 0, 8f), new QuestSpot("b_boxtown", 62f, 22f, 0, 8f), new QuestSpot("b_bridge", 12f, -25f, 2, 5f), new QuestSpot("b_hold", -20f, -25f, 0, 7f),
            new QuestSpot("b_casino", -27f, -1f, 0, 7f), new QuestSpot("b_helling", -32f, -68f, 0, 8f), new QuestSpot("b_wreck", -86f, -70f, 0, 7f), new QuestSpot("b_factory", 12f, -70f, 0, 8f),
            new QuestSpot("b_fruit", 42f, -76f, 0, 7f), new QuestSpot("b_treehouse", 44f, -36f, 0, 6f),
        };

        // Marksmen, one on the deck of the freighter, one on the walks of Boxtown.
        public readonly struct Sniper
        {
            public readonly string Id;
            public readonly Vector3 Position;
            // where he looks, 0 = north, 90 = east
            public readonly float Yaw;

            public Sniper(string id, float x, float z, int level, float yaw)
            {
                Id = id;
                Position = At(x, z, level);
                Yaw = yaw;
            }
        }

        static Sniper[] ownSnipers;
        public static Sniper[] Snipers => ownSnipers ??= new Sniper[]
        {
            new Sniper("deck", -9.5f, -30.2f, 1, 180f), new Sniper("boxtown", 46f, 29f, 1, 225f),
        };

        // ----- the events -----

        public readonly struct EventSpot
        {
            public readonly string Id;
            public readonly Vector3 Position;
            public readonly float Radius;

            public EventSpot(string id, float x, float z, float radius)
            {
                Id = id;
                Position = At(x, z);
                Radius = radius;
            }
        }

        // the middle of each event, for the map and the banner
        static EventSpot[] ownEventSpots;
        public static EventSpot[] EventSpots => ownEventSpots ??= new EventSpot[]
        {
            new EventSpot("whale", 6f, -3f, 22f), new EventSpot("ghost_liner", -76f, 14f, 30f), new EventSpot("waterspout", -8f, 4f, 30f),
            new EventSpot("fire_barge", 20f, -4f, 14f), new EventSpot("shore_leave", 6f, 48f, 26f), new EventSpot("bloom", 40f, 0f, 26f),
        };

        public static EventSpot FindEvent(string id) => System.Array.Find(EventSpots, e => e.Id == id);

        // She Is Back: where she leaps, at the height of the water. Free water for WhaleRoom around each.
        public const float WhaleRoom = 9f;
        static Vector3[] ownWhaleSpots;
        public static Vector3[] WhaleSpots => ownWhaleSpots ??= new Vector3[] { Wet(6f, -3f), Wet(-52f, -10f), Wet(-86f, -14f) };
        static Vector3 Wet(float x, float z) => new Vector3(x, HarborPlan.WaterY, z);

        // Ghost Liner: her middle while she lies at the north quay, 60 x 12 along x, clear of the casino. The gangway comes down
        // to LinerGangway. LinerCourse ends in the berth, she leaves the way she came.
        public static (Vector3 at, float yaw) LinerBerth => (Wet(-77f, 7.2f), 0f);
        public static Vector3 LinerGangway => At(-60f, 17f);
        static Vector3[] ownLinerCourse;
        public static Vector3[] LinerCourse => ownLinerCourse ??= new Vector3[] { Wet(-215f, -6f), Wet(-170f, -2f), Wet(-120f, 5f), LinerBerth.at };

        // Waterspout: over the water, along the north quay and the east quay. Stays away from the starts and the grove.
        static Vector3[] ownSpoutCourse;
        public static Vector3[] SpoutCourse => ownSpoutCourse ??= new Vector3[]
        {
            At(-92f, -16f), At(-70f, -8f), At(-54f, 6f), At(-44f, 17f), At(-14f, 17f), At(8f, 8f), At(27f, 4f), At(27f, -12f), At(8f, -10f), At(-10f, 10f)
        };

        // Fire Barge: in from the sea, between casino and freighter, to the east quay where she blows up.
        static Vector3[] ownFireBargeCourse;
        public static Vector3[] FireBargeCourse => ownFireBargeCourse ??= new Vector3[] { Wet(-112f, -18f), Wet(-64f, -13f), Wet(-44f, -12.4f), Wet(-12f, -12.4f), Wet(6f, -8f), Wet(20.4f, -4f) };

        // Bloom: where the large blossoms open, on the east quay and in Boxtown
        static Vector3[] ownBloomSpots;
        public static Vector3[] BloomSpots => ownBloomSpots ??= new Vector3[] { At(32.6f, -16f), At(40f, -8f), At(33f, 12f), At(52f, -4f), At(54f, 21f), At(72f, 21f), At(64f, -10f), At(78f, -4f) };

        // Shore Leave: the safe behind the bar of The Drowned Note, its door towards -z before the turn
        public static (Vector3 at, float yaw) SafeSpot
        {
            get
            {
                Landmark bar = FindLandmark("karaoke");
                Vector2 p = bar.Point(2.9f, 4.4f);
                return (At(p.x, p.y), bar.Yaw);
            }
        }

        // The strong room of The Lucky Herring, part of the model Ship_Barge: door and room behind it.
        public static Vault VaultSpot => new Vault("casino", At(-35.55f, 0.5f), 0f, 4f, 3f);

        // ----- what stands -----

        public sealed class Landmark
        {
            public readonly string Id, Model;
            public readonly HarborZone Zone;
            public readonly Vector3 Center;
            public readonly float Yaw;
            // one walks into it or through it, only its walls stand in the way
            public readonly bool Open;
            // the ground it takes, before its turn
            public readonly Vector2 Size;

            public Landmark(string id, HarborZone zone, string model, float x, float z, float yaw, float width, float depth, bool open, float lift = 0f)
            {
                Id = id;
                Zone = zone;
                Model = model;
                Center = new Vector3(x, lift, z);
                Yaw = yaw;
                Size = new Vector2(width, depth);
                Open = open;
            }

            // a place in the house, from its middle and before its turn
            public Vector2 Point(float x, float z) => Flat(Center) + Turn(new Vector2(x, z), Yaw);

            // is it inside of the walls, whichever way they are turned?
            public bool Holds(Vector2 p, float margin = 0f)
            {
                Vector2 local = Turn(p - Flat(Center), -Yaw);
                return Mathf.Abs(local.x) <= Size.x * 0.5f + margin && Mathf.Abs(local.y) <= Size.y * 0.5f + margin;
            }

            public Rect Area
            {
                get
                {
                    float a = Yaw * Mathf.Deg2Rad, c = Mathf.Abs(Mathf.Cos(a)), s = Mathf.Abs(Mathf.Sin(a));
                    var size = new Vector2(Size.x * c + Size.y * s, Size.x * s + Size.y * c);
                    return new Rect(Flat(Center) - size * 0.5f, size);
                }
            }
        }

        // Fronts look south (yaw 0) or west (yaw 90): the camera sees nothing else.
        // boats on land stand on their keel, their models have the waterline at 0
        const float Keel = 1f;
        static Landmark[] ownLandmarks;
        public static Landmark[] Landmarks => ownLandmarks ??= new Landmark[]
        {
            // the freighter, bow to the west, and the casino
            new Landmark("ship_bow", HarborZone.Freighter, "Ship_Bow", -37.5f, -25f, 0f, 17f, 14f, true),
            new Landmark("ship_hold_a", HarborZone.Freighter, "Ship_HoldA", -20.5f, -25f, 0f, 17f, 14f, true),
            new Landmark("ship_hold_b", HarborZone.Freighter, "Ship_HoldB", -3.5f, -25f, 0f, 17f, 14f, true),
            new Landmark("ship_stern", HarborZone.Freighter, "Ship_Stern", 13.5f, -25f, 0f, 17f, 14f, true),
            new Landmark("casino", HarborZone.Barge, "Ship_Barge", -27f, -1f, 0f, 26f, 12f, true),
            new Landmark("lighthouse", HarborZone.Lighthouse, "Ship_Lighthouse", -103f, 19f, 0f, 14f, 14f, true),

            // the village on stilts: fronts to a walk south or west of them
            new Landmark("stilt_1", HarborZone.StiltVillage, "Town_StiltA", -102f, 50f, 0f, 6f, 6f, true),
            new Landmark("stilt_2", HarborZone.StiltVillage, "Town_StiltB", -84.4f, 50f, 0f, 6f, 6f, true),
            new Landmark("stilt_3", HarborZone.StiltVillage, "Town_StiltC", -72f, 50f, 0f, 6f, 6f, true),
            new Landmark("stilt_4", HarborZone.StiltVillage, "Town_StiltD", -103.8f, 61f, 90f, 6f, 6f, true),
            new Landmark("stilt_5", HarborZone.StiltVillage, "Town_StiltE", -103.8f, 70f, 90f, 6f, 6f, true),
            new Landmark("stilt_6", HarborZone.StiltVillage, "Town_StiltA", -74f, 60f, 90f, 6f, 6f, true),
            new Landmark("stilt_7", HarborZone.StiltVillage, "Town_StiltD", -74f, 69f, 90f, 6f, 6f, true),
            new Landmark("stilt_8", HarborZone.StiltVillage, "Town_StiltC", -85.6f, 71f, 0f, 6f, 6f, true),
            new Landmark("stilt_9", HarborZone.StiltVillage, "Town_StiltB", -98f, 82f, 0f, 6f, 6f, true),
            new Landmark("stilt_10", HarborZone.StiltVillage, "Town_StiltE", -82.6f, 82f, 0f, 6f, 6f, true),
            new Landmark("stilt_11", HarborZone.StiltVillage, "Town_StiltA", -72.6f, 82f, 0f, 6f, 6f, true),
            // what floats in the lagoon, out of the way of the boats
            new Landmark("trawler_a", HarborZone.StiltVillage, "Ship_Trawler_A", -78f, 33f, 94f, 5f, 12.2f, false, HarborPlan.WaterY),
            new Landmark("trawler_b", HarborZone.StiltVillage, "Ship_Trawler_B", -103f, 35f, 265f, 5f, 12.2f, false, HarborPlan.WaterY),

            // the market and the yard behind it, where boats spend the winter
            new Landmark("fish_hall", HarborZone.FishMarket, "Town_FishHall", -43f, 46f, 0f, 34f, 20f, true),
            new Landmark("smokehouse", HarborZone.FishMarket, "Town_Smokehouse", -57f, 72f, 0f, 8f, 7f, true),
            new Landmark("net_loft", HarborZone.FishMarket, "Town_NetLoft", -33f, 74f, 0f, 10f, 8f, true),
            new Landmark("yacht", HarborZone.FishMarket, "Ship_Yacht", -46f, 86f, 96f, 3.6f, 11f, false, Keel),

            // Anchor Street: she bends between them
            new Landmark("tattoo", HarborZone.AnchorStreet, "Town_Tattoo", -5f, 37f, 0f, 8f, 8f, true),
            new Landmark("laundry", HarborZone.AnchorStreet, "Town_Laundry", -6f, 52f, 0f, 8f, 8f, true),
            new Landmark("tug", HarborZone.AnchorStreet, "Ship_Tug", -9f, 69f, 278f, 5.2f, 11f, false, Keel),
            new Landmark("karaoke", HarborZone.AnchorStreet, "Town_Karaoke", 17f, 43f, 90f, 13f, 11f, true),
            new Landmark("pawn", HarborZone.AnchorStreet, "Town_Pawn", 14f, 55f, 90f, 8f, 8f, true),
            new Landmark("hotel", HarborZone.AnchorStreet, "Town_Hotel", 17f, 67f, 90f, 14f, 10f, true),
            new Landmark("church", HarborZone.AnchorStreet, "Town_Church", 12f, 84f, 0f, 10f, 14f, true),
            new Landmark("diner", HarborZone.AnchorStreet, "Town_Diner", 29f, 80f, 0f, 14f, 8f, true),
            new Landmark("port_office", HarborZone.AnchorStreet, "Town_PortOffice", 31f, 48f, 0f, 9f, 9f, true),

            new Landmark("aquarium", HarborZone.Aquarium, "Town_Aquarium", 65f, 67f, 0f, 34f, 30f, true),
            new Landmark("penguins", HarborZone.Aquarium, "Town_PenguinYard", 93f, 69f, 0f, 12f, 9f, true),

            // Boxtown: two rows, the walks of their upper floors run along the fronts (BoxDecks)
            new Landmark("box_a", HarborZone.Boxtown, "Town_BoxA", 48f, 34f, 0f, 12f, 6f, true),
            new Landmark("box_b", HarborZone.Boxtown, "Town_BoxB", 62f, 34f, 0f, 12f, 6f, true),
            new Landmark("box_c", HarborZone.Boxtown, "Town_BoxC", 76f, 34f, 0f, 12f, 6f, true),
            new Landmark("box_d", HarborZone.Boxtown, "Town_BoxD", 48f, 12f, 0f, 12f, 6f, true),
            new Landmark("box_e", HarborZone.Boxtown, "Town_BoxE", 62f, 12f, 0f, 12f, 6f, true),
            new Landmark("box_f", HarborZone.Boxtown, "Town_BoxF", 76f, 12f, 0f, 12f, 6f, true),
            new Landmark("crane", HarborZone.Boxtown, "Quay_Crane", 32.6f, -8f, 90f, 5.6f, 12.6f, false),

            // the yards of the south
            new Landmark("slip_hull", HarborZone.Shipyard, "Ship_SlipHull", -32f, -68f, 0f, 40f, 14f, true),
            new Landmark("sail_loft", HarborZone.Shipyard, "Town_SailLoft", -48f, -84.6f, 0f, 12f, 9f, true),
            new Landmark("factory", HarborZone.FishFactory, "Town_Factory", 12f, -71f, 0f, 24f, 30f, true),
            new Landmark("wreck_a", HarborZone.CuttersBeach, "Ship_WreckA", -89f, -70f, 0f, 30f, 10f, true),
            new Landmark("wreck_b", HarborZone.CuttersBeach, "Ship_WreckB", -78f, -85.4f, -4f, 26f, 10f, true),
            new Landmark("wreck_c", HarborZone.CuttersBeach, "Ship_WreckC", -66f, -60f, 90f, 24f, 9f, true),
            new Landmark("sub_wreck", HarborZone.CuttersBeach, "Ship_SubWreck", -93f, -55f, 0f, 26f, 6f, true),

            // the jungle
            new Landmark("grove", HarborZone.BossGrove, "Wild_Grove", 80f, -58f, 0f, 42f, 42f, true),
            new Landmark("steamer", HarborZone.Jungle, "Wild_Steamer", 109f, -58f, 0f, 12f, 64f, false),
            new Landmark("fruit_hall", HarborZone.Jungle, "Town_FruitHall", 42f, -76f, 0f, 20f, 22f, true),
            new Landmark("treehouse", HarborZone.Jungle, "Wild_Treehouse", 44f, -36f, 0f, 9f, 9f, true),
            new Landmark("idol", HarborZone.Jungle, "Wild_Idol", 67f, -28f, 0f, 3f, 3f, false),
            new Landmark("jungle_kitchen", HarborZone.Jungle, "Wild_Kitchen", 92f, -29f, 0f, 6f, 5f, false),
            new Landmark("pond", HarborZone.Jungle, "Wild_Pond", 53f, -46f, 0f, 7f, 6f, false),
            new Landmark("rope_bridge", HarborZone.Jungle, "Wild_RopeBridge_8", 41f, -53f, 0f, 3.3f, 8.2f, true),
        };

        // A way into a house: the middle of the opening, and which way is out (0 = to the south, 90 = to the west).
        public readonly struct Door
        {
            public readonly string House;
            public readonly Vector2 At, Out;

            public Door(Landmark m, float x, float z, float yaw)
            {
                House = m.Id;
                At = m.Point(x, z);
                Out = Turn(new Vector2(0f, -1f), m.Yaw + yaw);
            }

            // where one stands before it
            public Vector2 Step => At + Out * 1.1f;
        }

        // From the notes of the models (docs/devlog/harbor/kit_*.json).
        static Door[] ownDoors;
        public static Door[] Doors => ownDoors ??= AllDoors();

        static Door[] AllDoors()
        {
            var list = new List<Door>();
            foreach (Landmark m in Landmarks)
                // aboard one goes over the gangways and the landing
                if (m.Zone != HarborZone.Freighter && m.Zone != HarborZone.Barge && HarborMeasures.Doors.TryGetValue(m.Model, out float[] doors))
                    for (int i = 0; i + 2 < doors.Length; i += 3)
                        list.Add(new Door(m, doors[i], doors[i + 1], doors[i + 2]));
            return list.ToArray();
        }

        // What the game treats as one house of several storeys (World/StoreyBuilding): its models, its ground with the walks that
        // belong to it, its floors, and up to which storey its rooms are only drawn from near by.
        public readonly struct Building
        {
            public readonly string Name;
            public readonly string[] Marks;
            public readonly Rect Area;
            public readonly int Storeys, ClosedTo;
            // a bridge: no walls, seen through from below
            public readonly bool Open;

            public Building(string name, Rect area, int storeys, int closedTo, bool open, params string[] marks)
            {
                Name = name;
                Area = area;
                Storeys = storeys;
                ClosedTo = closedTo;
                Open = open;
                Marks = marks;
            }

            public bool Holds(Vector2 p) => Area.Contains(p);
        }

        static Building[] ownBuildings;
        public static Building[] Buildings => ownBuildings ??= new Building[]
        {
            new Building("Freighter", Box(-46f, -32f, 5f, -18f), 2, 0, false, "ship_bow", "ship_hold_a", "ship_hold_b"), new Building("Freighter Stern", Box(5f, -32f, 22f, -18f), 3, 0, false, "ship_stern"),
            // the lamp looks for its tower by the name of the model
            new Building("Ship_Lighthouse", Box(-109f, 14f, -97f, 24f), 3, 1, false, "lighthouse"),
            new Building("Box A", Box(36f, 27f, 55f, 37f), 2, 1, false, "box_a"), new Building("Box B", Box(55f, 27f, 69f, 37f), 2, 1, false, "box_b"), new Building("Box C", Box(69f, 27f, 82.6f, 37f), 2, 1, false, "box_c"),
            new Building("Box D", Box(36f, 5f, 55f, 15f), 2, 1, false, "box_d"), new Building("Box E", Box(55f, 5f, 69f, 15f), 2, 1, false, "box_e"), new Building("Box F", Box(69f, 5f, 82.6f, 15f), 2, 1, false, "box_f"),
            new Building("Box Bridge", Box(82.6f, 5f, 86f, 31f), 2, -1, true),
        };

        public static Landmark FindLandmark(string id) => System.Array.Find(Landmarks, l => l.Id == id);

        // ----- over the water -----

        // The walks of the stilt village on level 0, over the lagoon. West to east or south to north, planks every 4 m.
        public readonly struct Boardwalk
        {
            public readonly string Id;
            public readonly Rect Area;

            public Boardwalk(string id, float x1, float z1, float x2, float z2)
            {
                Id = id;
                Area = Box(x1, z1, x2, z2);
            }
        }

        static Boardwalk[] ownBoardwalks;
        public static Boardwalk[] Boardwalks => ownBoardwalks ??= new Boardwalk[]
        {
            // two ways from the land, one from the mole
            new Boardwalk("south", -110f, 43.6f, -66f, 47f), new Boardwalk("north", -110f, 75.6f, -66f, 79f), new Boardwalk("mole", -92f, 24f, -88.6f, 43.6f),
            new Boardwalk("west", -110f, 47f, -106.8f, 75.6f), new Boardwalk("middle", -92f, 47f, -88.6f, 56f), new Boardwalk("east", -80.2f, 47f, -77f, 75.6f),
            // the square with the smoke ovens, and its way north and east
            new Boardwalk("square", -98f, 56f, -83.6f, 68f), new Boardwalk("square_north", -92f, 68f, -88.6f, 75.6f), new Boardwalk("square_east", -83.6f, 60f, -80.2f, 63.2f),
            // quiet corner in the north west
            new Boardwalk("start_way", -110f, 79f, -106.8f, 83.6f), new Boardwalk("start", -111f, 83.6f, -101.4f, 92.4f),
            // the anglers' place in the north
            new Boardwalk("anglers_way", -92f, 79f, -88.6f, 86f), new Boardwalk("anglers", -95f, 86f, -84f, 92.4f),
        };

        public const int DeckLevel = 1;

        // Boxtown's upper walks, on level 1. The fronts of the boxes open onto them.
        static Rect[] ownBoxDecks;
        public static Rect[] BoxDecks => ownBoxDecks ??= new Rect[] { Box(42f, 27f, 86f, 31f), Box(42f, 5f, 86f, 9f) };

        // what the decks are made of, 4 m each: rail to the south, the last one is shut to the east, in the north with a gap for
        // the bridge
        static Prop[] ownBoxWalks;
        public static Prop[] BoxWalks => ownBoxWalks ??= Walks();

        static Prop[] Walks()
        {
            var list = new List<Prop>();
            foreach (Rect deck in BoxDecks)
                for (float x = deck.xMin + 2f; x < deck.xMax; x += 4f)
                    list.Add(new Prop(x + 2f < deck.xMax - 0.1f ? "Town_BoxDeck_4" : deck == BoxDecks[0] ? "Town_BoxDeck_4_Gate" : "Town_BoxDeck_4_End", x, deck.center.y, 0f, DeckLevel));
            return list.ToArray();
        }

        // rails where no house closes the back of a deck: middle and length
        public static readonly (float x, float z, float length)[] BoxRails = { (55f, 31f, 2f), (69f, 31f, 2f), (83f, 31f, 2f), (85f, 31f, 2f), (55f, 9f, 2f), (69f, 9f, 2f), (82.42f, 9f, 0.84f), (85.58f, 9f, 0.84f) };

        // up to the decks from the west: foot in the west, 6 m long
        static Prop[] ownBoxStairs;
        public static Prop[] BoxStairs => ownBoxStairs ??= new Prop[] { new Prop("Town_BoxStair", 39f, 29f, 90f), new Prop("Town_BoxStair", 39f, 7f, 90f) };

        // from deck to deck over the yard, three pieces of 6 m
        static Prop[] ownBoxBridges;
        public static Prop[] BoxBridges => ownBoxBridges ??= new Prop[] { new Prop("Town_BoxBridge_6", 84f, 12f, 90f, 1), new Prop("Town_BoxBridge_6", 84f, 18f, 90f, 1), new Prop("Town_BoxBridge_6", 84f, 24f, 90f, 1) };

        // From the south quay onto the deck of the freighter, high end at her side (z = -32).
        static Prop[] ownGangways;
        public static Prop[] Gangways => ownGangways ??= new Prop[] { new Prop("Ship_Gangway", -24.5f, -36f), new Prop("Ship_Gangway", 2.5f, -36f) };

        // ----- water and land -----

        public enum Surface { Land, Water, Walk, Ship }

        // What carries at level 0: land, the walks and huts over the lagoon, the two ships one enters, or water.
        public static Surface SurfaceAt(Vector2 p)
        {
            if (HarborPlan.Freighter.Contains(p) || HarborPlan.Barge.Contains(p))
                return Surface.Ship;
            if (!IsWet(p))
                return Surface.Land;
            foreach (Rect walk in WalkRects)
                if (walk.Contains(p))
                    return Surface.Walk;
            return Surface.Water;
        }

        // nobody walks here
        public static bool InWater(Vector2 p) => SurfaceAt(p) == Surface.Water;

        // sea, basin and lagoon, whatever stands or floats in them, also beyond the edge of the map
        public static bool IsWet(Vector2 p)
        {
            if (HarborPlan.Basin.Contains(p))
                return true;
            if (p.y > HarborPlan.Mole.yMax)
                return p.x < HarborPlan.Lagoon.xMax;
            if (p.y > HarborPlan.Mole.yMin)
                return p.x < HarborPlan.Mole.xMin;
            return p.x < (p.y > HarborPlan.Mouth.yMin ? HarborPlan.Mouth.xMax : SeaWest);
        }

        // the beach ends out there
        const float SeaWest = -136f;

        // the walks and the floors of the huts beside them
        static Rect[] ownWalkRects;
        public static Rect[] WalkRects
        {
            get
            {
                if (ownWalkRects == null)
                {
                    var list = new List<Rect>();
                    foreach (Boardwalk walk in Boardwalks)
                        list.Add(walk.Area);
                    foreach (Landmark m in Landmarks)
                        if (m.Zone == HarborZone.StiltVillage && m.Open)
                            list.Add(m.Area);
                    ownWalkRects = list.ToArray();
                }
                return ownWalkRects;
            }
        }

        // Where land or a walk ends at the water. Nobody gets over it, everybody can shoot over it.
        public readonly struct Edge
        {
            public readonly Vector2 From, To, Out;
            // Walk: a boardwalk or a hut, Land: quay or beach
            public readonly Surface Of;

            public Edge(Vector2 from, Vector2 to, Vector2 outward, Surface of)
            {
                From = from;
                To = to;
                Out = outward;
                Of = of;
            }

            public float Length => (To - From).magnitude;
            public Vector2 Middle => (From + To) * 0.5f;
            // the front of a piece (-z) looks to the water
            public float Yaw => Out.y < -0.5f ? 0f : Out.y > 0.5f ? 180f : Out.x < 0f ? 90f : 270f;
        }

        static Edge[] ownEdges;
        // inside of the map
        public static Edge[] Edges => ownEdges ??= EdgesOf(HalfX, HalfZ);

        // Cut along every line where the surface can change, west to east and south to north.
        public static void Cells(float halfX, float halfZ, out float[] xs, out float[] zs)
        {
            var x = new SortedSet<float> { -halfX, halfX };
            var z = new SortedSet<float> { -halfZ, halfZ };
            void Cut(Rect r)
            {
                foreach (float v in new[] { r.xMin, r.xMax })
                    if (Mathf.Abs(v) < halfX)
                        x.Add(Mathf.Round(v * 100f) / 100f);
                foreach (float v in new[] { r.yMin, r.yMax })
                    if (Mathf.Abs(v) < halfZ)
                        z.Add(Mathf.Round(v * 100f) / 100f);
            }
            foreach (Rect r in new[] { HarborPlan.Basin, HarborPlan.Mouth, HarborPlan.Mole, HarborPlan.Lagoon, HarborPlan.Freighter, HarborPlan.Barge })
                Cut(r);
            foreach (Rect r in WalkRects)
                Cut(r);
            if (halfX > -SeaWest)
                x.Add(SeaWest);
            xs = new float[x.Count];
            zs = new float[z.Count];
            x.CopyTo(xs);
            z.CopyTo(zs);
        }

        public static Edge[] EdgesOf(float halfX, float halfZ)
        {
            Cells(halfX, halfZ, out float[] xs, out float[] zs);
            var list = new List<Edge>();
            Surface At(int i, int k) => SurfaceAt(new Vector2((xs[i] + xs[i + 1]) * 0.5f, (zs[k] + zs[k + 1]) * 0.5f));
            // 0: water does not begin here, 1: behind it, -1: before it
            int Side(Surface a, Surface b) => a == Surface.Water && (b == Surface.Land || b == Surface.Walk) ? -1 : b == Surface.Water && (a == Surface.Land || a == Surface.Walk) ? 1 : 0;
            void Scan(int lines, int steps, System.Func<int, int, (int side, Surface of)> look, System.Func<int, int, Vector2> corner, Vector2 forward)
            {
                for (int line = 1; line < lines; line++)
                {
                    int from = 0;
                    (int side, Surface of) was = (0, Surface.Land);
                    for (int step = 0; step <= steps; step++)
                    {
                        (int side, Surface of) now = step < steps ? look(line, step) : (0, Surface.Land);
                        if (now == was)
                            continue;
                        if (was.side != 0)
                            list.Add(new Edge(corner(line, from), corner(line, step), forward * was.side, was.of));
                        was = now;
                        from = step;
                    }
                }
            }
            (int, Surface) Between(Surface a, Surface b)
            {
                int side = Side(a, b);
                return (side, side > 0 ? a : side < 0 ? b : Surface.Land);
            }
            Scan(xs.Length - 1, zs.Length - 1, (i, k) => Between(At(i - 1, k), At(i, k)), (i, k) => new Vector2(xs[i], zs[k]), Vector2.right);
            Scan(zs.Length - 1, xs.Length - 1, (k, i) => Between(At(i, k - 1), At(i, k)), (k, i) => new Vector2(xs[i], zs[k]), Vector2.up);
            return list.ToArray();
        }

        static bool OnLand(Vector2 p) => HarborPlan.InMap(p.x, p.y) && SurfaceAt(p) == Surface.Land;

        // Does the land jut out at this end of an edge? ahead: on along the edge, outward: to its water.
        public static bool Juts(Vector2 end, Vector2 ahead, Vector2 outward) =>
            OnLand(end - ahead * 0.3f - outward * 0.3f) && HarborPlan.InMap(end.x + ahead.x * 0.3f, end.y + ahead.y * 0.3f) && !OnLand(end + ahead * 0.3f - outward * 0.3f) && SurfaceAt(end + ahead * 0.3f + outward * 0.3f) == Surface.Water;

        // sand runs into the water, no quay wall
        public static bool IsBeach(Edge e) => e.Of == Surface.Land && e.Middle.y < -43f;

        // ----- ground -----

        public enum GroundKind { Slab, Quay, Cobbles, Paving, Asphalt, Gravel, Sand, WetSand, Soil, Moss }

        public readonly struct GroundArea
        {
            public readonly string Id;
            public readonly GroundKind Kind;
            public readonly Rect Area;

            public GroundArea(string id, GroundKind kind, float x1, float z1, float x2, float z2)
            {
                Id = id;
                Kind = kind;
                Area = Box(x1, z1, x2, z2);
            }
        }

        // where Boxtown plays football
        public static Rect Pitch => Box(94.4f, 10f, 112f, 32f);

        // How far ground and sea go on beyond the edge, west/east and south/north.
        public const float OutsideX = 175f, OutsideZ = 135f;

        // The later one lies on the earlier one, Slab where there is none. Only where it is not wet (IsWet).
        static GroundArea[] ownGround;
        public static GroundArea[] Ground => ownGround ??= new GroundArea[]
        {
            new GroundArea("market", GroundKind.Cobbles, -66f, 20f, -20f, 66f), new GroundArea("winter_yard", GroundKind.Gravel, -66f, 66f, -20f, OutsideZ),
            new GroundArea("anchor_street", GroundKind.Paving, -20f, 20f, 24f, 95f), new GroundArea("aquarium", GroundKind.Paving, 44f, 46f, 100f, 86f),
            new GroundArea("boxtown", GroundKind.Gravel, 36f, -2f, 90f, 42f), new GroundArea("pitch", GroundKind.Soil, Pitch.xMin, Pitch.yMin, Pitch.xMax, Pitch.yMax),
            new GroundArea("beach", GroundKind.Sand, -OutsideX, -OutsideZ, -60f, -44f), new GroundArea("shore", GroundKind.WetSand, -OutsideX, -48.4f, -62f, -44f),
            new GroundArea("ship_yard", GroundKind.Gravel, -60f, -OutsideZ, -6f, -46f), new GroundArea("slipway", GroundKind.Slab, -54f, -77f, -10f, -59f), new GroundArea("jungle", GroundKind.Moss, 30f, -OutsideZ, OutsideX, -20f),
            // the quay all around the basin
            new GroundArea("mole", GroundKind.Quay, -112f, 14f, -66f, 24f), new GroundArea("north_quay", GroundKind.Quay, -66f, 14f, 30f, 20f), new GroundArea("east_quay", GroundKind.Quay, 24f, -38f, 30f, 14f),
            new GroundArea("south_quay", GroundKind.Quay, -62f, -38f, 24f, -32f),
        };

        public static GroundKind GroundAt(Vector2 p)
        {
            for (int i = Ground.Length - 1; i >= 0; i--)
                if (Ground[i].Area.Contains(p))
                    return Ground[i].Kind;
            return GroundKind.Slab;
        }

        // Roads and trodden ways as bands with a soft edge. Street: asphalt, Path: earth or sand. Nothing stands on them.
        static Road[] ownWays;
        public static Road[] Ways => ownWays ??= new Road[]
        {
            // from the corner of the quay out of the harbor
            new Road("harbor_road", RoadKind.Street, 6f, 27f, 20f, 31f, 32f, 40f, 42f, 41f, 58f, 41f, 76f, 47f, 86f, 60f, 88.4f, 88f, 88.4f, 111f, 86f, OutsideX, 82f),
            new Road("east_road", RoadKind.Street, 5f, 88f, 87f, 104.6f, 78f, 104f, 60f, 101f, 44f, 91f, 36f, 91f, 6f, 90f, -4f, 70f, -7f, 46f, -5f, 30f, -4f),
            // Anchor Street, she has had a few
            new Road("anchor_street", RoadKind.Street, 5.4f, 5f, 20f, 5.4f, 32f, 7.4f, 43f, 3.4f, 55f, 7.4f, 68f, 8f, 75f),
            new Road("tug_lane", RoadKind.Path, 3f, 2f, 60f, -8f, 60f, -16f, 62f, -17f, 76f, -10f, 82f, -2f, 90f),
            new Road("back_yards", RoadKind.Path, 3f, 24.6f, 72f, 24.6f, 56f, 25f, 34f),
            new Road("yard_lane", RoadKind.Path, 3.4f, -20f, 64f, -42f, 62f, -62f, 66f, -64.4f, 77.4f),
            new Road("winter_lane", RoadKind.Path, 3f, -45f, 63f, -45f, 79f, -30f, 83f, -17f, 80f),
            // the south
            new Road("beach_way", RoadKind.Path, 3.4f, -57f, -41f, -60.2f, -44f, -62.6f, -45.7f, -70f, -46.4f, -84f, -48f, -104f, -48.6f),
            new Road("beach_loop", RoadKind.Path, 3f, -107.4f, -52f, -106.2f, -66f, -107f, -84f, -96f, -90f),
            new Road("beach_middle", RoadKind.Path, 3f, -108f, -62f, -88f, -62f, -73f, -62f, -71.75f, -64f, -71.75f, -75f, -60f, -78f),
            new Road("yard_way", RoadKind.Path, 3.4f, -57f, -40f, -57f, -78f, -57f, -90f),
            new Road("helling_way", RoadKind.Path, 3.4f, -57f, -54f, -30f, -53f, -5f, -52f),
            new Road("yard_south", RoadKind.Path, 3.4f, -38f, -79f, -30f, -90f, -8f, -89f, -5f, -76f, -5f, -44f),
            new Road("factory_way", RoadKind.Path, 3.4f, -5f, -49f, 12f, -49f, 27f, -48f, 27f, -90f),
            // the jungle
            new Road("jungle_gate", RoadKind.Path, 3.4f, 30f, -26f, 38f, -28f, 52f, -30f, 60f, -32f, 67f, -40f),
            new Road("jungle_east", RoadKind.Path, 3.4f, 108f, -14f, 100f, -20f, 85f, -24f, 82f, -36f),
            new Road("jungle_link", RoadKind.Path, 3f, 60f, -32f, 70.4f, -32f, 77f, -25f, 85f, -24f),
            new Road("jungle_bridge", RoadKind.Path, 2.6f, 38f, -28f, 37.4f, -42f, 41f, -48f, 41f, -58f, 42f, -63.2f),
            new Road("jungle_south", RoadKind.Path, 3f, 41f, -60f, 55f, -61f, 60f, -60f),
            new Road("jungle_back", RoadKind.Path, 3f, 55f, -61f, 56f, -80f, 58f, -88f, 80f, -86f, 84f, -78f),
            new Road("jungle_quay", RoadKind.Path, 3f, 27f, -48f, 32f, -46f, 38f, -46f),
        };

        // The way around the basin, always free: where one walks in its middle.
        static Vector2[] ownQuayRing;
        public static Vector2[] QuayRing => ownQuayRing ??= new Vector2[]
        {
            V(-90f, 21.6f), V(-66f, 19f), V(-24f, 19.6f), V(20f, 17.4f), V(25.8f, 14f), V(25.8f, -28f), V(24f, -35f), V(8f, -42f), V(-12f, -42f), V(-20f, -41.55f), V(-28.6f, -41.55f), V(-33f, -35.4f), V(-57f, -36f), V(-60.2f, -44f), V(-62.6f, -45.7f), V(-70f, -46.4f), V(-84f, -48f), V(-104f, -48.6f)
        };
        public const float RingWidth = 2.2f;

        public static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b) => CheckpointLayout.SegmentDistance(p, a, b);

        public static bool OnWay(Vector2 p, float margin = 0f)
        {
            foreach (Road way in Ways)
                for (int i = 1; i < way.Points.Length; i++)
                    if (SegmentDistance(p, way.Points[i - 1], way.Points[i]) <= way.HalfWidth + margin)
                        return true;
            for (int i = 1; i < QuayRing.Length; i++)
                if (SegmentDistance(p, QuayRing[i - 1], QuayRing[i]) <= RingWidth * 0.5f + margin)
                    return true;
            return false;
        }

        // ----- the edge of the map -----

        // Kit pieces of 4 m along a line, stretched to fill it. Their front looks to the south, or west if the line runs north.
        public readonly struct FenceLine
        {
            public readonly string Piece;
            public readonly Vector2 From, To;

            public FenceLine(string piece, float x1, float z1, float x2, float z2)
            {
                Piece = piece;
                From = new Vector2(x1, z1);
                To = new Vector2(x2, z2);
            }

            public float Length => (To - From).magnitude;
            public float Yaw => Mathf.Abs(To.x - From.x) > Mathf.Abs(To.y - From.y) ? 0f : 90f;
        }

        public const float FenceStep = 4f, FenceThick = 0.3f;

        static FenceLine[] ownFences;
        public static FenceLine[] Fences => ownFences ??= new FenceLine[]
        {
            new FenceLine("Prop_Fence_4", -65.6f, 94.5f, 114.5f, 94.5f), new FenceLine("Prop_Fence_4", 114.5f, 90f, 114.5f, 94.5f), new FenceLine("Prop_Fence_4", 114.5f, -20f, 114.5f, 78f),
            new FenceLine("Prop_Fence_4", -60f, -94.5f, 30f, -94.5f),
        };

        // Where road and beach go on but not for us, and what grows over the edge.
        static Prop[] ownBarricades;
        public static Prop[] Barricades => ownBarricades ??= Rim();

        static Prop[] Rim()
        {
            var list = new List<Prop>();
            for (int i = 0; i < 4; i++)
                list.Add(new Prop("Prop_Barrier", 114.4f, 79.5f + i * 3f, 90f));
            // the brook below the rope bridge, ankle deep
            for (int i = 0; i < 3; i++)
                list.Add(new Prop("Wild_Brook_8", 33f + i * 8f, -53f));
            string[] rocks = { "Wild_Rocks_A", "Wild_Rocks_B", "Wild_Rocks_C" };
            for (int i = 0; i < 9; i++)
                list.Add(new Prop(rocks[i % 3], -114.4f, -93f + i * 5f, i * 83f % 360f));
            for (int i = 0; i < 11; i++)
                list.Add(new Prop(rocks[(i + 1) % 3], -110f + i * 4.6f, -94.4f, i * 67f % 360f));
            string[] green = { "Wild_Undergrowth_A", "Wild_Undergrowth_C", "Wild_Undergrowth_B", "Wild_Undergrowth_D" };
            for (int i = 0; i < 18; i++)
                list.Add(new Prop(green[i % 4], 32f + i * 4f, -93.4f, i % 4 * 90f));
            return list.ToArray();
        }

        // Beyond the edge, only to look at: warehouses in the north and east, the forest goes on in the south east, and out at sea
        // lies what never got in.
        static Prop[] ownBackdrop;
        public static Prop[] Backdrop => ownBackdrop ??= Outside();

        static Prop[] Outside()
        {
            var list = new List<Prop>
            {
                new Prop("Town_Skyline_A", -40f, 112f), new Prop("Town_Skyline_B", 4f, 114f), new Prop("Town_Skyline_C", 47f, 111f), new Prop("Town_Skyline_A", 91f, 115f),
                new Prop("Town_Skyline_C", 135f, 58f, 90f), new Prop("Town_Skyline_B", 133f, 14f, 90f), new Prop("Town_Skyline_A", 138f, 106f, 45f),
                // the sea: wrecks that stick out, a tug that still waits, buoys
                new Prop("Ship_WreckB", -146f, -20f, 24f, lift: HarborPlan.WaterY - 2.4f), new Prop("Ship_Tug", -134f, 34f, 200f, lift: HarborPlan.WaterY), new Prop("Ship_WreckA", -150f, 74f, 80f, lift: HarborPlan.WaterY - 3.4f),
                new Prop("Ship_Trawler_A", -128f, 60f, 130f, lift: HarborPlan.WaterY), new Prop("Ship_Trawler_B", -98f, 110f, 15f, lift: HarborPlan.WaterY), new Prop("Ship_Yacht", -80f, 104f, 160f, lift: HarborPlan.WaterY),
                new Prop("Ship_Rowboat_A", -122f, 80f, 70f, lift: HarborPlan.WaterY), new Prop("Ship_Rowboat_B", -124f, 4f, 20f, lift: HarborPlan.WaterY),
                new Prop("Prop_Buoys_A", -119f, -10f, 0f, lift: HarborPlan.WaterY), new Prop("Prop_Buoys_B", -121f, -30f, 40f, lift: HarborPlan.WaterY), new Prop("Prop_Buoys_A", -132f, -6f, 90f, lift: HarborPlan.WaterY),
                new Prop("Prop_Buoys_B", -136f, 52f, 10f, lift: HarborPlan.WaterY),
            };
            string[] trees = { "Wild_Tree_A", "Wild_Palm_A", "Wild_Tree_C", "Wild_Palm_C", "Wild_Tree_B", "Wild_Tree_D", "Wild_Palm_B" };
            for (int i = 0; i < 22; i++)
                list.Add(new Prop(trees[i % 7], 120f + i * 13 % 26, -92f + i * 3.6f, i * 71f % 360f));
            for (int i = 0; i < 12; i++)
                list.Add(new Prop(trees[(i + 3) % 7], 34f + i * 7f, -101f - i * 7 % 12, i * 53f % 360f));
            return list.ToArray();
        }

        // ----- helpers -----

        // Buildings of several storeys, each with children L0 to L2 (World/StoreyBuilding).
        public static readonly string[] Storeyed = { "ship_bow", "ship_hold_a", "ship_hold_b", "ship_stern", "lighthouse", "box_a", "box_b", "box_c", "box_d", "box_e", "box_f" };

        public static bool IsStoreyed(Landmark m) => System.Array.IndexOf(Storeyed, m.Id) >= 0;

        // one floor, walls and a roof that opens over whoever walks in
        public static readonly string[] Houses =
        {
            "casino", "stilt_1", "stilt_2", "stilt_3", "stilt_4", "stilt_5", "stilt_6", "stilt_7", "stilt_8", "stilt_9", "stilt_10", "stilt_11", "smokehouse", "net_loft",
            "tattoo", "laundry", "karaoke", "pawn", "hotel", "church", "diner", "port_office", "aquarium", "sail_loft", "factory", "fruit_hall"
        };

        public static bool IsHouse(Landmark m) => System.Array.IndexOf(Houses, m.Id) >= 0;

        // Is somebody below a roof here, on the storey of p?
        // Models that are more than their room: the room in the space of the model, seen from its middle.
        static readonly System.Collections.Generic.Dictionary<string, Rect> rooms = new System.Collections.Generic.Dictionary<string, Rect>();
        public static Rect RoomOf(Landmark m) => rooms.TryGetValue(m.Id, out Rect room) ? room : new Rect(m.Size * -0.5f, m.Size);

        static bool InRoom(Landmark m, Vector2 p) => RoomOf(m).Contains(Turn(p - Flat(m.Center), -m.Yaw));

        public static bool Indoors(Vector3 p)
        {
            int level = LevelOf(p);
            foreach (Landmark m in Landmarks)
            {
                if (IsHouse(m) ? level > 0 || !InRoom(m, Flat(p)) : !IsStoreyed(m) || !m.Holds(Flat(p)))
                    continue;
                // the deck of the freighter lies open, but for the cabins below the bridge
                if (m.Zone == HarborZone.Freighter)
                    return level == 0 || m.Id == "ship_stern";
                return m.Id != "lighthouse" || (Flat(p) - Flat(m.Center)).magnitude <= HarborPlan.LighthouseRadius;
            }
            return false;
        }

        public static float StandHeight(Vector3 p) => p.y + (Indoors(p) ? MapFloor.Top : 0f);

        // the squad of a SquadBrain in the scene ("Squad <id>")
        public static Squad FindSquad(string brainName)
        {
            foreach (Squad squad in Squads)
                if (brainName == "Squad " + squad.Id)
                    return squad;
            return null;
        }

        // The Dschungelmungel in his grove.
        public static IEnumerable<Vector3> BossHomes()
        {
            foreach (Squad squad in Squads)
                if (squad.Boss)
                    yield return squad.Position;
        }
    }
}
