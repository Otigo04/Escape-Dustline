using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;
using Road = Dustline.Raid.SuburbsLayout.Road;
using Patch = Dustline.Raid.SuburbsLayout.Patch;
using Member = Dustline.Raid.SuburbsLayout.Member;
using Prop = Dustline.Raid.ValeriaLayout.Prop;
using Exit = Dustline.Raid.ValeriaLayout.Exit;
using WallLine = Dustline.Raid.ValeriaLayout.WallLine;
using Place = Dustline.Raid.HarvestLayout.Place;

namespace Dustline.Raid
{
    // Everything fixed about Tungelheim Depot, as plain data: 176 x 176 m, centered on (0, 0). The numbers shared with the
    // trains, the boss and the models are in DepotPlan; design and zone table:
    // docs/superpowers/specs/2026-12-22-rail-depot-design.md. Built by Dustline > Build Tungelheim Depot, checked by DepotCheck.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DepotLayout
    {
        public const string MapId = DepotPlan.MapId;
        public const float Half = DepotPlan.Half;
        public const float BossLeash = DepotPlan.BossLeash;
        const float Deck = DepotPlan.DeckHeight;
        // the floor of everything that stands on rails
        const float CarFloor = Deck + DepotPlan.RailTop;

        public static readonly Vector3 PlayerStart = new Vector3(-76f, 0f, -74f);
        // one of these is rolled per raid (RaidSpawns), the first is PlayerStart: the delivery road, the south edge below
        // the yard, the east edge between the lines, the gardens, behind the Nordstern, the town road in the north
        public static readonly Vector2[] PlayerStarts =
        {
            new Vector2(-76f, -74f), new Vector2(22f, -80f), new Vector2(84f, -4f), new Vector2(-82f, -9f), new Vector2(-42f, 82f), new Vector2(-2.6f, 84f)
        };
        public static readonly Vector3 BossHome = DepotPlan.BossHome;

        public static Vector2 Turn(Vector2 v, float yaw) => HarvestLayout.Turn(v, yaw);

        // The direction of a stall on the ground (DepotPlan.StallDirection without the engine).
        public static Vector2 StallWay(int stall) => Turn(Vector2.up, DepotPlan.StallAngle(stall));

        // A hole in the wall of a building: where on the edge of the footprint (local meters) and how wide.
        public readonly struct Opening
        {
            public readonly Vector2 At;
            public readonly float Width;

            public Opening(float x, float z, float width)
            {
                At = new Vector2(x, z);
                Width = width;
            }
        }

        // A building, or a carriage of the Nordstern: its model (DepotKit or the Suburbs kit), front to +z, turned by Yaw.
        // Floor: how high one walks inside.
        public sealed class Structure
        {
            public readonly string Id, Model;
            public readonly DepotZone Zone;
            public readonly Vector3 Center;
            public readonly float Yaw, Height, Floor;
            public readonly Vector2 Size;
            public readonly Opening[] Doors;
            public bool Enterable => Doors.Length > 0;

            public Structure(string id, DepotZone zone, string model, float x, float z, float yaw, float width, float depth, float height, float floor = 0f, params Opening[] doors)
            {
                Id = id;
                Zone = zone;
                Model = model;
                Center = new Vector3(x, 0f, z);
                Yaw = yaw;
                Size = new Vector2(width, depth);
                Height = height;
                Floor = floor;
                Doors = doors;
            }

            // True if the point lies inside the (turned) footprint, grown by margin on every side.
            public bool Inside(Vector3 p, float margin)
            {
                Vector2 local = Turn(new Vector2(p.x - Center.x, p.z - Center.z), -Yaw);
                return Mathf.Abs(local.x) <= Size.x * 0.5f + margin && Mathf.Abs(local.y) <= Size.y * 0.5f + margin;
            }

            public Vector3 Door(int i)
            {
                Vector2 at = Turn(Doors[i].At, Yaw);
                return Center + new Vector3(at.x, 0f, at.y);
            }

            // the way out of a door
            public Vector3 Front(int i)
            {
                Vector2 at = Doors[i].At;
                bool side = Mathf.Abs(at.x) / Size.x > Mathf.Abs(at.y) / Size.y;
                at = Turn(side ? new Vector2(Mathf.Sign(at.x), 0f) : new Vector2(0f, Mathf.Sign(at.y)), Yaw);
                return new Vector3(at.x, 0f, at.y);
            }
        }

        public sealed class Squad
        {
            public readonly string Id;
            public readonly DepotZone Zone;
            public readonly Vector3 Position;
            public readonly bool Boss;
            public readonly Member[] Members;
            public SquadRoutine Routine { get; private set; } = SquadRoutine.Guard;
            public Vector3[] Waypoints { get; private set; } = new Vector3[0];
            // only in raids that roll this variant (RaidVariety), null = always there
            public string Variant { get; private set; }

            public Squad(string id, DepotZone zone, float x, float z, bool boss, params Member[] members)
            {
                Id = id;
                Zone = zone;
                Position = new Vector3(x, HeightAt(x, z), z);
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
                    Waypoints[i] = new Vector3(xz[i * 2], HeightAt(xz[i * 2], xz[i * 2 + 1]), xz[i * 2 + 1]);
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
            public readonly DepotZone Zone;
            public readonly float X, Z, Yaw;
            // only in raids that roll this variant (RaidVariety), null = always there
            public readonly string Variant;

            public ContainerSpot(string model, DepotZone zone, float x, float z, float yaw = 0f, string variant = null)
            {
                Model = model;
                Zone = zone;
                X = x;
                Z = z;
                Yaw = yaw;
                Variant = variant;
            }

            // on the ground, the platform or the floor of a carriage
            public Vector3 Position => new Vector3(X, HeightAt(X, Z), Z);
        }

        static Member M(string prefab, int count = 1) => new Member(prefab, count);
        static Opening O(float x, float z, float width) => new Opening(x, z, width);
        static ContainerSpot C(string model, DepotZone zone, float x, float z, float yaw = 0f, string variant = null) => new ContainerSpot(model, zone, x, z, yaw, variant);
        static Prop P(string piece, float x, float z, float yaw = 0f, string variant = null) => new Prop(piece, x, z, yaw, variant);
        static WallLine W(string piece, float x1, float z1, float x2, float z2) => new WallLine(piece, x1, z1, x2, z2);

        // ----- what stands -----

        public static readonly Structure[] Structures =
        {
            new Structure("gatehouse", DepotZone.Forecourt, "Depot_Gatehouse", -55f, -65.4f, 0f, 5f, 4f, 3.4f),
            // gates to the delivery yard in the south and to the loading dock in the north
            new Structure("goods_shed", DepotZone.GoodsShed, "Depot_GoodsShed", -42f, -38f, 0f, 26f, 12f, 8f, 0f, O(0f, 6f, 4f), O(0f, -6f, 4f)),
            // the crossing keeper's house, its door looks at the barriers
            new Structure("keeper_house", DepotZone.GoodsShed, "House_Single_1", -19.4f, -8.6f, 270f, 9f, 8f, 7.2f, 0f, O(0f, 4f, 2f)),

            new Structure("hump_tower", DepotZone.MarshallingYard, "Depot_HumpTower", 78.7f, -40.6f, 0f, 5f, 5f, 12f),
            new Structure("signal_box", DepotZone.Station, "Depot_SignalBox", 27f, -4.7f, 0f, 7f, 5f, 7f),

            // the hall: gates to the platform and to the town
            new Structure("station", DepotZone.Station, "Depot_Station", 0f, 28f, 0f, 34f, 16f, 16f, 0f, O(0f, 8f, 4f), O(0f, -8f, 4f)),

            new Structure("coal_stage", DepotZone.CoalYard, "Depot_CoalStage", -62f, 39f, 0f, 14f, 8f, 11f),
            new Structure("water_tower", DepotZone.CoalYard, "Depot_WaterTower", -69.6f, 49.4f, 0f, 6f, 6f, 13f),

            // the stranded luxury train: the engine to the west, all with a door to their platform and to the next one
            new Structure("nordstern_loco", DepotZone.Nordstern, "Nordstern_Loco", -63f, 66f, 270f, 4.4f, 14f, 4.2f, CarFloor, O(-2.2f, -4.35f, 1.4f), O(0f, -7f, 1.2f)),
            new Structure("nordstern_salon", DepotZone.Nordstern, "Nordstern_Salon", -47f, 66f, 270f, 4.4f, 14f, 4.2f, CarFloor, O(-2.2f, -4.6f, 1.4f), O(0f, 7f, 1.2f), O(0f, -7f, 1.2f)),
            new Structure("nordstern_dining", DepotZone.Nordstern, "Nordstern_Dining", -31f, 66f, 270f, 4.4f, 14f, 4.2f, CarFloor, O(-2.2f, -4.6f, 1.4f), O(0f, 7f, 1.2f), O(0f, -7f, 1.2f)),
            new Structure("nordstern_sleeper", DepotZone.Nordstern, "Nordstern_Sleeper", -15f, 66f, 270f, 4.4f, 14f, 4.2f, CarFloor, O(-2.2f, -4.6f, 1.4f), O(0f, 7f, 1.2f), O(0f, -7f, 1.2f)),

            // around the square: the hotel closes it in the north, the pub west, the bakery east, the post at the tram road
            new Structure("hotel", DepotZone.TownSquare, "Depot_Hotel", 14f, 76f, 180f, 22f, 9f, 14f),
            new Structure("pub", DepotZone.TownSquare, "Pub", -17f, 52f, 180f, 10f, 8f, 7f, 0f, O(0f, 4f, 2f)),
            new Structure("bakery", DepotZone.TownSquare, "Bakery", 26f, 54.4f, 270f, 8f, 7f, 5f, 0f, O(0f, 3.5f, 2f)),
            new Structure("post_office", DepotZone.TownSquare, "House_Shop_2", -39f, 46.5f, 90f, 8f, 9f, 7.4f, 0f, O(0f, 4.5f, 1.8f)),
        };

        // Raised floors one can walk on: the platforms and the loading dock (DeckHeight), ramps up to them that rise or
        // fall along x, and boards from a platform into a carriage.
        public readonly struct Floor
        {
            public readonly string Id;
            public readonly Rect Area;
            // height at the west and at the east end
            public readonly float West, East;
            public readonly bool Board;

            public Floor(string id, float xMin, float zMin, float width, float depth, float west, float east, bool board = false)
            {
                Id = id;
                Area = new Rect(xMin, zMin, width, depth);
                West = west;
                East = east;
                Board = board;
            }

            public bool Ramp => West != East;
            public float HeightAt(float x) => Mathf.Lerp(West, East, (x - Area.xMin) / Area.width);
        }

        // The platform of the station has a gap in the middle, as wide as the gate of the hall, so one walks out on the
        // level; the ramps in it lead up to both halves. It ends east of the west crossing.
        public static readonly Floor[] Floors =
        {
            new Floor("platform_ramp_w", -27f, 12.8f, 3f, 6.2f, 0f, Deck), new Floor("platform_w", -24f, 12.8f, 19f, 6.2f, Deck, Deck), new Floor("platform_ramp_mw", -5f, 12.8f, 3f, 6.2f, Deck, 0f),
            new Floor("platform_ramp_me", 2f, 12.8f, 3f, 6.2f, 0f, Deck), new Floor("platform_e", 5f, 12.8f, 31f, 6.2f, Deck, Deck), new Floor("platform_ramp_e", 36f, 12.8f, 3f, 6.2f, Deck, 0f),
            // the loading dock of the goods shed, as high as the wagons that stop there
            new Floor("dock_ramp_w", -64f, -28f, 3f, 6.2f, 0f, Deck), new Floor("dock", -61f, -28f, 24f, 6.2f, Deck, Deck), new Floor("dock_ramp_e", -37f, -28f, 3f, 6.2f, Deck, 0f),
            // the private platform of the Nordstern
            new Floor("nord_ramp_w", -63f, 57.4f, 3f, 6.2f, 0f, Deck), new Floor("nord_platform", -60f, 57.4f, 51f, 6.2f, Deck, Deck), new Floor("nord_ramp_e", -9f, 57.4f, 3f, 6.2f, Deck, 0f),
            new Floor("board_loco", -59.5f, 63.3f, 1.7f, 1f, CarFloor, CarFloor, true), new Floor("board_salon", -43.3f, 63.3f, 1.8f, 1f, CarFloor, CarFloor, true),
            new Floor("board_dining", -27.3f, 63.3f, 1.8f, 1f, CarFloor, CarFloor, true), new Floor("board_sleeper", -11.3f, 63.3f, 1.8f, 1f, CarFloor, CarFloor, true),
            // through the gangways from car to car
            new Floor("gangway_0", -56.2f, 65.05f, 2.4f, 1.9f, CarFloor, CarFloor, true), new Floor("gangway_1", -40.2f, 65.05f, 2.4f, 1.9f, CarFloor, CarFloor, true), new Floor("gangway_2", -24.2f, 65.05f, 2.4f, 1.9f, CarFloor, CarFloor, true),
        };

        // How high one stands at a place: 0, or on a platform, a ramp or in a carriage.
        public static float HeightAt(float x, float z)
        {
            float height = 0f;
            var p = new Vector2(x, z);
            foreach (Floor f in Floors)
                if (f.Area.Contains(p))
                    height = Mathf.Max(height, f.HeightAt(x));
            foreach (Structure s in Structures)
                if (s.Floor > height && s.Inside(new Vector3(x, 0f, z), 0f))
                    height = s.Floor;
            return height;
        }

        // the place on whatever one stands on there
        public static Vector3 On(Vector2 p) => new Vector3(p.x, HeightAt(p.x, p.y), p.y);

        // ----- rails -----

        // A line of rails. An end lies over the edge of the map, on another line, or at a buffer stop.
        public sealed class Track
        {
            public readonly string Id;
            public readonly Vector2[] Points;
            // rails set into the street, without ballast and sleepers
            public readonly bool Tram;
            // the same line as a road: length, samples, distance
            public readonly Road Line;

            public Track(string id, bool tram, params Vector2[] points)
            {
                Id = id;
                Tram = tram;
                Points = points;
                var xz = new float[points.Length * 2];
                for (int i = 0; i < points.Length; i++)
                {
                    xz[i * 2] = points[i].x;
                    xz[i * 2 + 1] = points[i].y;
                }
                Line = new Road(id, RoadKind.Path, BallastWidth, xz);
            }

            public float DistanceTo(Vector2 p) => Line.DistanceTo(p);
        }

        public const float BallastWidth = 3.4f;
        // how far the rails run on beyond the edge
        const float Out = Half + 22f;

        static Vector2 V(float x, float z) => new Vector2(x, z);

        // points of a curve that leaves a towards ta and reaches b coming from tb
        static Vector2[] Curve(Vector2 a, Vector2 ta, Vector2 tb, Vector2 b, int steps = 12)
        {
            var points = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, u = 1f - t;
                points[i] = a * (u * u * u) + ta * (3f * u * u * t) + tb * (3f * u * t * t) + b * (t * t * t);
            }
            return points;
        }

        static Vector2[] Join(params Vector2[][] parts)
        {
            var all = new List<Vector2>();
            foreach (Vector2[] part in parts)
                foreach (Vector2 p in part)
                    if (all.Count == 0 || (all[all.Count - 1] - p).sqrMagnitude > 0.01f)
                        all.Add(p);
            return all.ToArray();
        }

        static Track Through(DepotTrack track) => new Track(track.ToString().ToLowerInvariant(), false, V(-Out, DepotPlan.ZOf(track)), V(Out, DepotPlan.ZOf(track)));

        // from the edge of the turntable to the back wall of the stall
        static Track StallTrack(int stall) => new Track("stall_" + stall, false, V(52f, 46f) + StallWay(stall) * DepotPlan.TurntableRadius, V(52f, 46f) + StallWay(stall) * (DepotPlan.ArenaRadius + 1f));

        // where the fan of the sidings begins in the west, and where it ends
        static readonly Vector2 Throat = new Vector2(-12f, -50f);
        const float LeadTo = 6f;

        static Vector2[] LeadPoints(int siding)
        {
            float z = DepotPlan.SidingZ[siding];
            return Curve(Throat, V(-6f, Throat.y), V(0f, z), V(LeadTo, z));
        }

        static Track Lead(int siding) => new Track("lead_" + (siding + 1), false, LeadPoints(siding));

        // the way onto the turntable: in line with the bridge and this stall
        public const int BridgeStall = 2;
        static readonly Vector2 TurntableGate = V(52f, 46f) - StallWay(BridgeStall) * DepotPlan.TurntableRadius;

        public static readonly Track[] Tracks =
        {
            Through(DepotTrack.Freight), Through(DepotTrack.Main), Through(DepotTrack.Platform),
            // the sidings run out in the east, where the shunter comes from (DepotShunter): the first, third and fifth
            // straight, the others join the third. In the west they meet in a fan, the first leaves the freight line there
            new Track("siding_1", false, Join(Curve(V(-25f, -20f), V(-13f, -20f), V(-9f, -36f), V(5f, -36f)), new[] { V(Out, -36f) })),
            Lead(0), new Track("siding_2", false, Join(LeadPoints(1), new[] { V(69f, -43f) }, Curve(V(69f, -43f), V(76f, -43f), V(77f, -50f), V(84f, -50f)))),
            new Track("siding_3", false, V(-15f, -50f), V(Out, -50f)),
            new Track("siding_4", false, Join(LeadPoints(3), new[] { V(69f, -57f) }, Curve(V(69f, -57f), V(76f, -57f), V(77f, -50f), V(84f, -50f)))),
            new Track("siding_5", false, Join(LeadPoints(4), new[] { V(Out, -64f) })),
            // to the coaling stage, off the platform line
            new Track("coal", false, Join(Curve(V(-34f, 11f), V(-43f, 11f), V(-42f, 21f), V(-52f, 21f)), new[] { V(-82f, 21f) })),
            new Track("nordstern", false, V(-Out, 66f), V(-5.4f, 66f)),
            new Track("turntable", false, Curve(TurntableGate, TurntableGate - StallWay(BridgeStall) * 15f, V(58f, 11f), V(78f, 11f), 16)),
            StallTrack(0), StallTrack(1), StallTrack(2), StallTrack(3), StallTrack(4), StallTrack(5), StallTrack(6), StallTrack(7),
            // where the gangers keep their crane
            new Track("gangers", false, Join(Curve(V(47f, 4f), V(54f, 4f), V(55f, -4.6f), V(62f, -4.6f)), new[] { V(75f, -4.6f) })),
            // the tram of the town: in from the north, around the station, over the crossing and out in the south
            new Track("tram", true, Join(new[] { V(-1f, Out) }, Curve(V(-1f, 54f), V(-1f, 46f), V(-3f, 43f), V(-11f, 43f)), Curve(V(-21f, 43f), V(-27f, 43f), V(-30f, 40f), V(-30f, 34f)),
                Curve(V(-30f, -23f), V(-30f, -31f), V(-20f, -37f), V(-20f, -47f)), new[] { V(-20f, -Out) })),
        };

        // a buffer stop at every end that leads nowhere else: where, and the yaw that turns its front to the wagons
        public static readonly (Vector2 at, float yaw)[] Buffers =
        {
            (V(-16.2f, -50f), 90f), (V(-82.7f, 21f), 90f), (V(-4.8f, 66f), 270f), (V(75.7f, -4.6f), 270f)
        };

        // ----- the marshalling yard -----

        // A wagon in the yard, along x on a siding (DepotPlan.SidingZ). The shunter moves them during the raid (ShuntYard),
        // so nothing else of the map stands on a siding between DepotPlan.SidingFrom and SidingTo.
        public readonly struct Wagon
        {
            public readonly string Model;
            public readonly int Siding;
            public readonly float X, Yaw;

            public Wagon(string model, int siding, float x, float yaw = 90f)
            {
                Model = model;
                Siding = siding;
                X = x;
                Yaw = yaw;
            }

            public Vector3 Position => new Vector3(X, 0f, DepotPlan.SidingZ[Siding]);
        }

        public const float WagonLength = 10f, WagonWidth = 3f;

        // Rows of wagons with gaps that never lie in line: who walks from the south to the north has to look for the next
        // one. The third siding has the clearing in the middle (quest place d_yard). Open wagons have their low side to the
        // camera (270). Coupled ones stand 10.4 m apart.
        public static readonly Wagon[] Wagons =
        {
            new Wagon("Depot_Boxcar_A", 0, 16f), new Wagon("Depot_Hopper", 0, 26.4f), new Wagon("Depot_Boxcar_B", 0, 46f), new Wagon("Depot_Tanker", 0, 56.4f),
            new Wagon("Depot_Tanker", 1, 21f), new Wagon("Depot_Gondola", 1, 31.4f, 270f), new Wagon("Depot_Boxcar_B", 1, 41.8f), new Wagon("Depot_Boxcar_A", 1, 61f),
            new Wagon("Depot_Boxcar_B", 2, 12f), new Wagon("Depot_Flat", 2, 22.4f, 270f), new Wagon("Depot_Boxcar_A", 2, 52f), new Wagon("Depot_Hopper", 2, 62.4f),
            new Wagon("Depot_Hopper", 3, 16f), new Wagon("Depot_Boxcar_A", 3, 35.6f), new Wagon("Depot_Gondola", 3, 46f, 270f), new Wagon("Depot_Tanker", 3, 56.4f),
            new Wagon("Depot_Flat", 4, 18f, 270f), new Wagon("Depot_Boxcar_B", 4, 28.4f), new Wagon("Depot_Hopper", 4, 50f), new Wagon("Depot_Boxcar_A", 4, 60.4f),
        };

        // ----- ground -----

        public static readonly Road[] Roads =
        {
            // along the south edge to the way out
            new Road("service_road", RoadKind.Street, 6f, -98f, -71.5f, -60f, -71.5f, -20f, -74f, 20f, -74.5f, 60f, -74.5f, 80f, -77f, 98f, -78f).WithVerge(1f),
            // the town road with the tram: in from the south, over the west crossing, around the station and back over the east crossing
            new Road("station_street", RoadKind.Street, 5f, -20f, -98f, -20f, -47f, -21.2f, -41f, -24.6f, -34.6f, -28.6f, -28.6f, -30f, -23f, -30f, 34f, -28.6f, 39.4f, -24.6f, 42.4f, -20f, 43f, 20f, 43f, 28f, 39.5f,
                34f, 33f, 41f, 25f, 44f, 18f, 44f, -25.7f),
            new Road("north_street", RoadKind.Street, 5f, -1f, 43f, -1f, 98f),
            new Road("shed_lane", RoadKind.Street, 4.6f, -42f, -72.6f, -42f, -43.5f),
            // between the freight line and the yard, down the east side to the way out
            new Road("yard_road", RoadKind.Path, 4f, -27.4f, -30.6f, -18f, -28.4f, -8f, -27.2f, 44f, -27.4f, 74f, -28f, 81f, -30.4f, 84.6f, -36f, 84.6f, -70f, 82f, -77f),
            new Road("coal_lane", RoadKind.Path, 4f, -30f, 26f, -42f, 27f, -51.5f, 28f),
            // around the coaling stage and the water tower to the handcar
            new Road("tower_path", RoadKind.Path, 2.4f, -51.5f, 28f, -50.4f, 44f, -54f, 53.6f, -62f, 55.2f, -72f, 55.8f, -79f, 60f, -80f, 70f),
            // behind the Nordstern
            new Road("north_path", RoadKind.Path, 2.4f, -1f, 73.5f, -20f, 73f, -50f, 73.4f, -70f, 72.4f, -80f, 70f),
            new Road("garden_path", RoadKind.Path, 2.2f, -30f, -9f, -46f, -9.4f, -66f, -8.6f, -98f, -9f),
            new Road("signal_path", RoadKind.Path, 2.2f, -30f, -15.4f, -12f, -15.6f, 8f, -13.6f, 20f, -10.4f, 34f, -10f, 44f, -10f),
            new Road("east_path", RoadKind.Path, 3f, 44f, -11f, 62f, -11.4f, 98f, -10.4f),
        };

        public static readonly Patch[] Patches =
        {
            new Patch("forecourt", PatchKind.Asphalt, -74f, -67.2f, 27f, 15.2f),
            new Patch("goods_yard", PatchKind.Paving, -60f, -57f, 33.5f, 12.6f),
            new Patch("goods_apron", PatchKind.Paving, -66f, -32f, 33f, 10f),
            new Patch("yard", PatchKind.Field, -17.2f, -67.6f, 99.2f, 34.4f),
            new Patch("coal_yard", PatchKind.Field, -85f, 15f, 42f, 39f),
            new Patch("gardens", PatchKind.Garden, -80f, -17f, 42f, 15f),
            new Patch("gangers_yard", PatchKind.Field, 48f, -17.4f, 34f, 15f),
            new Patch("platform_side", PatchKind.Paving, -27f, 12.8f, 67f, 7.2f),
            new Patch("station_place", PatchKind.Paving, -21f, 36f, 43f, 4.5f),
            new Patch("square", PatchKind.Paving, 1.8f, 45.8f, 26.6f, 25.7f),
            new Patch("pub_yard", PatchKind.Paving, -26f, 45.8f, 22f, 11.2f),
        };

        // The ground has two layers of yards: gravel, and the asphalt of the forecourt, below; paving and beds above. Two that
        // overlap have to be on different ones, or they flicker (DepotCheck).
        public static bool LowPatch(Patch patch) => patch.Kind == PatchKind.Field || patch.Kind == PatchKind.Asphalt;

        // Fences, walls and hedges in straight lines; the gaps are the gates. A length that is no multiple of the piece
        // (2 m) leaves gaps, or lets the pieces run into each other.
        public static readonly WallLine[] Walls =
        {
            // the forecourt: brick towards the fields, open to the road
            W("Wall_Stone", -74.4f, -51.6f, -62.4f, -51.6f), W("Wall_Stone", -74.8f, -66f, -74.8f, -54f),
            // the wire around the yard: the gaps are where people cut it
            W("Fence_Wire", -16f, -69.4f, -2f, -69.4f), W("Fence_Wire", 2f, -69.4f, 14f, -69.4f), W("Fence_Wire", 20f, -69.4f, 44f, -69.4f), W("Fence_Wire", 50f, -69.4f, 66f, -69.4f), W("Fence_Wire", 72f, -69.4f, 80f, -69.4f),
            // the gardens of the railwaymen, one hedge or fence each
            W("Fence_Wood", -79.4f, -1.8f, -61.4f, -1.8f), W("Fence_Wood", -57.4f, -1.8f, -39.4f, -1.8f), W("Fence_Wood", -66f, -17f, -66f, -11f), W("Fence_Wood", -52f, -15.8f, -52f, -11.8f),
            W("Hedge", -66f, -7f, -66f, -3f), W("Hedge", -52f, -7f, -52f, -3f), W("Hedge", -38.6f, -16.8f, -38.6f, -10.8f),
            // the keeper's front garden
            W("Fence_Wood", -26f, -14.4f, -26f, -10.4f), W("Fence_Wood", -26f, -6.6f, -26f, -2.6f), W("Fence_Wood", -26f, -2.2f, -14f, -2.2f),
            // hedges of the town
            W("Hedge", -26.4f, 47f, -26.4f, 55f), W("Hedge", 30.8f, 45f, 30.8f, 51f), W("Wall_Stone", -34f, 53f, -44f, 53f),
            // the coal yard towards the town
            W("Wall_Stone", -43.6f, 30.4f, -43.6f, 40.4f),
            // between the platform and the hall, from column to column: too narrow to walk, and whoever fell in never got out
            W("Hedge", -14f, 19.66f, -10f, 19.66f), W("Hedge", -8f, 19.66f, -4f, 19.66f), W("Hedge", 4f, 19.66f, 8f, 19.66f), W("Hedge", 10f, 19.66f, 14f, 19.66f),
        };

        // ----- people and loot -----

        public const string TrainExit = "the_415";

        public static readonly Exit[] Exits =
        {
            new Exit("service_road", "Service Road", 78f, -78f, ExitRule.Always, 0f, 30f, 80f),
            // only while the train stands there: its two coaches have all their doors on the eastern half of the platform
            new Exit(TrainExit, "The 4:15", 20f, 15f, ExitRule.Train, ExitRules.TrainFirst, 20f, 80f),
            // somebody pumps it here when he hears you call, and so does everybody else
            new Exit("handcar", "Handcar", -80f, 70f, ExitRule.CallIn, 0f, 30f, 80f),
        };

        public static readonly Place[] QuestPlaces =
        {
            new Place("d_goods_shed", -42f, -38f, 6f), new Place("d_yard", 37f, -50f, 8f), new Place("d_hump_tower", 74f, -40f, 4f), new Place("d_signal_box", 22f, -8f, 4f),
            new Place("d_board", 0f, 28f, 5f), new Place("d_platform", -20f, 16f, 4f), new Place("d_coal_yard", -64f, 28f, 7f), new Place("d_water_tower", -74f, 44f, 4f),
            new Place("d_dining_car", -34f, 66f, 4f), new Place("d_sleeper", -18f, 66f, 4f), new Place("d_square", 4f, 60f, 6f), new Place("d_roundhouse", 52f, 46f, 10f),
        };

        public static readonly Squad[] Squads =
        {
            // the night shift that never got a letter through
            new Squad("mail_camp", DepotZone.Forecourt, -56f, -58.6f, false, M(EnemyRoster.Scavenger, 2), M(EnemyRoster.Raider)).Camp(),
            // who walks out along the road has to get past them
            new Squad("road_block", DepotZone.Forecourt, 55f, -73f, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Raider)),
            new Squad("shed", DepotZone.GoodsShed, -41f, -36.6f, false, M(EnemyRoster.Shotgunner), M(EnemyRoster.Raider), M(EnemyRoster.Scavenger)),
            // over the dock, down to the crossing and back
            new Squad("dock", DepotZone.GoodsShed, -50f, -25f, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Scavenger)).Patrol(-50f, -25f, -39f, -25f, -32.6f, -25.6f, -30f, -13f, -32.6f, -25.6f, -48f, -30f, -65.4f, -26f, -60f, -25f),
            // through the lanes between the wagons, from gap to gap
            new Squad("yard_hunters", DepotZone.MarshallingYard, 28f, -53.5f, false, M(EnemyRoster.Stormer), M(EnemyRoster.Scavenger, 2)).Patrol(28f, -53.5f, 12f, -53.5f, 40f, -60.5f, 24f, -60.5f, 60f, -46.5f, 40f, -39.5f, 32f, -31f, 14f, -39.5f, 24f, -46.5f),
            new Squad("yard_clearing", DepotZone.MarshallingYard, 40f, -46.5f, false, M(EnemyRoster.Shotgunner), M(EnemyRoster.Raider), M(EnemyRoster.Bomber)).Camp(),
            new Squad("hump_tower", DepotZone.MarshallingYard, 73f, -38f, false, M(EnemyRoster.Marksman), M(EnemyRoster.Raider)),
            // they wait for a train like everybody before them
            new Squad("hall", DepotZone.Station, 1f, 27f, false, M(EnemyRoster.Stormer), M(EnemyRoster.Raider), M(EnemyRoster.Rifleman)),
            new Squad("platform", DepotZone.Station, 28f, 15.4f, false, M(EnemyRoster.Raider), M(EnemyRoster.Marksman)).Patrol(28f, 15.4f, 33f, 15.4f, 40.6f, 16f, 33f, 15.4f, 8f, 15.4f),
            new Squad("signal_box", DepotZone.Station, 20f, -6.4f, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Scavenger)),
            new Squad("coalers", DepotZone.CoalYard, -62f, 27f, false, M(EnemyRoster.Shotgunner), M(EnemyRoster.Scavenger, 2)).Camp(),
            // around the stage and the tower
            new Squad("tower_watch", DepotZone.CoalYard, -75f, 42f, false, M(EnemyRoster.Bomber), M(EnemyRoster.Raider)).Patrol(-75f, 42f, -76f, 55f, -62f, 55.2f, -51f, 46f, -51.2f, 31f, -66f, 32f),
            // first class only
            new Squad("conductors", DepotZone.Nordstern, -31f, 60.6f, false, M(EnemyRoster.Raider), M(EnemyRoster.Shotgunner), M(EnemyRoster.Marksman)).Patrol(-31f, 60.6f, -50f, 60.6f, -58f, 60.4f, -50f, 60.6f, -12f, 60.6f),
            new Squad("stokers", DepotZone.Nordstern, -57f, 71.6f, false, M(EnemyRoster.Stormer), M(EnemyRoster.Scavenger)),
            new Squad("square", DepotZone.TownSquare, 11.4f, 56.4f, false, M(EnemyRoster.Raider), M(EnemyRoster.Rifleman), M(EnemyRoster.Scavenger)).Camp(),
            new Squad("tram_road", DepotZone.TownSquare, 8f, 43f, false, M(EnemyRoster.Shotgunner), M(EnemyRoster.Raider)).Patrol(8f, 43f, 26f, 40.6f, 8f, 43f, -18f, 43f, -30f, 33f, -30f, 20f, -30f, 33f, -18f, 43f),
            // the last ones who look after the engines; nobody stands in the circle itself
            new Squad("engine_crew", DepotZone.Roundhouse, 45f, 21f, false, M(EnemyRoster.Tank), M(EnemyRoster.Raider)),
            new Squad("switchman", DepotZone.Roundhouse, 52f, 46f, true, M(EnemyRoster.Switchman)),

            // only in some raids (Variants)
            new Squad("camp_gardens", DepotZone.CoalYard, -46f, -6.4f, false, M(EnemyRoster.Raider), M(EnemyRoster.Scavenger)).Camp().Optional("camp_gardens"),
            new Squad("camp_gangers", DepotZone.Station, 67f, -12.4f, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Scavenger)).Camp().Optional("camp_gangers"),
        };

        // What only some raids have (RaidVariety): two camps, two barricades, a robbed mail convoy, a wedding party that
        // waited at the Nordstern, one stash along the south and one at the far edges.
        public static readonly MapVariant[] Variants =
        {
            new MapVariant("camp_gardens", 0.5f), new MapVariant("camp_gangers", 0.5f), new MapVariant("block_west", 0.45f), new MapVariant("block_east", 0.45f),
            new MapVariant("convoy", 0.45f), new MapVariant("wedding", 0.35f),
            new MapVariant("stash_hedge", 1f, "stash_south"), new MapVariant("stash_sleepers", 1f, "stash_south"),
            new MapVariant("stash_birches", 1f, "stash_north"), new MapVariant("stash_coal", 1f, "stash_north"),
        };

        public static readonly ContainerSpot[] Containers =
        {
            // forecourt: between the mail cars, behind the gatehouse, along the delivery road
            C("Suitcase", DepotZone.Forecourt, -70.4f, -53.6f), C("DuffelBag", DepotZone.Forecourt, -61.4f, -57.6f), C("Toolbox", DepotZone.Forecourt, -51f, -62.8f), C("Footlocker", DepotZone.Forecourt, -49.6f, -54.4f),
            C("ScrapPile", DepotZone.Forecourt, -37.6f, -66.4f), C("DuffelBag", DepotZone.Forecourt, 9f, -79.8f), C("AmmoCan", DepotZone.Forecourt, 59.4f, -70.8f), C("Footlocker", DepotZone.Forecourt, 38f, -79.8f),
            C("MedicalBox", DepotZone.Forecourt, -28.5f, -78.8f),

            // goods shed: three on the pallets around the middle, the best at the back wall; dock, yard and the keeper's house
            C("SupplyCrate", DepotZone.GoodsShed, -45.8f, -34f), C("Toolbox", DepotZone.GoodsShed, -38f, -41.6f), C("SupplyCrate", DepotZone.GoodsShed, -46.6f, -41.4f), C("WeaponCase", DepotZone.GoodsShed, -31f, -35f, 270f),
            C("SupplyCrate", DepotZone.GoodsShed, -58.6f, -26.8f), C("DuffelBag", DepotZone.GoodsShed, -40.6f, -22.9f), C("SupplyCrate", DepotZone.GoodsShed, -76.6f, -44.4f, 38f), C("AmmoCan", DepotZone.GoodsShed, -57.6f, -46.6f), C("ScrapPile", DepotZone.GoodsShed, -29f, -54.8f),
            C("Suitcase", DepotZone.GoodsShed, -19.06f, -10.76f, 270f), C("MedicalBox", DepotZone.GoodsShed, -16.26f, -9.29f, 270f), C("Footlocker", DepotZone.GoodsShed, -11.4f, -5.4f), C("Footlocker", DepotZone.GoodsShed, -14.6f, -41.6f),

            // the yard: in the lanes between the wagons, at the buffers, under the tower
            C("SupplyCrate", DepotZone.MarshallingYard, 15f, -47.2f), C("AmmoCan", DepotZone.MarshallingYard, -9f, -55.6f), C("Toolbox", DepotZone.MarshallingYard, 24f, -38.8f), C("DuffelBag", DepotZone.MarshallingYard, 47f, -38.8f),
            C("WeaponCase", DepotZone.MarshallingYard, 33f, -47.2f), C("MedicalBox", DepotZone.MarshallingYard, 45f, -47.2f), C("SupplyCrate", DepotZone.MarshallingYard, 55f, -52.8f), C("ScrapPile", DepotZone.MarshallingYard, 66.4f, -53.5f),
            C("AmmoCan", DepotZone.MarshallingYard, 10.6f, -61.2f), C("Suitcase", DepotZone.MarshallingYard, 28f, -61.2f), C("Toolbox", DepotZone.MarshallingYard, 50f, -59.8f), C("SupplyCrate", DepotZone.MarshallingYard, 64f, -45.8f),
            C("SupplyCrate", DepotZone.MarshallingYard, 81.6f, -45.6f, 180f), C("Toolbox", DepotZone.MarshallingYard, 77.4f, -33.2f), C("Footlocker", DepotZone.MarshallingYard, 34.6f, -67f), C("DuffelBag", DepotZone.MarshallingYard, 5.4f, -39.5f),

            // the station: ticket counters, waiting room, left luggage on the platform, the signal box
            C("WeaponCase", DepotZone.Station, 12.8f, 34.25f, 180f), C("Suitcase", DepotZone.Station, -13.8f, 22.4f), C("Suitcase", DepotZone.Station, -3.6f, 33f), C("MedicalBox", DepotZone.Station, 8f, 22f),
            C("DuffelBag", DepotZone.Station, -9.1f, 17.9f), C("Suitcase", DepotZone.Station, -20f, 18f), C("Suitcase", DepotZone.Station, 13f, 17.9f), C("SupplyCrate", DepotZone.Station, 34.4f, 17.8f), C("Toolbox", DepotZone.Station, 32.4f, -3f),
            C("AmmoCan", DepotZone.Station, 22.6f, -3.4f), C("Footlocker", DepotZone.Station, 6.4f, -9.4f), C("Toolbox", DepotZone.Station, 72f, -8.4f), C("ScrapPile", DepotZone.Station, 57f, -7.8f),

            // coal yard and gardens
            C("SupplyCrate", DepotZone.CoalYard, -53.4f, 32.4f), C("Toolbox", DepotZone.CoalYard, -71.4f, 37f), C("AmmoCan", DepotZone.CoalYard, -81f, 26f), C("ScrapPile", DepotZone.CoalYard, -47.4f, 24.2f),
            C("MedicalBox", DepotZone.CoalYard, -65f, 52.8f), C("DuffelBag", DepotZone.CoalYard, -74.4f, 51.8f), C("Footlocker", DepotZone.CoalYard, -83f, 45.6f), C("Footlocker", DepotZone.CoalYard, -63.6f, -14.4f), C("Suitcase", DepotZone.CoalYard, -45.4f, -11.8f),

            // the Nordstern: every carriage has something, the sleeper the best
            C("Toolbox", DepotZone.Nordstern, -57.4f, 66.9f, 180f), C("Suitcase", DepotZone.Nordstern, -53.05f, 67.3f, 90f), C("MedicalBox", DepotZone.Nordstern, -41f, 64.7f), C("SupplyCrate", DepotZone.Nordstern, -36.65f, 64.7f),
            C("Suitcase", DepotZone.Nordstern, -46.6f, 67.5f, 180f), C("WeaponCase", DepotZone.Nordstern, -11.4f, 67.05f, 90f), C("DuffelBag", DepotZone.Nordstern, -18.5f, 67.1f, 180f),
            C("Suitcase", DepotZone.Nordstern, -20f, 58.4f), C("DuffelBag", DepotZone.Nordstern, -38f, 58.4f), C("Footlocker", DepotZone.Nordstern, -64f, 70.4f), C("AmmoCan", DepotZone.Nordstern, -26f, 76.4f),

            // the square and its houses
            C("SupplyCrate", DepotZone.TownSquare, -21.14f, 52.51f, 90f), C("MedicalBox", DepotZone.TownSquare, -15.69f, 54.14f, 90f), C("SupplyCrate", DepotZone.TownSquare, 28.26f, 51.26f, 0f), C("Suitcase", DepotZone.TownSquare, 23.5f, 51.26f, 0f),
            C("Toolbox", DepotZone.TownSquare, -42.09f, 49.64f, 180f), C("Suitcase", DepotZone.TownSquare, -35.36f, 48.96f, 270f), C("DuffelBag", DepotZone.TownSquare, 5f, 69.8f), C("WeaponCase", DepotZone.TownSquare, 23.4f, 69.2f, 200f),
            C("AmmoCan", DepotZone.TownSquare, 15.8f, 53.6f), C("Footlocker", DepotZone.TownSquare, -8.6f, 47.4f), C("ScrapPile", DepotZone.TownSquare, 27.6f, 44.8f),

            // the roundhouse: at the edge of the circle, where he can see you take it
            C("WeaponCase", DepotZone.Roundhouse, 34f, 48f, 90f), C("WeaponCase", DepotZone.Roundhouse, 54f, 28.2f), C("SupplyCrate", DepotZone.Roundhouse, 37.4f, 55f, 110f), C("MedicalBox", DepotZone.Roundhouse, 61.7f, 30.5f, 330f),
            C("DuffelBag", DepotZone.Roundhouse, 46.6f, 30.5f, 40f),

            // only in some raids (Variants)
            C("SupplyCrate", DepotZone.CoalYard, -43.6f, -3.4f, 0f, "camp_gardens"), C("AmmoCan", DepotZone.Station, 70.6f, -15.4f, 0f, "camp_gangers"),
            C("AmmoCan", DepotZone.GoodsShed, -34.4f, -5f, 0f, "block_west"), C("AmmoCan", DepotZone.Station, 48.6f, -7.6f, 0f, "block_east"),
            C("SupplyCrate", DepotZone.Forecourt, -11.6f, -71f, 0f, "convoy"), C("Suitcase", DepotZone.Forecourt, -3.2f, -70.95f, 0f, "convoy"), C("MedicalBox", DepotZone.Nordstern, -34.4f, 62.4f, 0f, "wedding"),
            C("WeaponCase", DepotZone.Forecourt, -82f, -56f, 90f, "stash_hedge"), C("WeaponCase", DepotZone.MarshallingYard, 79.8f, -66.9f, 0f, "stash_sleepers"),
            C("WeaponCase", DepotZone.Nordstern, -57.4f, 81.4f, 0f, "stash_birches"), C("WeaponCase", DepotZone.CoalYard, -84f, 35.6f, 90f, "stash_coal"),
        };

        // The story spots; DepotDressing adds the rest.
        public static readonly Prop[] Props =
        {
            // 1 the forecourt: the mail was loaded and never left
            P("Depot_MailCar", -71f, -58.4f), P("Depot_MailCar", -67.8f, -58.4f), P("Depot_MailCar", -64.4f, -61f, 12f), P("Depot_MailCar", -49.4f, -58.4f, 90f), P("Depot_MailBag", -69.2f, -55f, 20f), P("Depot_MailBag", -66.4f, -54.8f, 130f), P("Depot_MailBag", -65f, -57f, 70f),
            P("Campfire", -57.8f, -56.2f, 20f), P("Tent_Small", -61.6f, -54.4f, 30f), P("Depot_Phone", -51.2f, -65.4f, 180f), P("Billboard_Torn", -80f, -63.4f, 215f), P("Bicycle", -58.6f, -62.6f, 90f),
            // 2 the block before the way out
            P("Roadblock", 50f, -76.6f, 85f), P("Roadblock", 50.4f, -72.4f, 95f), P("Sandbags", 53.6f, -78.4f, 80f), P("Sandbags", 57f, -71.4f), P("FireBarrel", 57.6f, -78.6f), P("Wreck_Van", 66.4f, -80.4f, 80f), P("Wreck_Kombi", 14.6f, -79.6f, 100f),

            // 3 the goods shed: cranes at the dock, everything still on its pallets
            P("Depot_SteamCrane", -69f, -36.6f, 60f), P("Crates_Stack", -48.6f, -36.6f), P("Crates_Stack", -48.6f, -41.3f, 180f), P("Depot_LuggageCart", -36.6f, -34f, 90f), P("Barrels_Group", -35.1f, -41.6f), P("Depot_MailBag", -43.8f, -42f),
            P("Crates_Stack", -54f, -26.8f, 90f), P("Barrels_Group", -46.4f, -23.2f, 90f), P("Crates_Stack", -44f, -26.8f), P("Depot_LuggageCart", -53f, -22.8f, 90f), P("Depot_MailCar", -36.6f, -49.4f, 180f), P("Depot_MailCar", -48.8f, -49.6f, 172f),
            P("Crates_Stack", -56.4f, -49.8f), P("Crates_Stack", -57.6f, -52.6f, 90f), P("Barrels_Group", -53f, -54.6f), P("Depot_LuggageCart", -32.6f, -47f), P("Dumpster", -29.4f, -48.6f, 90f),
            // 4 the keeper of the crossing: the lamp still burns, the coffee is cold
            P("Depot_Bench", -24.8f, -12.4f, 270f), P("Clothesline_Colorful", -19f, -3.2f), P("VegBed", -11.8f, -10f, 90f), P("VegBed", -9.6f, -10f, 90f), P("Bicycle", -24.8f, -4.4f),

            // between the lines: somebody made a home of an old wagon, and a tanker that jumped the rails long ago
            P("Depot_Boxcar_B", 3f, -6.6f, 84f), P("Clothesline_Colorful", 5f, -3.4f, 4f), P("VegBed", -5f, -7f, 90f), P("VegBed", -5f, -4.2f, 90f), P("Couch_Outdoor", 0f, -9.8f, 180f), P("FireBarrel", 3f, -10f), P("Tree_Leaf", 11.6f, -5.6f), P("Depot_St_TimetablePillar", 38f, -13.4f),
            P("Depot_Tanker", -78f, -38f, 38f), P("Depot_SleeperPile", -73f, -43f, 20f), P("Depot_WheelSets", -82f, -31.6f, 60f), P("Barrels_Group", -71.6f, -33.2f, 30f),

            // 5 the yard: a fire in the clearing, wheels and rails around the sidings
            P("Campfire", 37f, -46.5f), P("FireBarrel", 41.6f, -53.6f), P("Tarp_Shelter", -14.6f, -60f, 90f), P("Depot_WheelSets", 57f, -31.4f, 90f), P("Depot_SleeperPile", 39.6f, -32.2f), P("Depot_RailStack", 16f, -33.1f), P("Depot_WheelSets", 70.6f, -60.6f, 90f),
            P("Barrels_Group", 74.6f, -58.4f, 90f), P("Depot_SleeperPile", 75f, -61f), P("Depot_SleeperPile", -9f, -60.6f), P("Depot_WheelSets", -11f, -44.6f, 110f), P("Depot_RailStack", -4.6f, -66f, 4f), P("Wreck_Burned", -13f, -66f, 70f), P("Depot_CoalHeap_B", -14f, -36.6f),
            P("Depot_SleeperPile", 46f, -31.6f), P("Barrels_Group", 26f, -33f),

            // 6 the gardens behind the line: somebody weeded here until the last train
            P("Shed", -75.6f, -4.4f, 180f), P("VegBed", -70.6f, -3.8f), P("VegBed", -70.6f, -5.8f), P("Greenhouse_Broken", -60f, -4.8f, 180f), P("VegBed", -55f, -3.6f), P("VegBed", -55f, -5.6f), P("ChickenCoop", -48.4f, -14.4f), P("Shed", -56.4f, -14.4f),
            P("VegBed", -61f, -14.4f, 90f), P("Scarecrow_B", -73.4f, -14.4f, 200f), P("VegBed", -70f, -12.6f), P("VegBed", -70f, -14.8f), P("Couch_Outdoor", -76.8f, -13f, 90f), P("Picnic_Set", -41.8f, -13.8f), P("Tree_Leaf", -79.6f, -5f), P("Tree_Leaf", -49f, -4f),

            // 7 the gangers' yard: rails and sleepers for a line nobody will lay
            P("Depot_SteamCrane", 71.4f, -4.6f, 270f), P("Depot_RailStack", 53f, -15.6f), P("Depot_RailStack", 61f, -15.6f, 3f), P("Depot_SleeperPile", 65f, -8.2f), P("Depot_SleeperPile", 78f, -14f), P("Depot_WheelSets", 52f, -7.4f, 90f), P("Shed", 80.4f, -5.4f, 270f), P("Barrels_Group", 74f, -14.4f, 90f),
            P("Depot_Handcar", 63f, -4.6f, 90f),

            // 8 the hall: the great board, benches full of luggage, a queue that never moved
            P("Depot_Board", -7.4f, 34.3f, 180f), P("Depot_WaitingRow", -7.2f, 26.4f), P("Depot_WaitingRow", 7.4f, 29.8f, 180f), P("Depot_Statue", -13.4f, 28f, 90f), P("Depot_St_LuggageCat", -7.6f, 29.8f, 20f), P("Depot_Luggage_B", 7.4f, 26.4f, 200f),
            P("Depot_St_Piano", -13.4f, 33.2f, 120f), P("Depot_St_LostChildren", -9f, 21.9f), P("Depot_TicketDesk", 14.3f, 27f, 270f), P("Depot_St_Queue", 11.9f, 27f, 90f), P("Depot_St_ShoeShine", 12.6f, 22f), P("Depot_Mannequin", 4.6f, 24f, 180f),
            // 9 the platform: whoever waited here left everything behind
            P("Depot_St_NameBoard", -15.8f, 18.5f, 180f), P("Depot_Bench", 9.4f, 18f, 180f), P("Depot_St_NameBoard", 26f, 18.5f, 180f), P("Depot_Luggage_A", -11.7f, 17.9f), P("Depot_Luggage_C", 16.4f, 17.8f, 60f), P("Depot_LuggageCart", 30.5f, 17.8f, 90f), P("Depot_Luggage_B", -22.6f, 17.9f, 10f), P("Depot_Kiosk_B", 21.4f, 17.6f, 180f),
            P("Toys_Pile", -7.4f, 14.6f, 30f),

            // 10 the coal yard: the stage, heaps on both sides of its track, cranes that stopped in mid-swing
            P("Depot_Hopper", -73f, 21f, 90f), P("Depot_Hopper", -58f, 21f, 90f), P("Depot_CoalHeap_A", -78.4f, 31f, 20f), P("Depot_CoalHeap_B", -79.4f, 38f, 100f), P("Depot_CoalHeap_A", -47.4f, 36.4f, 100f), P("Depot_CoalHeap_B", -57f, 48.6f, 60f), P("Depot_SteamCrane", -74f, 26.4f, 100f),
            P("Depot_CoalHeap_B", -47f, 17.4f), P("Depot_CoalHeap_A", -80.4f, 51f), P("Campfire", -60f, 31.4f), P("FireBarrel", -56f, 25.4f), P("Barrels_Group", -53.4f, 39f), P("Crates_Stack", -62f, 45.4f),

            // 11 the Nordstern: lamps, flowers and trunks for guests who had paid for the whole way
            P("Depot_Lamp", -51f, 58.2f), P("Depot_Lamp", -41f, 58.2f), P("Depot_Lamp", -23f, 58.2f), P("Depot_Lamp", -11f, 58.2f), P("Depot_Planter", -46f, 62f), P("Depot_Planter", -30f, 62f), P("Depot_Planter", -14f, 62f), P("Depot_Planter", -54f, 62f),
            P("Depot_LuggageCart", -34.4f, 58.6f, 90f), P("Depot_Luggage_B", -44.4f, 58.4f, 20f), P("Depot_Luggage_A", -26f, 58.4f), P("Depot_Bench", -15f, 58.4f), P("Depot_Handcar", -75.6f, 66f, 90f),

            // 12 the square: the clock, kiosks, the tram that was too late as well
            P("Depot_ClockPillar", 13f, 62f), P("Depot_Tram", -1f, 55f), P("Depot_Kiosk_A", 8.6f, 51f, 180f), P("Depot_Kiosk_B", 19.4f, 49.4f, 180f), P("Depot_Statue", 20.4f, 62.6f, 200f), P("Depot_Bench", 9.4f, 65.4f, 180f), P("Depot_Bench", 16.4f, 66f, 180f),
            P("Depot_Planter", 5f, 66.4f), P("Depot_Planter", 20.4f, 67f), P("Depot_Planter", 5f, 48f), P("Depot_Planter", 24.4f, 47.6f), P("Campfire", 13.6f, 58f, 30f), P("Sandbags", 10f, 47.2f), P("Sandbags", 14f, 47.2f), P("Depot_Phone", 19.6f, 57.4f, 270f), P("Depot_St_NameBoard", -6.6f, 55f, 90f), P("Depot_Bench", -8.4f, 55f, 90f), P("Car_Kombi", 14f, 38.6f, 90f),
            P("Car_Small", -12f, 38.6f, 90f), P("Depot_Luggage_C", 9.6f, 69.6f), P("Depot_St_TimetablePillar", -5f, 38.4f), P("Depot_St_CafeTable", 5.6f, 53f, 30f), P("Depot_St_CafeTable", 9f, 54.4f, 200f), P("Depot_St_CafeTable", -24f, 49.4f, 80f), P("Depot_St_CafeTable", -39.6f, 62.2f, 10f), P("BeerTable", -21.4f, 46.8f), P("BeerTable_Tipped", -8.8f, 50.4f, 20f), P("Depot_MailCar", -36.6f, 39.4f, 90f), P("Depot_MailBag", -33.4f, 42f, 40f),

            // 13 the roundhouse: pieces of engines are the only cover, between the ways the wagons take
            P("Depot_WheelSets", 53.6f, 30.6f, 96f), P("Depot_SleeperPile", 41.2f, 35.1f, 45f), P("Depot_SleeperPile", 37.4f, 40.9f, 70f), P("Depot_WheelSets", 36.5f, 47.7f, 6f), P("Depot_CoalHeap_B", 59.8f, 33.6f, 60f),

            // only in some raids (Variants)
            P("Campfire", -47.4f, -4f, 0f, "camp_gardens"), P("Tarp_Shelter", -41.4f, -5.6f, 200f, "camp_gardens"), P("Campfire", 65.4f, -14f, 0f, "camp_gangers"), P("Tent_Small", 69.4f, -13f, 80f, "camp_gangers"),
            P("Roadblock", -30.6f, -5.6f, 0f, "block_west"), P("Sandbags", -26.8f, -8.6f, 90f, "block_west"), P("Roadblock", 43.4f, -7.4f, 0f, "block_east"), P("Sandbags", 40f, -7.6f, 0f, "block_east"),
            P("Wreck_Van", -8f, -73f, 80f, "convoy"), P("Depot_MailCar", 0.6f, -73.6f, 100f, "convoy"), P("Depot_MailBag", -5.6f, -70f, 0f, "convoy"), P("Trash_Burnt", -13.4f, -70.6f, 0f, "convoy"),
            P("BeerTable", -36.6f, 61.8f, 0f, "wedding"), P("Depot_Mannequin", -41.4f, 62f, 180f, "wedding"), P("Depot_Mannequin", -42.4f, 62f, 180f, "wedding"),
            P("Trash_Burnt", -80.6f, -54.2f, 0f, "stash_hedge"), P("Tarp_Shelter", 76.6f, -67.4f, 90f, "stash_sleepers"), P("Tarp_Shelter", -61f, 80.6f, 100f, "stash_birches"), P("Mattress", -82.2f, 37.2f, 90f, "stash_coal"),
        };

        // What belongs to the lines and is used by the trains (names are the contract): barriers and bells at the
        // crossings, signals, signal bridges, the glass roof over the platform, levers at the points.
        public static readonly Prop[] LineProps = MakeLineProps();

        static Prop[] MakeLineProps()
        {
            var list = new List<Prop>();
            foreach (float x in new[] { DepotPlan.CrossingWest, DepotPlan.CrossingEast })
            {
                // the arm of a barrier reaches to its +x over the road, its post stands beside it
                foreach (var (z, yaw) in new[] { (-23.4f, 180f), (-16.6f, 0f), (0.6f, 180f), (14.4f, 0f) })
                    list.Add(P("Depot_Barrier", x + (yaw > 0f ? 0.9f : -0.9f), z, yaw));
                list.Add(P("Depot_Bell", x + 3.7f, -1.4f, 180f));
                list.Add(P("Depot_Bell", x - 3.7f, -13.6f, 180f));
            }
            // signals: beside the freight line and between main and platform line
            foreach (var (x, z, yaw) in new[]
                     {
                         (-68f, -17f, 270f), (-23.4f, -23.4f, 90f), (38.6f, -17f, 270f), (72f, -23f, 90f),
                         (-54f, 7.5f, 270f), (56f, 7.5f, 270f), (-22f, 0.8f, 90f), (14f, 0.8f, 90f), (-66f, 0.8f, 90f),
                     })
                list.Add(P("Depot_Signal", x, z, yaw));
            list.Add(P("Depot_Gantry", -40f, 7.5f, 90f));
            list.Add(P("Depot_Gantry", 81f, 7.5f, 90f));
            foreach (float x in new[] { -24f, 0f, 24f })
                list.Add(P("Depot_TrainShed", x, 12.9f));
            // a lever at every set of points
            foreach (var (x, z) in new[] { (-20f, -17.6f), (-7.4f, -25.6f), (84f, -47.6f), (81.2f, -53.6f), (-37f, 13.6f), (76f, 13.4f), (49f, 1.6f) })
                list.Add(P("Depot_Switch", x, z));
            return list.ToArray();
        }

        // where reinforcements walk in from (RaidEscalation): road ends and edges, away from the first start
        public static readonly Vector2[] ReinforcementSpots =
        {
            new Vector2(-3f, 85f), new Vector2(85f, -10.6f), new Vector2(-20f, -85f), new Vector2(-85f, 58f), new Vector2(84.6f, -58f), new Vector2(-85f, -9f)
        };

        // Containers of a zone with tier 1 or 2 get extra items from Loot_Tier<n>.
        public static int LootTier(DepotZone zone)
        {
            switch (zone)
            {
                case DepotZone.Forecourt: return 0;
                case DepotZone.Nordstern:
                case DepotZone.Station:
                case DepotZone.Roundhouse: return 2;
                default: return 1;
            }
        }

        // How hard a zone is for veterans and champions (SquadTiers).
        public static float Difficulty(DepotZone zone)
        {
            switch (zone)
            {
                case DepotZone.Forecourt: return 0.15f;
                case DepotZone.GoodsShed: return 0.3f;
                case DepotZone.CoalYard: return 0.4f;
                case DepotZone.TownSquare: return 0.45f;
                case DepotZone.MarshallingYard:
                case DepotZone.Station: return 0.5f;
                case DepotZone.Nordstern: return 0.6f;
                default: return 0.75f;
            }
        }

        // the squad of a SquadBrain in the scene ("Squad <id>")
        public static Squad FindSquad(string brainName)
        {
            foreach (Squad squad in Squads)
                if (brainName == "Squad " + squad.Id)
                    return squad;
            return null;
        }

        public static IEnumerable<Vector3> BossHomes()
        {
            foreach (Squad squad in Squads)
                if (squad.Boss)
                    yield return squad.Position;
        }

        // How far to the middle of the nearest rails; those in the street do not count, one may stand on them.
        public static float ToTrack(Vector2 p)
        {
            float best = float.MaxValue;
            foreach (Track track in Tracks)
                if (!track.Tram)
                    best = Mathf.Min(best, track.DistanceTo(p));
            return best;
        }

        // True inside one of the stalls of the roundhouse, grown by margin.
        public static bool InStalls(Vector2 p, float margin)
        {
            Vector2 d = p - new Vector2(DepotPlan.Turntable.x, DepotPlan.Turntable.z);
            for (int i = 0; i < DepotPlan.Stalls; i++)
            {
                Vector2 local = Turn(d, -DepotPlan.StallAngle(i));
                float deep = local.y - DepotPlan.ArenaRadius;
                if (deep > -margin && deep < DepotPlan.StallDepth + margin && Mathf.Abs(local.x) < DepotKit.StallHalfWidth(deep) + margin)
                    return true;
            }
            return false;
        }

        // Things on wheels stand on the rails, if there are any under them.
        public static float RailUnder(string piece, float x, float z)
        {
            switch (piece)
            {
                case "Depot_Hopper":
                case "Depot_SteamCrane":
                case "Depot_Handcar": return ToTrack(new Vector2(x, z)) < 0.6f ? DepotPlan.RailTop : 0f;
                default: return 0f;
            }
        }

        // True inside something nobody can enter.
        public static bool IsSolid(Vector3 p)
        {
            foreach (Structure s in Structures)
                if (!s.Enterable && s.Inside(p, 0f))
                    return true;
            return InStalls(new Vector2(p.x, p.z), 0f);
        }
    }

    // The pieces only Tungelheim Depot has (tools/blender/depot, one FBX each in Folder) with the sizes of the contract.
    // Everything else comes from the Harvest, Valeria and Suburbs kits; Info answers for all four.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DepotKit
    {
        public const string Folder = "Assets/_Project/Art/Models/Depot";

        public static readonly Dictionary<string, SuburbsKit.Piece> Props = Pieces();

        static Dictionary<string, SuburbsKit.Piece> Pieces()
        {
            var props = new Dictionary<string, SuburbsKit.Piece>();
            void Add(string name, float width, float depth, float height, bool solid = true) => props[name] = new SuburbsKit.Piece(name, width, depth, height, solid);

            // as they were measured
            foreach (KeyValuePair<string, DepotMeasures.Model> m in DepotMeasures.Models)
                Add(m.Key, m.Value.Size.x, m.Value.Size.z, m.Value.Size.y, m.Value.Boxes.Length > 0 && m.Key != "Depot_Platform");
            return props;
        }

        // half the width of a stall, deep meters behind its gate: the neighbour starts exactly there
        public static float StallHalfWidth(float deep) => (DepotPlan.ArenaRadius + deep) * Mathf.Tan(90f / (DepotPlan.Stalls - 1) * Mathf.Deg2Rad);

        // What of a piece stands on the ground (x, z, width, depth, before its turn): the legs of a bridge, the post of a
        // barrier, the walls and columns of a hall. Empty: walked over or through.
        public static Rect[] Footprint(string piece)
        {
            if (DepotMeasures.Models.TryGetValue(piece, out DepotMeasures.Model model))
                return piece == "Depot_Platform" ? new Rect[0] : model.Boxes;
            Vector3 size = Info(piece).Size;
            return Has(piece) ? new[] { new Rect(-size.x * 0.5f, -size.z * 0.5f, size.x, size.z) } : HarvestKit.Footprint(piece);
        }

        public static bool Has(string piece) => Props.ContainsKey(piece);

        public static bool Known(string piece) => Has(piece) || HarvestKit.Known(piece);

        public static SuburbsKit.Piece Info(string piece) => Props.TryGetValue(piece, out SuburbsKit.Piece own) ? own : HarvestKit.Info(piece);

        public static string PathOf(string model) => Has(model) ? $"{Folder}/{model}.fbx" : HarvestKit.PathOf(model);
    }
}
