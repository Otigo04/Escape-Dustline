using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    public enum SuburbsZone { Entrance, LindenAllee, Park, Supermarket, School, SunsetHeights }

    public enum BuildingKind { GasStation, BusShelter, Barn, Church, Pub, Bakery, Pavilion, Supermarket, School, Gym, Villa, VillaLarge, WaterTower }

    // Single/Double/Bungalow are one storey. SingleUpper, DoubleUpper, Townhouse, Terrace, Shop and Farmhouse carry a
    // facade upper floor (it fades with the roof, the room stays one storey). BungalowGarage: bungalow plus garage.
    // New values only at the end (the order is the number in old data).
    public enum HouseType { Single, Double, Bungalow, SingleUpper, DoubleUpper, Townhouse, Terrace, Shop, BungalowGarage, Farmhouse }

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
    // A village: houses stand on plots, turned towards a point on their street, the landmarks sit around a square in
    // the middle. A fence runs along z = FenceZ with one gate: the boss compound and the rail crossing lie behind it.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SuburbsLayout
    {
        public const float Half = 80f;
        public const float GateWidth = 8f;
        public const float FenceZ = 55f;
        public static readonly Vector3 PlayerStart = new Vector3(-72f, 0f, -72f);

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
                case HouseType.Townhouse: return new Vector2(7f, 9f);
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

        // two storeys to look at (the upper one only a facade): by the camera rule only on the north and east side of a way
        public static bool HasUpperFloor(HouseType house) =>
            house == HouseType.SingleUpper || house == HouseType.DoubleUpper || house == HouseType.Townhouse ||
            house == HouseType.Terrace || house == HouseType.Shop || house == HouseType.Farmhouse;

        // True if the point lies on a raised sidewalk of a Suburbs street (things there stand SidewalkTop higher)
        public static bool OnSidewalk(Vector2 p) => RoadEnds.OnSidewalk(Roads, Patches, p);

        const SuburbsZone Allee = SuburbsZone.LindenAllee;

        static Building Villa(string id, float x, float z) =>
            new Building(id, BuildingKind.Villa, SuburbsZone.SunsetHeights, x, z, 9f, 8f, true, DoorSide.South);

        public static readonly Building[] Buildings =
        {
            // zone 1: the way in
            new Building("gas_station", BuildingKind.GasStation, SuburbsZone.Entrance, -60f, -70f, 14f, 10f, true, DoorSide.North),
            new Building("bus_shelter", BuildingKind.BusShelter, SuburbsZone.Entrance, -70f, -54f, 6f, 3f, false, DoorSide.North),
            new Building("barn", BuildingKind.Barn, SuburbsZone.Entrance, -14f, -74f, 12f, 8f, true, DoorSide.North),

            // zone 2: the old village around the square
            new Building("church", BuildingKind.Church, Allee, -22f, -8f, 10f, 14f, true, DoorSide.East),
            new Building("pub", BuildingKind.Pub, Allee, 20f, -26f, 10f, 8f, true, DoorSide.North),
            new Building("bakery", BuildingKind.Bakery, Allee, -6f, 8f, 8f, 7f, true, DoorSide.South),

            // zone 3: park
            new Building("pavilion", BuildingKind.Pavilion, SuburbsZone.Park, -40f, 26f, 6f, 6f, false, DoorSide.South),
            // a landmark to find your way by, seen from far
            new Building("water_tower", BuildingKind.WaterTower, SuburbsZone.Park, -74f, 48f, 6f, 6f, false, DoorSide.South),

            // zone 4: supermarket, parking lot to the south
            new Building("supermarket", BuildingKind.Supermarket, SuburbsZone.Supermarket, 27f, 32f, 28f, 14f, true, DoorSide.South),

            // zone 5: school and gym around the yard
            new Building("school_main", BuildingKind.School, SuburbsZone.School, 64f, 26f, 22f, 9f, true, DoorSide.South),
            new Building("school_gym", BuildingKind.Gym, SuburbsZone.School, 71f, 8f, 9f, 14f, true, DoorSide.West),

            // zone 6: Sunset Heights, north of the fence
            new Building("villa_boss", BuildingKind.VillaLarge, SuburbsZone.SunsetHeights, 24f, 70f, 14f, 10f, true, DoorSide.South),
            Villa("villa_1", 0f, 70f), Villa("villa_2", 44f, 70f), Villa("villa_w1", -30f, 70f), Villa("villa_w2", -56f, 70f),

            // Build 5: the farm shed by the field path
            new Building("farm_shed", BuildingKind.Barn, SuburbsZone.Entrance, 28f, -65f, 12f, 8f, true, DoorSide.North),
        };

        public static readonly Plot[] Plots =
        {
            new Plot("h01", SuburbsZone.Entrance, -58f, -40f, HouseType.Single, 0, -47f, -51f),
            new Plot("h14", SuburbsZone.Entrance, -66f, -20f, HouseType.Single, 1, -56f, -30f),
            new Plot("h02", Allee, -42f, -26f, HouseType.Double, 1, -27f, -36f),
            // the door looks north (Build 5): towards the church its garden gate opened onto the church wall
            new Plot("h03", Allee, -34f, -8f, HouseType.Bungalow, 2, -34f, 8f),
            new Plot("h04", Allee, -22f, -52f, HouseType.Single, 3, -36f, -44f),
            new Plot("h05", Allee, -4f, -36f, HouseType.Single, 1, 0f, -20f),
            new Plot("h06", Allee, 12f, -40f, HouseType.Bungalow, 0, 12f, -20f),
            new Plot("h07", Allee, 24f, 0f, HouseType.Single, 2, 24f, -14f),
            new Plot("h08", Allee, 40f, 2f, HouseType.Double, 3, 40f, -14f),
            new Plot("h09", Allee, 36f, -30f, HouseType.Single, 0, 36f, -15f),
            new Plot("h10", Allee, 52f, -28f, HouseType.Bungalow, 1, 52f, -12f),
            new Plot("h11", Allee, 68f, -24f, HouseType.Double, 2, 68f, -10f),
            new Plot("h12", SuburbsZone.Park, -62f, 40f, HouseType.Single, 3, -50f, 30f),
            new Plot("h13", SuburbsZone.Park, -44f, 44f, HouseType.Bungalow, 0, -44f, 30f),

            // Build 5 (Orhan: "too much open space"): a house by the field path, one burnt out, two east of the
            // Allee, a row north of the bakery and one behind the supermarket
            new Plot("h15", SuburbsZone.Entrance, -4f, -56f, HouseType.Single, 2, -4f, -68f),
            new Plot("h17", Allee, 70f, -39f, HouseType.Single, 1, 60f, -39f),
            new Plot("h18", Allee, 38f, -50f, HouseType.Single, 0, 38f, -40f, ruin: true),
            new Plot("h19", SuburbsZone.Park, -8f, 40f, HouseType.Double, 2, 4f, 40f),
            new Plot("h20", SuburbsZone.Park, -8f, 24f, HouseType.Bungalow, 1, 6f, 24f),
            new Plot("h21", SuburbsZone.Supermarket, 48f, 46f, HouseType.Single, 3, 48f, 34f),
        };

        public static readonly Road[] Roads =
        {
            new Road("main", RoadKind.Street, 7f, -100f, -69.4f, -80f, -64f, -58f, -58f, -36f, -44f, -18f, -28f, -12f, -16f),
            new Road("allee", RoadKind.Street, 7f, 12f, -12f, 32f, -16f, 52f, -12f, 80f, -8f, 100f, -5.2f),
            new Road("market", RoadKind.Street, 6f, 4f, 0f, 8f, 12f, 12f, 20f, 6f, 30f, 4f, 44f, 10f, 52f, 10f, 62f),
            new Road("school", RoadKind.Street, 6f, 52f, -12f, 56f, 2f, 60f, 12f),
            // roads at the edge run on into the forest, so no end shows; the park path ends at the water tower
            new Road("heights", RoadKind.Street, 6f, -100f, 60f, -80f, 60f, -62f, 60f, -20f, 59f, 10f, 60f, 40f, 60f, 68f, 62f, 80f, 64f, 100f, 67.3f),
            new Road("park", RoadKind.Path, 3f, -12f, 0f, -28f, 8f, -46f, 14f, -60f, 24f, -71f, 31f, -74f, 43f),
            new Road("field", RoadKind.Path, 4f, -50f, -53f, -40f, -68f, -14f, -66f, 10f, -70f, 40f, -74f),
            // a trodden way from the park up to the torn fence (breach_park) and on to the villas
            new Road("side_path", RoadKind.Path, 3f, -20f, 4.5f, -19f, 20f, -18f, 40f, -18f, 59f),
        };

        public static readonly Patch[] Patches =
        {
            new Patch("plaza", PatchKind.Paving, -12f, -20f, 24f, 20f),
            new Patch("parking", PatchKind.Asphalt, 13f, 12f, 28f, 12f),
            new Patch("schoolyard", PatchKind.Asphalt, 54f, 4f, 12f, 16f),
            new Patch("allotments", PatchKind.Garden, 46f, -76f, 30f, 30f),
            new Patch("field", PatchKind.Field, -48f, -80f, 30f, 9f),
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

        // west to east: a breach by the water tower, the side path from the park, the main gate on the market road,
        // a cut in the wire behind the supermarket
        public static readonly FenceOpening[] FenceOpenings =
        {
            new FenceOpening("breach_west", -53f, -49.5f),
            new FenceOpening("breach_park", -20f, -16f),
            new FenceOpening("gate", 6f, 6f + GateWidth, true),
            new FenceOpening("breach_east", 46f, 49.5f),
        };

        // things you cannot cross and that are not buildings: the pond, the fountain, the fence pieces between its
        // openings and the rail embankment at the north edge
        public static readonly Blocker[] Blockers = BuildBlockers();

        static Blocker[] BuildBlockers()
        {
            var list = new System.Collections.Generic.List<Blocker>
            {
                new Blocker("pond", -68f, -7f, 16f, 14f),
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
            // on a round along the Linden Allee, through the park and around the schoolyard
            new Squad("entrance", SuburbsZone.Entrance, -48f, -60f, false, new Member(Scavenger, 2)).Camp(),
            new Squad("allee_west", Allee, -30f, -36f, false, new Member(Raider, 1), new Member(Dustline.Enemies.EnemyRoster.Stormer, 1)).Camp(),
            new Squad("church", Allee, -22f, -8f, false, new Member(Scavenger, 2), new Member(Dustline.Enemies.EnemyRoster.Bomber, 1)),
            new Squad("allee_east", Allee, 36f, -14f, false, new Member(Raider, 1), new Member(Rifleman, 1)).Patrol(22f, -14f, 44f, -14f, 58f, -11f),
            new Squad("park", SuburbsZone.Park, -40f, 18f, false, new Member(Dustline.Enemies.EnemyRoster.Marksman, 1), new Member(Scavenger, 1)).Patrol(-26f, 8f, -46f, 14f, -56f, 22f, -36f, 18f),
            new Squad("market", SuburbsZone.Supermarket, 24f, 18f, false, new Member(Raider, 1), new Member(Shotgunner, 1), new Member(Rifleman, 1), new Member(Dustline.Enemies.EnemyRoster.Bomber, 1)),
            new Squad("school", SuburbsZone.School, 60f, 14f, false, new Member(Dustline.Enemies.EnemyRoster.Tank, 1), new Member(Raider, 1), new Member(Rifleman, 1)).Patrol(57f, 6f, 63f, 8f, 63f, 18f, 57f, 18f),
            new Squad("boss", SuburbsZone.SunsetHeights, 24f, 61f, true, new Member(BossPrefab, 1), new Member(Raider, 1), new Member(Dustline.Enemies.EnemyRoster.Stormer, 1)),

            // Build 5: the houses by the field, a round east of the Allee, the new row north of the bakery, the fence
            new Squad("field_houses", SuburbsZone.Entrance, 10f, -60f, false, new Member(Scavenger, 2)).Camp(),
            new Squad("east_lane", Allee, 58f, -44f, false, new Member(Raider, 1), new Member(Scavenger, 1)).Patrol(50f, -42f, 62f, -48f, 62f, -34f, 48f, -38f),
            new Squad("north_row", SuburbsZone.Park, 2f, 32f, false, new Member(Rifleman, 1), new Member(Shotgunner, 1)),
            new Squad("fence_watch", SuburbsZone.Park, -36f, 50f, false, new Member(Dustline.Enemies.EnemyRoster.Marksman, 1), new Member(Scavenger, 1)),

            // only in some raids (Variants)
            new Squad("camp_park", SuburbsZone.Park, -24f, 44f, false, new Member(Raider, 1), new Member(Scavenger, 1)).Camp().Optional("camp_park"),
            new Squad("camp_allotments", Allee, 60f, -62f, false, new Member(Raider, 1), new Member(Shotgunner, 1)).Camp().Optional("camp_allotments"),
            new Squad("camp_villas", SuburbsZone.SunsetHeights, -43f, 66f, false, new Member(Raider, 1), new Member(Dustline.Enemies.EnemyRoster.Marksman, 1)).Camp().Optional("camp_villas"),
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
            new Prop("Sandbags", -8f, -24f, 0f), new Prop("Sandbags", -9.5f, -25.5f, 90f), new Prop("Crates_Stack", 8f, -24f, 20f),
            new Prop("Sandbags", -30f, 12f, 30f), new Prop("Wreck_Burned", -34f, 2f, 70f), new Prop("Board_Graffiti", -12f, 18f, 0f),
            new Prop("Wreck_Flipped", 44f, 24f, 15f), new Prop("Sandbags", 48f, 16f, 90f), new Prop("Barrels_Group", 46f, 8f, 0f),
            new Prop("Sandbags", 2f, -46f, 0f), new Prop("Wreck_Pickup", 14f, -50f, 100f), new Prop("Crates_Stack", -10f, -48f, 80f),
            new Prop("Roadblock", 66f, 40f, 90f), new Prop("Sandbags", 60f, 44f, 0f), new Prop("Tree_Fallen", -60f, 16f, 30f),
            new Prop("Trash_Burnt", 30f, -44f, 0f), new Prop("Wreck_Kombi", -50f, 33f, 160f), new Prop("Sandbags", 74f, -12f, 90f),

            // only in some raids (Variants)
            new Prop("Campfire", -24f, 47f, 0f, "camp_park"), new Prop("Tent_Small", -21f, 43f, 200f, "camp_park"), new Prop("Tarp_Shelter", -28f, 49f, 90f, "camp_park"),
            new Prop("Campfire", 60f, -59f, 0f, "camp_allotments"), new Prop("Tarp_Shelter", 56f, -58f, 20f, "camp_allotments"), new Prop("Sandbags", 64f, -64f, 0f, "camp_allotments"),
            new Prop("Campfire", -43f, 69f, 0f, "camp_villas"), new Prop("Tent_Small", -40f, 72f, 250f, "camp_villas"),
            new Prop("Roadblock", -44f, -49f, 57f, "block_main"), new Prop("Sandbags", -40f, -51f, 57f, "block_main"), new Prop("Cones", -48f, -53f, 0f, "block_main"),
            new Prop("Roadblock", 64f, -8f, 90f, "block_allee"), new Prop("Wreck_Burned", 70f, -11f, 10f, "block_allee"),
            new Prop("Wreck_Van", 53f, -8f, 15f, "convoy"), new Prop("Wreck_Pickup", 56f, 0f, 20f, "convoy"), new Prop("JerryCans", 51f, -2f, 0f, "convoy"),
            new Prop("Crates_Stack", -60f, -12f, 0f, "stash_pond"), new Prop("Mattress", -56f, -12.5f, 10f, "stash_pond"),
            new Prop("Tarp_Shelter", -64f, 47f, 0f, "stash_tower"),
            new Prop("Crates_Stack", 77.5f, -32f, 90f, "stash_school"), new Prop("JerryCans", 77.5f, -39.5f, 0f, "stash_school"),
        };

        public static readonly ContainerSpot[] Containers =
        {
            new ContainerSpot("MedicalBox", SuburbsZone.Entrance, -60f, -70f), new ContainerSpot("SupplyCrate", SuburbsZone.Entrance, -14f, -74f),
            new ContainerSpot("Suitcase", SuburbsZone.Entrance, -64f, -50f), new ContainerSpot("Toolbox", SuburbsZone.Entrance, -58f, -40f),

            new ContainerSpot("MedicalBox", Allee, -42f, -26f), new ContainerSpot("DuffelBag", Allee, -4f, -36f),
            new ContainerSpot("Suitcase", Allee, -22f, -3f), new ContainerSpot("SupplyCrate", Allee, 20f, -26f),
            new ContainerSpot("Toolbox", Allee, 36f, -30f), new ContainerSpot("Suitcase", Allee, 24f, 0f),
            new ContainerSpot("DuffelBag", Allee, -6f, 8f), new ContainerSpot("MedicalBox", Allee, 68f, -24f),

            new ContainerSpot("SupplyCrate", SuburbsZone.Park, -44f, 44f), new ContainerSpot("Toolbox", SuburbsZone.Park, -34f, 20f),
            new ContainerSpot("MedicalBox", SuburbsZone.Park, -62f, 40f),

            new ContainerSpot("SupplyCrate", SuburbsZone.Supermarket, 18f, 30f), new ContainerSpot("DuffelBag", SuburbsZone.Supermarket, 34f, 30f),
            new ContainerSpot("MedicalBox", SuburbsZone.Supermarket, 27f, 36f), new ContainerSpot("Suitcase", SuburbsZone.Supermarket, 36f, 18f),

            new ContainerSpot("MedicalBox", SuburbsZone.School, 58f, 26f), new ContainerSpot("SupplyCrate", SuburbsZone.School, 70f, 26f),
            new ContainerSpot("DuffelBag", SuburbsZone.School, 71f, 4f), new ContainerSpot("Suitcase", SuburbsZone.School, 71f, 12f),

            new ContainerSpot("WeaponCase", SuburbsZone.SunsetHeights, 24f, 70f), new ContainerSpot("DuffelBag", SuburbsZone.SunsetHeights, 0f, 70f),
            new ContainerSpot("WeaponCase", SuburbsZone.SunsetHeights, 44f, 70f), new ContainerSpot("SupplyCrate", SuburbsZone.SunsetHeights, -30f, 70f),

            // Build 5: two in every new house (the middle and a free corner), the farm shed, one in every old house
            // that had none, small finds at the cover in the open
            new ContainerSpot("Suitcase", SuburbsZone.Entrance, -4f, -56f), new ContainerSpot("Footlocker", SuburbsZone.Entrance, -1.2f, -58.3f),
            new ContainerSpot("MedicalBox", Allee, 70f, -39f), new ContainerSpot("Footlocker", Allee, 67.7f, -41.8f),
            new ContainerSpot("SupplyCrate", Allee, 38f, -50f), new ContainerSpot("ScrapPile", Allee, 35.2f, -47.7f),
            new ContainerSpot("DuffelBag", SuburbsZone.Park, -8f, 40f), new ContainerSpot("Footlocker", SuburbsZone.Park, -5.8f, 36.4f),
            new ContainerSpot("Suitcase", SuburbsZone.Park, -8f, 24f), new ContainerSpot("Footlocker", SuburbsZone.Park, -6.2f, 20.6f),
            new ContainerSpot("MedicalBox", SuburbsZone.Supermarket, 48f, 46f), new ContainerSpot("Footlocker", SuburbsZone.Supermarket, 50.8f, 43.7f),
            new ContainerSpot("SupplyCrate", SuburbsZone.Entrance, 29.5f, -65f), new ContainerSpot("Toolbox", SuburbsZone.Entrance, 26.5f, -62.8f),
            new ContainerSpot("Footlocker", SuburbsZone.Entrance, -66f, -20f), new ContainerSpot("Footlocker", Allee, -34f, -8f),
            new ContainerSpot("Suitcase", Allee, -22f, -52f), new ContainerSpot("Footlocker", Allee, 12f, -40f),
            new ContainerSpot("Footlocker", Allee, 40f, 2f), new ContainerSpot("Footlocker", Allee, 52f, -28f),
            new ContainerSpot("DuffelBag", SuburbsZone.SunsetHeights, -56f, 70f),
            new ContainerSpot("AmmoCan", Allee, -6.5f, -25.8f), new ContainerSpot("ScrapPile", Allee, 8f, -22f),
            new ContainerSpot("AmmoCan", SuburbsZone.Park, -31f, 14f), new ContainerSpot("AmmoCan", SuburbsZone.Supermarket, 49.5f, 18f),
            new ContainerSpot("ScrapPile", SuburbsZone.Entrance, 15f, -47.5f), new ContainerSpot("AmmoCan", SuburbsZone.Entrance, 2f, -48f),
            new ContainerSpot("ScrapPile", SuburbsZone.Park, -52.5f, 30f), new ContainerSpot("AmmoCan", SuburbsZone.School, 74f, -14f),
            new ContainerSpot("ScrapPile", Allee, 30f, -42f),

            // only in some raids (Variants)
            new ContainerSpot("DuffelBag", SuburbsZone.Park, -27f, 44f, 0f, "camp_park"), new ContainerSpot("AmmoCan", SuburbsZone.Park, -22f, 50.5f, 0f, "camp_park"),
            new ContainerSpot("SupplyCrate", Allee, 56f, -62f, 0f, "camp_allotments"), new ContainerSpot("AmmoCan", Allee, 64f, -60f, 0f, "camp_allotments"),
            new ContainerSpot("DuffelBag", SuburbsZone.SunsetHeights, -46f, 68f, 0f, "camp_villas"),
            new ContainerSpot("AmmoCan", SuburbsZone.Entrance, -42f, -54f, 0f, "block_main"),
            new ContainerSpot("AmmoCan", SuburbsZone.School, 67f, -5.5f, 0f, "block_allee"),
            new ContainerSpot("DuffelBag", SuburbsZone.School, 50.5f, -5f, 0f, "convoy"), new ContainerSpot("Suitcase", SuburbsZone.School, 59f, -2f, 0f, "convoy"),
            new ContainerSpot("SupplyCrate", Allee, -58f, -14f, 0f, "stash_pond"),
            new ContainerSpot("DuffelBag", SuburbsZone.Park, -66f, 50f, 0f, "stash_tower"),
            new ContainerSpot("SupplyCrate", Allee, 77.5f, -36f, 0f, "stash_school"),

            // the dead tell what happened (SuburbsDressing.Vignettes puts a body next to each): someone who tried the
            // west breach, a medic's bag left outside the gym (the field hospital), a traveller shot on the main road
            new ContainerSpot("DuffelBag", SuburbsZone.Park, -47f, 52.5f),
            new ContainerSpot("MedicalBox", SuburbsZone.School, 63f, -1f),
            new ContainerSpot("Suitcase", SuburbsZone.Entrance, -33f, -52f),

        };

        // a body beside each of the last three containers: x, z, yaw
        public static readonly (float x, float z, float yaw)[] Bodies =
        {
            (-48.8f, 52.2f, 80f),
            (64.9f, -0.4f, 200f),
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
