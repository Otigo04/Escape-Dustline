using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    public enum SuburbsZone { Entrance, LindenAllee, Park, Supermarket, School, SunsetHeights }

    public enum BuildingKind { GasStation, BusShelter, Barn, Church, Pub, Bakery, Pavilion, Supermarket, School, Gym, Villa, VillaLarge, WaterTower }

    public enum HouseType { Single, Double, Bungalow }

    public enum DoorSide { North, South, East, West }

    public enum RoadKind { Street, Path }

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

            public float Yaw
            {
                get
                {
                    switch (Door)
                    {
                        case DoorSide.East: return 90f;
                        case DoorSide.South: return 180f;
                        case DoorSide.West: return 270f;
                        default: return 0f;
                    }
                }
            }

            // width and depth of the model, before it is turned
            public Vector2 LocalSize => Door == DoorSide.North || Door == DoorSide.South
                ? Footprint.size
                : new Vector2(Footprint.height, Footprint.width);

            public Vector3 Front => Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
            public Vector3 DoorPoint => Center + Front * (LocalSize.y * 0.5f);
        }

        // A house on its own piece of land. The plot is the garden around it; the house in the middle is turned so its
        // door looks at the given point, usually the street.
        public sealed class Plot
        {
            public readonly string Id;
            public readonly SuburbsZone Zone;
            public readonly Rect Area;
            public readonly HouseType House;
            public readonly int Palette;
            public readonly float Yaw;

            public Plot(string id, SuburbsZone zone, float x, float z, HouseType house, int palette, float faceX, float faceZ)
            {
                Id = id;
                Zone = zone;
                float size = house == HouseType.Double ? 16f : 14f;
                Area = new Rect(x - size * 0.5f, z - size * 0.5f, size, size);
                House = house;
                Palette = palette;
                Yaw = Mathf.Atan2(faceX - x, faceZ - z) * Mathf.Rad2Deg;
            }

            public Vector3 Center => new Vector3(Area.center.x, 0f, Area.center.y);
            public Vector2 HouseSize => SizeOf(House);
            public Vector3 Front => Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
            public Vector3 Door => Center + Front * (HouseSize.y * 0.5f);

            // True if the point lies inside the (turned) house, grown by margin on every side.
            public bool InsideHouse(Vector3 p, float margin)
            {
                Vector3 local = Quaternion.Euler(0f, -Yaw, 0f) * (p - Center);
                Vector2 half = HouseSize * 0.5f;
                return Mathf.Abs(local.x) <= half.x + margin && Mathf.Abs(local.z) <= half.y + margin;
            }
        }

        public sealed class Road
        {
            public readonly string Id;
            public readonly RoadKind Kind;
            public readonly float Width;
            public readonly Vector2[] Points;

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

            public ContainerSpot(string model, SuburbsZone zone, float x, float z, float yaw = 0f)
            {
                Model = model;
                Zone = zone;
                X = x;
                Z = z;
                Yaw = yaw;
            }
        }

        public static Vector2 SizeOf(HouseType house)
        {
            switch (house)
            {
                case HouseType.Double: return new Vector2(13f, 8f);
                case HouseType.Bungalow: return new Vector2(11f, 7f);
                default: return new Vector2(9f, 8f);
            }
        }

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
        };

        public static readonly Plot[] Plots =
        {
            new Plot("h01", SuburbsZone.Entrance, -58f, -40f, HouseType.Single, 0, -47f, -51f),
            new Plot("h14", SuburbsZone.Entrance, -66f, -20f, HouseType.Single, 1, -56f, -30f),
            new Plot("h02", Allee, -42f, -26f, HouseType.Double, 1, -27f, -36f),
            new Plot("h03", Allee, -34f, -8f, HouseType.Bungalow, 2, -12f, -8f),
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
