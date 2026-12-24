using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;
using Road = Dustline.Raid.SuburbsLayout.Road;
using Patch = Dustline.Raid.SuburbsLayout.Patch;
using Member = Dustline.Raid.SuburbsLayout.Member;
using Prop = Dustline.Raid.ValeriaLayout.Prop;
using Exit = Dustline.Raid.ValeriaLayout.Exit;
using WallLine = Dustline.Raid.ValeriaLayout.WallLine;

namespace Dustline.Raid
{
    public enum HarvestZone { Roadside, Homestead, GoldenSea, PivotField, Fairground, Graveyard, Airstrip, Cathedral, ThreshingFloor }

    public enum Crop { Wheat, Corn, Sunflower }

    // Everything fixed about Harvest Fields, as plain data: 168 x 168 m, centered on (0, 0). Design and zone table:
    // docs/superpowers/specs/2026-12-22-harvest-fields-design.md. Built by Dustline > Build Harvest Fields.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HarvestLayout
    {
        public const string MapId = "fields";
        public const float Half = 84f;
        public const float BossLeash = 30f;
        public static readonly Vector3 PlayerStart = new Vector3(-72f, 0f, -70f);
        // one of these is rolled per raid (RaidSpawns), the first is PlayerStart: the gate, the south road, the east edge,
        // behind the fair, the north edge at the rails, the pasture between barn and pond
        public static readonly Vector2[] PlayerStarts =
        {
            new Vector2(-72f, -70f), new Vector2(28f, -80f), new Vector2(79f, -40f), new Vector2(-80f, 20f), new Vector2(-28f, 82f), new Vector2(-43f, -8f)
        };
        public static readonly Vector3 BossHome = new Vector3(58f, 0f, 58f);
        public static readonly Vector3 PivotCenter = new Vector3(46f, 0f, -46f);
        // the abandoned harvest fair in the west
        public static readonly Rect FairGround = new Rect(-76f, 4f, 38f, 38f);
        public static readonly Vector3 CropCircle = new Vector3(0f, 0f, 8f);

        // A field of living crop: a rectangle, or a ring when Outer > 0 (Inner = the bare middle).
        public readonly struct Field
        {
            public readonly string Id;
            public readonly Crop Crop;
            public readonly Rect Area;
            public readonly Vector2 Center;
            public readonly float Inner, Outer;

            public Field(string id, Crop crop, float xMin, float zMin, float width, float depth)
            {
                Id = id;
                Crop = crop;
                Area = new Rect(xMin, zMin, width, depth);
                Center = Area.center;
                Inner = Outer = 0f;
            }

            public Field(string id, Crop crop, Vector2 center, float inner, float outer)
            {
                Id = id;
                Crop = crop;
                Center = center;
                Inner = inner;
                Outer = outer;
                Area = new Rect(center.x - outer, center.y - outer, outer * 2f, outer * 2f);
            }

            public bool Contains(float x, float z)
            {
                if (Outer <= 0f)
                    return Area.Contains(new Vector2(x, z));
                float d = (new Vector2(x, z) - Center).magnitude;
                return d >= Inner && d <= Outer;
            }
        }

        public static readonly Field[] Fields =
        {
            new Field("golden_sea", Crop.Wheat, -32f, -22f, 64f, 56f),
            new Field("pivot", Crop.Corn, new Vector2(46f, -46f), 4f, 24f),
            new Field("sunflowers", Crop.Sunflower, -78f, 73f, 48f, 9f),
            new Field("reaper_ring", Crop.Wheat, new Vector2(58f, 58f), 13f, 24f),
        };

        // A building: its model (HarvestKit or the Suburbs kit), the door on the local front (+z), turned by Yaw.
        // Doors are points on the edge of the footprint, in local meters.
        public sealed class Structure
        {
            public readonly string Id, Model;
            public readonly HarvestZone Zone;
            public readonly Vector3 Center;
            public readonly float Yaw, Height, DoorWidth;
            public readonly Vector2 Size;
            public readonly Vector2[] LocalDoors;
            public readonly bool Enterable;

            public Structure(string id, HarvestZone zone, string model, float x, float z, float yaw, float width, float depth, float height, bool enterable,
                float doorWidth = 2f, float doorX = 0f, bool backDoor = false)
            {
                Id = id;
                Zone = zone;
                Model = model;
                Center = new Vector3(x, 0f, z);
                Yaw = yaw;
                Size = new Vector2(width, depth);
                Height = height;
                Enterable = enterable;
                DoorWidth = doorWidth;
                LocalDoors = !enterable ? new Vector2[0]
                    : backDoor ? new[] { new Vector2(doorX, depth * 0.5f), new Vector2(doorX, -depth * 0.5f) } : new[] { new Vector2(doorX, depth * 0.5f) };
            }

            // True if the point lies inside the (turned) footprint, grown by margin on every side.
            public bool Inside(Vector3 p, float margin)
            {
                Vector2 local = Turn(new Vector2(p.x - Center.x, p.z - Center.z), -Yaw);
                return Mathf.Abs(local.x) <= Size.x * 0.5f + margin && Mathf.Abs(local.y) <= Size.y * 0.5f + margin;
            }

            public Vector3 Door(int i)
            {
                Vector2 at = Turn(LocalDoors[i], Yaw);
                return Center + new Vector3(at.x, 0f, at.y);
            }

            // the way out of a door
            public Vector3 Front(int i)
            {
                Vector2 at = Turn(new Vector2(0f, LocalDoors[i].y > 0f ? 1f : -1f), Yaw);
                return new Vector3(at.x, 0f, at.y);
            }
        }

        // Turned like Quaternion.Euler(0, yaw, 0) turns (x, 0, z).
        public static Vector2 Turn(Vector2 v, float yaw)
        {
            float a = yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(v.x * c + v.y * s, v.y * c - v.x * s);
        }

        public sealed class Squad
        {
            public readonly string Id;
            public readonly HarvestZone Zone;
            public readonly Vector3 Position;
            public readonly bool Boss;
            public readonly Member[] Members;
            public SquadRoutine Routine { get; private set; } = SquadRoutine.Guard;
            public Vector3[] Waypoints { get; private set; } = new Vector3[0];
            // only in raids that roll this variant (RaidVariety), null = always there
            public string Variant { get; private set; }

            public Squad(string id, HarvestZone zone, float x, float z, bool boss, params Member[] members)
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
            public readonly HarvestZone Zone;
            public readonly float X, Z, Yaw;
            // only in raids that roll this variant (RaidVariety), null = always there
            public readonly string Variant;

            public ContainerSpot(string model, HarvestZone zone, float x, float z, float yaw = 0f, string variant = null)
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

        // A place a quest sends the player to (docs, section 2). Kept free of anything solid.
        public readonly struct Place
        {
            public readonly string Id;
            public readonly Vector2 At;
            public readonly float Radius;

            public Place(string id, float x, float z, float radius)
            {
                Id = id;
                At = new Vector2(x, z);
                Radius = radius;
            }
        }

        static Member M(string prefab, int count = 1) => new Member(prefab, count);
        static ContainerSpot C(string model, HarvestZone zone, float x, float z, float yaw = 0f, string variant = null) => new ContainerSpot(model, zone, x, z, yaw, variant);
        static Prop P(string piece, float x, float z, float yaw = 0f, string variant = null) => new Prop(piece, x, z, yaw, variant);
        static WallLine W(string piece, float x1, float z1, float x2, float z2) => new WallLine(piece, x1, z1, x2, z2);

        public static readonly Structure[] Structures =
        {
            // the last fuel stop on the county road, and the bus nobody waits for any more
            new Structure("fuel_stop", HarvestZone.Roadside, "GasStation", 0f, -61.5f, 180f, 14f, 10f, 5.3f, true),
            new Structure("bus_shelter", HarvestZone.Roadside, "BusShelter", -46f, -68.4f, 180f, 6f, 3f, 2.7f, false),

            // the homestead: farmhouse west, red barn north, workshop east of one yard, open to the lane in the south
            new Structure("farmhouse", HarvestZone.Homestead, "House_Farmhouse_1", -46.5f, -41f, 90f, 14f, 9f, 9.4f, true),
            new Structure("red_barn", HarvestZone.Homestead, "RedBarn", -36.5f, -27.3f, 180f, 14f, 10f, 9f, true, 4f),
            new Structure("workshop", HarvestZone.Homestead, "Barn", -21.2f, -41.5f, 270f, 12f, 8f, 8.1f, true),

            // the harvest fair: the festival tent, open to the square in the north and to the back lot in the south
            new Structure("fair_tent", HarvestZone.Fairground, "FestivalTent", -66f, 13.8f, 0f, 14f, 9f, 7f, true, 12f, 0f, true),

            // between fair and airstrip, the hangar mouth looks down the strip
            new Structure("flight_office", HarvestZone.Airstrip, "House_Single_2", -52f, 49.5f, 90f, 9f, 8f, 7.2f, true),
            new Structure("hangar", HarvestZone.Airstrip, "Hangar", -39f, 65.2f, 270f, 12f, 12f, 6f, true, 10f),
            new Structure("windmill", HarvestZone.Airstrip, "Windmill", -79f, 47.6f, 200f, 4f, 4f, 11f, false),

            new Structure("scrap_office", HarvestZone.Graveyard, "House_Single_3", 74f, 15.8f, 180f, 9f, 8f, 7.2f, true),

            // the Cathedral with its six silos: gates north and south, the nave is the short way through
            new Structure("cathedral", HarvestZone.Cathedral, "Cathedral", 6f, 58f, 0f, 22f, 14f, 24f, true, 4f, 0f, true),
            new Structure("silo_w1", HarvestZone.Cathedral, "GrainSilo", -22.5f, 49.8f, 0f, 7f, 7f, 16f, false),
            new Structure("silo_w2", HarvestZone.Cathedral, "GrainSilo", -22.5f, 58f, 0f, 7f, 7f, 16f, false),
            new Structure("silo_w3", HarvestZone.Cathedral, "GrainSilo", -22.5f, 66.2f, 90f, 7f, 7f, 16f, false),
            new Structure("silo_e1", HarvestZone.Cathedral, "GrainSilo", 25.2f, 50.2f, 180f, 7f, 7f, 16f, false),
            new Structure("silo_e2", HarvestZone.Cathedral, "GrainSilo", 25.2f, 58.2f, 180f, 7f, 7f, 16f, false),
            new Structure("silo_e3", HarvestZone.Cathedral, "GrainSilo", 25.2f, 66.2f, 180f, 7f, 7f, 16f, false),
        };

        public static readonly Road[] Roads =
        {
            // the county road along the south edge: fast, open and watched
            new Road("county_road", RoadKind.Street, 6f, -117f, -75f, -40f, -75f, -10f, -76.4f, 30f, -76f, 62f, -76.4f, 78f, -75.2f, 117f, -73.835f).WithVerge(1.2f),
            // into the yard, and around the farmhouse north past the fair
            new Road("farm_lane", RoadKind.Path, 4f, -34f, -74f, -34.5f, -60f, -33f, -45f),
            new Road("west_lane", RoadKind.Path, 3.5f, -34f, -54f, -49f, -54f, -55.6f, -49.5f, -55.6f, -26f, -49f, -14f, -43f, -4f, -35.2f, 2f, -35.2f, 38f, -27f, 41.5f, -15f, 42.5f),
            // to the fair: the back way from the south, and through the gate from the lane; they meet in the square
            new Road("fair_path", RoadKind.Path, 2.6f, -44.5f, -6.5f, -50f, 0f, -51f, 6f, -53.5f, 13f, -56f, 20f),
            new Road("fair_lane", RoadKind.Path, 2.6f, -35.2f, 26f, -53f, 26f),
            new Road("strip_track", RoadKind.Path, 3.5f, -35.2f, 38f, -36f, 48f, -39f, 53.5f, -47f, 56.6f, -52f, 62f),
            // south of the wheat to the graveyard, then north to the grain yard
            new Road("south_track", RoadKind.Path, 4f, -28.8f, -34.6f, -25f, -30.8f, -12f, -28f, 10f, -27.5f, 24f, -25.5f, 34f, -19.5f, 38.3f, -12f),
            new Road("east_lane", RoadKind.Path, 4f, 38.3f, -12f, 38.6f, 8f, 37f, 26f, 31.5f, 36f, 27f, 42f),
            new Road("graveyard_west", RoadKind.Path, 3.5f, 38.5f, 4.5f, 47f, 5f, 53f, 5f),
            // the long way round in the east
            new Road("canal_road", RoadKind.Path, 4f, 72.5f, -74f, 77f, -62f, 77f, -32f, 71f, -21.5f, 63.5f, -15.5f, 63f, -6f),
            // to the threshing floor: from the graveyard and from the grain yard, both through the tall ring
            new Road("reaper_south", RoadKind.Path, 2.6f, 64f, 12f, 64f, 24f, 61.5f, 34f, 58.5f, 40f, 58f, 46f),
            new Road("reaper_west", RoadKind.Path, 2.6f, 29.5f, 43.5f, 38f, 49f, 46f, 54f),
            // the service way to the middle of the pivot field
            new Road("pivot_road", RoadKind.Path, 2.6f, 46f, -74f, 46f, -49f),
            // footpaths through the Golden Sea, they meet in the crop circle
            new Road("sea_path_sw", RoadKind.Path, 1.6f, -25.5f, -30.5f, -24f, -20f, -17f, -9f, -4f, 4.5f),
            new Road("sea_path_ne", RoadKind.Path, 1.6f, 3.5f, 12f, 13f, 19f, 23f, 27.5f, 36.5f, 30f),
            new Road("sea_path_nw", RoadKind.Path, 1.6f, -4f, 12f, -13f, 21f, -21f, 31f, -28f, 41f),
        };

        public static readonly Patch[] Patches =
        {
            new Patch("forecourt", PatchKind.Asphalt, -11f, -72f, 22f, 5.2f),
            new Patch("farmyard", PatchKind.Paving, -40.5f, -46.5f, 14f, 12f),
            new Patch("garden", PatchKind.Garden, -66f, -49f, 8.5f, 9f),
            new Patch("stubble", PatchKind.Field, -13f, -54.5f, 32f, 23.5f),
            new Patch("grain_yard", PatchKind.Paving, -16f, 37f, 45f, 9.4f),
            new Patch("precinct", PatchKind.Asphalt, -28f, 46.4f, 57f, 22.6f),
            new Patch("loading_yard", PatchKind.Paving, -20f, 69f, 44f, 6.6f),
            new Patch("scrapyard", PatchKind.Asphalt, 46.5f, -14f, 34f, 36.5f),
            new Patch("fair", PatchKind.Field, FairGround.x, FairGround.y, FairGround.width, FairGround.height),
            new Patch("fair_square", PatchKind.Paving, -63f, 19.6f, 11.4f, 9.6f),
            new Patch("airstrip", PatchKind.Garden, -78f, 58.5f, 31f, 13f),
        };

        // the irrigation pond in the west: nobody crosses it. What is seen is its shore (PondShore), inside this area
        public static readonly SuburbsLayout.Blocker[] Blockers = { new SuburbsLayout.Blocker("pond", -80f, -12f, 16f, 10f) };

        // A point on the edge of the pond (radians around its middle), by meters further out: round corners, no straight bank.
        public static Vector2 PondShore(float angle, float by)
        {
            Rect area = Blockers[0].Area;
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            float round = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), 3.2f) + Mathf.Pow(Mathf.Abs(s), 3.2f), -1f / 3.2f);
            float bays = 0.95f + 0.03f * Mathf.Sin(3f * angle + 0.7f) + 0.02f * Mathf.Sin(5f * angle + 2f);
            return area.center + new Vector2(c * (area.width * 0.5f * bays + by), s * (area.height * 0.5f * bays + by)) * round;
        }

        public static bool InPond(Vector2 p)
        {
            Rect area = Blockers[0].Area;
            Vector2 d = p - area.center;
            return area.Contains(p) && d.sqrMagnitude < (PondShore(Mathf.Atan2(d.y / area.height, d.x / area.width), 0f) - area.center).sqrMagnitude;
        }

        // the grain spur: from its buffer stop past the loading yard and out to the north-east
        public static readonly Vector2[] Rails = { new Vector2(-26f, 78f), new Vector2(30f, 78f), new Vector2(37f, 80f), new Vector2(73f, 110f) };

        // Fences, walls and hedges in straight lines; the gaps are the gates.
        public static readonly WallLine[] Walls =
        {
            // the scrapyard: gates west, south and north
            W("Fence_Wire", 46f, -15f, 60f, -15f), W("Fence_Wire", 67f, -15f, 81f, -15f), W("Fence_Wire", 81f, -15f, 81f, 23f), W("Fence_Wire", 81f, 23f, 67f, 23f),
            W("Fence_Wire", 61f, 23f, 46f, 23f), W("Fence_Wire", 46f, 23f, 46f, 9f), W("Fence_Wire", 46f, 1f, 46f, -15f),
            // the hen yard, gate to the lane
            W("Fence_Wood", -67f, -37f, -59f, -37f), W("Fence_Wood", -67f, -37f, -67f, -29f), W("Fence_Wood", -67f, -29f, -59f, -29f), W("Fence_Wood", -59f, -37f, -59f, -34f),
            // kitchen garden
            W("Fence_Wood", -66.4f, -49.6f, -57.6f, -49.6f), W("Fence_Wood", -66.4f, -49.6f, -66.4f, -39.6f),
            // the orchard along the lane, two gaps
            W("Wall_Stone", -68.5f, -56f, -76f, -56f), W("Wall_Stone", -64f, -20f, -64f, -26f), W("Wall_Stone", -68f, -14.6f, -80f, -14.6f),
            // pasture between lane and fair
            W("Fence_Rural", -62f, -14f, -62f, -2f), W("Fence_Rural", -62f, -2f, -53f, -2f), W("Fence_Rural", -62f, -23f, -62f, -17f),
            // the fair: open to the north and west, the gate in the east, a gap for the path in the south
            W("Fence_Rural", -38.2f, 3.8f, -38.2f, 21.4f), W("Fence_Rural", -38.2f, 30.6f, -38.2f, 41.4f), W("Fence_Rural", -75f, 3.8f, -55f, 3.8f), W("Fence_Rural", -46.6f, 3.8f, -38.2f, 3.8f),
            // the grain yard: stone wall towards the wheat, three gaps
            W("Wall_Stone", -12f, 36.4f, -2f, 36.4f), W("Wall_Stone", 6f, 36.4f, 18f, 36.4f),
            // hedge behind the bus stop, and along the fuel stop's back lot
            W("Hedge", -52f, -64.4f, -40f, -64.4f), W("Hedge", 10.6f, -66f, 10.6f, -56f),
            // the old boundary of the pivot field
            W("Fence_Rural", 20f, -66f, 20f, -57f), W("Fence_Rural", 72.8f, -56f, 72.8f, -38f),
        };

        public static readonly Exit[] Exits =
        {
            new Exit("county_road", "County Road", 76f, -72f, ExitRule.Always, 0f, 30f, 60f),
            // the train is loaded first
            new Exit("grain_train", "Grain Train", 30f, 74f, ExitRule.OpensAfter, 300f, 35f, 85f),
            // the pilot lands when somebody calls, and everybody hears it
            new Exit("airstrip", "Crop Duster", -70f, 66f, ExitRule.CallIn, 0f, 30f, 75f),
        };

        public static readonly Place[] QuestPlaces =
        {
            new Place("h_farmhouse", -46f, -40f, 5f), new Place("h_barn", -36f, -26f, 6f), new Place("h_crop_circle", 0f, 8f, 5f), new Place("h_pivot", 46f, -46f, 5f),
            new Place("h_fair", -57f, 23f, 5f), new Place("h_graveyard", 62f, 4f, 8f), new Place("h_hangar", -40f, 66f, 6f), new Place("h_windmill", -74f, 52f, 4f),
            new Place("h_cathedral", 6f, 58f, 8f), new Place("h_threshing_floor", 58f, 58f, 10f), new Place("h_fruit_stand", -60f, -62f, 4f),
        };

        public static readonly Squad[] Squads =
        {
            // a late breakfast at the fruit stand
            new Squad("fruit_stand", HarvestZone.Roadside, -53.5f, -58.8f, false, M(EnemyRoster.Scavenger, 2)).Camp(),
            new Squad("fuel_stop", HarvestZone.Roadside, 1f, -70f, false, M(EnemyRoster.Raider), M(EnemyRoster.Scavenger), M(EnemyRoster.Bomber)),
            // who takes the road all the way has to get past them
            new Squad("road_block", HarvestZone.Roadside, 55f, -75f, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Raider)),
            // through the yard, around the barn and back past the garden
            new Squad("farm", HarvestZone.Homestead, -33f, -42f, false, M(EnemyRoster.Shotgunner), M(EnemyRoster.Scavenger, 2)).Patrol(-33f, -42f, -26.5f, -32.8f, -14f, -30f, -26.5f, -32.8f, -34f, -53f, -54.6f, -49.5f, -55f, -28f, -54.6f, -49.5f, -34f, -53f),
            // hunters on the footpaths, only their heads show
            new Squad("sea_hunters", HarvestZone.GoldenSea, 9f, 16f, false, M(EnemyRoster.Raider), M(EnemyRoster.Stormer)).Patrol(0f, 11.8f, 23f, 27.5f, 0f, 11.8f, -3f, 5.5f, -24f, -20f, -4f, 4f, -13f, 21f),
            // the stand overlooks the west half of the wheat
            new Squad("sea_stand", HarvestZone.GoldenSea, -21f, 12f, false, M(EnemyRoster.Marksman), M(EnemyRoster.Scavenger)),
            new Squad("pivot", HarvestZone.PivotField, 48.5f, -53f, false, M(EnemyRoster.Scavenger, 2), M(EnemyRoster.Shotgunner)).Patrol(46f, -53f, 46f, -71f, 46f, -53f, 53f, -42f, 46f, -38f, 39f, -42f),
            // through the lanes: past the stalls, down to the carousel, up to the wheel and home behind the stalls
            new Squad("fair_patrol", HarvestZone.Fairground, -47f, 25.4f, false, M(EnemyRoster.Stormer), M(EnemyRoster.Scavenger)).Patrol(-47f, 25.4f, -54f, 21.4f, -53.4f, 13f, -51.6f, 9f, -53.4f, 13f, -60f, 30.5f, -57f, 40f, -47f, 36f),
            // they sleep between the tables, the fire is still warm
            new Squad("fair_square", HarvestZone.Fairground, -61.4f, 24f, false, M(EnemyRoster.Shotgunner), M(EnemyRoster.Raider), M(EnemyRoster.Bomber)).Camp(),
            new Squad("graveyard", HarvestZone.Graveyard, 60.5f, 8f, false, M(EnemyRoster.Shotgunner), M(EnemyRoster.Raider), M(EnemyRoster.Bomber)).Patrol(60.5f, 8f, 64f, 20f, 60.5f, 8f, 50f, 5f, 62.5f, -2f, 63.5f, -12f, 66f, 1f),
            new Squad("hangar", HarvestZone.Airstrip, -47.5f, 63.5f, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Raider), M(EnemyRoster.Bomber)),
            new Squad("strip", HarvestZone.Airstrip, -62f, 53.5f, false, M(EnemyRoster.Raider), M(EnemyRoster.Marksman)).Patrol(-62f, 53.5f, -72f, 55f, -69f, 69f, -64.4f, 60f, -48f, 58f),
            new Squad("grain_yard", HarvestZone.Cathedral, 6f, 45.5f, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Raider), M(EnemyRoster.Marksman)),
            // the congregation
            new Squad("nave", HarvestZone.Cathedral, 6f, 60f, false, M(EnemyRoster.Stormer), M(EnemyRoster.Shotgunner), M(EnemyRoster.Raider)),
            new Squad("train", HarvestZone.Cathedral, 14f, 73f, false, M(EnemyRoster.Raider, 2), M(EnemyRoster.Rifleman)).Patrol(14f, 73f, -12f, 72.5f, 5f, 67.5f, 28f, 71.5f),
            // nobody stands with the Reaper, only the scarecrows watch
            new Squad("reaper", HarvestZone.ThreshingFloor, BossHome.x, BossHome.z, true, M(EnemyRoster.Reaper)),

            // only in some raids (Variants)
            new Squad("camp_orchard", HarvestZone.Homestead, -72f, -36.5f, false, M(EnemyRoster.Raider), M(EnemyRoster.Scavenger)).Camp().Optional("camp_orchard"),
            new Squad("camp_bales", HarvestZone.Roadside, 6f, -41f, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Scavenger)).Camp().Optional("camp_bales"),
        };

        // What only some raids have (RaidVariety): two camps, a barricade on each side of the wheat, a robbed convoy, the
        // harvest table on the airstrip, one stash hidden in the Golden Sea and one at the edge of the map.
        public static readonly MapVariant[] Variants =
        {
            new MapVariant("camp_orchard", 0.5f), new MapVariant("camp_bales", 0.5f), new MapVariant("camp_pond", 0.45f),
            new MapVariant("block_east", 0.5f), new MapVariant("block_west", 0.45f), new MapVariant("convoy", 0.4f), new MapVariant("harvest_table", 0.35f),
            new MapVariant("stash_sea_west", 1f, "stash_sea"), new MapVariant("stash_sea_east", 1f, "stash_sea"),
            new MapVariant("stash_sunflowers", 1f, "stash_edge"), new MapVariant("stash_pump", 1f, "stash_edge"),
        };

        public static readonly ContainerSpot[] Containers =
        {
            // roadside: behind the fruit stand, at the bus stop, around the tipped truck, in and behind the fuel stop
            C("SupplyCrate", HarvestZone.Roadside, -63.6f, -58.4f), C("Suitcase", HarvestZone.Roadside, -41.6f, -69f), C("DuffelBag", HarvestZone.Roadside, -20.5f, -71.2f),
            C("ScrapPile", HarvestZone.Roadside, -15.5f, -79.8f), C("Toolbox", HarvestZone.Roadside, -4.6f, -58.4f), C("MedicalBox", HarvestZone.Roadside, 0.84f, -61.64f, 0f),
            C("Footlocker", HarvestZone.Roadside, -9.4f, -57f), C("AmmoCan", HarvestZone.Roadside, 58.5f, -71.2f), C("DuffelBag", HarvestZone.Roadside, 61.5f, -79.8f),
            C("Footlocker", HarvestZone.Roadside, -77.5f, -79.8f),
            // inside the bale fort on the stubble, and the cart left between the rows
            C("SupplyCrate", HarvestZone.Roadside, 5f, -36.4f, 180f), C("ScrapPile", HarvestZone.Roadside, -7.5f, -47.5f), C("Footlocker", HarvestZone.Roadside, 16.5f, -50.5f),

            // homestead: farmhouse, barn (hayloft side and the corner behind the gate), workshop, hen yard, garden, orchard
            C("MedicalBox", HarvestZone.Homestead, -50.14f, -46.76f, 90f), C("Suitcase", HarvestZone.Homestead, -50.14f, -38.48f, 90f), C("SupplyCrate", HarvestZone.Homestead, -31.4f, -24.2f),
            C("Toolbox", HarvestZone.Homestead, -41.7f, -26.4f), C("AmmoCan", HarvestZone.Homestead, -31.2f, -30.4f), C("Toolbox", HarvestZone.Homestead, -20.2f, -44f),
            C("SupplyCrate", HarvestZone.Homestead, -22.2f, -38f), C("Footlocker", HarvestZone.Homestead, -65.2f, -30.6f), C("Footlocker", HarvestZone.Homestead, -58.6f, -51.6f),
            C("Suitcase", HarvestZone.Homestead, -76.5f, -49.5f), C("DuffelBag", HarvestZone.Homestead, -59.5f, -20.5f),

            // the wheat: what lies in the crop circle, under the stand, in the combine's lane and in the nests nobody sees from outside
            C("WeaponCase", HarvestZone.GoldenSea, 2.4f, 10.2f), C("AmmoCan", HarvestZone.GoldenSea, -19.2f, 14.6f), C("Toolbox", HarvestZone.GoldenSea, 5.6f, -14.6f),
            C("Footlocker", HarvestZone.GoldenSea, 19.4f, 0f), C("DuffelBag", HarvestZone.GoldenSea, -10.4f, -16.6f), C("MedicalBox", HarvestZone.GoldenSea, 17.6f, 27.8f),
            C("AmmoCan", HarvestZone.GoldenSea, 28.8f, 24.5f),

            // the pivot field: at the pump in the middle, beside the inner wheel track (the arm rolls over what lies in it), at the pump house and the wreck in the corners
            C("MedicalBox", HarvestZone.PivotField, 43.6f, -44f), C("Toolbox", HarvestZone.PivotField, 48.4f, -48.2f), C("DuffelBag", HarvestZone.PivotField, 60.2f, -45.6f),
            C("SupplyCrate", HarvestZone.PivotField, 31.8f, -46.6f), C("SupplyCrate", HarvestZone.PivotField, 68.2f, -66.2f), C("Suitcase", HarvestZone.PivotField, 68.6f, -24.6f),
            C("ScrapPile", HarvestZone.PivotField, 23.5f, -66.5f),

            // the fair: the best at the far end of the tent, a little something under the edge of the carousel
            C("WeaponCase", HarvestZone.Fairground, -71.4f, 11.4f, 90f), C("SupplyCrate", HarvestZone.Fairground, -60.8f, 11f), C("DuffelBag", HarvestZone.Fairground, -70.6f, 6.4f),
            C("AmmoCan", HarvestZone.Fairground, -41.2f, 15.5f), C("SupplyCrate", HarvestZone.Fairground, -59.8f, 21f), C("Footlocker", HarvestZone.Fairground, -49.6f, 33f),
            C("MedicalBox", HarvestZone.Fairground, -55.4f, 37f), C("ScrapPile", HarvestZone.Fairground, -73f, 30.6f), C("Footlocker", HarvestZone.Fairground, -41.4f, 38.6f),
            C("AmmoCan", HarvestZone.Fairground, -50.5f, 17.5f), C("Suitcase", HarvestZone.Fairground, -56.4f, 5.8f),

            // the graveyard: in the office, in the cabs and between the wrecks
            C("WeaponCase", HarvestZone.Graveyard, 72.85f, 18.94f, 180f), C("Toolbox", HarvestZone.Graveyard, 76.16f, 12.66f, 0f), C("SupplyCrate", HarvestZone.Graveyard, 48.2f, 19.8f),
            C("Toolbox", HarvestZone.Graveyard, 78.6f, -1.6f), C("DuffelBag", HarvestZone.Graveyard, 70.6f, -12.8f), C("ScrapPile", HarvestZone.Graveyard, 47.9f, -2.2f),
            C("ScrapPile", HarvestZone.Graveyard, 66.8f, 9f), C("AmmoCan", HarvestZone.Graveyard, 55f, 11.2f), C("MedicalBox", HarvestZone.Graveyard, 56f, -12.9f),

            // the airstrip: hangar, office, the plane's hold, under the windmill, a hole in the sunflowers
            C("SupplyCrate", HarvestZone.Airstrip, -35.4f, 61.4f), C("Toolbox", HarvestZone.Airstrip, -36f, 69f), C("WeaponCase", HarvestZone.Airstrip, -34.8f, 65.4f, 270f),
            C("MedicalBox", HarvestZone.Airstrip, -49.72f, 53.14f, 180f), C("Footlocker", HarvestZone.Airstrip, -55.14f, 47.77f, 90f), C("DuffelBag", HarvestZone.Airstrip, -62f, 69.6f),
            C("Suitcase", HarvestZone.Airstrip, -78.4f, 53.4f), C("AmmoCan", HarvestZone.Airstrip, -45.4f, 78f),

            // the Cathedral: the offerings before the idol, the sacks in the west aisle, the yard and the train
            C("WeaponCase", HarvestZone.Cathedral, 14.4f, 57.7f, 270f), C("SupplyCrate", HarvestZone.Cathedral, 14.4f, 60.2f, 270f), C("MedicalBox", HarvestZone.Cathedral, -2.2f, 53.8f),
            C("SupplyCrate", HarvestZone.Cathedral, -3.2f, 62.8f), C("DuffelBag", HarvestZone.Cathedral, -1.8f, 57.2f), C("Toolbox", HarvestZone.Cathedral, -13.4f, 38.4f),
            C("AmmoCan", HarvestZone.Cathedral, 20.8f, 45f), C("SupplyCrate", HarvestZone.Cathedral, -9.5f, 74.4f), C("DuffelBag", HarvestZone.Cathedral, 11f, 74.5f),
            C("Footlocker", HarvestZone.Cathedral, 29.6f, 62.2f), C("Suitcase", HarvestZone.Cathedral, -27.6f, 62f),

            // the threshing floor: what the Reaper took, laid out at the edge of his circle
            C("WeaponCase", HarvestZone.ThreshingFloor, 58f, 69.6f, 180f), C("WeaponCase", HarvestZone.ThreshingFloor, 69.4f, 58f, 270f), C("SupplyCrate", HarvestZone.ThreshingFloor, 66f, 66.2f, 225f),
            C("MedicalBox", HarvestZone.ThreshingFloor, 50.2f, 66f, 135f), C("DuffelBag", HarvestZone.ThreshingFloor, 66f, 49.8f, 315f),

            // only in some raids (Variants)
            C("DuffelBag", HarvestZone.Homestead, -75.5f, -35f, 0f, "camp_orchard"), C("AmmoCan", HarvestZone.Homestead, -70.6f, -39.6f, 0f, "camp_orchard"),
            C("AmmoCan", HarvestZone.Roadside, 8.6f, -44.6f, 0f, "camp_bales"),
            C("SupplyCrate", HarvestZone.Homestead, -60.4f, -9.8f, 0f, "camp_pond"), C("AmmoCan", HarvestZone.Graveyard, 42.6f, 14f, 0f, "block_east"),
            C("AmmoCan", HarvestZone.GoldenSea, -31.6f, 19.4f, 0f, "block_west"), C("SupplyCrate", HarvestZone.GoldenSea, 5.4f, -24.6f, 0f, "convoy"), C("Suitcase", HarvestZone.GoldenSea, -4.4f, -31.2f, 0f, "convoy"),
            C("MedicalBox", HarvestZone.Airstrip, -66f, 61.6f, 0f, "harvest_table"),
            C("WeaponCase", HarvestZone.GoldenSea, -27f, 3f, 0f, "stash_sea_west"), C("WeaponCase", HarvestZone.GoldenSea, 25f, 12f, 0f, "stash_sea_east"),
            C("WeaponCase", HarvestZone.Airstrip, -64f, 78.4f, 0f, "stash_sunflowers"), C("WeaponCase", HarvestZone.PivotField, 80.4f, -67f, 0f, "stash_pump"),
        };

        // The story spots; HarvestDressing adds the rest.
        public static readonly Prop[] Props =
        {
            // 1 breakfast at the fruit stand: the bus passengers never got further
            P("FruitStand", -60f, -58.4f, 180f), P("Crates_Stack", -56.7f, -57.4f, 10f), P("Campfire", -52f, -60.8f, 20f), P("Tent_Small", -49.6f, -57.4f, 200f), P("Car_Kombi", -65.5f, -66.5f, 78f),
            P("Billboard_Torn", -70.5f, -61.5f, 215f), P("Luggage_Pile", -50.4f, -65.9f, 30f), P("Mailbox_Row", -38.2f, -69.2f, 180f),
            // 2 the grain truck took the bend too fast, the road is half shut
            P("GrainTruck_Tipped", -21f, -75f, 12f), P("Cones", -27.5f, -74f), P("Cones", -26.5f, -77.4f, 40f), P("Wreck_Kombi", -14.6f, -77.6f, 115f),
            // 3 the fuel stop, siphoned dry
            P("Wreck_Pickup", -8f, -70.3f, 82f), P("JerryCans", 5.2f, -68.4f, 30f), P("Barrels_Group", 9.2f, -69f, 0f), P("Dumpster", -9.2f, -60.4f, 90f),
            // 4 the roadblock before the exit
            P("Roadblock", 50f, -77.9f, 80f), P("Roadblock", 50.4f, -73.4f, 100f), P("Sandbags", 53.6f, -78.6f, 70f), P("Sandbags", 58.6f, -73f, 0f), P("FireBarrel", 57.6f, -78.2f), P("Wreck_Burned", 66.5f, -79.4f, 80f),
            // 5 the bale fort: children built it, somebody else holds it now
            P("BaleStack", 5f, -34.2f, 0f), P("BaleStack", 0.6f, -38f, 90f), P("BaleStack", 9.4f, -38f, 90f), P("RoundBale", 1f, -43.6f, 20f), P("Toys_Pile", 7.2f, -36f, 30f),
            P("RoundBale", -9.5f, -36f, 60f), P("RoundBale", -10f, -52f, 10f), P("RoundBale", 14.5f, -36.4f, 100f), P("RoundBale", 16f, -44f, 45f), P("RoundBale", 0f, -51.5f, 80f),
            P("RoundBale", -5.6f, -42.6f, 30f), P("RoundBale", 9f, -50.4f, 0f), P("HayCart", -7f, -50.2f, 40f),

            // 6 the yard: the tractor still in the way, washing on the line, the pump over the well
            P("Tractor", -37.2f, -36.6f, 60f), P("Well", -30f, -41.6f), P("SeedDrill", -14.2f, -45.6f, 90f), P("Plow", -14.2f, -39.4f, 20f), P("FuelTank", -27.6f, -49f, 90f),
            P("Clothesline_Colorful", -60.6f, -38.2f, 0f), P("ChickenCoop", -63.8f, -33f, 90f), P("Trough", -61f, -30.6f, 0f), P("Greenhouse_Broken", -61.8f, -53.4f, 0f), P("Workbench", -24.6f, -49.2f, 180f),
            P("Fridge_Dumped", -48.6f, -31f, 200f), P("Bike_KidsFallen", -38.4f, -49.6f, 40f),
            // 7 three graves under the orchard wall, the fourth is open
            P("Grave_Cross", -80f, -52.4f), P("Grave_Cross", -78.2f, -52.4f), P("Grave_Cross", -76.4f, -52.4f), P("Lantern_Post", -74.6f, -53f, 180f),
            // 8 the pond: somebody fished here
            P("Bench", -62.8f, -5.6f, 270f), P("Hunting_Stand", -71f, -0.4f, 180f), P("Trough", -57f, -11f, 60f),

            // 9 the row of scarecrows (between two lanes of the runaway combine, CombineRun), all with their eyes on the circle; one has turned around
            P("Scarecrow_A", -25f, 24.5f, 123f), P("Scarecrow_B", -18.6f, 24.5f, 132f), P("Scarecrow_A", -8f, 24.5f, 154f), P("Scarecrow_C", 0f, 24.5f, 180f), P("Scarecrow_B", 9f, 24.5f, 209f),
            P("Scarecrow_A", 15f, 24.5f, 222f), P("Scarecrow_B", 27f, 24.5f, 60f),
            // 10 the driver of the combine stepped out for a minute; the tractor went looking for him
            P("Combine_Wreck_A", -1.5f, -13f, 270f), P("Tractor", 17f, 0.4f, 205f), P("Hunting_Stand", -21.6f, 15f, 200f), P("Picnic_Set", 19.4f, 27f, 20f), P("Mattress", -12f, -17.4f, 30f),

            // 11 the pump house of the pivot, the pick-up that ran out of road
            P("Shed", 65f, -67.4f, 0f), P("FuelTank", 69.4f, -69.8f, 0f), P("Barrels_Group", 62f, -69.4f, 20f), P("Wreck_Pickup", 69.4f, -28.4f, 150f), P("Trash_Burnt", 25.4f, -68f),

            // 12 the harvest fair that never opened: gate, stalls along the lane, the crown in the square, tables before the tent.
            // Carousel and wheel are its two ends; the wheel stands in the north-west, so for the camera it covers the empty strip behind the fair
            P("FairGate", -38.2f, 26f, 90f), P("TicketBooth", -40.4f, 31.6f, 180f), P("FairStall_A", -45f, 30.6f, 180f), P("FairStall_B", -49.6f, 30.6f, 180f), P("FairStall_C", -54.2f, 30.6f, 180f),
            P("FairStall_C", -44.4f, 19.8f, 0f), P("FairStall_A", -50.4f, 19.8f, 0f), P("LightChain", -42.2f, 25.4f, 90f), P("LightChain", -51.9f, 25.4f, 90f), P("LightChain", -66f, 24.9f, 0f),
            P("HarvestCrown", -57f, 26.8f, 0f), P("FerrisWheel", -68f, 37.6f, 180f), P("TicketBooth", -58.6f, 34.4f, 180f), P("Carousel", -44f, 10.4f, 0f), P("HighStriker", -65.4f, 29.2f, 180f),
            P("BeerTable", -71.2f, 22.4f, 0f), P("BeerTable_Tipped", -67.6f, 21.8f, 25f), P("BeerTable", -64.6f, 23f, 90f), P("BeerTable", -47.4f, 22.8f, 0f), P("BeerTable_Tipped", -47.6f, 28.3f, 0f),
            P("BeerTable_Tipped", -63.2f, 14.4f, 70f), P("BeerTable", -69.2f, 13.8f, 90f), P("Campfire", -62.4f, 26.6f, 0f), P("Scarecrow_C", -60.2f, 28.2f, 170f), P("Lantern_Post", -54f, 23.6f, 270f),
            P("Lantern_Post", -61.4f, 19.2f, 0f), P("BaleStack", -63.8f, 6.2f, 0f), P("HayCart", -58.3f, 8.4f, 78f), P("Crates_Stack", -53.6f, 33.4f, 0f), P("Barrels_Group", -44.8f, 34.4f, 0f),
            P("Cart_Overturned", -73.4f, 27.2f, 40f), P("RoundBale", -69.4f, 31f, 30f), P("RoundBale", -73.8f, 23.6f, 80f), P("RoundBale", -46.4f, 39.6f, 70f), P("RoundBale", -40f, 36.2f, 10f), P("Toys_Pile", -47.4f, 16.9f, 0f), P("Bench", -50f, 13.6f, 270f),

            // 13 the graveyard: they stand in rows, as if they waited for the season
            P("Combine_Wreck_B", 51.2f, -8.6f, 12f), P("Combine_Wreck_A", 57.9f, -6.6f, 352f), P("Combine_Wreck_C", 69.6f, -6.6f, 340f), P("Combine_Wreck_B", 76.4f, -8f, 8f),
            P("Combine_Wreck_C", 52.4f, 15.6f, 82f), P("Combine_Wreck_A", 73.4f, 4.6f, 94f), P("Tractor", 58.8f, 13f, 25f), P("Plow", 55f, 1.4f, 70f), P("SeedDrill", 67.1f, 16f, 85f),
            P("Crates_Stack", 60f, 21.2f, 0f), P("Barrels_Group", 48f, 11f, 0f), P("FireBarrel", 63.4f, 8.6f), P("Wreck_Flipped", 79.4f, 8f, 4f), P("Dumpster", 67.6f, 21f, 0f),

            // 14 the airstrip: a plane with room for one more
            P("CropDuster", -57f, 65f, 270f), P("Windsock", -65f, 57f), P("FuelTank", -50.6f, 70.2f, 90f), P("Barrels_Group", -53.6f, 57.6f, 90f), P("Couch_Outdoor", -45.2f, 49f, 90f), P("Fence_Wood", -57.4f, 56.4f, 0f),
            P("Workbench", -39f, 70f, 180f), P("Crates_Stack", -38f, 60.9f, 0f),

            // 15 the Cathedral: pews before the idol, the conveyor over the west yard, grain wagons on the spur
            P("Scarecrow_C", 15.8f, 58.2f, 270f), P("Bench", 10.2f, 55.6f, 90f), P("Bench", 10.2f, 60.8f, 90f), P("Bench", 8.6f, 55.6f, 90f), P("Bench", 8.6f, 60.8f, 90f),
            P("Lantern_Post", 16f, 56.6f, 270f), P("Lantern_Post", 16f, 59.8f, 270f), P("Haystack", 8.6f, 52.6f, 0f), P("Crates_Stack", 1.3f, 63.4f, 180f), P("Barrels_Group", -0.4f, 58.4f, 0f),
            P("ConveyorBridge", -12f, 58f, 180f), P("GrainWagon", -15f, 78f, 90f), P("GrainWagon", -5.4f, 78f, 90f), P("GrainWagon", 4.2f, 78f, 90f), P("GrainWagon", 21.6f, 78f, 90f),
            P("Combine", -10.4f, 48.8f, 100f), P("Tractor", 16.8f, 47.8f, 250f), P("Sandbags", 2.4f, 43.4f, 0f), P("Sandbags", 9.6f, 43.4f, 0f), P("Sandbags", 17.6f, 40.2f, 90f), P("Wreck_Van", -2f, 40f, 70f),
            P("Crates_Stack", -13.6f, 70f, 90f), P("Sandbags", 20f, 73.6f, 90f), P("FireBarrel", 8.6f, 70.4f), P("Haystack", 2f, 70f, 0f), P("Cart_Overturned", -18f, 73.4f, 30f),

            // 16 the threshing floor: the scarecrows watch, the bales are the only cover
            P("RoundBale", 63.4f, 63.2f, 45f), P("RoundBale", 52.6f, 63.4f, 135f), P("RoundBale", 63.6f, 52.6f, 135f), P("RoundBale", 52.4f, 52.8f, 45f), P("BaleStack", 58f, 66.6f, 0f), P("BaleStack", 66.8f, 58f, 90f),
            P("Scarecrow_A", 46.1f, 60.4f, 102f), P("Scarecrow_B", 48.2f, 65.6f, 128f), P("Scarecrow_A", 53.4f, 69.4f, 158f), P("Scarecrow_B", 62.6f, 69.4f, 202f), P("Scarecrow_A", 69.4f, 62.8f, 247f),
            P("Scarecrow_B", 69.2f, 53f, 294f), P("Scarecrow_A", 63.4f, 46.8f, 334f), P("Scarecrow_B", 51.6f, 47.6f, 32f),

            // only in some raids (Variants)
            P("Campfire", -73.6f, -33.6f, 0f, "camp_orchard"), P("Tent_Small", -76f, -39f, 60f, "camp_orchard"), P("FireBarrel", -69.6f, -34f, 0f, "camp_orchard"),
            P("Campfire", 4f, -43.8f, 0f, "camp_bales"), P("Tarp_Shelter", 10.8f, -46.8f, 300f, "camp_bales"), P("Sandbags", 1.4f, -46.4f, 0f, "camp_bales"),
            P("Tarp_Shelter", -58.6f, -5.6f, 200f, "camp_pond"), P("Campfire", -57.4f, -8.4f, 0f, "camp_pond"), P("JerryCans", -61f, -12.4f, 40f, "camp_pond"),
            P("Roadblock", 37.4f, 14.6f, 8f, "block_east"), P("Sandbags", 41.4f, 13f, 0f, "block_east"), P("Wreck_Burned", 43.2f, 18f, 20f, "block_east"),
            P("Roadblock", -36.2f, 20f, 0f, "block_west"), P("Sandbags", -33.4f, 21.2f, 0f, "block_west"), P("Cones", -34.6f, 17f, 0f, "block_west"),
            P("Wreck_Van", 2f, -28.4f, 70f, "convoy"), P("Wreck_Pickup", -5.6f, -27.6f, 110f, "convoy"), P("Luggage_Pile", -1.4f, -31.2f, 20f, "convoy"), P("Trash_Burnt", 6.8f, -29.6f, 0f, "convoy"),
            P("Workbench", -66f, 63.4f, 0f, "harvest_table"), P("Workbench", -63.9f, 63.4f, 0f, "harvest_table"), P("Scarecrow_A", -66f, 64.7f, 180f, "harvest_table"), P("Scarecrow_B", -64f, 64.7f, 180f, "harvest_table"), P("Lantern_Post", -62.2f, 63.4f, 270f, "harvest_table"),
            P("Mattress", -25.4f, 1.6f, 20f, "stash_sea_west"), P("Mattress", 26.6f, 13.4f, 70f, "stash_sea_east"),
            P("Tarp_Shelter", -66.4f, 79f, 100f, "stash_sunflowers"), P("Crates_Stack", 80.8f, -64.4f, 90f, "stash_pump"),
        };

        // ----- where no crop grows -----

        // A mown strip through a field.
        public readonly struct Lane
        {
            public readonly Vector2 From, To;
            public readonly float Width;

            public Lane(float x1, float z1, float x2, float z2, float width)
            {
                From = new Vector2(x1, z1);
                To = new Vector2(x2, z2);
                Width = width;
            }

            public bool Contains(Vector2 p)
            {
                Vector2 ab = To - From;
                float t = Mathf.Clamp01(Vector2.Dot(p - From, ab) / ab.sqrMagnitude);
                return (From + ab * t - p).sqrMagnitude <= Width * Width * 0.25f;
            }
        }

        public static readonly Lane[] Lanes =
        {
            // what the combine had mown when it stopped: two passes from the east edge
            new Lane(1f, -13f, 36f, -13f, 5.2f), new Lane(16f, -17.6f, 36f, -17.6f, 4.4f),
            // the tractor's tramlines
            new Lane(16.1f, 2f, 16.1f, 36f, 0.7f), new Lane(17.9f, 2f, 17.9f, 36f, 0.7f), new Lane(-28.9f, -24f, -28.9f, 36f, 0.7f), new Lane(-27.1f, -24f, -27.1f, 36f, 0.7f),
            // a way into the sunflowers that ends blind
            new Lane(-45.4f, 71f, -45.4f, 78f, 1.6f),
        };

        // the wheels of the pivot arm run in these circles
        public static readonly float[] PivotTracks = { 12f, 22f };
        public const float PivotTrackWidth = 1.2f;

        public static bool OnPivotTrack(Vector2 p)
        {
            float turn = (p - new Vector2(PivotCenter.x, PivotCenter.z)).magnitude;
            foreach (float track in PivotTracks)
                if (Mathf.Abs(turn - track) < PivotTrackWidth * 0.5f)
                    return true;
            return false;
        }

        // Hidden nests and room around what stands in the fields: x, z, radius.
        public static readonly Vector3[] Nests =
        {
            new Vector3(-26.2f, 2.4f, 2.4f), new Vector3(25.8f, 12.8f, 2.4f), new Vector3(-11.2f, -17.4f, 2.6f), new Vector3(18.7f, 27.2f, 2.4f),
            new Vector3(-65f, 78.6f, 3f), new Vector3(-45.4f, 78f, 1.8f), new Vector3(17f, 0.4f, 3.2f), new Vector3(-21f, 14f, 3f),
        };

        // Part of the pattern somebody pressed into the wheat: the round place, a ring, six satellites and their spokes.
        static bool InCropCircle(Vector2 p)
        {
            Vector2 d = p - new Vector2(CropCircle.x, CropCircle.z);
            float r = d.magnitude;
            if (r < 5f || r > 6.6f && r < 7.8f)
                return true;
            if (r > 14.2f)
                return false;
            for (int i = 0; i < 6; i++)
            {
                float a = (i * 60f + 30f) * Mathf.Deg2Rad;
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if ((d - way * 12f).sqrMagnitude < 4.4f)
                    return true;
                float along = Vector2.Dot(d, way);
                if (along > 7f && along < 12f && Mathf.Abs(d.x * way.y - d.y * way.x) < 0.45f)
                    return true;
            }
            return false;
        }

        // Bare lanes and spots inside the fields: no crop grows here, so nobody hides here.
        public static bool IsBare(float x, float z)
        {
            var p = new Vector2(x, z);
            if (InCropCircle(p))
                return true;
            foreach (Lane lane in Lanes)
                if (lane.Contains(p))
                    return true;
            if (OnPivotTrack(p))
                return true;
            foreach (Vector3 nest in Nests)
                if ((new Vector2(nest.x, nest.y) - p).sqrMagnitude < nest.z * nest.z)
                    return true;
            if (clearings == null)
                clearings = BuildClearings();
            foreach (Vector3 c in clearings)
                if ((new Vector2(c.x, c.y) - p).sqrMagnitude < c.z * c.z)
                    return true;
            foreach (Road road in fieldRoads)
                if (road.DistanceTo(p) < road.HalfWidth)
                    return true;
            var at = new Vector3(x, 0f, z);
            foreach (Structure s in fieldStructures)
                if (s.Inside(at, 0.8f))
                    return true;
            return false;
        }

        // what stands in or beside a field (x, z, radius): asked for every plant, so the rest of the map stays out
        static Vector3[] clearings;
        static Road[] fieldRoads;
        static Structure[] fieldStructures;

        static Vector3[] BuildClearings()
        {
            fieldRoads = System.Array.FindAll(Roads, r =>
            {
                for (float d = 0f; d < r.Length; d += 0.5f)
                {
                    r.Sample(d, out Vector2 at, out _);
                    if (TouchesField(at, r.HalfWidth))
                        return true;
                }
                return false;
            });
            fieldStructures = System.Array.FindAll(Structures, s => TouchesField(new Vector2(s.Center.x, s.Center.z), s.Size.magnitude * 0.5f + 0.8f));
            var spots = new List<Vector3>();
            foreach (ContainerSpot c in Containers)
                Add(c.X, c.Z, 1.1f);
            foreach (Prop prop in Props)
                Add(prop.X, prop.Z, HarvestKit.Info(prop.Piece).Radius + 0.3f);
            return spots.ToArray();

            void Add(float x, float z, float radius)
            {
                if (TouchesField(new Vector2(x, z), radius))
                    spots.Add(new Vector3(x, z, radius));
            }
        }

        static bool TouchesField(Vector2 p, float by)
        {
            foreach (Field f in Fields)
                if (f.Outer > 0f ? (p - f.Center).magnitude < f.Outer + by && (p - f.Center).magnitude > f.Inner - by
                    : p.x > f.Area.xMin - by && p.x < f.Area.xMax + by && p.y > f.Area.yMin - by && p.y < f.Area.yMax + by)
                    return true;
            return false;
        }

        // where reinforcements walk in from (RaidEscalation): road ends, the rails and the edges, away from the start
        public static readonly Vector2[] ReinforcementSpots =
        {
            new Vector2(80f, -48f), new Vector2(-28f, 80f), new Vector2(-80f, 44f), new Vector2(80f, 29f), new Vector2(30f, -80f), new Vector2(-66f, -17.5f),
        };

        // Containers of a zone with tier 1 or 2 get extra items from Loot_Tier<n>.
        public static int LootTier(HarvestZone zone)
        {
            switch (zone)
            {
                case HarvestZone.Roadside: return 0;
                case HarvestZone.Graveyard:
                case HarvestZone.Cathedral:
                case HarvestZone.ThreshingFloor: return 2;
                default: return 1;
            }
        }

        // How hard a zone is for veterans and champions (SquadTiers).
        public static float Difficulty(HarvestZone zone)
        {
            switch (zone)
            {
                case HarvestZone.Roadside: return 0.1f;
                case HarvestZone.Homestead: return 0.25f;
                case HarvestZone.GoldenSea: return 0.35f;
                case HarvestZone.PivotField:
                case HarvestZone.Fairground: return 0.4f;
                case HarvestZone.Airstrip: return 0.45f;
                case HarvestZone.Graveyard: return 0.5f;
                case HarvestZone.Cathedral: return 0.6f;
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

        // True inside a pond or a building nobody can enter.
        public static bool IsSolid(Vector3 p)
        {
            if (InPond(new Vector2(p.x, p.z)))
                return true;
            foreach (Structure s in Structures)
                if (!s.Enterable && s.Inside(p, 0f))
                    return true;
            return false;
        }
    }

    // The pieces only Harvest Fields has (tools/blender/make_harvest_kit.py, one FBX each in Folder) with the sizes agreed
    // in the design. Everything else comes from the Valeria and Suburbs kits; Info answers for all three.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HarvestKit
    {
        public const string Folder = "Assets/_Project/Art/Models/Harvest";

        public static readonly Dictionary<string, SuburbsKit.Piece> Props = Pieces();

        static Dictionary<string, SuburbsKit.Piece> Pieces()
        {
            var props = new Dictionary<string, SuburbsKit.Piece>();
            void Add(string name, float width, float depth, float height, bool solid = true) => props[name] = new SuburbsKit.Piece(name, width, depth, height, solid);

            Add("Cathedral", 22f, 14f, 24f);
            Add("GrainSilo", 7f, 7f, 16f);
            Add("ConveyorBridge", 14f, 2f, 12f);
            Add("Combine", 5.2f, 8f, 4f);
            Add("Combine_Wreck_A", 5.2f, 8f, 4f);
            Add("Combine_Wreck_B", 5.2f, 8f, 4f);
            Add("Combine_Wreck_C", 5.2f, 8f, 4f);
            Add("PivotArm", 3f, 24f, 4f, false);
            Add("RedBarn", 14f, 10f, 9f);
            Add("Hangar", 12f, 12f, 6f);
            Add("CropDuster", 11f, 8f, 3f);
            Add("Tractor", 2.4f, 4f, 2.6f);
            Add("GrainTruck_Tipped", 7f, 3f, 3f);
            Add("GrainWagon", 3f, 9f, 3.6f);
            Add("FruitStand", 4f, 2.5f, 2.6f);
            Add("ChickenCoop", 3f, 2.5f, 2.2f);
            Add("Scarecrow_A", 1.6f, 0.5f, 2.4f, false);
            Add("Scarecrow_B", 1.6f, 0.5f, 2.4f, false);
            Add("Scarecrow_C", 1.6f, 0.5f, 2.4f, false);
            Add("FestivalTent", 14f, 9f, 7f);
            Add("FerrisWheel", 14f, 6f, 16f);
            Add("Carousel", 9f, 9f, 6f);
            Add("FairStall_A", 4f, 2.5f, 3f);
            Add("FairStall_B", 4f, 2.5f, 3f);
            Add("FairStall_C", 4f, 2.5f, 3f);
            Add("TicketBooth", 2.2f, 2.2f, 3.2f);
            Add("HighStriker", 2f, 1.5f, 5f);
            Add("BeerTable", 2.2f, 1.8f, 0.8f);
            Add("BeerTable_Tipped", 2.2f, 2f, 1.1f);
            Add("HarvestCrown", 3f, 3f, 5f);
            // walked through and under: only their posts stand on the ground (Posts)
            Add("FairGate", 8f, 1f, 5f, false);
            Add("LightChain", 6f, 0.4f, 3.2f, false);
            Add("RoundBale", 1.6f, 1.6f, 1.6f);
            Add("BaleStack", 4f, 2f, 2.6f);
            Add("Plow", 2.4f, 3f, 1.4f);
            Add("SeedDrill", 3.4f, 2.4f, 1.6f);
            Add("FuelTank", 3f, 1.8f, 2.2f);
            Add("Windsock", 1.6f, 1.6f, 5f);
            return props;
        }

        // What of a piece stands on the ground (x, z, width, depth, before its turn): the posts of a gate, nothing of a bridge.
        public static Rect[] Footprint(string piece)
        {
            Vector3 size = Info(piece).Size;
            Rect Post(float x, float width) => new Rect(x - width * 0.5f, -size.z * 0.5f, width, size.z);
            switch (piece)
            {
                case "ConveyorBridge":
                case "PivotArm": return new Rect[0];
                case "FairGate": return new[] { Post(-3.25f, 1.5f), Post(3.25f, 1.5f) };
                case "LightChain": return new[] { Post(-2.9f, 0.2f), Post(2.9f, 0.2f) };
                default: return new[] { new Rect(-size.x * 0.5f, -size.z * 0.5f, size.x, size.z) };
            }
        }

        // What the halls bring along (local x, z, before the turn of the building): machines, pillars and heaps, the outer
        // walls as deep as they reach in. Props and containers stand beside it, not in it.
        public static Rect[] Fittings(string model)
        {
            Rect At(float x, float z, float width, float depth) => new Rect(x - width * 0.5f, z - depth * 0.5f, width, depth);
            switch (model)
            {
                case "Cathedral":
                    return new[]
                    {
                        // two walls, four pillars, the stairs, the lift, sacks twice, the big heap in two parts and the small one
                        At(-10.5f, 0f, 0.6f, 13.2f), At(10.5f, 0f, 0.6f, 13.2f), At(-5f, -3.3f, 0.7f, 0.7f), At(-5f, 3.3f, 0.7f, 0.7f), At(5f, -3.3f, 0.7f, 0.7f), At(5f, 3.3f, 0.7f, 0.7f),
                        At(-9.6f, -2.4f, 1.4f, 3.1f), At(-8.4f, -5.4f, 2.4f, 1.4f), At(-3.9f, -5.5f, 1.5f, 0.8f), At(-7f, 5.5f, 1.4f, 1.2f),
                        At(7.6f, -3.1f, 5f, 3.6f), At(8f, -5.2f, 3.6f, 1.4f), At(8.5f, 4.5f, 2.9f, 2.9f),
                    };
                case "Hangar":
                    return new[]
                    {
                        At(-5.7f, 0f, 0.8f, 11.6f), At(5.7f, 0f, 0.8f, 11.6f), At(0f, -5.5f, 11.4f, 0.4f),
                        At(-3.4f, -4.85f, 2.7f, 0.9f), At(-0.9f, -5f, 1f, 0.6f), At(3.55f, -4.5f, 1.4f, 1.5f), At(4.55f, 1.6f, 0.9f, 0.9f),
                    };
                default: return new Rect[0];
            }
        }

        public static bool Has(string piece) => Props.ContainsKey(piece);

        public static bool Known(string piece) => Has(piece) || ValeriaKit.Known(piece);

        public static SuburbsKit.Piece Info(string piece) => Props.TryGetValue(piece, out SuburbsKit.Piece own) ? own : ValeriaKit.Info(piece);

        public static string PathOf(string model) => Has(model) ? $"{Folder}/{model}.fbx" : ValeriaKit.Has(model) ? ValeriaKit.PathOf(model) : SuburbsKit.PathOf(model);
    }
}
