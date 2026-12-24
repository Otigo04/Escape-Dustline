using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    public enum SuburbsZone { Entrance, LindenAllee, Park, Supermarket, School, SunsetHeights }

    public enum BuildingKind { GasStation, BusShelter, Barn, Church, Pub, Bakery, Pavilion, Supermarket, School, Gym, Villa, VillaLarge, WaterTower }

    // Single/Double/Bungalow are one storey. SingleUpper, DoubleUpper, Townhouse, Terrace, Shop and Farmhouse carry a
    // facade upper floor (it fades with the roof, the room stays one storey). BungalowGarage: bungalow plus garage.
    // TwoStorey: a town house with stairs and rooms on a real upper floor (World.StoreyBuilding), only for maps whose
    // builder puts it together (TwoStoreyHouse) and which have a FloorTracker.
    // New values only at the end (the order is the number in old data).
    public enum HouseType { Single, Double, Bungalow, SingleUpper, DoubleUpper, Townhouse, Terrace, Shop, BungalowGarage, Farmhouse, TwoStorey }

    public enum DoorSide { North, South, East, West }

    public enum RoadKind { Street, Path }

    // what lies beside the carriageway: a raised paved sidewalk with a curb (Suburbs) or a grass verge (Valeria)
    public enum RoadEdge { Sidewalk, Verge }

    // How a road or path ends where nothing else is (RoadEnds): a round asphalt turning circle, a barrier across it
    // (Roadblock), a garden gate (Gate_Garden) or a field gate (Fence_Rural in Valeria, Fence_Wood in Suburbs).
    public enum EndCap { None, TurningCircle, Barrier, Gate, FieldGate }

    public enum PatchKind { Paving, Asphalt, Garden, Field }

    // Everything fixed about Tungelheim Suburbs, as plain data. Meters, centered on (0, 0), x and z from -Half to +Half.
    // The camera looks from -x/-z and the player starts in that corner. Rect.x is world x, Rect.y is world z.
    // A small town on a simple street grid (layout B, docs/superpowers/specs/2026-12-21-layout-suburbs-entwurf.md): rows of
    // houses on their lots with the door to the street, shops around the square in the middle. The camera looks from the
    // south-west, so two-storey fronts stand on the north and east side of a street. A fence runs along z = FenceZ with one
    // gate: the boss compound and the rail crossing lie behind it.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SuburbsLayout
    {
        public const float Half = 80f;
        public const float GateWidth = 8f;
        public const float FenceZ = 44f;
        public static readonly Vector3 PlayerStart = new Vector3(-72f, 0f, -72f);
        // one of these is rolled per raid (RaidSpawns), the first is PlayerStart
        public static readonly Vector2[] PlayerStarts =
        {
            new Vector2(-72f, -72f), new Vector2(77f, 49f), new Vector2(-77f, 74f), new Vector2(77f, -77f), new Vector2(-36f, 4f), new Vector2(-10f, 71f)
        };

        public const string Scavenger = "Enemy_Ranged";
        public const string Raider = "Enemy_Raider";
        public const string Rifleman = "Enemy_Rifleman";
        public const string Shotgunner = "Enemy_Shotgunner";
        // the Block Captain, built by Dustline > Build Suburbs Content
        public const string BossPrefab = "Enemy_Captain";

        // A landmark: one building with a fixed footprint. Its model is built with the door on the local front (+z),
        // so a door to the east means the model is turned by 90 degrees and its local width runs along world z.
        public sealed class Building
        {
            public readonly string Id;
            public readonly BuildingKind Kind;
            public readonly SuburbsZone Zone;
            public readonly Rect Footprint;
            public readonly bool Enterable;
            public readonly DoorSide Door;

            public Building(string id, BuildingKind kind, SuburbsZone zone, float x, float z, float width, float depth, bool enterable, DoorSide door)
            {
                Id = id;
                Kind = kind;
                Zone = zone;
                Footprint = new Rect(x - width * 0.5f, z - depth * 0.5f, width, depth);
                Enterable = enterable;
                Door = door;
            }

            public Vector3 Center => new Vector3(Footprint.center.x, 0f, Footprint.center.y);

            public float Yaw => YawOf(Door);

            // width and depth of the model, before it is turned
            public Vector2 LocalSize => Door == DoorSide.North || Door == DoorSide.South
                ? Footprint.size
                : new Vector2(Footprint.height, Footprint.width);

            public Vector3 Front => Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
            public Vector3 DoorPoint => Center + Front * (LocalSize.y * 0.5f);
        }

        // A house on its own piece of land. The plot is the garden around it (Area). Old plots: a square around the house,
        // turned so its door looks at the given point. New plots (layout B): the lot as a rectangle and the side the door
        // looks to (DoorSide, Yaw N 0 / E 90 / S 180 / W 270).
        public sealed class Plot
        {
            public readonly string Id;
            public readonly SuburbsZone Zone;
            public readonly Rect Area;
            public readonly HouseType House;
            public readonly int Palette;
            public readonly float Yaw;
            // a house whose roof fell in long ago
            public readonly bool Ruin;
            // the door side of a lot plot, null for the old plots that look at a point
            public readonly DoorSide? Side;
            public readonly Vector3 Center;

            public Plot(string id, SuburbsZone zone, float x, float z, HouseType house, int palette, float faceX, float faceZ, bool ruin = false)
            {
                Ruin = ruin;
                Id = id;
                Zone = zone;
                float size = house == HouseType.Double ? 16f : 14f;
                Area = new Rect(x - size * 0.5f, z - size * 0.5f, size, size);
                Center = new Vector3(x, 0f, z);
                House = house;
                Palette = palette;
                Yaw = Mathf.Atan2(faceX - x, faceZ - z) * Mathf.Rad2Deg;
            }

            // a house at (x, z) on its lot (Lot(xMin, xMax, zMin, zMax)), the door looking to the given side
            public Plot(string id, SuburbsZone zone, HouseType house, int palette, float x, float z, DoorSide door, Rect lot, bool ruin = false)
            {
                Id = id;
                Zone = zone;
                House = house;
                Palette = palette;
                Center = new Vector3(x, 0f, z);
                Area = lot;
                Side = door;
                Yaw = YawOf(door);
                Ruin = ruin;
            }

            public Vector2 HouseSize => SizeOf(House);
            public Vector3 Front => Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
            public Vector3 Right => Quaternion.Euler(0f, Yaw, 0f) * Vector3.right;
            // the main door (the middle one of a terrace, the house door of a bungalow with garage)
            public Vector3 Door => DoorAt(MainDoorOf(House));
            // every front door, west to east in the model (a terrace has three)
            public Vector3[] Doors => System.Array.ConvertAll(DoorsOf(House), DoorAt);

            Vector3 DoorAt(HouseDoor d) => Center + Right * d.X + Front * (HouseSize.y * 0.5f);

            // True if the point lies inside the (turned) house, grown by margin on every side.
            public bool InsideHouse(Vector3 p, float margin)
            {
                Vector3 local = Quaternion.Euler(0f, -Yaw, 0f) * (p - Center);
                Vector2 half = HouseSize * 0.5f;
                return Mathf.Abs(local.x) <= half.x + margin && Mathf.Abs(local.z) <= half.y + margin;
            }
        }

        // a lot as x and z ranges, the way the layout drafts write them
        public static Rect Lot(float xMin, float xMax, float zMin, float zMax) => new Rect(xMin, zMin, xMax - xMin, zMax - zMin);

        public static float YawOf(DoorSide side)
        {
            switch (side)
            {
                case DoorSide.East: return 90f;
                case DoorSide.South: return 180f;
                case DoorSide.West: return 270f;
                default: return 0f;
            }
        }

        // A door in the front wall (local +z) of a house model: the middle of the opening along x and its width.
        public readonly struct HouseDoor
        {
            public readonly float X, Width;

            public HouseDoor(float x, float width)
            {
                X = x;
                Width = width;
            }
        }

        // A street or path along a line of points. Width is the carriageway; a street can have a sidewalk (raised, with
        // a curb) or a verge (grass) of Sidewalk meters on each side, and a cap at an end that leads nowhere else.
        public sealed class Road
        {
            // top of a raised sidewalk above the ground (the curb face at the carriageway edge is this high)
            public const float SidewalkTop = 0.12f;
            // the outer strip of a sidewalk where lamps, poles, bins and mailboxes may stand
            public const float EdgeBand = 0.7f;
            // a street-edge piece keeps this much off the curb
            public const float CurbClear = 0.3f;

            public readonly string Id;
            public readonly RoadKind Kind;
            public readonly float Width;
            public readonly Vector2[] Points;

            // meters beside the carriageway on each side, 0 = none (the ground meets the road)
            public float Sidewalk { get; private set; }
            public RoadEdge Edge { get; private set; } = RoadEdge.Sidewalk;
            public EndCap StartCap { get; private set; } = EndCap.None;
            public EndCap EndCap { get; private set; } = EndCap.None;

            public float HalfWidth => Width * 0.5f;
            // carriageway plus sidewalk or verge: nothing but street-edge pieces stands inside this
            public float OuterHalfWidth => Width * 0.5f + Sidewalk;
            public bool HasRaisedSidewalk => Sidewalk > 0f && Edge == RoadEdge.Sidewalk;

            public Road WithSidewalk(float width)
            {
                Sidewalk = width;
                Edge = RoadEdge.Sidewalk;
                return this;
            }

            public Road WithVerge(float width)
            {
                Sidewalk = width;
                Edge = RoadEdge.Verge;
                return this;
            }

            public Road CapStart(EndCap cap)
            {
                StartCap = cap;
                return this;
            }

            public Road CapEnd(EndCap cap)
            {
                EndCap = cap;
                return this;
            }

            public EndCap CapAt(bool atEnd) => atEnd ? EndCap : StartCap;

            // True if a piece of this radius at p stands on the road: always on the carriageway; on the sidewalk or
            // verge too, unless it is a street-edge piece (SuburbsKit.IsStreetEdge) in the outer edge band.
            public bool Blocks(Vector2 p, float radius, bool streetEdge)
            {
                float d = DistanceTo(p);
                if (d < HalfWidth + radius)
                    return true;
                if (Sidewalk <= 0f)
                    return false;
                if (streetEdge)
                    return d - radius < HalfWidth + CurbClear || (d < OuterHalfWidth - EdgeBand);
                return d < OuterHalfWidth + radius;
            }

            // points as x, z pairs
            public Road(string id, RoadKind kind, float width, params float[] xz)
            {
                Id = id;
                Kind = kind;
                Width = width;
                Points = new Vector2[xz.Length / 2];
                for (int i = 0; i < Points.Length; i++)
                    Points[i] = new Vector2(xz[i * 2], xz[i * 2 + 1]);
            }

            public float DistanceTo(Vector2 p)
            {
                float best = float.MaxValue;
                for (int i = 1; i < Points.Length; i++)
                {
                    Vector2 a = Points[i - 1], ab = Points[i] - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
                }

                return best;
            }

            public float Length
            {
                get
                {
                    float length = 0f;
                    for (int i = 1; i < Points.Length; i++)
                        length += Vector2.Distance(Points[i - 1], Points[i]);
                    return length;
                }
            }

            // The point and the direction at the given distance along the road.
            public void Sample(float distance, out Vector2 point, out Vector2 direction)
            {
                for (int i = 1; i < Points.Length; i++)
                {
                    Vector2 a = Points[i - 1], b = Points[i];
                    float length = Vector2.Distance(a, b);
                    if (distance <= length || i == Points.Length - 1)
                    {
                        direction = (b - a).normalized;
                        point = a + direction * Mathf.Min(distance, length);
                        return;
                    }

                    distance -= length;
                }

                point = Points[0];
                direction = Vector2.up;
            }
        }

        // a stretch of ground with its own surface: the square, parking lots, gardens, a field
        public sealed class Patch
        {
            public readonly string Id;
            public readonly PatchKind Kind;
            public readonly Rect Area;

            public Patch(string id, PatchKind kind, float xMin, float zMin, float width, float depth)
            {
                Id = id;
                Kind = kind;
                Area = new Rect(xMin, zMin, width, depth);
            }

            // Gardens and fields lie under the ways and yards that cross them (Suburbs, Valeria): two at one height flicker.
            public float Height => Kind == PatchKind.Garden || Kind == PatchKind.Field ? 0.01f : 0.02f;
        }

        public sealed class Blocker
        {
            public readonly string Id;
            public readonly Rect Area;

            public Blocker(string id, float xMin, float zMin, float width, float depth)
            {
                Id = id;
                Area = new Rect(xMin, zMin, width, depth);
            }
        }

        public sealed class Extraction
        {
            public readonly string Id;
            public readonly string Name;
            public readonly Vector3 Position;

            public Extraction(string id, string name, float x, float z)
            {
                Id = id;
                Name = name;
                Position = new Vector3(x, 0f, z);
            }
        }

        public readonly struct Member
        {
            public readonly string Prefab;
            public readonly int Count;

            public Member(string prefab, int count)
            {
                Prefab = prefab;
                Count = count;
            }
        }

        public sealed class Squad
        {
            public readonly string Id;
            public readonly SuburbsZone Zone;
            public readonly Vector3 Position;
            public readonly bool Boss;
            public readonly Member[] Members;

            public Squad(string id, SuburbsZone zone, float x, float z, bool boss, params Member[] members)
            {
                Id = id;
                Zone = zone;
                Position = new Vector3(x, 0f, z);
                Boss = boss;
                Members = members;
            }

            // what the squad does at its post (EnemyMind): guard by default
            public SquadRoutine Routine { get; private set; } = SquadRoutine.Guard;
            public Vector3[] Waypoints { get; private set; } = new Vector3[0];
            // only in raids that roll this variant (RaidVariety), null = always there
            public string Variant { get; private set; }

            public Squad Optional(string variant)
            {
                Variant = variant;
                return this;
            }

            public Squad Camp()
            {
                Routine = SquadRoutine.Camp;
                return this;
            }

            // walks the points (x, z pairs) in a loop
            public Squad Patrol(params float[] xz)
            {
                Routine = SquadRoutine.Patrol;
                Waypoints = new Vector3[xz.Length / 2];
                for (int i = 0; i < Waypoints.Length; i++)
                    Waypoints[i] = new Vector3(xz[i * 2], 0f, xz[i * 2 + 1]);
                return this;
            }
        }

        public readonly struct ContainerSpot
        {
            public readonly string Model;
            public readonly SuburbsZone Zone;
            public readonly float X, Z, Yaw;
            // only in raids that roll this variant (RaidVariety), null = always there
            public readonly string Variant;

            public ContainerSpot(string model, SuburbsZone zone, float x, float z, float yaw = 0f, string variant = null)
            {
                Model = model;
                Zone = zone;
                X = x;
                Z = z;
                Yaw = yaw;
                Variant = variant;
            }

            public Vector3 Position => new Vector3(X, 0f, Z);
        }

        // a prop placed by hand (cover, camps, roadblocks); the dressing adds the rest (SuburbsDressing)
        public readonly struct Prop
        {
            public readonly string Piece;
            public readonly float X, Z, Yaw;
            public readonly string Variant;

            public Prop(string piece, float x, float z, float yaw = 0f, string variant = null)
            {
                Piece = piece;
                X = x;
                Z = z;
                Yaw = yaw;
                Variant = variant;
            }

            public Vector3 Position => new Vector3(X, 0f, Z);
        }

        // width (local x) and depth (local z) of the house walls; the room the cutaway opens is the whole rectangle
        // (tools/blender/kit2/houses.py, KINDS)
        public static Vector2 SizeOf(HouseType house)
        {
            switch (house)
            {
                case HouseType.Double:
                case HouseType.DoubleUpper: return new Vector2(13f, 8f);
                case HouseType.Bungalow: return new Vector2(11f, 7f);
                case HouseType.Townhouse:
                case HouseType.TwoStorey: return new Vector2(7f, 9f);
                case HouseType.Terrace: return new Vector2(18f, 8f);
                case HouseType.Shop: return new Vector2(8f, 9f);
                // bungalow 11 x 7 (centre x -2) and the garage 4 x 6 at the east end (x 3.5 .. 7.5)
                case HouseType.BungalowGarage: return new Vector2(15f, 7f);
                case HouseType.Farmhouse: return new Vector2(14f, 9f);
                default: return new Vector2(9f, 8f);
            }
        }

        static readonly HouseDoor[] OneDoor = { new HouseDoor(0f, 2f) };
        static readonly HouseDoor[] NarrowDoor = { new HouseDoor(0f, 1.8f) };
        static readonly HouseDoor[] TerraceDoors = { new HouseDoor(-6f, 1.6f), new HouseDoor(0f, 1.6f), new HouseDoor(6f, 1.6f) };
        static readonly HouseDoor[] TwoStoreyDoor = { new HouseDoor(-0.9f, 1.8f) };
        static readonly HouseDoor[] BungalowGarageDoor = { new HouseDoor(-2f, 2f) };

        // the door openings in the front wall, west to east (tools/blender/kit2/houses.py, DOORS)
        public static HouseDoor[] DoorsOf(HouseType house)
        {
            switch (house)
            {
                case HouseType.Townhouse:
                case HouseType.Shop: return NarrowDoor;
                case HouseType.Terrace: return TerraceDoors;
                case HouseType.BungalowGarage: return BungalowGarageDoor;
                case HouseType.TwoStorey: return TwoStoreyDoor;
                default: return OneDoor;
            }
        }

        // the door the house is entered by: the one nearest the middle
        public static HouseDoor MainDoorOf(HouseType house)
        {
            HouseDoor best = default;
            float bestX = float.MaxValue;
            foreach (HouseDoor d in DoorsOf(house))
                if (Mathf.Abs(d.X) < bestX)
                {
                    best = d;
                    bestX = Mathf.Abs(d.X);
                }
            return best;
        }

        // two storeys to look at (the upper one only a facade, but for TwoStorey): by the camera rule only on the north and east side of a way
        public static bool HasUpperFloor(HouseType house) =>
            house == HouseType.SingleUpper || house == HouseType.DoubleUpper || house == HouseType.Townhouse ||
            house == HouseType.Terrace || house == HouseType.Shop || house == HouseType.Farmhouse || house == HouseType.TwoStorey;

        // True if the point lies on a raised sidewalk of a Suburbs street (things there stand SidewalkTop higher)
        public static bool OnSidewalk(Vector2 p) => RoadEnds.OnSidewalk(Roads, Patches, p);

        // How high the ground lies at p for things placed on it: SidewalkTop on a raised sidewalk, else 0.
        public static float GroundHeight(Vector3 p) => OnSidewalk(new Vector2(p.x, p.z)) ? Road.SidewalkTop : 0f;

        const SuburbsZone Allee = SuburbsZone.LindenAllee;

        static Building Villa(string id, float x, float z, DoorSide door) =>
            new Building(id, BuildingKind.Villa, SuburbsZone.SunsetHeights, x, z, 9f, 8f, true, door);

        public static readonly Building[] Buildings =
        {
            // zone 1: the way in, the farm south of the Landstrasse, the bus stop at the exit
            new Building("gas_station", BuildingKind.GasStation, SuburbsZone.Entrance, -60f, -68.25f, 14f, 10f, true, DoorSide.North),
            new Building("bus_shelter", BuildingKind.BusShelter, SuburbsZone.Entrance, -76f, -62.5f, 6f, 3f, false, DoorSide.North),
            new Building("barn", BuildingKind.Barn, SuburbsZone.Entrance, -14f, -72f, 12f, 8f, true, DoorSide.North),
            new Building("farm_shed", BuildingKind.Barn, SuburbsZone.Entrance, 4f, -72f, 12f, 8f, true, DoorSide.North),
            new Building("bus_stop", BuildingKind.BusShelter, SuburbsZone.Entrance, 36.5f, -74f, 3f, 6f, false, DoorSide.East),

            // zone 2: the old village around the square
            new Building("church", BuildingKind.Church, Allee, -22f, -8f, 10f, 14f, true, DoorSide.East),
            new Building("pub", BuildingKind.Pub, Allee, 12.5f, -25f, 10f, 8f, true, DoorSide.North),
            new Building("bakery", BuildingKind.Bakery, Allee, 2.5f, 4.5f, 8f, 7f, true, DoorSide.South),

            // zone 3: park; the water tower is a landmark to find your way by, seen from far
            new Building("pavilion", BuildingKind.Pavilion, SuburbsZone.Park, -62f, 22f, 6f, 6f, false, DoorSide.South),
            new Building("water_tower", BuildingKind.WaterTower, SuburbsZone.Park, -73f, 37f, 6f, 6f, false, DoorSide.South),

            // zone 4: supermarket, parking lot to the south
            new Building("supermarket", BuildingKind.Supermarket, SuburbsZone.Supermarket, 31f, 32f, 28f, 14f, true, DoorSide.South),

            // zone 5: school and gym around the yard
            new Building("school_main", BuildingKind.School, SuburbsZone.School, 64f, 27.5f, 22f, 9f, true, DoorSide.South),
            new Building("school_gym", BuildingKind.Gym, SuburbsZone.School, 70.5f, 10.5f, 9f, 14f, true, DoorSide.West),

            // zone 6: Sunset Heights, north of the fence: five villas north of the street, four and the Captain's south of it
            Villa("villa_w2", -66f, 72f, DoorSide.South),
            Villa("villa_n2", -42f, 72f, DoorSide.South),
            Villa("villa_w1", -18f, 72f, DoorSide.South),
            Villa("villa_1", 12f, 72f, DoorSide.South),
            Villa("villa_2", 36f, 72f, DoorSide.South),
            Villa("villa_s1", -66f, 51f, DoorSide.North),
            Villa("villa_s2", -36f, 51f, DoorSide.North),
            Villa("villa_s3", -6f, 51f, DoorSide.North),
            new Building("villa_boss", BuildingKind.VillaLarge, SuburbsZone.SunsetHeights, 31f, 51f, 14f, 10f, true, DoorSide.North),
            Villa("villa_s4", 62f, 51f, DoorSide.North),
        };

        public static readonly Plot[] Plots =
        {
            // landstrasse
            new Plot("h01", SuburbsZone.Entrance, HouseType.Single, 0, -74.5f, -44.75f, DoorSide.South, Lot(-80f, -65f, -51.25f, -38.75f)),
            new Plot("h23", SuburbsZone.Entrance, HouseType.DoubleUpper, 3, -57.5f, -44.75f, DoorSide.South, Lot(-65f, -48.5f, -51.25f, -38.75f)),
            // weiherstrasse
            new Plot("h14", SuburbsZone.Entrance, HouseType.BungalowGarage, 1, -71.5f, -32.25f, DoorSide.North, Lot(-80f, -63f, -38.75f, -26.25f)),
            new Plot("h02", Allee, HouseType.Single, 1, -55.75f, -32.75f, DoorSide.North, Lot(-63f, -48.5f, -38.75f, -26.25f)),
            // kirchstrasse
            new Plot("h24", SuburbsZone.Entrance, HouseType.SingleUpper, 2, -33f, -45f, DoorSide.West, Lot(-39.5f, -26f, -51.25f, -38.75f)),
            new Plot("h25", Allee, HouseType.SingleUpper, 0, -33f, -32.5f, DoorSide.West, Lot(-39.5f, -26f, -38.75f, -26.25f)),
            // hauptstrasse
            new Plot("h04", Allee, HouseType.Double, 3, -19f, -43.75f, DoorSide.East, Lot(-26f, -12.5f, -51.25f, -36.25f)),
            new Plot("h26", Allee, HouseType.Townhouse, 1, -19.5f, -31.25f, DoorSide.East, Lot(-26f, -12.5f, -36.25f, -26.25f)),
            new Plot("h15", Allee, HouseType.Townhouse, 2, 3.5f, -41.125f, DoorSide.West, Lot(-3.5f, 10f, -51.25f, -31f)),
            // Marktplatz
            new Plot("m01", Allee, HouseType.Shop, 0, 2f, -25.5f, DoorSide.North, Lot(-3.5f, 7f, -31f, -20f)),
            // allee
            new Plot("h09", Allee, HouseType.Double, 0, 26f, -25.25f, DoorSide.North, Lot(18.5f, 34.5f, -35f, -18.75f)),
            new Plot("h27", Allee, HouseType.Single, 3, 40f, -25.25f, DoorSide.North, Lot(34.5f, 47.5f, -35f, -18.75f)),
            new Plot("h10", Allee, HouseType.BungalowGarage, 1, 56f, -24.75f, DoorSide.North, Lot(47.5f, 64.5f, -35f, -18.75f)),
            new Plot("h11", Allee, HouseType.Single, 2, 70.25f, -25.25f, DoorSide.North, Lot(64.5f, 77.5f, -35f, -18.75f)),
            // landstrasse
            new Plot("h05", Allee, HouseType.Terrace, 1, 20f, -44.75f, DoorSide.South, Lot(10f, 30f, -51.25f, -35f)),
            new Plot("h06", Allee, HouseType.Single, 0, 35.5f, -44.75f, DoorSide.South, Lot(30f, 43f, -51.25f, -35f)),
            new Plot("h18", Allee, HouseType.DoubleUpper, 0, 50.5f, -44.75f, DoorSide.South, Lot(43f, 59f, -51.25f, -35f), ruin: true),
            new Plot("h17", Allee, HouseType.BungalowGarage, 1, 67.5f, -45.25f, DoorSide.South, Lot(59f, 76f, -51.25f, -35f)),
            // allee
            new Plot("m02", Allee, HouseType.Shop, 1, 21.5f, -3.75f, DoorSide.South, Lot(16.5f, 26.5f, -9.25f, 2f)),
            new Plot("m03", Allee, HouseType.Shop, 0, 31.5f, -3.75f, DoorSide.South, Lot(26.5f, 36.5f, -9.25f, 2f)),
            new Plot("h07", Allee, HouseType.Townhouse, 2, 41f, -2.25f, DoorSide.South, Lot(36.5f, 45.5f, -9.25f, 3.5f)),
            new Plot("h08", Allee, HouseType.SingleUpper, 3, 60f, -2.75f, DoorSide.South, Lot(54.5f, 66f, -9.25f, 2.5f)),
            new Plot("h28", Allee, HouseType.Townhouse, 0, 70.5f, -2.25f, DoorSide.South, Lot(66f, 75f, -9.25f, 3.25f)),
            // Marktplatz
            new Plot("m04", Allee, HouseType.Shop, 3, -7f, 5.5f, DoorSide.South, Lot(-12f, -2f, 0f, 11f)),
            // marktstrasse
            new Plot("m05", SuburbsZone.Park, HouseType.Shop, 1, 2f, 16f, DoorSide.East, Lot(-3.5f, 7.5f, 11f, 21.5f)),
            // kirchstrasse
            new Plot("h03", Allee, HouseType.SingleUpper, 2, -33f, -9.125f, DoorSide.West, Lot(-39.5f, -28f, -17.75f, -0.5f)),
            new Plot("h29", SuburbsZone.Park, HouseType.SingleUpper, 1, -33f, 15.875f, DoorSide.West, Lot(-39.5f, -28f, 10f, 21.75f)),
            // gartenstrasse
            new Plot("h20", SuburbsZone.Park, HouseType.Townhouse, 1, -23.5f, 15.75f, DoorSide.North, Lot(-28f, -19f, 10f, 21.75f)),
            new Plot("h12", SuburbsZone.Park, HouseType.SingleUpper, 3, -40.5f, 36.75f, DoorSide.South, Lot(-46f, -33.5f, 30.25f, 43.5f)),
            new Plot("h13", SuburbsZone.Park, HouseType.Townhouse, 0, -29f, 37.25f, DoorSide.South, Lot(-33.5f, -24.5f, 30.25f, 43.5f)),
            new Plot("h19", SuburbsZone.Park, HouseType.Townhouse, 2, -14.5f, 37.25f, DoorSide.South, Lot(-19f, -10f, 30.25f, 43.5f)),
            new Plot("h21", SuburbsZone.Park, HouseType.DoubleUpper, 3, -1.25f, 36.75f, DoorSide.South, Lot(-10f, 7.5f, 30.25f, 43.5f)),
            // weiherstrasse
            new Plot("h22", SuburbsZone.Park, HouseType.SingleUpper, 2, -74.5f, -11.25f, DoorSide.South, Lot(-80f, -66f, -17.75f, -4f)),
            new Plot("h30", SuburbsZone.Park, HouseType.BungalowGarage, 0, -57f, -11.75f, DoorSide.South, Lot(-66f, -48.5f, -17.75f, -4f)),
            // kirchstrasse
            new Plot("h31", SuburbsZone.Park, HouseType.Single, 3, -55f, 2.5f, DoorSide.East, Lot(-61f, -48.5f, -4f, 9f)),
        };

        // Streets have a raised sidewalk of 1.5 m on both sides. Ways at the edge run on into the forest, paths start on the
        // carriageway of their street, so the sidewalk opens for them and no end shows.
        const float Walk = 1.5f;

        public static readonly Road[] Roads =
        {
            new Road("landstrasse", RoadKind.Street, 6.5f, -100f, -56f, 100f, -56f).WithSidewalk(Walk),
            new Road("busweg", RoadKind.Street, 5.5f, 44f, -56f, 44f, -100f).WithSidewalk(Walk),
            new Road("hauptstrasse", RoadKind.Street, 6f, -8f, -56f, -8f, -20f).WithSidewalk(Walk),
            new Road("kirchstrasse", RoadKind.Street, 6f, -44f, -56f, -44f, 25f).WithSidewalk(Walk),
            new Road("weiherstrasse", RoadKind.Street, 5.5f, -100f, -22f, -8f, -22f).WithSidewalk(Walk),
            new Road("gartenstrasse", RoadKind.Street, 5.5f, -44f, 26f, 12f, 26f).WithSidewalk(Walk),
            new Road("marktstrasse", RoadKind.Street, 6f, 12f, -14f, 12f, 60f).WithSidewalk(Walk),
            new Road("allee", RoadKind.Street, 6.5f, 12f, -14f, 100f, -14f).WithSidewalk(Walk),
            new Road("schulstrasse", RoadKind.Street, 6f, 50f, -14f, 50f, 18f).WithSidewalk(Walk),
            new Road("heights", RoadKind.Street, 5f, -100f, 61.5f, 100f, 61.5f).WithSidewalk(Walk),

            // the lane past the square, from the Weiherstrasse to the Gartenstrasse
            new Road("kirchgasse", RoadKind.Path, 4.5f, -14.25f, -19.25f, -14.25f, 23.25f),
            // the park: along the pond to the forest, around to the water tower, through the west breach to the villas
            new Road("parkweg", RoadKind.Path, 3f, -46.5f, 12f, -58f, 13f, -70f, 13f, -78f, 17f, -100f, 28f),
            new Road("parkrunde", RoadKind.Path, 3f, -45f, 26f, -48.5f, 26f, -58f, 29f, -64f, 34f, -68.3f, 37f),
            new Road("bruchweg", RoadKind.Path, 3f, -58f, 29f, -51.25f, 43.5f, -51.25f, 46f, -45f, 47.3f, -44f, 52f, -44f, 59.5f),
            // a trodden way up to the torn fence (breach_park) and on to the villas
            new Road("zaunpfad", RoadKind.Path, 3f, -21.75f, 28.5f, -21.75f, 59.5f),
            // between the fields, through the allotments, from the school to the cut fence (breach_east)
            new Road("feldweg", RoadKind.Path, 3f, -30f, -59f, -30f, -100f),
            new Road("gartenweg", RoadKind.Path, 3f, 46.5f, -70f, 100f, -70f),
            new Road("ladehof", RoadKind.Path, 4.5f, 50f, 18f, 50f, 34f, 47.75f, 41f),
        };

        public static readonly Patch[] Patches =
        {
            new Patch("plaza", PatchKind.Paving, -12f, -20f, 24f, 20f),
            new Patch("parking", PatchKind.Asphalt, 18f, 10f, 26f, 13f),
            new Patch("schoolyard", PatchKind.Asphalt, 55f, 4f, 11f, 16f),
            new Patch("loading_yard", PatchKind.Asphalt, 17f, 39.5f, 30f, 4f),
            new Patch("allotments", PatchKind.Garden, 50f, -78f, 28f, 16f),
            new Patch("field", PatchKind.Field, -50f, -79f, 18f, 16f),
            new Patch("field_east", PatchKind.Field, 12f, -79f, 22f, 16f),
            new Patch("farmyard", PatchKind.Paving, -22f, -67f, 34f, 6f),
            new Patch("cemetery", PatchKind.Garden, -39.25f, -0.5f, 21.75f, 10f),
            new Patch("backyard", PatchKind.Paving, -12f, 11.5f, 8.5f, 10f),
            new Patch("pitch", PatchKind.Field, 56f, 34f, 22f, 9f),
            new Patch("station_lot", PatchKind.Asphalt, 44f, 66.5f, 14f, 9.5f),
            new Patch("park", PatchKind.Garden, -80f, 10f, 31.5f, 33.5f),
        };

        // A way through the fence of Sunset Heights, from x XMin to XMax. The main gate is half blocked by a wrecked van
        // (the gap beside it stays walkable), the breaches are torn wire where people got in on foot.
        public readonly struct FenceOpening
        {
            public readonly string Id;
            public readonly float XMin, XMax;
            public readonly bool Gate;

            public FenceOpening(string id, float xMin, float xMax, bool gate = false)
            {
                Id = id;
                XMin = xMin;
                XMax = xMax;
                Gate = gate;
            }

            public float Width => XMax - XMin;
            public Vector3 Center => new Vector3((XMin + XMax) * 0.5f, 0f, FenceZ + 0.5f);
        }

        // west to east: a breach at the end of the park, one on the path from the Gartenstrasse, the main gate on the Marktstrasse,
        // a cut in the wire behind the supermarket
        public static readonly FenceOpening[] FenceOpenings =
        {
            new FenceOpening("breach_west", -53f, -49.5f),
            new FenceOpening("breach_park", -23.5f, -20f),
            new FenceOpening("gate", 8f, 8f + GateWidth, true),
            new FenceOpening("breach_east", 46f, 49.5f),
        };

        // things you cannot cross and that are not buildings: the pond, the fountain, the fence pieces between its
        // openings and the rail embankment at the north edge
        public static readonly Blocker[] Blockers = BuildBlockers();

        static Blocker[] BuildBlockers()
        {
            var list = new System.Collections.Generic.List<Blocker>
            {
                new Blocker("pond", -76f, -2f, 14f, 12f),
                new Blocker("fountain", -1.5f, -11.5f, 3f, 3f),
            };

            float from = -Half;
            for (int i = 0; i <= FenceOpenings.Length; i++)
            {
                float to = i < FenceOpenings.Length ? FenceOpenings[i].XMin : Half;
                list.Add(new Blocker("fence_" + i, from, FenceZ, to - from, 1f));
                if (i < FenceOpenings.Length)
                    from = FenceOpenings[i].XMax;
            }

            list.Add(new Blocker("rail_embankment", -Half, 77f, 140f, 3f));
            return list.ToArray();
        }

        public static readonly Extraction[] Extractions =
        {
            new Extraction("bus", "Bus Hall", 40f, -74f),
            new Extraction("drain", "Drain Outlet", 78f, 16f),
            new Extraction("rail", "Rail Crossing", 74f, 74f),
        };

        public static readonly Squad[] Squads =
        {
            // by the fire at the way in and on the main road, on guard in the church, the market and behind the gate,
            // on a round along the Linden Allee, through the park and around the schoolyard; rounds keep to streets and
            // yards, the garden fences are obstacles
            new Squad("entrance", SuburbsZone.Entrance, -48f, -67f, false, new Member(Scavenger, 2)).Camp(),
            new Squad("allee_west", Allee, 13f, -35f, false, new Member(Raider, 1), new Member(Dustline.Enemies.EnemyRoster.Stormer, 1)).Camp(),
            new Squad("church", Allee, -22f, -8f, false, new Member(Scavenger, 2), new Member(Dustline.Enemies.EnemyRoster.Bomber, 1)),
            new Squad("allee_east", Allee, 36f, -14f, false, new Member(Raider, 1), new Member(Rifleman, 1)).Patrol(22f, -14f, 44f, -14f, 62f, -14f),
            new Squad("park", SuburbsZone.Park, -56f, 20f, false, new Member(Dustline.Enemies.EnemyRoster.Marksman, 1), new Member(Scavenger, 1)).Patrol(-52f, 14f, -70f, 16f, -66f, 30f, -54f, 36f),
            new Squad("market", SuburbsZone.Supermarket, 30f, 18f, false, new Member(Raider, 1), new Member(Shotgunner, 1), new Member(Rifleman, 1), new Member(Dustline.Enemies.EnemyRoster.Bomber, 1)),
            new Squad("school", SuburbsZone.School, 60f, 12f, false, new Member(Dustline.Enemies.EnemyRoster.Tank, 1), new Member(Raider, 1), new Member(Rifleman, 1)).Patrol(57f, 8f, 63f, 10f, 63f, 18f, 57f, 18f),
            new Squad("boss", SuburbsZone.SunsetHeights, 31f, 61.5f, true, new Member(BossPrefab, 1), new Member(Raider, 1), new Member(Dustline.Enemies.EnemyRoster.Stormer, 1)),

            // Build 5: the farmyard, a round on the Landstrasse, the Gartenstrasse, the fence
            new Squad("field_houses", SuburbsZone.Entrance, -2f, -64f, false, new Member(Scavenger, 2)).Camp(),
            new Squad("east_lane", Allee, 56f, -56f, false, new Member(Raider, 1), new Member(Scavenger, 1)).Patrol(30f, -56f, 70f, -56f, 44f, -64f),
            new Squad("north_row", SuburbsZone.Park, -4f, 26f, false, new Member(Rifleman, 1), new Member(Shotgunner, 1)),
            new Squad("fence_watch", SuburbsZone.Park, -21.75f, 40f, false, new Member(Dustline.Enemies.EnemyRoster.Marksman, 1), new Member(Scavenger, 1)),

            // only in some raids (Variants)
            new Squad("camp_park", SuburbsZone.Park, -66f, 28f, false, new Member(Raider, 1), new Member(Scavenger, 1)).Camp().Optional("camp_park"),
            new Squad("camp_allotments", Allee, 64f, -63.5f, false, new Member(Raider, 1), new Member(Shotgunner, 1)).Camp().Optional("camp_allotments"),
            new Squad("camp_villas", SuburbsZone.SunsetHeights, -51f, 52f, false, new Member(Raider, 1), new Member(Dustline.Enemies.EnemyRoster.Marksman, 1)).Camp().Optional("camp_villas"),
        };

        // What only some raids have (RaidVariety, rolled at raid start by RaidVariants): three camps with their loot,
        // two roadblocks, a wrecked convoy on the school road and one of three stashes.
        public static readonly MapVariant[] Variants =
        {
            new MapVariant("camp_park", 0.5f), new MapVariant("camp_allotments", 0.5f), new MapVariant("camp_villas", 0.4f),
            new MapVariant("block_main", 0.5f), new MapVariant("block_allee", 0.5f), new MapVariant("convoy", 0.4f),
            new MapVariant("stash_pond", 1f, "stash"), new MapVariant("stash_tower", 1f, "stash"), new MapVariant("stash_school", 1f, "stash"),
        };

        public static readonly Prop[] Props =
        {
            // cover in the open: sandbag nests on the square and in the park, wrecks and barricades on the way east
            new Prop("Sandbags", -6f, -17f, 0f), new Prop("Sandbags", -7.5f, -18.5f, 90f), new Prop("Crates_Stack", 8f, -17f, 20f),
            new Prop("Sandbags", -54f, 18f, 30f), new Prop("Wreck_Burned", -52f, 30f, 70f), new Prop("Board_Graffiti", -11f, 18f, 0f),
            new Prop("Wreck_Flipped", 38f, 13f, 15f), new Prop("Sandbags", 40.5f, 16f, 90f), new Prop("Barrels_Group", 44.5f, 6f, 0f),
            new Prop("Sandbags", 2f, -46f, 0f), new Prop("Wreck_Pickup", 16f, -57.5f, 95f), new Prop("Crates_Stack", -1.5f, -52f, 80f),
            new Prop("Roadblock", 52f, 40f, 90f), new Prop("Sandbags", 54f, 41f, 0f), new Prop("Tree_Fallen", -74f, 24f, 30f),
            new Prop("Trash_Burnt", 31.6f, -37.4f, 0f), new Prop("Wreck_Kombi", -50f, 36f, 160f), new Prop("Sandbags", 74f, -12f, 90f),

            // only in some raids (Variants)
            new Prop("Campfire", -66f, 27f, 0f, "camp_park"), new Prop("Tent_Small", -69f, 31f, 200f, "camp_park"), new Prop("Tarp_Shelter", -63f, 31f, 90f, "camp_park"),
            new Prop("Campfire", 64f, -66f, 0f, "camp_allotments"), new Prop("Tarp_Shelter", 60f, -64.5f, 20f, "camp_allotments"), new Prop("Sandbags", 68f, -67f, 0f, "camp_allotments"),
            new Prop("Campfire", -51f, 50.5f, 0f, "camp_villas"), new Prop("Tent_Small", -48f, 49f, 250f, "camp_villas"),
            new Prop("Roadblock", -56f, -54.5f, 90f, "block_main"), new Prop("Sandbags", -53f, -51.9f, 90f, "block_main"), new Prop("Cones", -60f, -57.5f, 0f, "block_main"),
            new Prop("Roadblock", 64f, -12.5f, 90f, "block_allee"), new Prop("Wreck_Burned", 70f, -15.5f, 10f, "block_allee"),
            new Prop("Wreck_Van", 51.5f, -2f, 5f, "convoy"), new Prop("Wreck_Pickup", 48.5f, 6f, 185f, "convoy"), new Prop("JerryCans", 46f, 0f, 0f, "convoy"),
            new Prop("Crates_Stack", -77.1f, 8.2f, 0f, "stash_pond"), new Prop("Mattress", -77.5f, 4.5f, 10f, "stash_pond"),
            new Prop("Tarp_Shelter", -73f, 42f, 0f, "stash_tower"),
            new Prop("Crates_Stack", 78.6f, -32f, 90f, "stash_school"), new Prop("JerryCans", 78.6f, -39.5f, 0f, "stash_school"),
        };

        public static readonly ContainerSpot[] Containers =
        {
            // every house and every building you can enter holds one, the bigger houses a second in the far corner; small
            // finds at the cover in the open
            new ContainerSpot("MedicalBox", SuburbsZone.Entrance, -60.84f, -68.11f, 180f), new ContainerSpot("SupplyCrate", SuburbsZone.Entrance, -14f, -72f),
            new ContainerSpot("Suitcase", SuburbsZone.Entrance, -72.5f, -65.5f), new ContainerSpot("Toolbox", SuburbsZone.Entrance, -78.14f, -47.03f, 90f),
            new ContainerSpot("MedicalBox", Allee, -57.05f, -34.43f, 180f), new ContainerSpot("DuffelBag", Allee, 13.3f, -41.61f, 180f),
            new ContainerSpot("Suitcase", Allee, -22f, -3f), new ContainerSpot("SupplyCrate", Allee, 11.19f, -27.3f, 270f),
            new ContainerSpot("Toolbox", Allee, 28.85f, -22.11f, 180f), new ContainerSpot("Suitcase", Allee, 42.66f, -5.89f, 0f),
            new ContainerSpot("DuffelBag", Allee, 5.64f, 2.25f, 270f), new ContainerSpot("MedicalBox", Allee, 71.98f, -28.39f, 0f),
            new ContainerSpot("SupplyCrate", SuburbsZone.Park, -26.36f, 38.8f, 270f), new ContainerSpot("Toolbox", SuburbsZone.Park, -58f, 18f),
            new ContainerSpot("MedicalBox", SuburbsZone.Park, -44.14f, 38.11f, 90f), new ContainerSpot("SupplyCrate", SuburbsZone.Supermarket, 26.87f, 37.91f, 270f),
            new ContainerSpot("DuffelBag", SuburbsZone.Supermarket, 31.41f, 37.75f, 90f), new ContainerSpot("MedicalBox", SuburbsZone.Supermarket, 43.95f, 34.29f, 180f),
            new ContainerSpot("Suitcase", SuburbsZone.Supermarket, 40f, 18f), new ContainerSpot("MedicalBox", SuburbsZone.School, 74.14f, 24.08f, 270f),
            new ContainerSpot("SupplyCrate", SuburbsZone.School, 53.86f, 30.26f, 90f), new ContainerSpot("DuffelBag", SuburbsZone.School, 67f, 13.09f, 180f),
            new ContainerSpot("Suitcase", SuburbsZone.School, 73.92f, 16.64f, 180f), new ContainerSpot("WeaponCase", SuburbsZone.SunsetHeights, 29.71f, 46.86f, 0f),
            new ContainerSpot("DuffelBag", SuburbsZone.SunsetHeights, 15.64f, 73.27f, 270f), new ContainerSpot("WeaponCase", SuburbsZone.SunsetHeights, 39.64f, 70.87f, 270f),
            new ContainerSpot("SupplyCrate", SuburbsZone.SunsetHeights, -20.79f, 68.86f, 0f), new ContainerSpot("Suitcase", Allee, -0.14f, -42.79f, 90f),
            new ContainerSpot("Footlocker", Allee, 6.14f, -43.77f, 0f), new ContainerSpot("MedicalBox", Allee, 64.84f, -47.05f, 90f),
            new ContainerSpot("Footlocker", Allee, 72.16f, -42.61f, 180f), new ContainerSpot("SupplyCrate", Allee, 56.14f, -46.45f, 270f),
            new ContainerSpot("ScrapPile", Allee, 48.25f, -47.89f, 0f), new ContainerSpot("DuffelBag", SuburbsZone.Park, -12.84f, 33.61f, 0f),
            new ContainerSpot("Footlocker", SuburbsZone.Park, -11.86f, 39.89f, 270f), new ContainerSpot("Suitcase", SuburbsZone.Park, -20.86f, 18.68f, 270f),
            new ContainerSpot("Footlocker", SuburbsZone.Park, -20.86f, 14.05f, 270f), new ContainerSpot("MedicalBox", SuburbsZone.Park, 1.75f, 33.61f, 0f),
            new ContainerSpot("Footlocker", SuburbsZone.Park, -3.28f, 38.11f, 270f), new ContainerSpot("SupplyCrate", SuburbsZone.Entrance, 5.5f, -72f),
            new ContainerSpot("Toolbox", SuburbsZone.Entrance, 2.5f, -69.8f), new ContainerSpot("Footlocker", SuburbsZone.Entrance, -76.16f, -34.89f, 0f),
            new ContainerSpot("Footlocker", Allee, -31.32f, -7.22f, 90f), new ContainerSpot("Suitcase", Allee, -22.14f, -47.44f, 90f),
            new ContainerSpot("Footlocker", Allee, 39.14f, -42.93f, 270f), new ContainerSpot("Footlocker", Allee, 56.36f, -1.39f, 90f),
            new ContainerSpot("Footlocker", Allee, 51.34f, -27.39f, 0f), new ContainerSpot("DuffelBag", SuburbsZone.SunsetHeights, -62.36f, 73.27f, 270f),
            new ContainerSpot("AmmoCan", Allee, -4.5f, -18.8f), new ContainerSpot("ScrapPile", Allee, 9.8f, -15.5f),
            new ContainerSpot("AmmoCan", SuburbsZone.Park, -55f, 16.5f), new ContainerSpot("AmmoCan", SuburbsZone.Supermarket, 32.7f, 38.39f, 180f),
            new ContainerSpot("ScrapPile", SuburbsZone.Entrance, 16f, -62.5f), new ContainerSpot("AmmoCan", Allee, 2f, -48f),
            new ContainerSpot("ScrapPile", SuburbsZone.Park, -52.5f, 27f), new ContainerSpot("AmmoCan", Allee, 73.1f, -10.3f),
            new ContainerSpot("ScrapPile", Allee, 30f, -37f), new ContainerSpot("Footlocker", SuburbsZone.Park, -76.4f, -9.57f, 0f),
            new ContainerSpot("Suitcase", SuburbsZone.Entrance, -59.53f, -43.39f, 270f), new ContainerSpot("Footlocker", SuburbsZone.Entrance, -31.32f, -43.1f, 90f),
            new ContainerSpot("DuffelBag", Allee, -31.32f, -33.8f, 90f), new ContainerSpot("Footlocker", Allee, -16.57f, -33.89f, 0f),
            new ContainerSpot("Suitcase", Allee, 41.45f, -28.39f, 0f), new ContainerSpot("Footlocker", Allee, 73.14f, -5.18f, 270f),
            new ContainerSpot("Toolbox", SuburbsZone.Park, -35.28f, 19.52f, 180f), new ContainerSpot("Footlocker", SuburbsZone.Park, -52.18f, -9.11f, 180f),
            new ContainerSpot("Suitcase", SuburbsZone.Park, -58.14f, 1.05f, 90f), new ContainerSpot("MedicalBox", Allee, -1.14f, -22.71f, 90f),
            new ContainerSpot("Toolbox", Allee, 19.99f, -0.5f, 270f), new ContainerSpot("Footlocker", Allee, 34.64f, -6.54f, 270f),
            new ContainerSpot("Suitcase", Allee, -4.54f, 1.86f, 0f), new ContainerSpot("MedicalBox", SuburbsZone.Park, 4.95f, 12.86f, 0f),
            new ContainerSpot("DuffelBag", SuburbsZone.SunsetHeights, -38.36f, 73.27f, 270f), new ContainerSpot("Footlocker", SuburbsZone.SunsetHeights, -69.64f, 49.73f, 90f),
            new ContainerSpot("SupplyCrate", SuburbsZone.SunsetHeights, -33.22f, 54.14f, 180f), new ContainerSpot("DuffelBag", SuburbsZone.SunsetHeights, -9.64f, 49.73f, 90f),
            new ContainerSpot("Footlocker", SuburbsZone.SunsetHeights, 58.36f, 49.73f, 90f),

            // only in some raids (Variants)
            new ContainerSpot("DuffelBag", SuburbsZone.Park, -69f, 27f, 0f, "camp_park"), new ContainerSpot("AmmoCan", SuburbsZone.Park, -63f, 26.5f, 0f, "camp_park"),
            new ContainerSpot("SupplyCrate", Allee, 60.8f, -67.2f, 0f, "camp_allotments"), new ContainerSpot("AmmoCan", Allee, 68f, -64.5f, 0f, "camp_allotments"),
            new ContainerSpot("DuffelBag", SuburbsZone.SunsetHeights, -54f, 49f, 0f, "camp_villas"),
            new ContainerSpot("AmmoCan", SuburbsZone.Entrance, -52f, -52.2f, 0f, "block_main"),
            new ContainerSpot("AmmoCan", SuburbsZone.School, 66f, -10f, 0f, "block_allee"),
            new ContainerSpot("DuffelBag", SuburbsZone.School, 47.4f, -4f, 0f, "convoy"), new ContainerSpot("Suitcase", SuburbsZone.School, 53.8f, 4f, 0f, "convoy"),
            new ContainerSpot("SupplyCrate", Allee, -77.5f, 1.5f, 0f, "stash_pond"),
            new ContainerSpot("DuffelBag", SuburbsZone.Park, -70.5f, 42f, 0f, "stash_tower"),
            new ContainerSpot("SupplyCrate", Allee, 78.6f, -36.7f, 0f, "stash_school"),

            // the dead tell what happened (Bodies puts a body next to each): someone who tried the west breach, a medic's
            // bag left outside the gym (the field hospital), a traveller shot on the Landstrasse
            new ContainerSpot("DuffelBag", SuburbsZone.Park, -52.5f, 41.8f),
            new ContainerSpot("MedicalBox", SuburbsZone.School, 64.5f, 5.5f),
            new ContainerSpot("Suitcase", SuburbsZone.Entrance, -33.2f, -52.8f),
        };

        // a body beside each of the last three containers: x, z, yaw
        public static readonly (float x, float z, float yaw)[] Bodies =
        {
            (-50.6f, 41.2f, 80f),
            (62.5f, 5f, 200f),
            (-31.4f, -53.3f, 135f),
        };

        // How good the loot is: 0 at the way in, up to 3 behind the gate (GDD: Uncommon to Epic in the suburbs).
        // Containers of a zone with tier 1 to 3 get extra items from the tier table Loot_Tier<n>.
        public static int LootTier(SuburbsZone zone)
        {
            switch (zone)
            {
                case SuburbsZone.LindenAllee:
                case SuburbsZone.Park: return 1;
                case SuburbsZone.Supermarket:
                case SuburbsZone.School: return 2;
                case SuburbsZone.SunsetHeights: return 3;
                default: return 0;
            }
        }

        // True if the point is inside a blocker or a building nobody can enter.
        public static bool IsSolid(Vector3 p)
        {
            foreach (Blocker b in Blockers)
                if (Inside(b.Area, p))
                    return true;
            foreach (Building b in Buildings)
                if (!b.Enterable && Inside(b.Footprint, p))
                    return true;
            return false;
        }

        static bool Inside(Rect r, Vector3 p) => p.x >= r.xMin && p.x <= r.xMax && p.z >= r.yMin && p.z <= r.yMax;
    }
}
