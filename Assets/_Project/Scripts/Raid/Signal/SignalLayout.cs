using System.Collections.Generic;
using UnityEngine;
using Road = Dustline.Raid.SuburbsLayout.Road;

namespace Dustline.Raid
{
    // What stands where on Signal Mountain, as plain data. The floor plan (levels, places, ramps) is in SignalPlan, the small
    // things that grow and lie around in SignalDressing. Buildings are never turned: their cut-away walls look to -x and -z.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class SignalLayout
    {
        public readonly struct Building
        {
            public readonly string Id, Model;
            public readonly float X, Z;
            // the outer faces of its walls around the middle of its room; no walls: nobody walks in
            public readonly Rect Walls;

            public Building(string id, string model, float x, float z, float halfX = 0f, float halfZ = 0f, float roomX = 0f)
            {
                Id = id;
                Model = model;
                X = x;
                Z = z;
                Walls = new Rect(x + roomX - halfX, z - halfZ, halfX * 2f, halfZ * 2f);
            }

            public bool Enterable => Walls.width > 0f;
            public Vector3 Position => On(X, Z);

            // the ground the model covers, more or less
            public Rect Covers(float room)
            {
                Vector3 size = SignalKit.Sizes[Model];
                return new Rect(X - size.x * 0.5f - room, Z - size.z * 0.5f - room, size.x + room * 2f, size.z + room * 2f);
            }
        }

        // A thing placed by hand. Lift: above the ground there (on a stage, in the bay of the station).
        public readonly struct Spot
        {
            public readonly string Piece;
            public readonly float X, Z, Yaw, Lift, Scale;

            public Spot(string piece, float x, float z, float yaw = 0f, float lift = 0f, float scale = 1f)
            {
                Piece = piece;
                X = x;
                Z = z;
                Yaw = yaw;
                Lift = lift;
                Scale = scale;
            }

            public Vector3 Position => On(X, Z) + Vector3.up * Lift;
        }

        public static Vector3 On(float x, float z) => new Vector3(x, SignalPlan.GroundAt(x, z), z);

        public static readonly Vector3 PlayerStart = On(-103f, -109f);

        // ----- the lake -----

        public static readonly Vector2 LakeCenter = new Vector2(75f, 14f), LakeRadius = new Vector2(9.5f, 7.5f);
        public static readonly Rect LakeBox = new Rect(64f, 5f, 22f, 18f);
        public const float LakeDepth = 1.3f, WaterLevel = -0.16f;

        // 1 on the shore, 0 in the middle
        public static float LakeShare(float x, float z) =>
            new Vector2((x - LakeCenter.x) / LakeRadius.x, (z - LakeCenter.y) / LakeRadius.y).magnitude;

        // ----- the wind bridge -----

        // From the concert hall to the lake, four metres over the level between them.
        public static readonly Vector2 BridgeFrom = new Vector2(24f, 38.6f), BridgeTo = new Vector2(51.6f, 4f);
        public const int BridgePieces = 6;
        public const float BridgeWidth = 2.5f;

        // ----- ways -----

        public static readonly Road[] Roads =
        {
            // the foot
            new Road("pass", RoadKind.Street, 6f, -152f, -106f, -124f, -104f, -100f, -99f, -91f, -88f, -80f, -72f, -76f, -53f),
            new Road("camp_way", RoadKind.Path, 3f, -91f, -88f, -86f, -76f, -83f, -58f, -91f, -45f, -103f, -42f, -106f, -40f),
            new Road("station_way", RoadKind.Path, 3.4f, -91f, -88f, -80f, -100f, -66f, -105f, -48f, -108f, -22f, -112f, -13f, -110f, -12f, -106f),
            // the meadow
            new Road("farm_way", RoadKind.Path, 3.2f, -106f, -23f, -110f, -12f, -111f, 4f, -107f, 18f, -106f, 24f),
            new Road("meadow_road", RoadKind.Street, 5.4f, -76f, -36f, -72f, -28f, -60f, -26f, -50f, -31f, -40f, -29f, -32f, -18f),
            new Road("farm_link", RoadKind.Path, 3f, -72f, -28f, -84f, -25f, -96f, -23f, -106f, -22f),
            new Road("park_road", RoadKind.Street, 5f, -12f, -88f, -8f, -80f, 6f, -81f, 20f, -82f, 30f, -72f, 32f, -59f),
            new Road("park_east", RoadKind.Street, 5f, 20f, -82f, 38f, -88f, 42f, -98f, 49f, -100f),
            new Road("museum_way", RoadKind.Path, 3.2f, -8f, -80f, -21f, -66f, -20f, -46f, -26f, -30f, -32f, -18f),
            // the shoulder
            new Road("dish_way", RoadKind.Path, 3.4f, -106f, 41f, -104f, 50f, -88f, 51f, -72f, 48f, -56f, 48f, -43f, 54f),
            new Road("archive_way", RoadKind.Path, 3.2f, -43f, 54f, -43.2f, 63f),
            new Road("bunker_way", RoadKind.Path, 3.2f, -43f, 54f, -30f, 54f, -21f, 60f, -18f, 69f),
            new Road("village_road", RoadKind.Street, 4.4f, -32f, -1f, -29f, 4f, -26.2f, 9f, -25.6f, 20f, -20f, 26f, -4f, 25.4f, 8f, 20f, 14f, 21f, 14f, 25f),
            new Road("village_west", RoadKind.Path, 3f, -20f, 26f, -28f, 28f, -43f, 28f, -52f, 38f, -56f, 48f),
            new Road("relay_road", RoadKind.Street, 5f, 32f, -42f, 34f, -33f, 48f, -30f, 64f, -32f, 66f, -25f),
            new Road("relay_west", RoadKind.Path, 3.2f, 34f, -33f, 24f, -24f, 18f, -8f, 4f, 2f, -14f, 4f, -26.2f, 9f),
            new Road("garden_road", RoadKind.Street, 5f, 66f, -100f, 74f, -94f, 88f, -82f, 100f, -74f, 108f, -66f, 108f, -58f),
            new Road("garden_link", RoadKind.Path, 3.2f, 74f, -94f, 69f, -80f, 70f, -56f, 64f, -32f),
            // the ridge
            new Road("bunker_road", RoadKind.Path, 3.4f, -18f, 86f, -17f, 98f, -14f, 107f),
            new Road("ridge_way", RoadKind.Path, 3.4f, -17f, 94f, 2f, 88f, 20f, 82f, 36f, 80f, 40f, 87f),
            new Road("hall_road", RoadKind.Street, 4.4f, 14f, 42f, 15f, 48f, 25f, 50f, 38f, 49f, 41f, 62f, 40f, 74f, 40f, 87f),
            new Road("bridge_hall", RoadKind.Path, 2.6f, 25f, 50f, 24f, 40f),
            new Road("bridge_lake", RoadKind.Path, 2.6f, 52.6f, 2.8f, 58f, 1f, 65f, 0f),
            new Road("lake_way", RoadKind.Path, 3.4f, 66f, -8f, 65f, 0f, 60f, 8f, 60f, 22f, 66f, 30f, 70f, 37f),
            new Road("goat_way", RoadKind.Path, 3f, 65f, 0f, 84f, -2f, 98f, -4f, 106f, 8f, 106f, 22f),
            new Road("wind_way", RoadKind.Path, 3f, 108f, -41f, 107f, -26f, 98f, -14f, 98f, -4f),
            // the summit
            new Road("mast_west", RoadKind.Path, 3.2f, 40f, 104f, 52f, 101f, 62f, 92f, 74f, 88f),
            new Road("mast_road", RoadKind.Street, 5f, 70f, 54f, 73f, 64f, 80f, 74f),
            new Road("mast_east", RoadKind.Path, 3f, 106f, 39f, 107f, 54f, 98f, 68f, 93f, 76f),
        };

        // ----- yards -----

        // A round floor somebody laid or wore down. Rings: lines painted on it.
        public readonly struct Yard
        {
            public readonly Vector2 Center, Radius;
            public readonly bool Paved;
            public readonly int Rings;

            public Yard(float x, float z, float radiusX, float radiusZ, bool paved, int rings = 0)
            {
                Center = new Vector2(x, z);
                Radius = new Vector2(radiusX, radiusZ);
                Paved = paved;
                Rings = rings;
            }

            // 1 on its edge
            public float Share(Vector2 p) => new Vector2((p.x - Center.x) / Radius.x, (p.y - Center.y) / Radius.y).magnitude;
        }

        public static readonly Yard[] Yards =
        {
            // the squares of the three bosses
            new Yard(86f, 87f, 21.6f, 21.6f, true, 3), new Yard(-82f, 80f, 15.4f, 15.4f, true, 2), new Yard(93f, -88f, 17f, 17f, false, 1),
            new Yard(-20f, 26f, 6.4f, 5.4f, true, 1), new Yard(25f, 50.4f, 10f, 3.6f, true), new Yard(40f, -26.4f, 13f, 4.4f, true),
            new Yard(-43.2f, 61.6f, 6f, 3.4f, true), new Yard(-14f, 107.4f, 7f, 4f, true), new Yard(-61f, -103f, 9f, 3.4f, true),
            new Yard(-39f, -57f, 8f, 3.2f, false), new Yard(21f, -97f, 12.6f, 9.6f, false), new Yard(-98f, -56f, 8f, 7f, false), new Yard(-91f, -88f, 5.6f, 5.6f, false),
            new Yard(103f, 112f, 6.6f, 6.4f, true),
        };

        // ----- buildings -----

        public static readonly Building[] Buildings =
        {
            new Building("station", "ValleyStation", -59.5f, -95f, 3.6f, 4.8f, -3.4f),
            new Building("museum", "Museum", -38f, -49f, 6.8f, 4.5f),
            new Building("archive", "Archive", -40f, 71f, 8f, 5.4f),
            new Building("house_1", "House_A", -33f, 37f, 4f, 3.2f),
            new Building("house_2", "House_B", -20f, 39f, 4f, 3.2f),
            new Building("house_3", "House_C", -7f, 35f, 4f, 3.2f),
            new Building("house_4", "House_B", -34f, 19.4f, 4f, 3.2f),
            new Building("house_5", "House_A", -6f, 16f, 4f, 3.2f),
            new Building("school", "School", -17.4f, 13f, 5.5f, 3.5f),
            new Building("relay", "RelayHall", 40f, -15f, 11f, 7.4f),
            new Building("balloon_hall", "BalloonHall", 104f, -104f, 5.4f, 6f),
            new Building("bunker", "BunkerDoor", -14f, 114f),
            new Building("hall", "ConcertHall", 25f, 63f, 10f, 8.6f),
            new Building("booth", "StudioBooth", 86f, 99f),
            new Building("mast", "Mast", 103f, 112f),
            new Building("west_dish", "WestDish", -82f, 80f),
            new Building("radar", "RadarTower", 77f, -72f),
            // on their own along the way
            new Building("hut_summit", "House_C", 57f, 108f, 4f, 3.2f),
            new Building("hut_ridge", "House_B", 4f, 100f, 4f, 3.2f),
            new Building("hut_meadow", "House_A", 2f, -66f, 4f, 3.2f),
            new Building("hut_goats", "House_C", -104f, 110f, 4f, 3.2f),
        };
    }
}
