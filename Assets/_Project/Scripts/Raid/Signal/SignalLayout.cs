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
            // more than one: its storeys open up around the player (StoreyBuilding)
            public readonly int Storeys;

            public Building(string id, string model, float x, float z, float halfX = 0f, float halfZ = 0f, float roomX = 0f, int storeys = 1)
            {
                Id = id;
                Model = model;
                X = x;
                Z = z;
                Walls = new Rect(x + roomX - halfX, z - halfZ, halfX * 2f, halfZ * 2f);
                Storeys = storeys;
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

        // From the concert hall to the lake, four metres over the level between them. It crosses the border at both ends as steeply as
        // the bend of the ravine allows; a stone pier carries each end, so no rock of the faces stands in the way.
        public static readonly Vector2 BridgeFrom = new Vector2(26f, 37.93f), BridgeTo = new Vector2(52.61f, 13f);
        public const int BridgePieces = 4;
        public const float BridgeWidth = 2.5f;
        // the pier: half its width, half the way between its parapets, and how far it reaches back and out over the ravine
        public const float PierHalf = 2.4f, PierOpen = 1.7f, PierBack = 2f, PierOut = 3.6f;

        // metres to the middle line of the bridge
        public static float ToBridge(Vector2 p)
        {
            Vector2 way = BridgeTo - BridgeFrom;
            return Vector2.Distance(p, BridgeFrom + way * Mathf.Clamp01(Vector2.Dot(p - BridgeFrom, way) / way.sqrMagnitude));
        }

        // Is this point on one of the two piers, or closer to it than room?
        public static bool OnPier(Vector2 p, float room = 0f)
        {
            Vector2 way = (BridgeTo - BridgeFrom).normalized, side = new Vector2(way.y, -way.x);
            foreach (var (at, sign) in new[] { (BridgeFrom, 1f), (BridgeTo, -1f) })
            {
                float along = Vector2.Dot(p - at, way) * sign;
                if (along > -PierBack - room && along < PierOut + room && Mathf.Abs(Vector2.Dot(p - at, side)) < PierHalf + room)
                    return true;
            }
            return false;
        }

        // ----- ways -----

        // From both ends of a ramp straight on for LandingLength: as wide as the ramp there, as wide as the way at the far end. Ways meet
        // the far end, so none of them crosses the ramp or leaves a wedge of grass before it.
        public const float LandingLength = 3.4f;

        public readonly struct Landing
        {
            public readonly Vector2 Near, Out;
            public readonly float Width, FarWidth, Height;
            public readonly bool Street;

            public Landing(Vector2 near, Vector2 way, float width, float farWidth, float height, bool street)
            {
                Near = near;
                Out = way;
                Width = width;
                FarWidth = farWidth;
                Height = height;
                Street = street;
            }

            public Vector2 Far => Near + Out * LandingLength;

            // clockwise from above; more: how much wider on each side
            public Vector2[] Corners(float more)
            {
                var side = new Vector2(Out.y, -Out.x);
                return new[] { Near - side * (Width * 0.5f), Far - side * (FarWidth * 0.5f + more), Far + side * (FarWidth * 0.5f + more), Near + side * (Width * 0.5f) };
            }
        }

        static (Vector2 near, Vector2 way, float height)[] Ends(SignalPlan.Ramp r)
        {
            Vector2 up = r.AlongX ? Vector2.right : Vector2.up;
            Vector3 foot = r.At(0f), top = r.At(SignalPlan.Ramp.Length);
            return new[] { (new Vector2(foot.x, foot.z), -up, foot.y), (new Vector2(top.x, top.z), up, top.y) };
        }

        static Road[] Meet(Road[] roads)
        {
            foreach (Road road in roads)
                foreach (int i in new[] { 0, road.Points.Length - 1 })
                    foreach (SignalPlan.Ramp r in SignalPlan.Ramps)
                        foreach (var (near, way, _) in Ends(r))
                            if (Vector2.Distance(road.Points[i], near) < 2.5f)
                                road.Points[i] = near + way * LandingLength;
            return roads;
        }

        static List<Landing> landings;

        public static IReadOnlyList<Landing> Landings => landings ??= MakeLandings();

        static List<Landing> MakeLandings()
        {
            var list = new List<Landing>();
            foreach (SignalPlan.Ramp r in SignalPlan.Ramps)
                foreach (var (near, way, height) in Ends(r))
                {
                    float width = 0f;
                    bool street = false;
                    foreach (Road road in Roads)
                        if (Vector2.Distance(road.Points[0], near + way * LandingLength) < 0.1f || Vector2.Distance(road.Points[road.Points.Length - 1], near + way * LandingLength) < 0.1f)
                        {
                            width = Mathf.Max(width, road.Width);
                            street |= road.Kind == RoadKind.Street;
                        }
                    if (width > 0f)
                        list.Add(new Landing(near, way, r.Width - 0.6f, width, height, street));
                }
            return list;
        }

        public static readonly Road[] Roads = Meet(new[]
        {
            // the foot
            new Road("pass", RoadKind.Street, 6f, -152f, -106f, -124f, -104f, -100f, -99f, -91f, -88f, -80f, -72f, -76f, -53f),
            new Road("camp_way", RoadKind.Path, 3f, -91f, -88f, -86f, -76f, -83f, -58f, -91f, -45f, -103f, -42f, -106f, -40f),
            new Road("station_way", RoadKind.Path, 3.4f, -91f, -88f, -80f, -100f, -66f, -105f, -48f, -108f, -22f, -112f, -13f, -110f, -12f, -106f),
            // the meadow
            new Road("farm_way", RoadKind.Path, 3.2f, -106f, -23f, -110f, -12f, -111f, 4f, -107f, 18f, -106f, 24f),
            new Road("meadow_road", RoadKind.Street, 5.4f, -76f, -36f, -72f, -28f, -60f, -26f, -50f, -31f, -40f, -29f, -32f, -18f),
            new Road("farm_link", RoadKind.Path, 3f, -72f, -28f, -84f, -25f, -98f, -23f, -107.4f, -17f),
            new Road("park_road", RoadKind.Street, 5f, -12f, -88f, -8f, -80f, 6f, -81f, 20f, -82f, 30f, -72f, 32f, -59f),
            new Road("park_east", RoadKind.Street, 5f, 20f, -82f, 38f, -88f, 42f, -98f, 49f, -100f),
            new Road("radio_way", RoadKind.Street, 4.6f, 7f, -81f, 3f, -73f, 2f, -61f),
            new Road("radio_west", RoadKind.Path, 2.8f, -20.4f, -49f, -11.6f, -49f),
            new Road("museum_way", RoadKind.Path, 3.2f, -8f, -80f, -21f, -66f, -20f, -46f, -26f, -30f, -32f, -18f),
            // the shoulder
            new Road("dish_way", RoadKind.Path, 3.4f, -106f, 41f, -104f, 50f, -88f, 51f, -72f, 48f, -56f, 48f, -43f, 54f),
            new Road("hotel_way", RoadKind.Path, 3.4f, -56f, 48f, -56.6f, 60f, -54f, 76f, -55f, 88f, -60f, 96f),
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
            new Road("bridge_hall", RoadKind.Path, 2.6f, 25f, 50f, 23.2f, 44f, 24.2f, 39.6f),
            new Road("bridge_lake", RoadKind.Path, 2.6f, 54.4f, 11.3f, 57f, 11f, 60f, 13f),
            new Road("lake_way", RoadKind.Path, 3.4f, 66f, -8f, 65f, 0f, 60f, 8f, 60f, 22f, 66f, 30f, 70f, 37f),
            new Road("goat_way", RoadKind.Path, 3f, 65f, 0f, 84f, -2f, 98f, -4f, 106f, 8f, 106f, 22f),
            new Road("wind_way", RoadKind.Path, 3f, 108f, -41f, 107f, -26f, 98f, -14f, 98f, -4f),
            // the summit
            new Road("mast_west", RoadKind.Path, 3.2f, 40f, 104f, 52f, 101f, 62f, 92f, 74f, 88f),
            new Road("mast_road", RoadKind.Street, 5f, 70f, 54f, 73f, 64f, 80f, 74f),
            new Road("mast_east", RoadKind.Path, 3f, 106f, 39f, 107f, 54f, 98f, 68f, 93f, 76f),
        });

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
            new Yard(2f, -62.6f, 10f, 3.6f, true), new Yard(-65f, 97.2f, 9f, 3.4f, true), new Yard(103f, 112f, 6.6f, 6.4f, true),
        };

        // ----- buildings -----

        public static readonly Building[] Buildings =
        {
            new Building("station", "ValleyStation", -59.5f, -95f, 3.6f, 4.8f, -3.4f),
            // the big houses with storeys, their rooms are in SignalLayout.Houses.cs
            new Building("broadcasting", "BroadcastingHouse", 2f, -50f, 13f, 8f, 0f, 3),
            new Building("hotel", "HotelLongwave", -66f, 108f, 14f, 7f, 0f, 3),
            new Building("museum", "Museum", -38f, -49f, 6.8f, 4.5f),
            new Building("archive", "Archive", -40f, 71f, 8f, 5.4f),
            new Building("house_1", "House_A", -33f, 37f, 4f, 3.2f),
            new Building("house_2", "House_B", -20f, 39f, 4f, 3.2f),
            new Building("house_3", "House_C", -7f, 35f, 4f, 3.2f),
            new Building("house_4", "House_B", -34f, 19.4f, 4f, 3.2f),
            new Building("house_5", "House_A", -3.6f, 15f, 4f, 3.2f),
            new Building("school", "School", -17.4f, 13f, 5.5f, 3.5f),
            new Building("relay", "RelayHall", 40f, -15f, 11f, 7.4f),
            new Building("balloon_hall", "BalloonHall", 108f, -110f, 5.4f, 6f),
            new Building("bunker", "BunkerDoor", -14f, 114f),
            new Building("hall", "ConcertHall", 25f, 63f, 10f, 8.6f),
            new Building("booth", "StudioBooth", 86f, 99f),
            new Building("mast", "Mast", 103f, 112f),
            new Building("west_dish", "WestDish", -82f, 80f),
            new Building("radar", "RadarTower", 77f, -72f),
            // on their own along the way
            new Building("hut_summit", "House_C", 57f, 108f, 4f, 3.2f),
            new Building("hut_ridge", "House_B", 4f, 100f, 4f, 3.2f),
            new Building("hut_meadow", "House_A", 21f, -66f, 4f, 3.2f),
            new Building("hut_goats", "House_C", -104f, 110f, 4f, 3.2f),
        };
    }
}
