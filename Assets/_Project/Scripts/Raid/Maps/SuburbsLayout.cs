using UnityEngine;

namespace Dustline.Raid
{
    public enum SuburbsZone { Entrance, LindenAllee, Park, Supermarket, School, SunsetHeights }

    public enum BuildingKind { House, GasStation, Supermarket, School, BusShelter, Pavilion, Garage, Villa }

    public enum DoorSide { North, South, East, West }

    // Everything fixed about Tungelheim Suburbs, as plain data. Meters, centered on (0, 0), x and z from -Half to +Half.
    // The camera looks from -x/-z and the player starts in that corner. Rect.x is world x, Rect.y is world z.
    // A wall of fence runs along z = 38 with one gate: everything north of it (the boss compound and the rail crossing)
    // is only reachable through the gate.
    public static class SuburbsLayout
    {
        public const float Half = 55f;
        public const float GateWidth = 4f;
        public static readonly Vector3 PlayerStart = new Vector3(-48f, 0f, -48f);

        public const string Scavenger = "Enemy_Ranged";
        public const string Raider = "Enemy_Raider";
        // stands in for the Block Captain until milestone 4 adds his own prefab
        public const string BossPrefab = "Enemy_Warlord";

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

        static Building House(string id, float x, float z, DoorSide door) =>
            new Building(id, BuildingKind.House, SuburbsZone.LindenAllee, x, z, 9f, 8f, true, door);

        static Building Villa(string id, float x, float z, float width, float depth) =>
            new Building(id, BuildingKind.Villa, SuburbsZone.SunsetHeights, x, z, width, depth, true, DoorSide.South);

        public static readonly Building[] Buildings =
        {
            // zone 1: the way in
            new Building("gas_station", BuildingKind.GasStation, SuburbsZone.Entrance, -34f, -42f, 14f, 10f, true, DoorSide.North),
            new Building("bus_shelter", BuildingKind.BusShelter, SuburbsZone.Entrance, -44f, -34f, 6f, 3f, false, DoorSide.North),

            // zone 2: Linden Allee runs east-west at z -18 to -10, houses on both sides
            House("house_s1", -12f, -24f, DoorSide.North), House("house_s2", 0f, -24f, DoorSide.North),
            House("house_s3", 12f, -24f, DoorSide.North), House("house_s4", 24f, -24f, DoorSide.North),
            House("house_n1", -12f, -4f, DoorSide.South), House("house_n2", 0f, -4f, DoorSide.South),
            House("house_n3", 12f, -4f, DoorSide.South), House("house_n4", 24f, -4f, DoorSide.South),
            new Building("garage_1", BuildingKind.Garage, SuburbsZone.LindenAllee, 36f, -24f, 7f, 6f, true, DoorSide.North),
            new Building("garage_2", BuildingKind.Garage, SuburbsZone.LindenAllee, 36f, -4f, 7f, 6f, true, DoorSide.South),

            // zone 3: park
            new Building("pavilion", BuildingKind.Pavilion, SuburbsZone.Park, -28f, 34f, 6f, 6f, false, DoorSide.South),

            // zone 4: supermarket, parking lot to the south
            new Building("supermarket", BuildingKind.Supermarket, SuburbsZone.Supermarket, 12f, 24f, 28f, 16f, true, DoorSide.South),

            // zone 5: school, an L of two wings around the yard
            new Building("school_main", BuildingKind.School, SuburbsZone.School, 44f, 32f, 20f, 9f, true, DoorSide.South),
            new Building("school_gym", BuildingKind.School, SuburbsZone.School, 49.5f, 19f, 9f, 16f, true, DoorSide.West),

            // zone 6: Sunset Heights, north of the fence
            Villa("villa_boss", 10f, 47f, 14f, 10f), Villa("villa_1", -2f, 46f, 7f, 8f), Villa("villa_2", 22f, 46f, 8f, 8f),
            Villa("villa_w1", -30f, 46f, 9f, 8f), Villa("villa_w2", -44f, 46f, 9f, 8f),
        };

