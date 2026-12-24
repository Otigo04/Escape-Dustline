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
    // Everything fixed about Checkpoint Zero, as plain data. The numbers shared with the mechanics and the models are in
    // CheckpointPlan; design and zone table: docs/superpowers/specs/2026-12-23-checkpoint-zero-design.md. Built by
    // Dustline > Build Checkpoint Zero, checked by CheckpointCheck. This part: zones, starts, exits, ways, what stands, what
    // the mechanics and events use, and the types of the lists in CheckpointLayout.Content.cs (Squads, Containers, Props,
    // Variants, LootTier, Difficulty).
    // The builder places the wall, Landmarks, CrushableCars, Fences, Barricades and the ground: they do not belong into Props.
    // Searchlights, guns, gate, mines with their signs, belt, raft, cable with its masts, visa desks and whatever an event
    // brings are put up at run time.
    // The lists are made when they are first asked for: CheckpointLayout.Content.cs uses some of them for its own, and nobody
    // knows which of the two files C# sets up first.
    // Every position has its feet on its storey: y = 0, 4 or 8 (At). The map is not square: HalfX, HalfZ.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class CheckpointLayout
    {
        public const string MapId = CheckpointPlan.MapId;
        public const float HalfX = CheckpointPlan.HalfX, HalfZ = CheckpointPlan.HalfZ;
        public const float BossLeash = CheckpointPlan.BossLeash;

        static Vector2 V(float x, float z) => new Vector2(x, z);
        public static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
        public static Vector2 Turn(Vector2 v, float yaw) => HarvestLayout.Turn(v, yaw);
        static Rect Box(float x1, float z1, float x2, float z2) => Rect.MinMaxRect(x1, z1, x2, z2);

        // a place on a storey, 0 to 2
        public static Vector3 At(float x, float z, int level = 0) => new Vector3(x, level * Storeys.Height, z);
        public static int LevelOf(Vector3 p) => Storeys.FloorOf(p.y);

        // ----- types of the content -----

        // A squad keeps to its storey: the waypoints lie on the level of its post.
        public sealed class Squad
        {
            public readonly string Id;
            public readonly CheckpointZone Zone;
            public readonly Vector3 Position;
            public readonly bool Boss;
            public readonly Member[] Members;
            public SquadRoutine Routine { get; private set; } = SquadRoutine.Guard;
            public Vector3[] Waypoints { get; private set; } = new Vector3[0];
            // only in raids that roll this variant (RaidVariety), null = always there
            public string Variant { get; private set; }
            public int Level => LevelOf(Position);

            public Squad(string id, CheckpointZone zone, float x, float z, int level, bool boss, params Member[] members)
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
            public readonly CheckpointZone Zone;
            public readonly float X, Z, Yaw;
            public readonly int Level;
            // only in raids that roll this variant (RaidVariety), null = always there
            public readonly string Variant;

            public ContainerSpot(string model, CheckpointZone zone, float x, float z, int level = 0, float yaw = 0f, string variant = null)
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

        // A piece of CheckpointKit (full name, "Far_Bench"). Front -z, turned by Yaw.
        public readonly struct Prop
        {
            public readonly string Piece;
            public readonly float X, Z, Yaw;
            public readonly int Level;
            public readonly string Variant;

            public Prop(string piece, float x, float z, float yaw = 0f, int level = 0, string variant = null)
            {
                Piece = piece;
                X = x;
                Z = z;
                Yaw = yaw;
                Level = level;
                Variant = variant;
            }

            public Vector3 Position => At(X, Z, Level);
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
            public readonly CheckpointZone Zone;
            public readonly Rect Area;

            public ZoneArea(CheckpointZone zone, Rect area)
            {
                Zone = zone;
                Area = area;
            }
        }

        // The first one that holds a point counts. The wall walk and The Eye are asked before (ZoneAt).
        static ZoneArea[] ownZones;
        public static ZoneArea[] Zones => ownZones ??= new ZoneArea[]
        {
            new ZoneArea(CheckpointZone.TheWall, Box(CheckpointPlan.WallWest, -80f, CheckpointPlan.ApronEast, 80f)),
            new ZoneArea(CheckpointZone.WaitingTown, Box(-130f, 18f, -80f, 80f)),
            // with the overflow meadow south of the road
            new ZoneArea(CheckpointZone.LongQueue, Box(-130f, -80f, -84f, 18f)),
            new ZoneArea(CheckpointZone.CustomsHall, Box(-80f, 20f, CheckpointPlan.WallWest, 80f)),
            new ZoneArea(CheckpointZone.Impound, Box(-84f, -80f, CheckpointPlan.WallWest, -24f)),
            new ZoneArea(CheckpointZone.Inspection, Box(-84f, -24f, CheckpointPlan.WallWest, 20f)),
            new ZoneArea(CheckpointZone.PoppyStrip, Box(CheckpointPlan.ApronEast, -80f, 43f, 80f)),
            new ZoneArea(CheckpointZone.River, Box(43f, -80f, 71f, 80f)),
            new ZoneArea(CheckpointZone.ZeroPlaza, Box(76f, 25f, 130f, 80f)),
            new ZoneArea(CheckpointZone.FarSide, Box(71f, -80f, 130f, 80f)),
        };

        public static CheckpointZone ZoneAt(Vector3 p)
        {
            if (CheckpointPlan.SectionAt(p.x, p.z) != null && LevelOf(p) == 2)
                return CheckpointZone.WallWalk;
            if ((Flat(p) - Flat(CheckpointPlan.Eye)).magnitude <= CheckpointPlan.EyeRadius + 2f)
                return CheckpointZone.TheEye;
            foreach (ZoneArea zone in Zones)
                if (zone.Area.Contains(Flat(p)))
                    return zone.Zone;
            return CheckpointZone.PoppyStrip;
        }

        // ----- starts and exits -----

        // One of these is rolled per raid (RaidSpawns), the first is PlayerStart. All in the far west, x < -84: beside the end
        // of the queue, on both sides of the tent town, on the meadow. No enemy stands within StartClear of any of them.
        static Vector2[] ownPlayerStarts;
        public static Vector2[] PlayerStarts => ownPlayerStarts ??= new Vector2[] { V(-122f, 9.6f), V(-121f, 30f), V(-120f, 68f), V(-100f, 75f), V(-121f, -36f), V(-116f, -62f) };
        public static Vector3 PlayerStart => At(PlayerStarts[0].x, PlayerStarts[0].y);
        public const float StartClear = 28f;
        public static Vector3 BossHome => CheckpointPlan.BossHome;

        public const string WayBack = "way_back", RiverBoat = "river_boat", BorderHouse = "border_house";

        static Exit[] ownExits;
        public static Exit[] Exits => ownExits ??= new Exit[]
        {
            new Exit(WayBack, "The Way Back", -124f, -20f, ExitRule.Always, 0f, 0f, 90f),
            new Exit(RiverBoat, "River Boat", 47.5f, 72f, ExitRule.CallIn, 0f, 0f, 150f),
            // on the avenue in front of the Border House, open for whoever has a stamped visa (VisaDesk)
            new Exit(BorderHouse, "Border House", 122f, -8f, ExitRule.Visa, 0f, 0f, 150f),
        };

        static QuestSpot[] ownQuestPlaces;
        public static QuestSpot[] QuestPlaces => ownQuestPlaces ??= new QuestSpot[]
        {
            new QuestSpot("c_queue", -104f, 0f, 0, 6f), new QuestSpot("c_school", -112f, 62f, 0, 6f), new QuestSpot("c_kitchen", -94f, 36f, 0, 6f), new QuestSpot("c_hall", -56f, 40f, 0, 7f),
            new QuestSpot("c_impound", -61f, -49f, 0, 7f), new QuestSpot("c_cells", -23f, 48f, 1, 6f), new QuestSpot("c_signals", -23f, 70f, 1, 6f), new QuestSpot("c_walk", -23f, -28f, 2, 6f),
            new QuestSpot("c_tank", 12f, -46f, 0, 5f), new QuestSpot("c_eye", 20f, 46f, 1, 6f), new QuestSpot("c_line", 58f, 0f, 0, 4f), new QuestSpot("c_cafe", 92f, -34f, 0, 6f), new QuestSpot("c_chapel", 112f, -58f, 0, 6f),
        };

        // Marksmen on the wall walk, behind the parapet on the side they watch. Nobody else stands here.
        public readonly struct Sniper
        {
            public readonly string Section;
            public readonly Vector3 Position;
            // where he looks, 0 = north, 90 = east
            public readonly float Yaw;

            public Sniper(string section, float x, float z, float yaw)
            {
                Section = section;
                Position = At(x, z, 2);
                Yaw = yaw;
            }
        }

        static Sniper[] ownSnipers;
        public static Sniper[] Snipers => ownSnipers ??= new Sniper[]
        {
            // over the impound yard, over the customs hall, over the strip and The Eye
            new Sniper("barracks", -28.4f, -60f, 270f), new Sniper("scanner", -28.4f, 28f, 270f), new Sniper("cells", -17.6f, 50f, 90f),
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
            new EventSpot("breakthrough", -118f, 0f, 10f), new EventSpot("balloon", 82f, -62f, 8f), new EventSpot("border_open", -23f, 0f, 14f),
            new EventSpot("lost_luggage", -33f, 24f, 16f), new EventSpot("fireworks", -46f, -33f, 14f), new EventSpot("thunderstorm", 17f, 0f, 40f),
        };

        public static EventSpot FindEvent(string id) => System.Array.Find(EventSpots, e => e.Id == id);

        // Breakthrough: from the end of the queue down its middle lane, between the two islands below the canopy, through
        // the gate, and to a stop in the poppies beside the road. TankLane meters wide; only CrushableCars stand in it.
        static Vector3[] ownTankCourse;
        public static Vector3[] TankCourse => ownTankCourse ??= new Vector3[]
        {
            At(-118f, 0f), At(-76f, 0f), At(-42f, 0f), At(-12f, 0f), At(4f, 0f), At(14f, 4f), At(20f, 10.4f)
        };
        public const float TankLane = 4.4f;

        // A car of its own on the way of the tank: flattened in the event, solid until then. In the scene "Crush <index>".
        public readonly struct CrushableCar
        {
            public readonly string Model;
            public readonly Vector3 Position;
            public readonly float Yaw;

            public CrushableCar(string model, float x, float z, float yaw)
            {
                Model = model;
                Position = At(x, z);
                Yaw = yaw;
            }
        }

        // They wait to the east: the front of a car is -z, so 270 turns its nose to +x.
        static CrushableCar[] ownCrushableCars;
        public static CrushableCar[] CrushableCars => ownCrushableCars ??= new CrushableCar[]
        {
            new CrushableCar("Car_Hatch_A", -109.6f, 0.1f, 270f), new CrushableCar("Car_Estate_B", -103.2f, -0.2f, 268f), new CrushableCar("Car_Oldtimer_A", -96.8f, 0.2f, 271f),
            new CrushableCar("Car_Micro_B", -90.6f, 0f, 270f), new CrushableCar("Car_Taxi_A", -68f, 0.2f, 270f), new CrushableCar("Car_Hatch_B", -50f, -0.2f, 272f),
        };

        // The balloon: in from the south west, over the queue, the wall and the river, down on the meadow behind the raft.
        // Heights are those of its basket.
        static Vector3[] ownBalloonCourse;
        public static Vector3[] BalloonCourse => ownBalloonCourse ??= new Vector3[]
        {
            new Vector3(-150f, 22f, -30f), new Vector3(-104f, 18f, -20f), new Vector3(-60f, 17f, -22f), new Vector3(-23f, 18f, -34f), new Vector3(18f, 15f, -46f),
            new Vector3(58f, 12f, -58f), new Vector3(76f, 6f, -62f), new Vector3(82f, 0f, -62f)
        };

        // The luggage belt: from the sorting table in the hall out through its east wall, round to the scanner tunnel and
        // through the wall to its end above the safe corridor west of the mine field. BeltWidth is what one stands on.
        static Vector3[] ownBeltCourse;
        public static Vector3[] BeltCourse => ownBeltCourse ??= new Vector3[] { At(-63f, 27f), At(-33.5f, 27f), At(-33.5f, 24f), At(-8f, 24f) };
        public const float BeltWidth = 2.6f;

        // Thunderstorm: four cabinets inside the wall whose electric locks spring open. The door of a cabinet is its -z side,
        // turned by Yaw.
        public readonly struct Locker
        {
            public readonly string Id;
            public readonly Vector3 Position;
            public readonly float Yaw;

            public Locker(string id, float x, float z, int level, float yaw)
            {
                Id = id;
                Position = At(x, z, level);
                Yaw = yaw;
            }
        }

        static Locker[] ownLockers;
        public static Locker[] Lockers => ownLockers ??= new Locker[]
        {
            new Locker("barracks", -17f, -66f, 1, 90f), new Locker("armoury", -17f, -22f, 1, 90f), new Locker("scanner", -17f, 27f, 1, 90f), new Locker("signals", -17f, 72f, 0, 90f),
        };

        // Border Open: the strong room with the retained valuables, at the western foot of the wall between the gate and the
        // service door. Walls and roof come from the builder, the leaf that closes it and what lies inside from the event.
        public static Vault VaultSpot => new Vault("valuables", At(-37.4f, -18f), 90f, 3f, 3f);
        public const float VaultWall = OldTownLayout.VaultWall, VaultHeight = OldTownLayout.VaultHeight;

        // ----- the strip -----

        // A trodden path without mines. In a field no mine lies closer to its line than half the Width.
        public readonly struct SafePath
        {
            public readonly string Id;
            public readonly float Width;
            public readonly Vector2[] Points;

            public SafePath(string id, float width, params Vector2[] points)
            {
                Id = id;
                Width = width;
                Points = points;
            }

            public float Distance(Vector2 p)
            {
                float best = float.MaxValue;
                for (int i = 1; i < Points.Length; i++)
                    best = Mathf.Min(best, SegmentDistance(p, Points[i - 1], Points[i]));
                return best;
            }
        }

        static SafePath[] ownSafePaths;
        public static SafePath[] SafePaths => ownSafePaths ??= new SafePath[]
        {
            // along the eastern foot of the wire, from edge to edge: every way out of the wall ends on it
            new SafePath("patrol_west", 4f, V(-7f, -77f), V(-6.8f, -40f), V(-7.2f, 0f), V(-6.9f, 40f), V(-7f, 77f)),
            // along the river
            new SafePath("patrol_river", 4f, V(42.5f, -77f), V(42f, -52f), V(42.5f, 0f), V(42f, 40f), V(43f, 72f)),
            // through the fields
            new SafePath("belt_to_eye", 3.4f, V(-7f, 24f), V(1f, 25.5f), V(9f, 21f), V(17f, 25f), V(20f, 35f)),
            new SafePath("road_to_eye", 3.4f, V(26f, 7f), V(28f, 18f), V(24f, 26f), V(22f, 35f)),
            new SafePath("service_to_road", 3.4f, V(-7f, -28f), V(2f, -26f), V(10f, -20f), V(16f, -7f)),
            new SafePath("tank_to_bridge", 3.4f, V(14f, -39f), V(21f, -32f), V(27f, -22f), V(35f, -7f)),
            new SafePath("south_loop", 3.4f, V(8f, -52f), V(12f, -62f), V(21f, -67f), V(30f, -62f), V(41f, -57f)),
            new SafePath("south_edge", 3.4f, V(21f, -67f), V(18f, -77f)),
            // the open ground between the fields
            new SafePath("breach_to_raft", 3.4f, V(-7f, -50f), V(5f, -51.5f), V(20f, -51f), V(32f, -49f), V(42f, -52f)),
            new SafePath("cells_to_eye", 3.4f, V(-7f, 48f), V(3f, 50f), V(11f, 46f)),
            new SafePath("eye_to_boat", 3.4f, V(29f, 47f), V(36f, 56f), V(43f, 70f)),
            // to the doors of what stands in it
            new SafePath("to_greenhouse", 3.4f, V(11.4f, 7f), V(10f, 14.6f)),
            new SafePath("behind_the_glass", 3.4f, V(-7f, 16.9f), V(-4.8f, 16.9f)),
            new SafePath("to_bunker", 3.4f, V(34.6f, 7f), V(37f, 17f)),
            new SafePath("to_farm", 3.4f, V(32f, -49f), V(30.7f, -42.4f)),
            new SafePath("to_mill", 3.4f, V(13f, -62.8f), V(8.6f, -65f)),
        };

        public static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float t = d.sqrMagnitude < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
            return (a + d * t - p).magnitude;
        }

        public static bool OnSafePath(Vector2 p, float margin = 0f)
        {
            foreach (SafePath path in SafePaths)
                if (path.Distance(p) <= path.Width * 0.5f + margin)
                    return true;
            // nobody mines a room, or the step before a door
            foreach (Landmark m in Landmarks)
                if (m.Zone == CheckpointZone.PoppyStrip && IsHouse(m) && Grown(m.Area, 0.6f + margin).Contains(p))
                    return true;
            foreach (Door d in Doors)
                if ((d.At - p).magnitude <= DoorClear + margin && CheckpointPlan.Strip.Contains(d.At))
                    return true;
            return false;
        }

        static Rect Grown(Rect r, float by) => Rect.MinMaxRect(r.xMin - by, r.yMin - by, r.xMax + by, r.yMax + by);

        // ----- what stands -----

        public sealed class Landmark
        {
            public readonly string Id, Model;
            public readonly CheckpointZone Zone;
            public readonly Vector3 Center;
            public readonly float Yaw;
            // one walks into it or through it, only its walls stand in the way
            public readonly bool Open;
            // the ground it takes, before its turn
            public readonly Vector2 Size;

            public Landmark(string id, CheckpointZone zone, string model, float x, float z, float yaw, float width, float depth, bool open)
            {
                Id = id;
                Zone = zone;
                Model = model;
                Center = At(x, z);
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

        static Landmark[] ownLandmarks;
        public static Landmark[] Landmarks => ownLandmarks ??= new Landmark[]
        {
            // the waiting
            new Landmark("school_bus", CheckpointZone.WaitingTown, "Car_SchoolBus", -112f, 62f, 90f, 3f, 11f, true),
            new Landmark("kitchen", CheckpointZone.WaitingTown, "Camp_Kitchen", -94f, 38f, 0f, 8f, 6f, true),
            // the last pump before the border, right where the queue stops
            new Landmark("petrol", CheckpointZone.LongQueue, "Place_PetrolStation", -110.4f, -14.2f, 0f, 16f, 12f, true),
            new Landmark("caravan_hotel", CheckpointZone.LongQueue, "Place_CaravanHotel", -97.4f, -72f, 4f, 14f, 9f, true),
            new Landmark("hospital", CheckpointZone.WaitingTown, "Place_FieldHospital", -78.8f, 71.6f, -4f, 14f, 8f, true),
            new Landmark("speakers", CheckpointZone.WaitingTown, "Place_SpeakerTower", -126f, 50f, 20f, 4f, 4f, false),
            // the crossing
            new Landmark("canopy", CheckpointZone.Inspection, "Place_Canopy", -59f, 0f, 0f, 30f, 26f, true),
            new Landmark("hall", CheckpointZone.CustomsHall, "Place_CustomsHall", -56f, 39f, 0f, 40f, 30f, true),
            new Landmark("shed", CheckpointZone.Impound, "Place_ImpoundShed", -46f, -33f, 0f, 12f, 9f, true),
            new Landmark("carousel", CheckpointZone.Impound, "Imp_Carousel", -61f, -49f, 0f, 8f, 8f, false),
            // beside the strong room: whoever paid here paid twice
            new Landmark("exchange", CheckpointZone.Inspection, "Place_Exchange", -45.6f, -20f, 0f, 7f, 6f, true),
            new Landmark("truck_hall", CheckpointZone.CustomsHall, "Place_TruckHall", -49f, 69.2f, 0f, 16f, 10f, true),
            // the strip
            new Landmark("eye", CheckpointZone.TheEye, "Eye_Tower", 20f, 46f, 0f, 16f, 16f, true),
            // got through the wall and no further; people walk past it on the south side
            new Landmark("ram_truck", CheckpointZone.TheWall, "Car_RamTruck", -16.5f, -48.1f, 270f, 3.2f, 9.4f, false),
            new Landmark("tank_wreck", CheckpointZone.PoppyStrip, "Tank_Wreck", 12f, -46f, 28f, 3.6f, 7f, false),
            new Landmark("kennels", CheckpointZone.PoppyStrip, "Place_Kennels", 22f, 68f, 0f, 14f, 7f, true),
            // what stood here before the border, and what it left
            new Landmark("windmill", CheckpointZone.PoppyStrip, "Place_Windmill", 2f, -66.4f, 24f, 9f, 9f, false),
            new Landmark("farm", CheckpointZone.PoppyStrip, "Place_FarmRuin", 32.4f, -36f, 6f, 14f, 10f, true),
            new Landmark("greenhouse", CheckpointZone.PoppyStrip, "Place_Greenhouse", 2.4f, 16.2f, -6f, 12f, 6f, true),
            new Landmark("bunker", CheckpointZone.PoppyStrip, "Place_Bunker", 35f, 22.6f, 0f, 10f, 8f, true),
            new Landmark("mail_plane", CheckpointZone.PoppyStrip, "Place_PlaneWreck", 20.2f, -15.6f, 12f, 14f, 12f, false),
            // the river
            new Landmark("bridge", CheckpointZone.River, "Place_Bridge", 58f, 0f, 0f, 24f, 16f, true),
            // the other side: every house with its open front to the south, its walls towards the camera can be cut away
            new Landmark("guest_house", CheckpointZone.FarSide, "Place_GuestHouse", 88f, 13f, 0f, 14f, 12f, true),
            new Landmark("cafe", CheckpointZone.FarSide, "Place_Cafe", 92f, -30f, 0f, 14f, 12f, true),
            new Landmark("duty_free", CheckpointZone.FarSide, "Place_DutyFree", 115f, -30f, 0f, 14f, 12f, true),
            new Landmark("chapel", CheckpointZone.FarSide, "Place_Chapel", 113f, -61f, 0f, 10f, 14f, true),
            new Landmark("border_house", CheckpointZone.FarSide, "Place_BorderHouse", 120f, 3f, 0f, 12f, 10f, true),
            new Landmark("bakery", CheckpointZone.FarSide, "Place_Bakery", 92.4f, -14.4f, 0f, 12f, 10f, true),
            new Landmark("flower_shop", CheckpointZone.FarSide, "Place_FlowerShop", 111f, -16.8f, -6f, 7f, 6f, true),
            new Landmark("fire_station", CheckpointZone.ZeroPlaza, "Place_FireStation", 120.6f, 25.2f, 0f, 14f, 11f, true),
            new Landmark("market", CheckpointZone.FarSide, "Place_Market", 94.6f, -59f, 0f, 14f, 10f, true),
            new Landmark("row_houses", CheckpointZone.FarSide, "Place_RowHouses", 94.4f, -70.6f, 0f, 18f, 9f, true),
            new Landmark("sheep_barn", CheckpointZone.FarSide, "Place_SheepBarn", 122.6f, -73.4f, 0f, 12f, 9f, true),
            new Landmark("watermill", CheckpointZone.FarSide, "Place_Watermill", 70.2f, -38f, 0f, 11f, 9f, true),
            // the fair around the plaza
            new Landmark("ferris_wheel", CheckpointZone.ZeroPlaza, "Place_FerrisWheel", 78.6f, 72.8f, 0f, 14f, 6f, false),
            new Landmark("treehouse", CheckpointZone.FarSide, "Place_Treehouse", 75.2f, 60.4f, 15f, 7f, 7f, false),
            new Landmark("cinema", CheckpointZone.ZeroPlaza, "Place_Cinema", 121f, 71.8f, 0f, 14f, 12f, true),
            new Landmark("plaza", CheckpointZone.ZeroPlaza, "Place_Plaza", CheckpointPlan.BossHome.x, CheckpointPlan.BossHome.z, 0f, 44f, 44f, true),
            new Landmark("bandstand", CheckpointZone.ZeroPlaza, "Place_Bandstand", 100f, 74.6f, 0f, 10f, 8f, true),
        };

        // A way into a house: the middle of the opening, and which way is out (0 = to the south, 90 = to the west).
        public readonly struct Door
        {
            public readonly string House;
            public readonly Vector2 At, Out;

            public Door(string house, float x, float z, float yaw)
            {
                Landmark m = FindLandmark(house);
                House = house;
                At = m.Point(x, z);
                Out = Turn(new Vector2(0f, -1f), m.Yaw + yaw);
            }

            // where one stands before it
            public Vector2 Step => At + Out * 1.1f;
        }

        // no mine lies closer to a door than this, with the PathMargin of BorderMineRules three meters
        public const float DoorClear = 2.2f;

        // The doors of the second round, from the notes of the models (kit_west2.json, kit_far2.json).
        static Door[] ownDoors;
        public static Door[] Doors => ownDoors ??= new Door[]
        {
            new Door("border_house", -2.5f, 0.9f, 0f), new Door("petrol", 1.4f, 1.2f, 0f), new Door("caravan_hotel", 0f, -1.1f, 0f), new Door("hospital", 0f, -4f, 0f), new Door("hospital", -7f, 0f, 90f),
            new Door("exchange", 0f, -2.4f, 0f), new Door("truck_hall", 5f, -5f, 0f), new Door("truck_hall", -8f, 1.2f, 90f),
            new Door("farm", -1.3f, -5f, 0f), new Door("greenhouse", -6f, 0f, 90f), new Door("greenhouse", 6f, 0f, 270f), new Door("bunker", 2f, -4f, 0f),
            new Door("bakery", 2.4f, -5f, 0f), new Door("bakery", -6f, 1.4f, 90f), new Door("cinema", 0f, -6f, 0f), new Door("cinema", -7f, -2.6f, 90f),
            new Door("fire_station", -2.1f, -5.5f, 0f), new Door("fire_station", 4.4f, -5.5f, 0f), new Door("fire_station", -7f, 2.9f, 90f),
            new Door("row_houses", -1.3f, -4.2f, 0f), new Door("row_houses", 1.4f, 4.2f, 180f), new Door("sheep_barn", -2.3f, -4.5f, 0f), new Door("sheep_barn", -6f, 0.4f, 90f),
            new Door("watermill", 2.5f, -4.5f, 0f), new Door("watermill", 5.5f, 0.6f, 270f), new Door("flower_shop", 0f, -3f, 0f), new Door("flower_shop", -3.5f, 0f, 90f),
        };

        public static Landmark FindLandmark(string id) => System.Array.Find(Landmarks, l => l.Id == id);

        // Kit pieces of 4 m along a line, stretched to fill it. Their front looks to the south, or west if the line runs north.
        public readonly struct FenceLine
        {
            public readonly string Piece;
            public readonly Vector2 From, To;
            // outside of the map, only to look at
            public readonly bool Far;

            public FenceLine(string piece, float x1, float z1, float x2, float z2, bool far = false)
            {
                Piece = piece;
                From = new Vector2(x1, z1);
                To = new Vector2(x2, z2);
                Far = far;
            }

            public float Length => (To - From).magnitude;
            public float Yaw => Mathf.Abs(To.x - From.x) > Mathf.Abs(To.y - From.y) ? 0f : 90f;
        }

        public const float FenceStep = 4f, FenceThick = 0.3f;

        static FenceLine[] ownFences;
        public static FenceLine[] Fences => ownFences ??= new FenceLine[]
        {
            // the impound yard: gates to the meadow, to the inspection and to the breach
            new FenceLine("Post_Fence_4", -84f, -72f, -84f, -60f), new FenceLine("Post_Fence_4", -84f, -53f, -84f, -26f),
            new FenceLine("Post_Fence_4", -84f, -26f, -70f, -26f), new FenceLine("Post_Fence_4", -62f, -26f, -38f, -26f),
            new FenceLine("Post_Fence_4", -38f, -72f, -38f, -54f), new FenceLine("Post_Fence_4", -38f, -46f, -38f, -26f), new FenceLine("Post_Fence_4", -84f, -72f, -38f, -72f),
            // the edge in the west, open where road and tracks go on
            new FenceLine("Post_Fence_4", -129.5f, -79.5f, -129.5f, -23.4f), new FenceLine("Post_Fence_4", -129.5f, -16.6f, -129.5f, -7.6f), new FenceLine("Post_Fence_4", -129.5f, 7.6f, -129.5f, 79.5f),
            new FenceLine("Post_Fence_4", -129.5f, -79.5f, -30.4f, -79.5f), new FenceLine("Post_Fence_4", -129.5f, 79.5f, -115.6f, 79.5f), new FenceLine("Post_Fence_4", -108.4f, 79.5f, -30.4f, 79.5f),
            // the ends of the strip
            new FenceLine("Strip_Wire_4", -9.6f, -79.5f, 49.4f, -79.5f), new FenceLine("Strip_Wire_4", -9.6f, 79.5f, 49.4f, 79.5f),
            // hedges around the other side
            new FenceLine("Far_Hedge_4", 66.6f, -79.4f, 129.4f, -79.4f), new FenceLine("Far_Hedge_4", 66.6f, 79.4f, 129.4f, 79.4f),
            new FenceLine("Far_Hedge_4", 129.4f, -79.4f, 129.4f, -12.8f), new FenceLine("Far_Hedge_4", 129.4f, -3.2f, 129.4f, 43.6f), new FenceLine("Far_Hedge_4", 129.4f, 52.4f, 129.4f, 79.4f),
        };

        // where roads leave the map: they go on out there, but not for us
        static Prop[] ownBarricades;
        public static Prop[] Barricades => ownBarricades ??= new Prop[]
        {
            new Prop("Post_Barricade", -129f, -4.4f, 90f), new Prop("Post_Barricade", -129f, 0f, 90f), new Prop("Post_Barricade", -129f, 4.4f, 90f),
            new Prop("Post_Barricade", -129f, -20f, 90f), new Prop("Post_Barricade", -112f, 79f),
        };

        // Beyond the edge, only to look at: the queue goes on to the horizon, the avenue between its cherry trees.
        static Prop[] ownBackdrop;
        public static Prop[] Backdrop => ownBackdrop ??= Outside();

        static Prop[] Outside()
        {
            var list = new List<Prop>();
            string[] cars = { "Car_Estate_A", "Car_Van_B", "Car_Hatch_B", "Car_Oldtimer_B", "Car_Pickup_A", "Car_Micro_A", "Car_Taxi_B", "Car_Estate_B", "Car_Hatch_A", "Car_Van_A" };
            int n = 0;
            for (float x = -134.5f; x > -172f; x -= 6.4f)
                foreach (float z in new[] { -4.6f, 0f, 4.6f })
                    // a gap here and there, somebody gave up
                    if (++n % 7 != 3)
                        list.Add(new Prop(cars[n * 3 % cars.Length], x - n * 5 % 3 * 0.5f, z + (n % 3 - 1) * 0.15f, 268f + n % 5));
            for (float x = 134f; x < 172f; x += 8f)
                foreach (float side in new[] { -1f, 1f })
                    list.Add(new Prop(side > 0f ? "Far_Cherry_A" : "Far_Cherry_B", x, -8f + side * 6.4f, x * 37f % 360f));
            // orchards behind the hedges, thinner with the distance
            for (int i = 0; i < 26; i++)
                list.Add(new Prop(i % 2 == 0 ? "Far_Cherry_B" : "Far_Cherry_A", 72f + i * 37 % 60, 85f + i * 23 % 19, i * 71f % 360f));
            for (int i = 0; i < 22; i++)
            {
                float z = i < 11 ? 6f + i * 6.7f : -21f - (i - 11) * 5.6f;
                // the road of the getaway car stays open
                if (z < 38f || z > 53.5f)
                    list.Add(new Prop(i % 2 == 0 ? "Far_Cherry_A" : "Far_Cherry_B", 136f + i * 17 % 24, z, i * 53f % 360f));
            }
            // more of the tent town in the north west
            string[] tents = { "Camp_Tent_A", "Camp_Tent_C", "Camp_Tent_B", "Camp_Tent_D" };
            for (int i = 0; i < 8; i++)
                list.Add(new Prop(tents[i % 4], -126f + (i > 1 ? 7f : 0f) + i * 5.6f, 86f + i % 3 * 5f, i * 47f % 360f));
            return list.ToArray();
        }

        // The wire at the eastern foot of the wall, from south to north, open at the passages. Nobody walks here.
        public static IEnumerable<Rect> Aprons()
        {
            float from = -HalfZ;
            foreach (CheckpointPlan.Passage p in CheckpointPlan.Passages)
            {
                yield return Box(CheckpointPlan.WallEast, from, CheckpointPlan.ApronEast, p.Z - p.Width * 0.5f - 0.2f);
                from = p.Z + p.Width * 0.5f + 0.2f;
            }
            yield return Box(CheckpointPlan.WallEast, from, CheckpointPlan.ApronEast, HalfZ);
        }

        static Dictionary<CheckpointPlan.SectionKind, string> ownWallModels;
        public static Dictionary<CheckpointPlan.SectionKind, string> WallModels => ownWallModels ??= new Dictionary<CheckpointPlan.SectionKind, string>
        {
            { CheckpointPlan.SectionKind.Barracks, "Wall_Barracks" }, { CheckpointPlan.SectionKind.Breach, "Wall_Breach" }, { CheckpointPlan.SectionKind.Armoury, "Wall_Armoury" },
            { CheckpointPlan.SectionKind.Gatehouse, "Wall_Gatehouse" }, { CheckpointPlan.SectionKind.Scanner, "Wall_Scanner" }, { CheckpointPlan.SectionKind.Cells, "Wall_Cells" },
            { CheckpointPlan.SectionKind.Signals, "Wall_Signals" },
        };

        // ----- ground -----

        public enum GroundKind { Meadow, Concrete, Cobbles, Mud, Strip, Bank, Quay, Lawn, Paving, Road }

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

        // How far the ground goes on beyond the edge, west/east and south/north.
        public const float OutsideX = 176f, OutsideZ = 124f;

        // The later one lies on the earlier one, meadow where there is none. What is worn and trodden comes on top (Ways, Trodden).
        // Between Bank and Quay runs the river.
        static GroundArea[] ownGround;
        public static GroundArea[] Ground => ownGround ??= new GroundArea[]
        {
            new GroundArea("customs_apron", GroundKind.Concrete, -82f, -23f, -30f, 58f), new GroundArea("staff_yard", GroundKind.Cobbles, -82f, 58f, -30f, 79.5f),
            new GroundArea("impound_yard", GroundKind.Cobbles, -84f, -72f, -38f, -26f), new GroundArea("breach_lane", GroundKind.Mud, -38f, -79.5f, -30f, -23f),
            new GroundArea("under_the_wall", GroundKind.Concrete, -30f, -OutsideZ, -16f, OutsideZ), new GroundArea("wire", GroundKind.Mud, -16f, -OutsideZ, -10f, OutsideZ),
            new GroundArea("strip", GroundKind.Strip, -10f, -OutsideZ, 46f, OutsideZ), new GroundArea("west_bank", GroundKind.Bank, 46f, -OutsideZ, CheckpointPlan.RiverWest, OutsideZ),
            new GroundArea("quay", GroundKind.Quay, CheckpointPlan.RiverEast, -OutsideZ, 70.6f, OutsideZ), new GroundArea("far_lawn", GroundKind.Lawn, 70.6f, -OutsideZ, OutsideX, OutsideZ),
            new GroundArea("village_square", GroundKind.Paving, 83f, -52f, 123f, -36.6f),
            new GroundArea("border_road", GroundKind.Road, -OutsideX, -7f, 50f, 7f),
        };

        public static GroundKind GroundAt(Vector2 p)
        {
            for (int i = Ground.Length - 1; i >= 0; i--)
                if (Ground[i].Area.Contains(p))
                    return Ground[i].Kind;
            return GroundKind.Meadow;
        }

        // Roads and trodden ways as bands with a soft edge. Street: asphalt or paving, Path: earth.
        static Road[] ownWays;
        public static Road[] Ways => ownWays ??= new Road[]
        {
            // around the queue
            new Road("meadow_track", RoadKind.Path, 4.4f, -OutsideX, -22f, -146f, -19f, -124f, -20f, -108f, -24f, -98f, -37f, -92f, -51f, -80f, -56.5f),
            new Road("camp_main", RoadKind.Path, 4f, -104f, 7.2f, -103f, 18f, -106f, 33f, -101f, 48f, -103f, 64f, -110f, 74f, -112f, 82f, -115f, OutsideZ),
            new Road("camp_cross", RoadKind.Path, 3.4f, -124f, 27f, -114f, 30f, -105f, 31f, -94f, 28f, -80f, 34f),
            new Road("camp_north", RoadKind.Path, 3.4f, -101f, 48f, -92f, 55f, -80f, 64f),
            new Road("camp_west", RoadKind.Path, 3f, -121f, 28f, -122f, 46f, -119f, 64f, -110f, 74f),
            // the other side: the avenue bends to the Border House
            new Road("avenue", RoadKind.Street, 8f, 70f, 0f, 94f, 0f, 104f, -2.2f, 113f, -6.4f, 122f, -8f, OutsideX, -8f),
            new Road("village_lane", RoadKind.Street, 3.8f, 102.6f, -2f, 103.6f, -14f, 102.8f, -26f, 103.4f, -38f),
            new Road("plaza_walk", RoadKind.Street, 4.4f, 99f, -1f, 101f, 10f, 100f, 28f),
            new Road("raft_lane", RoadKind.Street, 3f, 69.6f, -52f, 77f, -50.4f, 84f, -46f),
            new Road("chapel_walk", RoadKind.Street, 3f, 103f, -50f, 103.6f, -64f, 107f, -70f, 113f, -70.6f),
            new Road("orchard_walk", RoadKind.Path, 2.6f, 77f, -50.4f, 80f, -62f, 77f, -71f, 69.6f, -73f),
            // where the getaway car comes from, right across the plaza to the quay
            new Road("getaway_east", RoadKind.Street, 5f, 119f, 48f, 130f, 48f, 146f, 47f, OutsideX, 42f),
            new Road("getaway_west", RoadKind.Street, 5f, 81f, 48f, 69.6f, 48f),
            // before the row houses, to the bakery, for the engine, and to the cinema: nobody here steps into mud
            new Road("back_lane", RoadKind.Street, 2.4f, 104f, -66f, 105f, -73f, 102.6f, -78f, 85f, -78f, 80.4f, -74f, 77f, -71f),
            new Road("bread_lane", RoadKind.Street, 2.4f, 103.2f, -21.8f, 94.8f, -21.8f, 86.4f, -21.4f, 84.6f, -19.6f, 84.6f, -13f),
            new Road("engine_drive", RoadKind.Street, 4.2f, 101f, 17.4f, 118.4f, 17.4f, 125f, 17.4f),
            new Road("barn_track", RoadKind.Path, 2.6f, 113f, -70.6f, 114.8f, -76f, 122.6f, -78.4f),
            new Road("mill_walk", RoadKind.Street, 2.4f, 71.6f, -51.4f, 72.4f, -44f),
            new Road("cinema_walk", RoadKind.Street, 2.8f, 125f, 50f, 123f, 57f, 121f, 64f),
            new Road("boat_walk", RoadKind.Street, 3f, 69.6f, 36f, 74f, 42f, 80f, 45f),
        };

        // The boat for River Boat, the raft and the anglers: a pier at the edge of the water. Nothing else is open there.
        static Prop[] ownPiers;
        public static Prop[] Piers => ownPiers ??= new Prop[]
        {
            new Prop("Place_Pier", 53f, 66f, 0f), new Prop("Place_Pier", 63f, 30f, 180f),
        };

        // The rope the raft is pulled along, from bank to bank beside it.
        public static Prop RaftRope => new Prop("Place_RaftRope", (CheckpointPlan.RaftWest.x + CheckpointPlan.RaftEast.x) * 0.5f, CheckpointPlan.RaftWest.z + 1.4f);

        // The escape line goes around The Eye over a mast between tower and mine field. Its foot stands a little outside the
        // bend, as in EscapeLine, so nobody rides into it.
        public static LineRun EscapeRun => LineRun.Around(CheckpointPlan.EscapeLineFrom, CheckpointPlan.EscapeLineTo, CheckpointPlan.Eye, CheckpointPlan.EyeRadius);

        public static Prop[] LineMasts()
        {
            const float Aside = 0.9f;
            IReadOnlyList<Vector3> points = EscapeRun.Points;
            var masts = new Prop[points.Count - 2];
            for (int i = 0; i < masts.Length; i++)
            {
                Vector2 at = Flat(points[i + 1]), before = (Flat(points[i]) - at).normalized, after = (Flat(points[i + 2]) - at).normalized;
                Vector2 foot = at - (before + after).normalized * Aside, along = (after - before).normalized;
                // the cable runs along the x of the model
                masts[i] = new Prop("Place_CableMast", foot.x, foot.y, -Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
            }
            return masts;
        }

        // trampled earth: center x, z and the radii
        static Vector4[] ownTrodden;
        public static Vector4[] Trodden => ownTrodden ??= new Vector4[]
        {
            new Vector4(-94f, 34f, 9f, 6f), new Vector4(-112f, 57f, 9f, 6f), new Vector4(-101f, 48f, 6f, 5f), new Vector4(-90f, 66f, 8f, 6f), new Vector4(-116f, 40f, 6f, 7f), new Vector4(-104f, 17f, 12f, 4.5f),
            new Vector4(-120f, 15f, 6f, 4f), new Vector4(-90f, 13.5f, 7f, 4f), new Vector4(-104f, -14f, 15f, 5.5f), new Vector4(-120f, -20f, 7f, 5f), new Vector4(-90f, -26f, 6f, 5f), new Vector4(-112f, -44f, 10f, 7f),
            new Vector4(-98f, -62f, 9f, 7f), new Vector4(-118f, -64f, 7f, 6f), new Vector4(-90f, -72f, 6f, 4f), new Vector4(-98f, -77f, 5f, 1.6f), new Vector4(-79f, 66f, 6f, 2.2f),
        };

        // ----- helpers -----

        // Where somebody stands: on a storey of the wall or of The Eye, on the floor of a house, or in the open.
        public static bool InTower(float x, float z) => (new Vector2(x, z) - Flat(CheckpointPlan.Eye)).magnitude <= CheckpointPlan.EyeRadius;

        public static bool Indoors(Vector3 p)
        {
            if (LevelOf(p) > 1)
                return false;
            if (CheckpointPlan.SectionAt(p.x, p.z) is CheckpointPlan.Section s)
                return s.Kind != CheckpointPlan.SectionKind.Breach && !(s.Kind == CheckpointPlan.SectionKind.Gatehouse && LevelOf(p) == 0 && Mathf.Abs(p.z) < 5f);
            if (InTower(p.x, p.z))
                return true;
            foreach (Landmark m in Landmarks)
                // the farm has lost its roof
                if (IsHouse(m) && m.Id != "farm" && InRoom(m, Flat(p)))
                    return true;
            return false;
        }

        // a building with a floor and walls one searches, all but the farm with a roof
        public static readonly string[] Houses =
        {
            "hall", "guest_house", "cafe", "duty_free", "chapel", "border_house",
            "petrol", "caravan_hotel", "hospital", "exchange", "truck_hall", "farm", "greenhouse", "bunker",
            "bakery", "flower_shop", "fire_station", "row_houses", "sheep_barn", "watermill", "cinema"
        };

        public static bool IsHouse(Landmark m) => System.Array.IndexOf(Houses, m.Id) >= 0;

        // Where a house takes more ground than its room: from the middle, before its turn.
        static readonly Dictionary<string, Rect> rooms = new Dictionary<string, Rect>
        {
            { "petrol", Box(-1.6f, 1.2f, 7.6f, 5.7f) }, { "caravan_hotel", Box(-5.4f, -1.1f, 5.4f, 4f) }, { "row_houses", Box(-2.8f, -3.8f, 2.8f, 3.8f) }, { "watermill", Box(-3f, -4.4f, 5.4f, 4.4f) },
        };

        public static Rect RoomOf(Landmark m) => rooms.TryGetValue(m.Id, out Rect room) ? room : new Rect(m.Size * -0.5f, m.Size);

        static bool InRoom(Landmark m, Vector2 p) => RoomOf(m).Contains(Turn(p - Flat(m.Center), -m.Yaw));

        public static float StandHeight(Vector3 p) => p.y + (Indoors(p) ? MapFloor.Top : 0f);

        // the squad of a SquadBrain in the scene ("Squad <id>")
        public static Squad FindSquad(string brainName)
        {
            foreach (Squad squad in Squads)
                if (brainName == "Squad " + squad.Id)
                    return squad;
            return null;
        }

        // Paulingo on his plaza.
        public static IEnumerable<Vector3> BossHomes()
        {
            foreach (Squad squad in Squads)
                if (squad.Boss)
                    yield return squad.Position;
        }
    }
}
