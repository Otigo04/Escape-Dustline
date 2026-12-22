using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;
using Road = Dustline.Raid.SuburbsLayout.Road;
using Member = Dustline.Raid.SuburbsLayout.Member;
using Prop = Dustline.Raid.ValeriaLayout.Prop;
using Exit = Dustline.Raid.ValeriaLayout.Exit;
using WallLine = Dustline.Raid.ValeriaLayout.WallLine;
using Place = Dustline.Raid.HarvestLayout.Place;

namespace Dustline.Raid
{
    // Everything fixed about Blackpine Forest, as plain data: 176 x 176 m, centered on (0, 0), all on one level. The numbers
    // shared with the mechanics, the boss and the models are in ForestPlan; design and zone table:
    // docs/superpowers/specs/2026-12-22-blackpine-forest-design.md. Built by Dustline > Build Blackpine Forest, checked by
    // ForestCheck. The trees and the small things are in ForestDressing.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ForestLayout
    {
        public const string MapId = ForestPlan.MapId;
        public const float Half = ForestPlan.Half;
        public const float BossLeash = ForestPlan.BossLeash;

        static Vector2 V(float x, float z) => new Vector2(x, z);

        public static readonly Vector3 PlayerStart = new Vector3(-78f, 0f, -76f);
        // one of these is rolled per raid (RaidSpawns), the first is PlayerStart: the trailhead, the south edge below the
        // market, the east edge above the sawmill, the east edge below the lodge, the north edge, the west shore
        public static readonly Vector2[] PlayerStarts = { V(-78f, -76f), V(16f, -84f), V(84.4f, -33f), V(84.4f, 26f), V(-30f, 84f), V(-83.6f, -4f) };
        public static readonly Vector3 BossHome = ForestPlan.BossHome;

        public static Vector2 Turn(Vector2 v, float yaw) => HarvestLayout.Turn(v, yaw);
        public static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
        // the place on the ground
        public static Vector3 On(Vector2 p) => new Vector3(p.x, 0f, p.y);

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

        // A building: its model (ForestKit). None is turned: their doors look to -z or -x, to the camera. With doors one can walk in.
        public sealed class Structure
        {
            public readonly string Id, Model;
            public readonly ForestZone Zone;
            public readonly Vector3 Center;
            public readonly float Yaw;
            public readonly Vector2 Size;
            // the walls from outside, in local meters: porch and eaves reach over them
            public readonly Rect Walls;
            public readonly Opening[] Doors;
            public bool Enterable => Doors.Length > 0;

            public Structure(string id, ForestZone zone, string model, float x, float z, float yaw, float width, float depth, Rect walls, params Opening[] doors)
            {
                Id = id;
                Zone = zone;
                Model = model;
                Center = new Vector3(x, 0f, z);
                Yaw = yaw;
                Size = new Vector2(width, depth);
                Walls = walls;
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

            public Vector3 RoomCenter => Center + On(Turn(Walls.center, Yaw));

            // the way out of a door
            public Vector3 Front(int i)
            {
                Vector2 at = Doors[i].At - Walls.center;
                bool side = Mathf.Abs(at.x) / Walls.width > Mathf.Abs(at.y) / Walls.height;
                at = Turn(side ? new Vector2(Mathf.Sign(at.x), 0f) : new Vector2(0f, Mathf.Sign(at.y)), Yaw);
                return new Vector3(at.x, 0f, at.y);
            }
        }

        public sealed class Squad
        {
            public readonly string Id;
            public readonly ForestZone Zone;
            public readonly Vector3 Position;
            public readonly bool Boss;
            public readonly Member[] Members;
            public SquadRoutine Routine { get; private set; } = SquadRoutine.Guard;
            public Vector3[] Waypoints { get; private set; } = new Vector3[0];
            // only in raids that roll this variant (RaidVariety), null = always there
            public string Variant { get; private set; }

            public Squad(string id, ForestZone zone, float x, float z, bool boss, params Member[] members)
            {
                Id = id;
                Zone = zone;
                Position = new Vector3(x, 0f, z);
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
                    Waypoints[i] = new Vector3(xz[i * 2], 0f, xz[i * 2 + 1]);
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
            public readonly ForestZone Zone;
            public readonly float X, Z, Yaw;
            // only in raids that roll this variant (RaidVariety), null = always there
            public readonly string Variant;
            // stands on something, this much above the ground
            public readonly float Lift;

            public ContainerSpot(string model, ForestZone zone, float x, float z, float yaw = 0f, string variant = null, float lift = 0f)
            {
                Model = model;
                Zone = zone;
                X = x;
                Z = z;
                Yaw = yaw;
                Variant = variant;
                Lift = lift;
            }

            public Vector2 At => new Vector2(X, Z);
            public Vector3 Position => new Vector3(X, HeightAt(X, Z) + Lift, Z);
        }

        // An opening in the forest: an ellipse where no tree stands. Packed: the snow is trodden down.
        public readonly struct Clearing
        {
            public readonly string Id;
            public readonly Vector2 Center, Radius;
            public readonly bool Packed;

            public Clearing(string id, float x, float z, float radiusX, float radiusZ, bool packed = true)
            {
                Id = id;
                Center = new Vector2(x, z);
                Radius = new Vector2(radiusX, radiusZ);
                Packed = packed;
            }

            // 0 in the middle, 1 on the edge
            public float Share(Vector2 p) => new Vector2((p.x - Center.x) / Radius.x, (p.y - Center.y) / Radius.y).magnitude;

            // meters to the edge (roughly), below 0 inside
            public float Distance(Vector2 p) => (Share(p) - 1f) * Mathf.Min(Radius.x, Radius.y);
        }

        static Member M(string prefab, int count = 1) => new Member(prefab, count);
        static Opening O(float x, float z, float width) => new Opening(x, z, width);
        static ContainerSpot C(string model, ForestZone zone, float x, float z, float yaw = 0f, string variant = null, float lift = 0f) => new ContainerSpot(model, zone, x, z, yaw, variant, lift);
        static Prop P(string piece, float x, float z, float yaw = 0f, string variant = null) => new Prop(piece, x, z, yaw, variant);
        static Rect Box(float x1, float z1, float x2, float z2) => Rect.MinMaxRect(x1, z1, x2, z2);
        static WallLine W(float x1, float z1, float x2, float z2) => new WallLine("Forest_Fence", x1, z1, x2, z2);

        // ----- what the mechanics use -----

        public enum TrapKind { Bear, Net, Log }

        public readonly struct Trap
        {
            public readonly TrapKind Kind;
            public readonly Vector2 At;
            // the log swings along its z, the net falls where it hangs
            public readonly float Yaw;

            public Trap(TrapKind kind, float x, float z, float yaw = 0f)
            {
                Kind = kind;
                At = new Vector2(x, z);
                Yaw = yaw;
            }

            public Vector3 Position => new Vector3(At.x, 0f, At.y);
            // how far its danger reaches
            public float Radius => Kind == TrapKind.Bear ? 0.8f : Kind == TrapKind.Net ? 1.4f : 2.6f;
        }

        // Laid at the short cuts through the wood, a few steps off every way, never two so close that one drives into the
        // next. Nothing else stands within their radius (ForestCheck).
        public static readonly Trap[] Traps =
        {
            new Trap(TrapKind.Bear, -45f, -44f), new Trap(TrapKind.Net, -34f, -62f), new Trap(TrapKind.Bear, -29f, -34f), new Trap(TrapKind.Log, 27f, -50f, 90f),
            new Trap(TrapKind.Bear, 24f, -28f), new Trap(TrapKind.Net, 34f, -14f, 20f), new Trap(TrapKind.Bear, 34f, 20f), new Trap(TrapKind.Log, 9.4f, 24f, 0f),
            new Trap(TrapKind.Bear, 44f, 21f), new Trap(TrapKind.Net, -22f, 50f), new Trap(TrapKind.Bear, -36f, 50f), new Trap(TrapKind.Log, 12f, 78f, 90f),
            new Trap(TrapKind.Bear, -52f, 48f), new Trap(TrapKind.Net, -80f, 44f), new Trap(TrapKind.Bear, 74f, 30f), new Trap(TrapKind.Bear, 71f, -28f),
        };

        // Where the wolves roam, closed rounds from place to place. They start at the den.
        public static readonly Vector2 WolfHome = V(-63f, 63f);
        public static readonly Vector2[][] WolfPaths =
        {
            new[] { V(-63f, 63f), V(-77f, 58f), V(-80f, 36f), V(-79f, 14f), V(-74f, 40f) },
            new[] { V(-63f, 63f), V(-50f, 58f), V(-34f, 60f), V(-18f, 74f), V(-40f, 76f) },
            new[] { V(-34f, 60f), V(-26f, 48f), V(0f, 50f), V(8f, 72f), V(-14f, 78f) },
        };

        // the sled stands here with its nose along the run (ForestPlan.SledRun)
        public static readonly Vector2 SledStart = ForestPlan.SledRun[0];
        public static float SledYaw
        {
            get
            {
                Vector2 way = ForestPlan.SledRun[1] - ForestPlan.SledRun[0];
                return Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
            }
        }
        // the run as a road: length, samples, distance
        public static readonly Road SledLine = MakeSledLine();

        static Road MakeSledLine()
        {
            var xz = new float[ForestPlan.SledRun.Length * 2];
            for (int i = 0; i < ForestPlan.SledRun.Length; i++)
            {
                xz[i * 2] = ForestPlan.SledRun[i].x;
                xz[i * 2 + 1] = ForestPlan.SledRun[i].y;
            }
            return new Road("sled_run", RoadKind.Path, ForestPlan.SledWidth, xz);
        }

        // The cabin comes in along the cable from beyond the east edge and stops at ForestPlan.GondolaStop.
        public static readonly Vector2 GondolaFrom = V(Half + 30f, -4f);
        // kept free from the stop to the edge
        public static readonly Rect GondolaWay = new Rect(70f, -6.2f, Half - 70f, 4.4f);

        // The rows of firm floes from the shore around the nose of the seaplane to its open hold (LakeIce): the walk over the thin
        // ice that always holds.
        public static readonly Vector2[] FirmIce = { V(-18f, 19.4f), V(-24f, 17f), V(-32f, 15.6f), V(-42f, 14.6f), V(-46f, 17.6f), V(-44.8f, 22.6f) };

        // ----- the events -----

        // where the white stag may stand, far from every way; the crate lies under him. His trail starts near the player.
        public static readonly Vector2[] StagPlaces = { V(-20f, 78f), V(40f, 30f), V(30f, -40f), V(-56f, -28f), V(80f, 46f) };
        // the great pack of the wolf moon crosses the map along this line, from edge to edge
        public static readonly Vector2[] WolfMoonWay = { V(-84f, 62f), V(-60f, 60f), V(-28f, 56f), V(-8f, 46f), V(18f, 30f), V(40f, 8f), V(52f, -22f), V(74f, -40f), V(84f, -50f) };
        // the presents under the big tree, and where the two squads come from that saw the lights
        public static readonly Vector2[] MarketGifts = { V(-5.6f, -50.6f), V(-3.2f, -53.2f), V(5.6f, -45.6f), V(1.4f, -53.8f) };
        public static readonly Vector2[] MarketVisitors = { V(-26f, -78f), V(24f, -22f) };

        // ----- what stands -----

        public static readonly Structure[] Structures =
        {
            // the door looks at the forest road
            new Structure("ranger_house", ForestZone.Trailhead, "Forest_RangerHouse", -58f, -62f, 0f, 9f, 7.4f, Box(-4.1f, -2.55f, 4.1f, 3.2f), O(0.4f, -2.3f, 1.6f)),
            // gates to the road and to the yard behind it
            new Structure("sawmill", ForestZone.Sawmill, "Forest_Sawmill", 54f, -54f, 0f, 22f, 12.2f, Box(-8.85f, -5.25f, 10.45f, 5.25f), O(0f, -5f, 4f), O(0f, 5f, 4f)),
            // open to the east, where the cabin comes in
            new Structure("gondola_station", ForestZone.GondolaStation, "Forest_GondolaStation", 68f, -4f, 0f, 14f, 12f, Box(-6.35f, -5.35f, 6.5f, 5.35f), O(-1.9f, -5.1f, 3f), O(6.4f, 1.2f, 6f)),
            new Structure("ski_rental", ForestZone.GondolaStation, "Forest_SkiRental", 64f, 12.5f, 0f, 7.2f, 5.2f, Box(-3.15f, -1.45f, 3.15f, 2.3f), O(-1f, -1.25f, 1.8f)),
            // on the shore, its slip leads onto the ice
            new Structure("boathouse", ForestZone.FrozenLake, "Forest_Boathouse", -15f, 30f, 0f, 7.8f, 6.2f, Box(-3.1f, -2.55f, 3.6f, 2.55f), O(1.85f, -2.35f, 1.7f), O(-2.9f, 0f, 3f)),
            new Structure("hunter_hut", ForestZone.HuntersCamp, "Forest_HunterHut", 26.6f, 19f, 0f, 5f, 4.2f, Box(-2.2f, -1.4f, 2.2f, 1.8f), O(0.55f, -1.15f, 1.6f)),
            new Structure("wolf_den", ForestZone.WolfDen, "Forest_Den", -58.6f, 72f, 0f, 12f, 9f, Box(-6f, -4.5f, 6f, 4.5f)),
            // closes the clearing of the Poacher in the north, its porch to the fight
            new Structure("lodge", ForestZone.Lodge, "Forest_Lodge", 56f, 82f, 0f, 17.6f, 11.6f, Box(-8.2f, -3.65f, 8.2f, 4.85f), O(-2.1f, -3.4f, 2.4f), O(-7.95f, -0.95f, 1.8f), O(7.95f, -0.8f, 1.7f)),
        };

        // ----- ground -----

        public static readonly Clearing[] Clearings =
        {
            new Clearing("trailhead", -65f, -67.6f, 18f, 9.4f), new Clearing("market", 0f, -48f, 18.5f, 17.5f), new Clearing("mill_yard", 54f, -55f, 20f, 15f),
            new Clearing("camp", 19f, 12.6f, 12.6f, 11.4f), new Clearing("gondola", 68f, -1f, 17f, 16.4f), new Clearing("shore", -13f, 24f, 5.4f, 5f),
            new Clearing("stone_circle", -4f, 66f, 9.4f, 9.4f), new Clearing("den", -62f, 65f, 9.6f, 6.4f, false), new Clearing("lodge", 56f, 59f, 21f, 21f),
            new Clearing("sled_start", 30f, 64f, 5f, 4.6f), new Clearing("signal_fire", -79.6f, 79.4f, 6f, 6f),
        };

        // RoadKind.Street: cars drove here, two tracks in packed snow. Path: trodden by boots. An end lies over the edge, on another
        // way, in a clearing or at a door.
        public static readonly Road[] Roads =
        {
            new Road("forest_road", RoadKind.Street, 6f, -112f, -73f, -88f, -74.4f, -64f, -75.6f, -40f, -74.4f, -16f, -73f, 8f, -75f, 32f, -77f, 56f, -76.4f, 80f, -76f, 112f, -73f),
            new Road("market_lane", RoadKind.Street, 4.6f, -6f, -73.6f, -3f, -68f, -1f, -62f),
            // straight through the saw hall
            new Road("mill_road", RoadKind.Street, 5f, 54f, -76.4f, 53.4f, -70f, 54f, -62f, 54f, -60f),
            new Road("ridge_road", RoadKind.Street, 4.6f, 54f, -48f, 53.6f, -40f, 50f, -31f, 50.6f, -21f, 55f, -13f, 55.4f, -4f, 53f, 6f, 53.4f, 18f, 56.6f, 28f, 56f, 39f),
            new Road("mill_bypass", RoadKind.Path, 3f, 70f, -58f, 76f, -50f, 78.6f, -38f, 77f, -26f, 79f, -17f, 80f, -10f),

            // from the trailhead over the brook to the market
            new Road("ranger_path", RoadKind.Path, 3f, -50f, -64f, -42f, -57f, -33f, -52.6f, -24f, -47.6f, -17f, -46f),
            new Road("west_shore", RoadKind.Path, 2.8f, -66f, -60f, -68f, -48f, -65f, -34f, -70f, -20f, -77f, -6f, -77f, 10f, -76f, 26f, -73f, 40f, -69f, 52f, -66f, 60f),
            new Road("flare_path", RoadKind.Path, 2.6f, -69f, 54f, -74f, 62f, -77f, 70f, -79f, 77f),
            new Road("south_shore", RoadKind.Path, 2.6f, -67f, -29f, -56f, -20f, -44f, -13f, -32f, -13.6f, -22f, -11f, -15f, -4f, -12.6f, 6f, -11.4f, 14f, -11f, 19.4f),
            new Road("lake_path", RoadKind.Path, 2.8f, -11f, -33.6f, -17f, -24f, -21f, -16f, -22f, -11f),
            // beside the sled run, on foot
            new Road("hunters_path", RoadKind.Path, 3f, 10f, -34f, 16f, -25f, 15f, -14f, 17f, -4f, 18f, 4f),
            new Road("upper_path", RoadKind.Path, 2.8f, 20f, 22f, 22f, 32f, 23f, 42f, 29f, 51f, 30f, 60f),
            new Road("run_crossing", RoadKind.Path, 2.6f, -12.4f, 8f, -4f, 9f, 4f, 9f, 9f, 11f),
            new Road("camp_east", RoadKind.Path, 2.8f, 29f, 10f, 38f, 5f, 46f, 1f, 55f, -1f),
            new Road("mill_trail", RoadKind.Path, 2.6f, 17f, -40f, 28f, -36f, 39f, -35f, 51f, -36f),
            new Road("shore_north", RoadKind.Path, 2.6f, -10f, 28f, -8.6f, 36f, -13f, 46f, -12f, 54f, -9.3f, 58.8f),
            new Road("den_path", RoadKind.Path, 2.6f, -55f, 61f, -44f, 57f, -32f, 58.6f, -22f, 63f, -12f, 65f),
            new Road("circle_path", RoadKind.Path, 2.6f, 4f, 67f, 13f, 66f, 20f, 67f, 27f, 65f),
            new Road("lodge_path", RoadKind.Path, 3f, 33f, 64f, 37f, 62.6f),
        };

        // The frozen brook that leaves the lake in the south. The ways lie over it, on two of them with a bridge.
        public static readonly Road Brook = new Road("brook", RoadKind.Path, 2.4f, -46f, 0.5f, -47f, -7f, -43f, -17f, -46f, -28f, -41f, -38f, -37.6f, -50f, -39f, -62f, -36f, -74f, -38f, -88f, -37f, -112f);

        // Where one can see from one place to the next: no tree between the two points, width meters.
        public readonly struct View
        {
            public readonly Vector2 From, To;
            public readonly float Width;

            public View(float x1, float z1, float x2, float z2, float width)
            {
                From = new Vector2(x1, z1);
                To = new Vector2(x2, z2);
                Width = width;
            }

            public float Distance(Vector2 p)
            {
                Vector2 way = To - From;
                float t = Mathf.Clamp01(Vector2.Dot(p - From, way) / way.sqrMagnitude);
                return Vector2.Distance(p, From + way * t);
            }
        }

        public static readonly View[] Views =
        {
            // the lights of the market from the road, the lake from the west shore and from the brook
            new View(-4f, -70f, 0f, -62f, 9f), new View(-77f, 4f, -70f, 14f, 9f), new View(-76f, 28f, -68f, 28f, 8f), new View(-34f, -13f, -40f, 0f, 12f), new View(-14f, 2f, -20f, 8f, 9f),
            // the lodge from the ridge, the gondola from the camp
            new View(56f, 28f, 56f, 40f, 11f), new View(44f, 1f, 54f, -2f, 8f),
        };

        // Rail fences in straight lines; the gaps are the gates.
        public static readonly WallLine[] Walls =
        {
            // the ranger's garden
            W(-51.4f, -58.6f, -51.4f, -52.6f), W(-63f, -53f, -54f, -53f),
            // the yard of the sawmill towards the road
            W(36f, -69.6f, 48f, -69.6f), W(60f, -69.6f, 72f, -69.6f),
            // the way in below the lodge
            W(45f, 37.4f, 51f, 37.4f), W(61f, 37.4f, 67f, 37.4f),
        };

        // ----- people and loot -----

        public const string GondolaExit = "last_gondola";

        public static readonly Exit[] Exits =
        {
            new Exit("forest_road", "Forest Road", 80f, -76f, ExitRule.Always, 0f, 30f, 80f),
            // only while the cabin stands there
            new Exit(GondolaExit, "Last Gondola", 72f, -4f, ExitRule.Gondola, ExitRules.GondolaFirst, 20f, 80f),
            // somebody sees the flare, and so does everybody else
            new Exit("ranger_flare", "Ranger Flare", -80f, 80f, ExitRule.CallIn, 0f, 30f, 80f),
        };

        public static readonly Place[] QuestPlaces =
        {
            new Place("f_ranger_house", -58f, -62f, 5f), new Place("f_market_tree", 0f, -48f, 7f), new Place("f_carousel", -14f, -54f, 6f), new Place("f_sawmill", 54f, -54f, 6f),
            new Place("f_camp", 18f, 12f, 6f), new Place("f_plane", -42f, 20f, 5f), new Place("f_boathouse", -14f, 24f, 7f), new Place("f_gondola", 68f, -4f, 5f),
            new Place("f_stone_circle", -4f, 66f, 6f), new Place("f_wolf_den", -62f, 66f, 6f), new Place("f_lodge", 56f, 58f, 10f), new Place("f_sled_start", 30f, 64f, 4f),
        };

        // Few but deadly: small squads of old hands. They keep to the ways, so their footprints lead somewhere.
        public static readonly Squad[] Squads =
        {
            // they came to be found by the ranger and stayed at his fire
            new Squad("lost_hikers", ForestZone.Trailhead, -53f, -68.6f, false, M(EnemyRoster.Scavenger, 2), M(EnemyRoster.Raider)).Camp(),
            new Squad("road_watch", ForestZone.Trailhead, -14f, -76f, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Raider)).Patrol(-14f, -76f, -30f, -73.6f, -48f, -75f, -30f, -73.6f),

            new Squad("market_guard", ForestZone.WinterMarket, 8f, -51f, false, M(EnemyRoster.Shotgunner), M(EnemyRoster.Raider), M(EnemyRoster.Bomber)).Camp(),
            // around the big tree, from stall to stall
            new Squad("market_round", ForestZone.WinterMarket, -8f, -45f, false, M(EnemyRoster.Stormer), M(EnemyRoster.Raider)).Patrol(-8f, -45f, -2f, -39.6f, 7.4f, -42f, 6f, -55.6f, -2.4f, -57f, -7.4f, -51.2f),

            new Squad("saw_crew", ForestZone.Sawmill, 54f, -53f, false, M(EnemyRoster.Tank), M(EnemyRoster.Raider), M(EnemyRoster.Scavenger)),
            new Squad("mill_exit", ForestZone.Sawmill, 66f, -73.4f, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Shotgunner)),
            new Squad("log_yard", ForestZone.Sawmill, 40f, -61f, false, M(EnemyRoster.Marksman), M(EnemyRoster.Raider)),

            new Squad("trappers", ForestZone.HuntersCamp, 16f, 9.6f, false, M(EnemyRoster.Stormer), M(EnemyRoster.Marksman), M(EnemyRoster.Raider)).Camp(),
            // the round of the traps: up to the run, down to the crossing
            new Squad("trap_round", ForestZone.HuntersCamp, 22f, 28f, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Shotgunner)).Patrol(22f, 30f, 23f, 42f, 29f, 51f, 23f, 42f, 20f, 23f, 28f, 10.4f, 37f, 5.6f, 28f, 10.4f, 20f, 23f),
            new Squad("south_hunters", ForestZone.HuntersCamp, 15.4f, -18f, false, M(EnemyRoster.Raider), M(EnemyRoster.Marksman)).Patrol(15.4f, -18f, 17f, -4f, 15.4f, -18f, 12f, -31f),

            // beside the lower half of the sled run, close enough to be run over
            new Squad("run_watch", ForestZone.HuntersCamp, 8.6f, -16f, false, M(EnemyRoster.Raider), M(EnemyRoster.Scavenger, 2)).Camp(),

            new Squad("ice_fishers", ForestZone.FrozenLake, -13f, 21.4f, false, M(EnemyRoster.Shotgunner), M(EnemyRoster.Scavenger, 2)).Camp(),
            new Squad("shore_patrol", ForestZone.FrozenLake, -44f, -13f, false, M(EnemyRoster.Stormer), M(EnemyRoster.Rifleman)).Patrol(-44f, -13f, -56f, -20f, -66f, -29.4f, -56f, -20f, -32f, -13.6f, -22f, -11f, -15f, -4f, -22f, -11f),

            new Squad("lift_crew", ForestZone.GondolaStation, 66f, -4f, false, M(EnemyRoster.Bomber), M(EnemyRoster.Raider), M(EnemyRoster.Rifleman)),
            new Squad("ridge_patrol", ForestZone.GondolaStation, 54f, -14f, false, M(EnemyRoster.Marksman), M(EnemyRoster.Raider)).Patrol(54.6f, -14f, 50.6f, -24f, 53.6f, -40f, 50.6f, -24f, 54.6f, -14f, 53f, 8f),

            // among the stones, whatever they wait for
            new Squad("circle", ForestZone.DeepWood, -4f, 63.6f, false, M(EnemyRoster.Tank), M(EnemyRoster.Marksman)),
            new Squad("deep_patrol", ForestZone.DeepWood, 12f, 66f, false, M(EnemyRoster.Stormer), M(EnemyRoster.Shotgunner)).Patrol(12f, 66f, 26f, 65.6f, 12f, 66f, -10f, 57f, -13f, 46f, -10f, 57f),
            // wants the pelts, does not dare to go in
            new Squad("den_watch", ForestZone.WolfDen, -45f, 57.4f, false, M(EnemyRoster.Marksman), M(EnemyRoster.Rifleman)),

            // the last guests of the lodge; nobody stands in the clearing itself
            new Squad("lodge_gate", ForestZone.Lodge, 56f, 34f, false, M(EnemyRoster.Tank), M(EnemyRoster.Stormer), M(EnemyRoster.Rifleman)),
            new Squad("poacher", ForestZone.Lodge, 56f, 58f, true, M(EnemyRoster.Poacher)),

            // only in some raids (Variants)
            new Squad("camp_brook", ForestZone.FrozenLake, -35f, -23f, false, M(EnemyRoster.Raider), M(EnemyRoster.Scavenger)).Camp().Optional("camp_brook"),
            new Squad("camp_ridge", ForestZone.GondolaStation, 63f, 24f, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Raider)).Camp().Optional("camp_ridge"),
        };

        // What only some raids have (RaidVariety): two camps, two tree blocks on the road, a snowed-in family, a ski party
        // that never went home, one stash in the south and one in the north.
        public static readonly MapVariant[] Variants =
        {
            new MapVariant("camp_brook", 0.5f), new MapVariant("camp_ridge", 0.5f), new MapVariant("block_road", 0.45f), new MapVariant("block_ridge", 0.45f),
            new MapVariant("family", 0.4f), new MapVariant("ski_party", 0.4f),
            new MapVariant("stash_ranger", 1f, "stash_south"), new MapVariant("stash_logs", 1f, "stash_south"),
            new MapVariant("stash_giant", 1f, "stash_north"), new MapVariant("stash_shore", 1f, "stash_north"),
        };

        public static readonly ContainerSpot[] Containers =
        {
            // the trailhead: what the hikers left at their cars, the ranger's rooms
            C("Suitcase", ForestZone.Trailhead, -74f, -66f), C("DuffelBag", ForestZone.Trailhead, -67.4f, -63.4f), C("Footlocker", ForestZone.Trailhead, -80f, -68.6f), C("MedicalBox", ForestZone.Trailhead, -55.4f, -61.8f),
            C("Toolbox", ForestZone.Trailhead, -60.6f, -63.4f), C("SupplyCrate", ForestZone.Trailhead, -56f, -55.6f), C("DuffelBag", ForestZone.Trailhead, -48f, -70.4f), C("AmmoCan", ForestZone.Trailhead, -22f, -78f),
            C("Suitcase", ForestZone.Trailhead, -45f, -80f), C("ScrapPile", ForestZone.Trailhead, 28f, -72.4f),

            // the market: behind the counters and around the tree
            C("SupplyCrate", ForestZone.WinterMarket, -10f, -36f), C("Suitcase", ForestZone.WinterMarket, 4.6f, -34.6f), C("DuffelBag", ForestZone.WinterMarket, 14.4f, -47.6f), C("MedicalBox", ForestZone.WinterMarket, 14f, -54f),
            C("Footlocker", ForestZone.WinterMarket, 10.4f, -59.6f), C("WeaponCase", ForestZone.WinterMarket, -5.6f, -44.4f), C("DuffelBag", ForestZone.WinterMarket, -18.4f, -51f), C("Suitcase", ForestZone.WinterMarket, -11.4f, -60f),
            C("AmmoCan", ForestZone.WinterMarket, -14.6f, -41f), C("SupplyCrate", ForestZone.WinterMarket, 1f, -60.6f),

            // the sawmill
            C("WeaponCase", ForestZone.Sawmill, 59.8f, -52f, 180f), C("Toolbox", ForestZone.Sawmill, 49.6f, -57.6f), C("SupplyCrate", ForestZone.Sawmill, 47.4f, -51.4f), C("Toolbox", ForestZone.Sawmill, 36.6f, -51f),
            C("ScrapPile", ForestZone.Sawmill, 48.4f, -62.6f), C("SupplyCrate", ForestZone.Sawmill, 69.4f, -61f), C("AmmoCan", ForestZone.Sawmill, 38f, -56f), C("DuffelBag", ForestZone.Sawmill, 45f, -66.6f),
            C("MedicalBox", ForestZone.Sawmill, 66f, -66f), C("Footlocker", ForestZone.Sawmill, 74f, -42f),

            // the camp of the hunters: skins, traps, too much ammunition
            C("WeaponCase", ForestZone.HuntersCamp, 23f, 17f), C("AmmoCan", ForestZone.HuntersCamp, 15.6f, 16.8f), C("SupplyCrate", ForestZone.HuntersCamp, 11f, 6f), C("DuffelBag", ForestZone.HuntersCamp, 25.4f, 7f),
            C("MedicalBox", ForestZone.HuntersCamp, 19f, 20.4f), C("Footlocker", ForestZone.HuntersCamp, 27.84f, 18.9f, 90f), C("ScrapPile", ForestZone.HuntersCamp, 19f, -13f), C("Suitcase", ForestZone.HuntersCamp, 19f, -28f),
            C("AmmoCan", ForestZone.HuntersCamp, 41f, 7f), C("DuffelBag", ForestZone.HuntersCamp, 26f, 39f),

            // the lake: the plane has the best of it, the shore the rest
            C("WeaponCase", ForestZone.FrozenLake, -42.66f, 22.65f, 90f, null, 0.84f), C("SupplyCrate", ForestZone.FrozenLake, -46.8f, 20.6f), C("MedicalBox", ForestZone.FrozenLake, -38.6f, 25f), C("Toolbox", ForestZone.FrozenLake, -12.4f, 30.6f),
            C("SupplyCrate", ForestZone.FrozenLake, -9.6f, 21f), C("DuffelBag", ForestZone.FrozenLake, -64.6f, 6f), C("Footlocker", ForestZone.FrozenLake, -29f, 40.4f), C("Suitcase", ForestZone.FrozenLake, -50f, -2.4f),
            C("ScrapPile", ForestZone.FrozenLake, -28f, -10f), C("Footlocker", ForestZone.FrozenLake, -72f, -14f), C("AmmoCan", ForestZone.FrozenLake, -72.6f, 34f), C("DuffelBag", ForestZone.FrozenLake, -62f, -38f),

            // the lift: tickets, skis, somebody's luggage
            C("SupplyCrate", ForestZone.GondolaStation, 63.4f, -4f), C("Suitcase", ForestZone.GondolaStation, 63.4f, -7.2f), C("Suitcase", ForestZone.GondolaStation, 71.4f, -7.6f), C("WeaponCase", ForestZone.GondolaStation, 70.4f, -1.2f, 180f),
            C("DuffelBag", ForestZone.GondolaStation, 64.4f, 13.8f), C("MedicalBox", ForestZone.GondolaStation, 70f, 11f), C("Toolbox", ForestZone.GondolaStation, 80f, 5f), C("Footlocker", ForestZone.GondolaStation, 58.4f, -13.6f),

            // the deep wood
            C("SupplyCrate", ForestZone.DeepWood, 0f, 68.4f), C("WeaponCase", ForestZone.DeepWood, -5.4f, 69f), C("AmmoCan", ForestZone.DeepWood, 16f, 70f), C("Suitcase", ForestZone.DeepWood, -28f, 63f),
            C("MedicalBox", ForestZone.DeepWood, -9f, 50f), C("DuffelBag", ForestZone.DeepWood, 26f, 68.6f), C("Footlocker", ForestZone.DeepWood, 14f, 60.6f),

            // the den: who was dragged here had something with him
            C("Suitcase", ForestZone.WolfDen, -66f, 62f), C("WeaponCase", ForestZone.WolfDen, -60f, 68.5f), C("DuffelBag", ForestZone.WolfDen, -55f, 63f), C("ScrapPile", ForestZone.WolfDen, -70f, 58f),
            C("MedicalBox", ForestZone.WolfDen, -82f, 74f),

            // the lodge: around the edge of the clearing and in the hall
            C("WeaponCase", ForestZone.Lodge, 61.6f, 84.6f, 180f), C("SupplyCrate", ForestZone.Lodge, 49.4f, 79.6f), C("ArmoredCrate", ForestZone.Lodge, 57.9f, 84.4f, 180f), C("MedicalBox", ForestZone.Lodge, 43f, 79f),
            C("WeaponCase", ForestZone.Lodge, 74f, 62f, 270f), C("DuffelBag", ForestZone.Lodge, 41f, 70f), C("SupplyCrate", ForestZone.Lodge, 70f, 45.4f), C("AmmoCan", ForestZone.Lodge, 45f, 42f),

            // only in some raids (Variants)
            C("SupplyCrate", ForestZone.FrozenLake, -32f, -20.6f, 0f, "camp_brook"), C("AmmoCan", ForestZone.GondolaStation, 66.4f, 22f, 0f, "camp_ridge"),
            C("AmmoCan", ForestZone.Trailhead, 31f, -80.6f, 0f, "block_road"), C("AmmoCan", ForestZone.GondolaStation, 47f, -28f, 0f, "block_ridge"),
            C("Suitcase", ForestZone.Trailhead, -61.6f, -82f, 0f, "family"), C("MedicalBox", ForestZone.Trailhead, -66f, -80f, 0f, "family"),
            C("DuffelBag", ForestZone.GondolaStation, 78.6f, 12f, 0f, "ski_party"), C("Suitcase", ForestZone.GondolaStation, 75f, 15f, 0f, "ski_party"),
            C("WeaponCase", ForestZone.Trailhead, -80f, -56f, 0f, "stash_ranger"), C("WeaponCase", ForestZone.Sawmill, 84f, -62f, 0f, "stash_logs"),
            C("WeaponCase", ForestZone.DeepWood, -32.6f, 69.6f, 0f, "stash_giant"), C("WeaponCase", ForestZone.FrozenLake, -84f, 20f, 0f, "stash_shore"),
        };

        // The story spots; ForestDressing adds the trees and the rest. Moved things (sled, cabin, traps, floes, presents of the
        // event) are not here, ForestDirector puts them up.
        public static readonly Prop[] Props =
        {
            // 1 the trailhead: a board with all the ways, three cars nobody came back to
            P("Forest_TrailBoard", -70f, -70.4f, 180f), P("Forest_SnowCar_A", -79.4f, -64f, 90f), P("Forest_SnowCar_B", -73.6f, -62.4f, 180f), P("Forest_SnowCar_A", -46.6f, -67f, 250f),
            P("Forest_Campfire", -52f, -66f), P("Forest_LogPile_A", -61.6f, -56.4f, 90f), P("Forest_SignPost", -64f, -71.4f, 194f), P("Forest_Snowman_A", -63.6f, -66.6f, 200f),
            // 2 the road
            P("Forest_SnowCar_B", -25.6f, -78.4f, 80f), P("Forest_SnowCar_A", 24f, -71.4f, 100f), P("Forest_SignPost", 0f, -70.6f, 171f),

            // 3 the winter market: stalls around the tree with their counters to the guests, two nutcrackers at the way in
            P("Forest_MarketTree", 0f, -48f), P("Forest_Carousel", -14f, -54f, 210f), P("Forest_Stall_A", -8.4f, -38f, 142f), P("Forest_Stall_B", 7f, -37.4f, 208f), P("Forest_Stall_C", 12.4f, -44f, 256f),
            P("Forest_Stall_D", 12.6f, -51f, 280f), P("Forest_Stall_A", 9.4f, -57f, 250f), P("Forest_Stall_B", -13.6f, -44f, 165f), P("Forest_Stall_C", -6.6f, -61f, 195f),
            P("Forest_Nutcracker", -5.4f, -64.4f, 180f), P("Forest_Nutcracker", 1.9f, -64.4f, 180f), P("Forest_LightPole", -5.6f, -56f), P("Forest_LightPole", 6.4f, -53.6f), P("Forest_LightPole", 6.6f, -41.4f),
            P("Forest_LightPole", -6.8f, -41.6f), P("Forest_LightPole", -9f, -49.4f), P("Forest_Presents_A", 4.6f, -51.6f, 30f), P("Forest_Presents_B", -4.8f, -52.6f, 200f), P("Forest_Snowman_B", -9f, -57.6f, 200f),
            P("Forest_SledGate", 0f, -31.4f), P("Forest_SignPost", -16.6f, -42.6f, 207f), P("Forest_Campfire", 9f, -48.4f),

            // 4 the sawmill: the last load was never driven
            P("Forest_LogTruck", 40.6f, -53f, 180f), P("Forest_LogPile_A", 38f, -47f, 90f), P("Forest_LogPile_B", 67.6f, -52.6f), P("Forest_LogPile_A", 69f, -47.4f, 90f), P("Forest_LogPile_B", 60.6f, -66f, 90f),
            P("Forest_LogPile_A", 47f, -42.6f), P("Forest_LogPile_B", 40f, -65.4f, 90f), P("Forest_Snowmobile", 61f, -42f, 60f), P("Forest_SignPost", 50f, -72f, 168f), P("Forest_Campfire", 41.6f, -58.8f),
            P("Forest_LogPile_B", 76f, -70.6f, 80f),

            // 5 the camp of the hunters: skins on the racks, a seat at either end of the glade
            P("Forest_Campfire", 18f, 14.4f), P("Forest_Tent_A", 11.4f, 13f, 110f), P("Forest_Tent_B", 14.6f, 20f, 160f), P("Forest_Tent_A", 27.4f, 12.6f, 250f), P("Forest_HideRack", 22.4f, 8.6f, 200f),
            P("Forest_HideRack", 14.4f, 4.4f, 170f), P("Forest_HighSeat", 8f, 1f, 180f), P("Forest_HighSeat", 31f, 24f, 200f), P("Forest_LogPile_A", 24f, 3.4f, 20f), P("Forest_Snowmobile", 22.6f, 22f, 200f),
            P("Forest_SignPost", 31f, 6.6f, 208f), P("Forest_HighSeat", 36f, -30.6f, 200f), P("Forest_SignPost", 13f, -36.6f, 166f),

            // 6 the lake: tents over their holes, the red plane nobody could reach in time
            P("Forest_Seaplane", -42f, 22f), P("Forest_FishTent", -66f, 11f, 120f), P("Forest_FishTent", -30f, 37.4f, 200f), P("Forest_FishTent", -52f, 2f, 200f), P("Forest_Campfire", -15.4f, 19.6f),
            P("Forest_FishTent", -18.4f, 13.6f, 250f), P("Forest_Bridge", -45f, -13.4f, 90f), P("Forest_Bridge", -37.2f, -54.6f, 62f), P("Forest_SignPost", -21f, -6.6f, 191f),
            P("Forest_HighSeat", -80f, 32f, 90f), P("Forest_SignPost", -71.4f, -31f, 180f), P("Forest_Snowman_B", -8.6f, 17.4f, 230f),

            // 7 the lift: skis in the snow, a queue of one snowman
            P("Forest_GondolaMast", 83.6f, -8f, 90f), P("Forest_Snowmobile", 59f, 9f, 30f), P("Forest_Snowmobile", 58.6f, 5.6f, 40f), P("Forest_Snowman_A", 60f, -7f, 260f), P("Forest_TrailBoard", 58.6f, -10f, 270f),
            P("Forest_SignPost", 50f, 3.6f, 187f), P("Forest_LogPile_B", 74f, 9f, 90f), P("Forest_LogPile_A", 82f, 2.4f),

            // 8 the deep wood: seven stones and a giant that fell in a single night
            P("Forest_StoneCircle_A", -4f, 72.4f), P("Forest_StoneCircle_B", 1f, 70f, 51f), P("Forest_StoneCircle_C", 2.3f, 64.6f, 103f), P("Forest_StoneCircle_A", -1.2f, 60.2f, 154f), P("Forest_StoneCircle_B", -6.8f, 60.2f, 206f),
            P("Forest_StoneCircle_C", -10.2f, 67.8f, 257f), P("Forest_StoneCircle_A", -8.8f, 70.2f, 309f), P("Forest_FallenGiant", -24f, 69f, 20f), P("Forest_SignPost", -15f, 60f, 203f), P("Forest_FallenGiant", 13.5f, 37.5f, 315f),
            P("Forest_SledGate", 26.3f, 61.5f, 236f), P("Forest_SignPost", 34f, 67f, 185f), P("Forest_LogPile_B", 32f, 68.6f, 90f),

            // 9 the den
            P("Forest_Rock_C", -69f, 68.6f, 40f), P("Forest_Rock_B", -50.4f, 66f, 200f), P("Forest_Rock_A", -57f, 60f, 20f), P("Forest_Pine_Dead", -70.4f, 63f), P("Forest_Rock_D", -72.6f, 74f, 100f),
            P("Forest_Campfire", -76.6f, 82.4f), P("Forest_SignPost", -71.4f, 53f, 188f),

            // 10 the clearing of the lodge: the only cover against his rifle, never in the way of the fight
            P("Forest_LogPile_A", 47f, 64f, 60f), P("Forest_LogPile_B", 65f, 63f, 120f), P("Forest_Rock_B", 49f, 50f, 30f), P("Forest_Rock_C", 64f, 50f, 200f), P("Forest_LogPile_A", 56f, 69.6f, 90f),
            P("Forest_HideRack", 72f, 70f, 210f), P("Forest_HideRack", 41f, 74.4f, 160f), P("Forest_Snowmobile", 69.4f, 75f, 200f), P("Forest_Rock_A", 38.4f, 56f), P("Forest_SignPost", 52.4f, 30f, 210f), P("Forest_LogPile_B", 71f, 80f),
            P("Forest_HighSeat", 36.4f, 72f, 90f),

            // only in some raids (Variants)
            P("Forest_Campfire", -36f, -20f, 0f, "camp_brook"), P("Forest_Tent_A", -31f, -24.4f, 250f, "camp_brook"), P("Forest_Campfire", 63f, 27f, 0f, "camp_ridge"), P("Forest_Tent_B", 67.6f, 26f, 240f, "camp_ridge"),
            P("Forest_LogPile_B", 34f, -78.6f, 10f, "block_road"), P("Forest_SnowCar_B", 35.6f, -73.4f, 80f, "block_road"), P("Forest_LogPile_A", 49.4f, -29f, 10f, "block_ridge"),
            P("Forest_SnowCar_B", -63f, -79.6f, 95f, "family"), P("Forest_Snowman_A", -57.4f, -80.6f, 200f, "family"), P("Forest_Snowman_B", -56f, -80f, 180f, "family"),
            P("Forest_Snowmobile", 80f, 14.6f, 120f, "ski_party"), P("Forest_Campfire", 77f, 14.4f, 0f, "ski_party"),
            P("Forest_LogPile_A", -81.6f, -53f, 10f, "stash_ranger"), P("Forest_LogPile_B", 84f, -65f, 90f, "stash_logs"), P("Forest_Tent_B", -36f, 72.6f, 120f, "stash_giant"), P("Forest_Tent_A", -84.6f, 23f, 120f, "stash_shore"),
        };

        // The fires that burn in every raid (BurningFires): wolves keep away from them.
        public static readonly Vector3[] Fires = MakeFires();

        static Vector3[] MakeFires()
        {
            var fires = new List<Vector3>();
            foreach (Prop p in Props)
                if (p.Piece == "Forest_Campfire" && p.Variant == null)
                    fires.Add(p.Position);
            return fires.ToArray();
        }

        // where reinforcements walk in from (RaidEscalation, Open Season): road ends and edges
        public static readonly Vector2[] ReinforcementSpots = { V(-85f, -73f), V(85f, -73f), V(85f, 12f), V(-6f, 85f), V(-85f, 50f), V(-20f, -85f), V(30f, 85f) };

        // Containers of a zone with tier 1 or 2 get extra items from Loot_Tier<n>.
        public static int LootTier(ForestZone zone)
        {
            switch (zone)
            {
                case ForestZone.Trailhead: return 0;
                case ForestZone.DeepWood:
                case ForestZone.WolfDen:
                case ForestZone.HuntersCamp:
                case ForestZone.Lodge: return 2;
                default: return 1;
            }
        }

        // How hard a zone is for veterans and champions (SquadTiers).
        public static float Difficulty(ForestZone zone)
        {
            switch (zone)
            {
                case ForestZone.Trailhead: return 0.3f;
                case ForestZone.WinterMarket: return 0.45f;
                case ForestZone.FrozenLake: return 0.5f;
                case ForestZone.Sawmill:
                case ForestZone.GondolaStation: return 0.55f;
                case ForestZone.HuntersCamp: return 0.6f;
                case ForestZone.WolfDen: return 0.65f;
                case ForestZone.DeepWood: return 0.7f;
                default: return 0.85f;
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

        // meters to the edge of the nearest way, below 0 on it; the sled run counts
        public static float ToWay(Vector2 p)
        {
            float best = SledLine.DistanceTo(p) - SledLine.HalfWidth;
            foreach (Road road in Roads)
                best = Mathf.Min(best, road.DistanceTo(p) - road.HalfWidth);
            return best;
        }

        // The top of the floes that lie on the thin ice (LakeIce).
        public const float IceTop = 0.11f;

        // The height one stands at: the floes of the lake lie a hand above the shore.
        public static float HeightAt(float x, float z)
        {
            int cell = LakeIceGrid.IndexAt(x, z);
            if (cell < 0)
                return 0f;
            Vector2 middle = LakeIceGrid.Center(cell);
            return ForestPlan.OnThinIce(middle.x, middle.y) ? IceTop : 0f;
        }

        // No footprints stay here: a way, the run, ice or a floor (SnowTracks).
        public static bool KeepsNoTracks(Vector2 p)
        {
            if (ToWay(p) < 0f || ForestPlan.OnLake(p.x, p.y))
                return true;
            foreach (Structure s in Structures)
                if (s.Enterable && s.Inside(On(p), 0f))
                    return true;
            return false;
        }
    }

    // The pieces of Blackpine Forest (tools/blender/forest, one FBX each in Folder). ForestMeasures holds what was measured in the
    // models; until a model is there the size of the contract counts. Everything else comes from the older kits.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ForestKit
    {
        public const string Folder = "Assets/_Project/Art/Models/Forest";

        public static readonly Dictionary<string, SuburbsKit.Piece> Props = Pieces();

        static Dictionary<string, SuburbsKit.Piece> Pieces()
        {
            var props = new Dictionary<string, SuburbsKit.Piece>();
            void Add(string name, float width, float depth, float height, bool solid = true)
            {
                if (ForestMeasures.Models.TryGetValue(name, out ForestMeasures.Model m))
                    props[name] = new SuburbsKit.Piece(name, m.Size.x, m.Size.z, m.Size.y, m.Boxes.Length > 0);
                else
                    props[name] = new SuburbsKit.Piece(name, width, depth, height, solid);
            }

            Add("Forest_Pine_A", 3.4f, 3.4f, 7f);
            Add("Forest_Pine_B", 4f, 4f, 9f);
            Add("Forest_Pine_C", 4.6f, 4.6f, 11f);
            Add("Forest_Pine_D", 2.6f, 2.6f, 5f);
            Add("Forest_Pine_Dead", 2.4f, 2.4f, 7f);
            Add("Forest_Birch_A", 3f, 3f, 6f);
            Add("Forest_Birch_B", 3f, 3f, 6f);
            Add("Forest_Stump_A", 1f, 1f, 0.6f);
            Add("Forest_Stump_B", 1.2f, 1.2f, 0.8f);
            Add("Forest_FallenGiant", 14f, 3f, 2.4f);
            Add("Forest_Rock_A", 1.5f, 1.4f, 1f);
            Add("Forest_Rock_B", 2.2f, 2f, 1.6f);
            Add("Forest_Rock_C", 3f, 2.6f, 2.2f);
            Add("Forest_Rock_D", 4f, 3.4f, 2.8f);
            Add("Forest_Cliff_A", 8f, 4f, 5f);
            Add("Forest_Cliff_B", 8f, 4f, 5f);
            Add("Forest_Drift_A", 2.4f, 1.6f, 0.4f, false);
            Add("Forest_Drift_B", 3.4f, 2f, 0.5f, false);
            Add("Forest_Drift_C", 4.4f, 2.4f, 0.6f, false);
            Add("Forest_Bush_A", 1.3f, 1.3f, 0.9f, false);
            Add("Forest_Bush_B", 1.6f, 1.6f, 1.1f, false);
            Add("Forest_Reeds", 1.2f, 1.2f, 1.3f, false);
            Add("Forest_Icicles", 2f, 0.3f, 0.8f, false);
            Add("Forest_Den", 12f, 9f, 5f);
            Add("Forest_StoneCircle_A", 1.4f, 0.9f, 3f);
            Add("Forest_StoneCircle_B", 1.4f, 0.9f, 3f);
            // a gate one walks through
            Add("Forest_StoneCircle_C", 3.6f, 1.2f, 3f);
            Add("Forest_IceFloe_A", 3f, 3f, 0.12f, false);
            Add("Forest_IceFloe_B", 3f, 3f, 0.12f, false);
            Add("Forest_IceFloe_C", 3f, 3f, 0.12f, false);
            Add("Forest_IceFloe_Safe", 3f, 3f, 0.12f, false);
            Add("Forest_MarketTree", 9f, 9f, 16f);

            Add("Forest_RangerHouse", 9f, 7f, 5f);
            Add("Forest_Sawmill", 22f, 12f, 8f);
            Add("Forest_GondolaStation", 14f, 12f, 8f);
            Add("Forest_GondolaMast", 3f, 3f, 12f);
            Add("Forest_GondolaCabin", 3f, 4f, 3f);
            Add("Forest_Lodge", 18f, 11f, 10f);
            Add("Forest_Boathouse", 8f, 6f, 5f);
            Add("Forest_SkiRental", 7f, 5f, 4f);
            Add("Forest_HunterHut", 5f, 4f, 4f);
            Add("Forest_Seaplane", 10f, 9f, 4f);

            Add("Forest_Carousel", 7f, 7f, 5.5f);
            foreach (string kind in new[] { "A", "B", "C", "D" })
                Add("Forest_Stall_" + kind, 3f, 2.5f, 3f);
            Add("Forest_Nutcracker", 1.4f, 1.4f, 4f);
            Add("Forest_Presents_A", 1.6f, 1.4f, 0.9f, false);
            Add("Forest_Presents_B", 1.8f, 1.5f, 1f, false);
            Add("Forest_LightPole", 0.4f, 0.4f, 3.6f);
            Add("Forest_Snowman_A", 1.1f, 1.1f, 1.7f);
            Add("Forest_Snowman_B", 1.2f, 1.2f, 1.9f);
            Add("Forest_Sled", 1.2f, 2.2f, 0.8f, false);
            Add("Forest_BearTrap", 1f, 1f, 0.3f, false);
            Add("Forest_NetTrap", 2.5f, 2.5f, 4f, false);
            Add("Forest_LogTrap", 5f, 1.5f, 4.5f, false);
            Add("Forest_HighSeat", 1.8f, 2.2f, 4.6f);
            Add("Forest_Tent_A", 2.8f, 3.4f, 1.9f);
            Add("Forest_Tent_B", 3.2f, 3.6f, 2.2f);
            Add("Forest_FishTent", 2.4f, 2.4f, 2.2f);
            Add("Forest_Campfire", 1.8f, 1.8f, 0.6f, false);
            Add("Forest_HideRack", 2.4f, 0.8f, 2f);
            Add("Forest_Snowmobile", 1.2f, 2.8f, 1.2f);
            Add("Forest_LogPile_A", 2f, 3.6f, 1.4f);
            Add("Forest_LogPile_B", 2.6f, 5f, 2f);
            Add("Forest_LogTruck", 2.8f, 9f, 3.4f);
            Add("Forest_SnowCar_A", 2f, 4.4f, 1.7f);
            Add("Forest_SnowCar_B", 2.1f, 4.8f, 2f);
            Add("Forest_TrailBoard", 2.6f, 0.6f, 2.6f);
            Add("Forest_SignPost", 1f, 0.4f, 2.4f);
            Add("Forest_Lantern", 0.4f, 0.4f, 2.4f);
            Add("Forest_Fence", 3f, 0.3f, 1.1f);
            Add("Forest_Bridge", 3f, 5f, 1.1f);
            Add("Forest_SledGate", 5.4f, 0.6f, 3.6f);
            return props;
        }

        // the ones that stand as a wood: one mesh each, shared by all of them
        public static readonly string[] Trees = { "Forest_Pine_A", "Forest_Pine_B", "Forest_Pine_C", "Forest_Pine_D", "Forest_Pine_Dead", "Forest_Birch_A", "Forest_Birch_B" };
        public static bool IsTree(string piece) => System.Array.IndexOf(Trees, piece) >= 0;

        // What of a piece stands on the ground (x, z, width, depth, before its turn): the trunk of a tree, the posts of a gate, the
        // rails of a bridge, the body of a plane. Empty: walked over or through.
        public static Rect[] Footprint(string piece)
        {
            if (ForestMeasures.Models.TryGetValue(piece, out ForestMeasures.Model model))
                return model.Boxes;
            if (!Has(piece))
                return HarvestKit.Footprint(piece);
            Vector3 size = Info(piece).Size;
            Rect Box(float x, float z, float width, float depth) => new Rect(x - width * 0.5f, z - depth * 0.5f, width, depth);
            if (IsTree(piece))
                return new[] { Box(0f, 0f, 0.6f, 0.6f) };
            switch (piece)
            {
                case "Forest_SledGate": return new[] { Box(-2.5f, 0f, 0.4f, 0.5f), Box(2.5f, 0f, 0.4f, 0.5f) };
                case "Forest_Bridge": return new[] { Box(-1.4f, 0f, 0.2f, size.z), Box(1.4f, 0f, 0.2f, size.z) };
                case "Forest_MarketTree": return new[] { Box(0f, 0f, 5f, 5f) };
                case "Forest_Seaplane": return new[] { Box(0f, 0f, 2.4f, size.z) };
                // open to -z and -x
                case "Forest_Den": return new[] { Box(1f, 3.4f, 10f, 2.2f), Box(5f, 0f, 2f, 9f), Box(-5f, 3f, 2f, 3f) };
                case "Forest_BearTrap":
                case "Forest_NetTrap":
                case "Forest_LogTrap": return new Rect[0];
            }
            return Info(piece).Solid ? new[] { Box(0f, 0f, size.x, size.z) } : new Rect[0];
        }

        public static bool Has(string piece) => Props.ContainsKey(piece);

        public static bool Known(string piece) => Has(piece) || HarvestKit.Known(piece);

        public static SuburbsKit.Piece Info(string piece) => Props.TryGetValue(piece, out SuburbsKit.Piece own) ? own : HarvestKit.Info(piece);

        public static string PathOf(string model) => Has(model) ? $"{Folder}/{model}.fbx" : HarvestKit.PathOf(model);
    }
}