        // things you cannot cross and that are not houses: the pond and the fence with its gate (x 8 to 12)
        public static readonly Blocker[] Blockers =
        {
            new Blocker("pond", -43f, 14f, 16f, 16f),
            new Blocker("fence_west", -Half, 38f, Half + 8f, 1f),
            new Blocker("fence_east", 12f, 38f, Half - 12f, 1f),
        };

        public static readonly Extraction[] Extractions =
        {
            new Extraction("bus", "Bus Hall", -22f, -48f),
            new Extraction("drain", "Drain Outlet", 52f, -14f),
            new Extraction("rail", "Rail Crossing", 46f, 50f),
        };

        public static readonly Squad[] Squads =
        {
            new Squad("entrance", SuburbsZone.Entrance, -26f, -36f, false, new Member(Scavenger, 2)),
            new Squad("allee_west", SuburbsZone.LindenAllee, -4f, -14f, false, new Member(Raider, 2)),
            new Squad("allee_house", SuburbsZone.LindenAllee, -12f, -4f, false, new Member(Scavenger, 2)),
            new Squad("allee_east", SuburbsZone.LindenAllee, 22f, -14f, false, new Member(Raider, 2)),
            new Squad("park", SuburbsZone.Park, -22f, 24f, false, new Member(Raider, 1), new Member(Scavenger, 1)),
            new Squad("market", SuburbsZone.Supermarket, 12f, 10f, false, new Member(Raider, 3)),
            new Squad("school", SuburbsZone.School, 42f, 22f, false, new Member(Raider, 3)),
            new Squad("boss", SuburbsZone.SunsetHeights, 10f, 41f, true, new Member(BossPrefab, 1), new Member(Raider, 2)),
        };

        public static readonly ContainerSpot[] Containers =
        {
            new ContainerSpot("MedicalBox", SuburbsZone.Entrance, -34f, -42f), new ContainerSpot("SupplyCrate", SuburbsZone.Entrance, -30f, -34f),
            new ContainerSpot("Toolbox", SuburbsZone.Entrance, -36f, -50f), new ContainerSpot("Suitcase", SuburbsZone.Entrance, -44f, -30f),

            new ContainerSpot("MedicalBox", SuburbsZone.LindenAllee, -12f, -24f), new ContainerSpot("DuffelBag", SuburbsZone.LindenAllee, 0f, -24f),
            new ContainerSpot("Suitcase", SuburbsZone.LindenAllee, 12f, -4f), new ContainerSpot("SupplyCrate", SuburbsZone.LindenAllee, 24f, -24f),
            new ContainerSpot("Toolbox", SuburbsZone.LindenAllee, 36f, -24f), new ContainerSpot("Suitcase", SuburbsZone.LindenAllee, 0f, -4f),

            new ContainerSpot("SupplyCrate", SuburbsZone.Park, -20f, 30f), new ContainerSpot("Toolbox", SuburbsZone.Park, -24f, 34f),
            new ContainerSpot("MedicalBox", SuburbsZone.Park, -16f, 16f),

            new ContainerSpot("SupplyCrate", SuburbsZone.Supermarket, 5f, 22f), new ContainerSpot("DuffelBag", SuburbsZone.Supermarket, 18f, 22f),
            new ContainerSpot("MedicalBox", SuburbsZone.Supermarket, 12f, 28f), new ContainerSpot("Suitcase", SuburbsZone.Supermarket, 22f, 20f),

            new ContainerSpot("MedicalBox", SuburbsZone.School, 40f, 32f), new ContainerSpot("SupplyCrate", SuburbsZone.School, 50f, 30f),
            new ContainerSpot("DuffelBag", SuburbsZone.School, 49f, 18f), new ContainerSpot("Suitcase", SuburbsZone.School, 49f, 24f),

            new ContainerSpot("WeaponCase", SuburbsZone.SunsetHeights, 10f, 48f), new ContainerSpot("DuffelBag", SuburbsZone.SunsetHeights, -2f, 46f),
            new ContainerSpot("WeaponCase", SuburbsZone.SunsetHeights, 22f, 46f), new ContainerSpot("SupplyCrate", SuburbsZone.SunsetHeights, 46f, 48f),
        };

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
