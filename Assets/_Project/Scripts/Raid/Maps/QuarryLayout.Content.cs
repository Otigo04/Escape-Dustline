using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;
using Member = Dustline.Raid.SuburbsLayout.Member;
using Prop = Dustline.Raid.ValeriaLayout.Prop;

namespace Dustline.Raid
{
    // Kestrel Quarry, what stands and who waits there: buildings, story spots, squads, crates, quest places, variants.
    public static partial class QuarryLayout
    {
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

        // A building: its model (QuarryKit). None is turned: doors look to -z, to the camera. With doors one can walk in.
        public sealed class Structure
        {
            public readonly string Id, Model;
            public readonly QuarryZone Zone;
            public readonly Vector3 Center;
            public readonly Vector2 Size;
            // the walls from outside, in local meters
            public readonly Rect Walls;
            public readonly Opening[] Doors;
            public bool Enterable => Doors.Length > 0;
            public int Level => LevelOf(Center);

            public Structure(string id, QuarryZone zone, string model, float x, float z, float width, float depth, Rect walls, params Opening[] doors)
            {
                Id = id;
                Zone = zone;
                Model = model;
                Center = On(x, z);
                Size = new Vector2(width, depth);
                Walls = walls;
                Doors = doors;
            }

            // True if the point lies inside the footprint, grown by margin on every side. Every level counts.
            public bool Inside(Vector2 p, float margin) =>
                Mathf.Abs(p.x - Center.x) <= Size.x * 0.5f + margin && Mathf.Abs(p.y - Center.z) <= Size.y * 0.5f + margin;

            public bool InRoom(Vector2 p) => Enterable && Walls.Contains(p - Flat(Center));

            public Vector3 Door(int i) => Center + new Vector3(Doors[i].At.x, 0f, Doors[i].At.y);

            public Vector3 RoomCenter => Center + new Vector3(Walls.center.x, 0f, Walls.center.y);

            // the way out of a door
            public Vector3 Front(int i)
            {
                Vector2 at = Doors[i].At - Walls.center;
                bool side = Mathf.Abs(at.x) / Walls.width > Mathf.Abs(at.y) / Walls.height;
                return side ? new Vector3(Mathf.Sign(at.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(at.y));
            }
        }

        // A squad keeps to one level: its waypoints lie on the level of its post.
        public sealed class Squad
        {
            public readonly string Id;
            public readonly QuarryZone Zone;
            public readonly Vector3 Position;
            public readonly bool Boss;
            public readonly Member[] Members;
            public SquadRoutine Routine { get; private set; } = SquadRoutine.Guard;
            public Vector3[] Waypoints { get; private set; } = new Vector3[0];
            // only in raids that roll this variant (RaidVariety), null = always there
            public string Variant { get; private set; }
            public int Level => LevelOf(Position);

            public Squad(string id, QuarryZone zone, float x, float z, bool boss, params Member[] members)
            {
                Id = id;
                Zone = zone;
                Position = On(x, z);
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
                    Waypoints[i] = On(xz[i * 2], xz[i * 2 + 1]);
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
            public readonly QuarryZone Zone;
            public readonly float X, Z, Yaw;
            // only in raids that roll this variant (RaidVariety), null = always there
            public readonly string Variant;

            public ContainerSpot(string model, QuarryZone zone, float x, float z, float yaw = 0f, string variant = null)
            {
                Model = model;
                Zone = zone;
                X = x;
                Z = z;
                Yaw = yaw;
                Variant = variant;
            }

            public Vector2 At => new Vector2(X, Z);
            // on the ground of its level; the builder lifts it onto the floor of a building
            public Vector3 Position => On(X, Z);
        }

        public readonly struct QuestSpot
        {
            public readonly string Id;
            public readonly Vector2 At;
            public readonly float Radius;
            public readonly int Floor;

            public QuestSpot(string id, float x, float z, int floor, float radius)
            {
                Id = id;
                At = new Vector2(x, z);
                Floor = floor;
                Radius = radius;
            }

            public Vector3 Position => On(At);
        }

        // A cone of crushed stone, poured by a belt or a truck (built by QuarryBuilder, no model).
        public readonly struct Heap
        {
            public readonly Vector3 Position;
            public readonly float Radius, Height;
            // the fine, pale one or the rough one
            public readonly bool Fine;

            public Heap(float x, float z, float radius, float height, bool fine)
            {
                Position = On(x, z);
                Radius = radius;
                Height = height;
                Fine = fine;
            }
        }

        // Ground that boots and wheels have worn: an ellipse without a road.
        public readonly struct Yard
        {
            public readonly string Id;
            public readonly Vector2 Center, Radius;

            public Yard(string id, float x, float z, float radiusX, float radiusZ)
            {
                Id = id;
                Center = new Vector2(x, z);
                Radius = new Vector2(radiusX, radiusZ);
            }

            public float Share(Vector2 p) => new Vector2((p.x - Center.x) / Radius.x, (p.y - Center.y) / Radius.y).magnitude;
        }

        static Member M(string prefab, int count = 1) => new Member(prefab, count);
        static Opening O(float x, float z, float width) => new Opening(x, z, width);
        static ContainerSpot C(string model, QuarryZone zone, float x, float z, float yaw = 0f, string variant = null) => new ContainerSpot(model, zone, x, z, yaw, variant);
        static Prop P(string piece, float x, float z, float yaw = 0f, string variant = null) => new Prop("Quarry_" + piece, x, z, yaw, variant);
        static Rect Box(float x1, float z1, float x2, float z2) => Rect.MinMaxRect(x1, z1, x2, z2);

        // ----- what stands -----

        public static readonly Structure[] Structures =
        {
            new Structure("weigh_house", QuarryZone.WeighStation, "Quarry_WeighHouse", -65f, -62f, 6f, 5f, Box(-2.75f, -1.9f, 2.75f, 2.25f), O(1.35f, -1.9f, 1.6f)),
            // two gates for the great trucks, a hole in the west wall
            new Structure("garage", QuarryZone.Garage, "Quarry_Garage", 4f, -66f, 20f, 12f, Box(-9.6f, -5.4f, 9.6f, 5.6f), O(-4.7f, -5.4f, 5f), O(4.7f, -5.4f, 5f), O(-9.6f, 1.9f, 1.8f)),
            new Structure("canteen", QuarryZone.Canteen, "Quarry_Canteen", -10f, 68.4f, 14f, 9f, Box(-6.55f, -2.65f, 6.55f, 4.2f), O(0.9f, -2.65f, 2.2f), O(6.55f, -0.9f, 1.8f)),
            // its steel gate stays shut: nobody gets in there but him
            new Structure("magazine", QuarryZone.Magazine, "Quarry_Magazine", 68f, 87.4f, 14f, 8f, Box(-7f, -4f, 7f, 4f)),
            new Structure("crusher", QuarryZone.CrusherPlant, "Quarry_Crusher", 60.5f, -56f, 9f, 8f, Box(-4.5f, -4f, 4.5f, 4f)),
            new Structure("control_hut", QuarryZone.CrusherPlant, "Quarry_ControlHut", 58.4f, -46f, 4f, 4f, Box(-2f, -2f, 2f, 2f)),
            new Structure("screen_tower", QuarryZone.CrusherPlant, "Quarry_ScreenTower", 72f, -56f, 6f, 6f, Box(-3f, -3f, 3f, 3f)),
            // the ropeway: its station on the rim, the unloading frame in the pit
            new Structure("cable_top", QuarryZone.CableStation, "Quarry_CableTop", -60.3f, 59.7f, 9f, 8f, Box(-4.5f, -4f, 4.5f, 4f)),
            new Structure("cable_end", QuarryZone.PitFloor, "Quarry_CableEnd", -14.3f, -25f, 5f, 5f, Box(-2.5f, -2.5f, 2.5f, 2.5f)),
        };

        public static readonly Yard[] Yards =
        {
            new Yard("weigh", -66f, -70f, 16f, 13f), new Yard("garage", 4f, -76f, 20f, 7f), new Yard("wheel", -4f, -22f, 18f, 11f), new Yard("crusher", 52f, -56f, 28f, 15f),
            new Yard("beach", -30f, -47f, 10f, 5f), new Yard("drill", -20f, 34f, 16f, 8f), new Yard("statue", 38f, 6f, 9f, 13f), new Yard("cable", -62f, 58f, 11f, 9f),
            new Yard("canteen", -11f, 60f, 13f, 6f), new Yard("arena", 68f, 66f, 19f, 18f), new Yard("lookout", 57f, 10f, 5f, 5f),
        };

        public static readonly Heap[] Heaps =
        {
            // what the screens let through, sorted by size
            new Heap(80f, -52f, 5f, 3.4f, true), new Heap(79f, -63.6f, 4.2f, 2.8f, false), new Heap(69.6f, -66f, 3.4f, 2.2f, true),
            // what waits for the belt
            new Heap(21f, -50.6f, 3.8f, 2.4f, false),
            // what the great wheel left behind, and the last loads of the terrace
            new Heap(-1f, -39.6f, 4f, 2.4f, false), new Heap(-4f, 38.2f, 2.6f, 1.7f, false), new Heap(44f, 38f, 3.6f, 2.3f, false),
        };

        // The story spots; QuarryDressing adds stones, grass, trees and the edges. What moves (belt, buckets, rubble, boxes, loose
        // rocks, falcons) is not here, QuarryDirector puts it up.
        public static readonly Prop[] Props =
        {
            // 1 the weigh station: every load was weighed, two trucks still wait for their paper
            P("Scale", -76.2f, -64f, 8f), P("Barrier", -83.4f, -66.4f, 333f), P("HaulTruck", -61f, -79f, 270f), P("HaulTruck", -48f, -78.8f, 262f), P("LightTower", -70.6f, -76.6f), P("BlastSign", -80.6f, -60.6f, 195f),
            P("TireStack", -58.6f, -61f), P("Block_A", -84f, -52f, 80f), P("BlockStack", -84f, -57f, 90f), P("ToolRack", -60.6f, -64.6f, 270f), P("SiteTrailer_B", -53.6f, -58.6f, 0f), P("FuelTank", -53f, -64.4f, 90f),

            // 2 the lake: on Sundays the workers swam here
            P("Jetty", -34f, -42.6f), P("RowBoat", -30.6f, -38f, 12f), P("Deckchairs", -29.6f, -44.6f, 200f), P("Parasol", -26.4f, -45f), P("Deckchairs", -40.6f, -45f, 170f), P("Parasol", -44f, -45.2f),
            P("BeerTable", -30.4f, -51.6f, 10f), P("BeerTable", -26.4f, -51f, 95f), P("Pump", -68.2f, -13f, 90f), P("SiteTrailer_A", -37f, -53.6f), P("Barrier", -56f, -44.4f, 4f), P("BlastSign", -22f, -12f, 20f),

            // 3 the pit floor: the great wheel stopped in the middle of a bite
            P("BucketWheel", 8.4f, -29.6f), P("Excavator", -38f, 9f, 200f), P("DrillRig", -12.6f, -12.4f, 180f), P("DynamiteCrate", -15.6f, -13.6f, 20f), P("KegStack", -26f, -14f, 200f), P("BlastMats", -14f, -3.4f, 10f),
            P("LightTower", -22f, -19f), P("LightTower", 6f, -6f), P("BlastSign", -14.6f, 1.4f, 10f), P("BlastSign", 4f, -9.4f, 20f), P("HaulTruck", -46f, 3.6f, 100f), P("Block_C", 1f, 8.6f, 20f), P("BlockStack", 8f, 14.6f, 0f),
            P("Block_B", 13f, 13.4f, 60f), P("MineCart", 1f, -3f, 40f), P("Barrier", -1f, 1f, 170f), P("ToolRack", 21.4f, -37f, 90f), P("SiteTrailer_B", 16f, -40.4f),

            // 4 the garage: one truck in pieces, tires as high as a man
            P("HaulTruck", -11.2f, -65f, 180f), P("TireStack", 16.4f, -61.6f), P("TireStack", 16.6f, -65.7f, 40f), P("TireStack", 20.6f, -62.4f, 80f), P("FuelTank", 19.6f, -70f, 90f), P("FuelTank", -24.4f, -66f, 90f),
            P("Barrier", 15.4f, -83.6f, 4f), P("LightTower", -7.8f, -72.4f), P("HaulTruck_Wreck", -9.4f, -53f, 250f), P("ToolRack", 0f, -58.8f, 180f), P("MineCart", 9f, -58f, 100f), P("Pump", -23.6f, -56f, 180f), P("TireStack", -26f, -80.4f),

            // 5 the crusher: it still runs if somebody pulls the lever
            P("Excavator", 27.4f, -42.4f, 160f), P("LightTower", 48f, -49f), P("LightTower", 66f, -46f), P("BlastSign", 31f, -51.6f, 20f), P("Barrier", 45f, -60.6f), P("Barrier", 35f, -60.6f), P("HaulTruck", 44f, -67.4f, 100f),
            P("FuelTank", 66f, -39f), P("SiteTrailer_A", 52f, -39.4f), P("ToolRack", 54.6f, -63.6f, 180f), P("TireStack", 80f, -44.6f), P("Block_B", 56f, -83f, 90f), P("BlockStack", 48f, -83f, 0f), P("Barrier", 70.6f, -82.6f, 95f),
            P("Block_A", 28f, -36f, 10f),

            // 6 the drill field: rows of holes, half of them loaded
            P("DrillRig", -30f, 37f, 180f), P("DrillRig", -13.4f, 36f, 180f), P("BlastMats", -25.6f, 36.4f), P("BlastMats", -9f, 32f, 80f), P("KegStack", -18f, 35.4f, 190f), P("DynamiteCrate", -16f, 33f, 30f), P("DynamiteCrate", -27.4f, 32.4f, 100f),
            P("LightTower", -24f, 31f), P("BlastSign", -33f, 22f, 10f), P("SiteTrailer_B", -50f, 33f), P("ToolRack", -45.6f, 30.6f, 180f), P("BeerTable", -53f, 37.4f, 20f), P("PowderKeg", -19.8f, 37.4f), P("PowderKeg", -19.9f, 33.6f),
            // the rails into the gorge that a blast closed
            P("CartTrack_4", 8f, 31f), P("CartTrack_4", 8f, 35f), P("CartTrack_4", 8f, 39f), P("CartTrack_4", 8f, 43f), P("MineCart", 8f, 35f), P("BlastSign", 14.6f, 39.4f, 15f), P("LightTower", 2.6f, 33f),
            P("Block_C", -67f, 35f, 70f), P("BlockStack", -84f, 37f, 90f), P("Barrier", -76f, 24f, 60f), P("Pump", -62f, 41.6f, 200f),

            // 7 the yard of the statue: he never let anybody finish it
            P("Kestrel", QuarryPlan.Statue.x, QuarryPlan.Statue.z), P("StoneSaw", 44f, -4.4f), P("Block_A", 38.6f, -3.6f, 90f), P("Block_B", 44.4f, 20f, 15f), P("BlockStack", 37f, 21f, 90f), P("Block_C", 33.3f, 25.5f, 70f),
            P("ToolRack", 47.95f, 7f, 90f), P("Memorial", 36.6f, 2.8f, 20f), P("SiteTrailer_A", 44.6f, -11.6f), P("LightTower", 34f, 16f), P("BeerTable", 46f, 24f, 100f), P("BlastSign", 33.4f, -6f, 20f),
            P("Block_B", 35f, 35f, 40f), P("HaulTruck", 28f, 39f, 180f), P("Barrier", 31.6f, -25.4f, 20f), P("TireStack", 42.4f, 32.5f),

            // 8 the ropeway: the buckets still go round
            P("ToolRack", -70.4f, 62.6f, 90f), P("LightTower", -73f, 57f), P("MineCart", -70f, 54f, 70f), P("KegStack", -60.2f, 66.4f, 180f), P("SiteTrailer_B", -78f, 66f, 90f), P("Barrier", -52f, 49.4f, 90f), P("Block_B", -77f, 52f, 20f),
            P("BlastSign", -46f, 57f, 20f), P("Parasol", -84f, 52f), P("Deckchairs", -84f, 54.6f, 90f), P("FuelTank", -48f, 66f, 90f), P("BlockStack", -38f, 60f, 10f),

            // 9 the canteen: the menu of the last day still hangs there
            P("BeerTable", -14f, 59f), P("BeerTable", -10.6f, 59f), P("BeerTable", -7.4f, 59f), P("Parasol", -13.7f, 56.4f), P("Parasol", -17f, 56f), P("SiteTrailer_A", -29f, 70f, 90f), P("SiteTrailer_B", -29f, 62f, 90f),
            P("SiteTrailer_A", 3f, 74f, 0f), P("LightTower", -22f, 60.4f), P("TireStack", 3f, 67f), P("FuelTank", -10f, 78f), P("Deckchairs", -22f, 72f, 20f), P("MineCart", -36f, 74f, 30f),
            P("HaulTruck", 30f, 57f, 80f), P("BlockStack", 24f, 71.4f, 0f), P("Block_A", 34f, 72f, 90f), P("Block_C", 42f, 57f, 40f), P("Pump", 16f, 78f, 200f), P("Barrier", 21f, 56f, 95f),

            // 10 the magazine: one yard, one man, one rule: horn first
            P("BlastSign", 49f, 58.6f, 40f), P("BlastSign", 60f, 47.6f, 10f), P("BlastSign", 82f, 48.6f, 350f), P("KegStack", 55.6f, 82f, 170f), P("KegStack", 82f, 82f, 190f), P("DynamiteCrate", 58.6f, 83.4f, 20f),
            P("DynamiteCrate", 78.4f, 84.4f, 100f), P("SiteTrailer_B", 50.6f, 82f, 90f), P("LightTower", 51f, 77.4f), P("LightTower", 84.6f, 76f), P("Barrier", 62f, 46.4f, 10f), P("BlastMats", 85f, 54.6f, 90f), P("PowderKeg", 53.6f, 79.6f),
            P("BlockStack", 54f, 50.6f, 0f),

            // the lookout and the long eastern rim
            P("BeerTable", 58.6f, 12.6f, 30f), P("Parasol", 55.4f, 13.4f), P("Deckchairs", 54.4f, 7f, 90f), P("HaulTruck_Wreck", 80f, 18f, 200f), P("Block_A", 83f, 34f, 80f), P("BlockStack", 58f, 32f, 0f), P("Block_C", 60f, 24f, 60f),
            P("SiteTrailer_A", 81f, -2f, 90f), P("Barrier", 64.6f, -24.6f, 80f), P("Excavator", 77f, -21f, 230f), P("LightTower", 66f, -14f), P("Block_B", 84f, 6f, 90f),

            // only in some raids (Variants)
            P("SiteTrailer_B", -48f, -56f, 90f, "camp_lake"), P("BeerTable", -52f, -52.4f, 30f, "camp_lake"), P("SiteTrailer_B", 76f, 8f, 90f, "camp_rim"), P("BeerTable", 72.6f, 9f, 20f, "camp_rim"),
            P("HaulTruck_Wreck", -6f, -83.1f, 280f, "wreck_road"), P("Block_B", 33f, -39f, 30f, "wreck_belt"), P("HaulTruck_Wreck", 38f, -49.4f, 60f, "wreck_belt"),
            P("Deckchairs", -23.4f, -38.6f, 250f, "sunday"), P("Parasol", -23.4f, -41.2f, 0f, "sunday"), P("KegStack", 20f, 41.6f, 200f, "smugglers"), P("DynamiteCrate", 22f, 42f, 60f, "smugglers"),
            P("TireStack", -30f, -58.4f, 0f, "stash_tires"), P("Block_A", 82f, -82f, 0f, "stash_block"), P("Block_C", 40f, 84f, 20f, "stash_rim"), P("BlockStack", -66f, 84.6f, 0f, "stash_trail"),
        };

        // ----- people and loot -----

        public static readonly QuestSpot[] QuestPlaces =
        {
            new QuestSpot("k_weigh", -66f, -64f, 0, 5f), new QuestSpot("k_jetty", -34f, -42f, 0, 4f), new QuestSpot("k_wheel", -4f, -22f, 0, 6f), new QuestSpot("k_garage", 4f, -66f, 0, 6f),
            new QuestSpot("k_crusher", 60f, -56f, 0, 5f), new QuestSpot("k_drill", -34f, 34f, 1, 5f), new QuestSpot("k_statue", 34f, 4f, 1, 6f), new QuestSpot("k_vein", 11f, 51f, 1, 5f),
            new QuestSpot("k_cable", -66f, 60f, 2, 5f), new QuestSpot("k_canteen", -10f, 68f, 2, 6f), new QuestSpot("k_magazine", 68f, 66f, 2, 9f), new QuestSpot("k_lookout", 56f, 10f, 2, 4f),
        };

        // Raiders who found the powder: bombers nearly everywhere, marksmen up on the edges.
        public static readonly Squad[] Squads =
        {
            new Squad("scale_guard", QuarryZone.WeighStation, -57.6f, -67f, false, M(EnemyRoster.Scavenger, 2), M(EnemyRoster.Raider)).Camp(),
            new Squad("road_watch", QuarryZone.WeighStation, -36f, -66f, false, M(EnemyRoster.Raider), M(EnemyRoster.Rifleman)).Patrol(-36f, -66f, -54f, -69f, -40f, -57f, -22f, -62.4f),

            new Squad("bathers", QuarryZone.TurquoiseLake, -32f, -47.6f, false, M(EnemyRoster.Scavenger, 2), M(EnemyRoster.Shotgunner)).Camp(),
            new Squad("shore_patrol", QuarryZone.TurquoiseLake, -58f, -9f, false, M(EnemyRoster.Raider), M(EnemyRoster.Stormer)).Patrol(-58f, -6f, -30f, -6.4f, -20f, -8.4f, -30f, -6.4f, -58f, -6f, -66f, -5f),

            new Squad("wheel_crew", QuarryZone.PitFloor, -2f, -21f, false, M(EnemyRoster.Bomber), M(EnemyRoster.Raider), M(EnemyRoster.Rifleman)),
            new Squad("pit_round", QuarryZone.PitFloor, -19f, -40f, false, M(EnemyRoster.Stormer), M(EnemyRoster.Raider)).Patrol(-19f, -42f, -19.6f, -34f, -9f, -21f, -8f, -8f, -9f, -21f, -19.6f, -34f),
            new Squad("cut_watch", QuarryZone.PitFloor, 5f, 3f, false, M(EnemyRoster.Marksman), M(EnemyRoster.Raider)),

            new Squad("mechanics", QuarryZone.Garage, 5.4f, -68f, false, M(EnemyRoster.Tank), M(EnemyRoster.Raider), M(EnemyRoster.Scavenger)),
            new Squad("tire_yard", QuarryZone.Garage, 20f, -58f, false, M(EnemyRoster.Shotgunner), M(EnemyRoster.Bomber)),

            new Squad("belt_crew", QuarryZone.CrusherPlant, 40f, -55.8f, false, M(EnemyRoster.Raider, 2), M(EnemyRoster.Bomber)),
            new Squad("crusher_guard", QuarryZone.CrusherPlant, 64f, -48.6f, false, M(EnemyRoster.Tank), M(EnemyRoster.Marksman)),
            new Squad("truck_watch", QuarryZone.CrusherPlant, 62f, -77f, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Shotgunner)),

            new Squad("drill_crew", QuarryZone.DrillField, -22f, 32.6f, false, M(EnemyRoster.Bomber), M(EnemyRoster.Raider), M(EnemyRoster.Shotgunner)),
            new Squad("terrace_patrol", QuarryZone.DrillField, -52f, 28f, false, M(EnemyRoster.Stormer), M(EnemyRoster.Rifleman)).Patrol(-64f, 24.6f, -44f, 26f, -4f, 26.4f, 16f, 26.4f, -4f, 26.4f, -44f, 26f),
            new Squad("gorge_watch", QuarryZone.DrillField, 17f, 34f, false, M(EnemyRoster.Marksman), M(EnemyRoster.Bomber)),

            new Squad("masons", QuarryZone.StatueYard, 40.6f, 0f, false, M(EnemyRoster.Tank), M(EnemyRoster.Raider), M(EnemyRoster.Bomber)).Camp(),
            new Squad("statue_round", QuarryZone.StatueYard, 30f, 10f, false, M(EnemyRoster.Marksman), M(EnemyRoster.Raider)).Patrol(29f, 12f, 29f, -10f, 29f, 12f, 38f, 17f, 45.6f, 15f, 38f, 17f),

            new Squad("winch_crew", QuarryZone.CableStation, -66f, 57f, false, M(EnemyRoster.Shotgunner), M(EnemyRoster.Marksman), M(EnemyRoster.Raider)),
            new Squad("trail_guard", QuarryZone.CableStation, -70f, 75f, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Bomber)),

            new Squad("lunch", QuarryZone.Canteen, -12.4f, 61.2f, false, M(EnemyRoster.Raider, 2), M(EnemyRoster.Shotgunner)).Camp(),
            new Squad("kitchen", QuarryZone.Canteen, -10f, 67f, false, M(EnemyRoster.Tank), M(EnemyRoster.Stormer)),
            new Squad("rim_patrol", QuarryZone.Canteen, 20f, 64f, false, M(EnemyRoster.Stormer), M(EnemyRoster.Marksman)).Patrol(20f, 64f, 40f, 64.6f, 20f, 64f, 0f, 55.4f, -20f, 52f, 0f, 55.4f),

            // on the way to the magazine; nobody stands in the yard itself
            new Squad("powder_gate", QuarryZone.Magazine, 70f, 40f, false, M(EnemyRoster.Tank), M(EnemyRoster.Bomber), M(EnemyRoster.Marksman)),
            new Squad("lookout", QuarryZone.StatueYard, 57f, 9f, false, M(EnemyRoster.Marksman), M(EnemyRoster.Rifleman)),
            new Squad("east_rim", QuarryZone.Magazine, 68f, 4f, false, M(EnemyRoster.Stormer), M(EnemyRoster.Raider)).Patrol(66f, 6f, 60f, -12f, 66f, 6f, 72f, 28f),
            new Squad("powderman", QuarryZone.Magazine, QuarryPlan.BossHome.x, QuarryPlan.BossHome.z, true, M(EnemyRoster.Powderman)),

            // only in some raids (Variants)
            new Squad("camp_lake", QuarryZone.TurquoiseLake, -52f, -54.6f, false, M(EnemyRoster.Raider), M(EnemyRoster.Scavenger)).Camp().Optional("camp_lake"),
            new Squad("camp_rim", QuarryZone.Magazine, 78f, 12f, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Bomber)).Camp().Optional("camp_rim"),
        };

        // What only some raids have (RaidVariety): two camps, two wrecks on the way, a Sunday that never ended, a load somebody
        // meant to steal, one stash on the pit floor and one on the rim.
        public static readonly MapVariant[] Variants =
        {
            new MapVariant("camp_lake", 0.5f), new MapVariant("camp_rim", 0.5f), new MapVariant("wreck_road", 0.45f), new MapVariant("wreck_belt", 0.45f),
            new MapVariant("sunday", 0.4f), new MapVariant("smugglers", 0.4f),
            new MapVariant("stash_tires", 1f, "stash_pit"), new MapVariant("stash_block", 1f, "stash_pit"),
            new MapVariant("stash_rim", 1f, "stash_high"), new MapVariant("stash_trail", 1f, "stash_high"),
        };

        public static readonly ContainerSpot[] Containers =
        {
            // the weigh station: papers, lunch boxes, what the drivers left
            C("MedicalBox", QuarryZone.WeighStation, -63.6f, -61.6f), C("Toolbox", QuarryZone.WeighStation, -66f, -61.1f), C("SupplyCrate", QuarryZone.WeighStation, -57.6f, -57.2f), C("DuffelBag", QuarryZone.WeighStation, -66.8f, -75.6f),
            C("Footlocker", QuarryZone.WeighStation, -84.6f, -62f), C("Suitcase", QuarryZone.WeighStation, -42f, -81f), C("AmmoCan", QuarryZone.WeighStation, -68.6f, -56.6f), C("ScrapPile", QuarryZone.WeighStation, -84f, -47f),

            // the lake
            C("DuffelBag", QuarryZone.TurquoiseLake, -36.6f, -46f), C("Suitcase", QuarryZone.TurquoiseLake, -25.8f, -42.4f), C("MedicalBox", QuarryZone.TurquoiseLake, -28.4f, -49.4f), C("SupplyCrate", QuarryZone.TurquoiseLake, -36.6f, -56.4f),
            C("Toolbox", QuarryZone.TurquoiseLake, -66.4f, -15.4f), C("Footlocker", QuarryZone.TurquoiseLake, -62f, -48f), C("ScrapPile", QuarryZone.TurquoiseLake, -70.4f, -42f), C("DuffelBag", QuarryZone.TurquoiseLake, -23.4f, -16.4f),

            // the pit floor
            C("WeaponCase", QuarryZone.PitFloor, -5.2f, -13.6f), C("SupplyCrate", QuarryZone.PitFloor, 0f, -12.6f), C("AmmoCan", QuarryZone.PitFloor, -17.4f, -10.6f), C("Toolbox", QuarryZone.PitFloor, -18f, -33f, 90f),
            C("ScrapPile", QuarryZone.PitFloor, -41.4f, 12.6f), C("DuffelBag", QuarryZone.PitFloor, -34.4f, 6f), C("SupplyCrate", QuarryZone.PitFloor, 18f, 9f), C("Footlocker", QuarryZone.PitFloor, -1f, 12.4f),
            C("MedicalBox", QuarryZone.PitFloor, 17.4f, -37.6f), C("Suitcase", QuarryZone.PitFloor, -56f, 8f), C("WeaponCase", QuarryZone.PitFloor, 10f, -36.4f),

            // the garage
            C("WeaponCase", QuarryZone.Garage, 2.4f, -61.5f, 180f), C("Toolbox", QuarryZone.Garage, -4.6f, -66.2f, 90f), C("Toolbox", QuarryZone.Garage, -4.4f, -62f), C("SupplyCrate", QuarryZone.Garage, 11.2f, -66.8f, 270f),
            C("ScrapPile", QuarryZone.Garage, -14f, -57.6f), C("DuffelBag", QuarryZone.Garage, 14f, -53.4f), C("AmmoCan", QuarryZone.Garage, 22.4f, -65.6f), C("Footlocker", QuarryZone.Garage, -22.6f, -52f), C("ScrapPile", QuarryZone.Garage, -20.4f, -80.6f),

            // the crusher
            C("WeaponCase", QuarryZone.CrusherPlant, 54f, -67f, 180f), C("Toolbox", QuarryZone.CrusherPlant, 54.4f, -43f), C("SupplyCrate", QuarryZone.CrusherPlant, 45.4f, -47f), C("AmmoCan", QuarryZone.CrusherPlant, 63f, -41.4f),
            C("ScrapPile", QuarryZone.CrusherPlant, 75.6f, -70f), C("MedicalBox", QuarryZone.CrusherPlant, 48f, -37.6f), C("DuffelBag", QuarryZone.CrusherPlant, 38f, -64f), C("SupplyCrate", QuarryZone.CrusherPlant, 62f, -37f),
            C("Footlocker", QuarryZone.CrusherPlant, 52.4f, -82.6f), C("Suitcase", QuarryZone.CrusherPlant, 71f, -37.4f),

            // the drill field: more powder than bread
            C("WeaponCase", QuarryZone.DrillField, -17.4f, 38.8f), C("AmmoCan", QuarryZone.DrillField, -10.6f, 34.6f), C("SupplyCrate", QuarryZone.DrillField, -33.6f, 33f, 90f), C("Toolbox", QuarryZone.DrillField, -49f, 30.5f),
            C("DuffelBag", QuarryZone.DrillField, -55.6f, 35.4f), C("ScrapPile", QuarryZone.DrillField, -66f, 40f), C("Footlocker", QuarryZone.DrillField, -76f, 41.4f), C("MedicalBox", QuarryZone.DrillField, -5f, 33f),

            // the yard of the statue
            C("WeaponCase", QuarryZone.StatueYard, 47f, 0.4f, 270f), C("Toolbox", QuarryZone.StatueYard, 47.9f, 4.4f, 270f), C("SupplyCrate", QuarryZone.StatueYard, 41.4f, 25.6f), C("DuffelBag", QuarryZone.StatueYard, 47.4f, 20.4f),
            C("Footlocker", QuarryZone.StatueYard, 41f, -13f), C("ScrapPile", QuarryZone.StatueYard, 38f, 33f), C("MedicalBox", QuarryZone.StatueYard, 34.6f, 13.2f), C("AmmoCan", QuarryZone.StatueYard, 23.6f, 33f),
            // the gorge: whoever blasts it open gets this
            C("ArmoredCrate", QuarryZone.DrillField, 11f, 54.4f, 180f), C("WeaponCase", QuarryZone.DrillField, 14.6f, 53f, 220f),

            // the ropeway
            C("Toolbox", QuarryZone.CableStation, -72.4f, 60f), C("SupplyCrate", QuarryZone.CableStation, -49f, 62f), C("WeaponCase", QuarryZone.CableStation, -74.6f, 69.6f, 200f), C("DuffelBag", QuarryZone.CableStation, -81.4f, 55f),
            C("Suitcase", QuarryZone.CableStation, -44f, 60f), C("AmmoCan", QuarryZone.CableStation, -48.4f, 58.8f), C("MedicalBox", QuarryZone.CableStation, -76f, 48.6f),

            // the canteen
            C("MedicalBox", QuarryZone.Canteen, -7f, 66.6f), C("SupplyCrate", QuarryZone.Canteen, -14.6f, 71.4f, 180f), C("DuffelBag", QuarryZone.Canteen, -23.4f, 57f), C("Suitcase", QuarryZone.Canteen, -25.6f, 68f),
            C("Footlocker", QuarryZone.Canteen, -25.4f, 63.4f), C("WeaponCase", QuarryZone.Canteen, 0f, 70f, 200f), C("ScrapPile", QuarryZone.Canteen, 24f, 75f), C("Toolbox", QuarryZone.Canteen, 36.6f, 56.4f), C("DuffelBag", QuarryZone.Canteen, 42f, 70f),

            // the magazine: around the edge of his yard
            C("WeaponCase", QuarryZone.Magazine, 55f, 78f, 150f), C("ArmoredCrate", QuarryZone.Magazine, 84f, 79f, 230f), C("SupplyCrate", QuarryZone.Magazine, 50.4f, 71f, 90f), C("AmmoCan", QuarryZone.Magazine, 60f, 84.4f),
            C("WeaponCase", QuarryZone.Magazine, 85f, 58.6f, 270f), C("SupplyCrate", QuarryZone.Magazine, 79.6f, 36f), C("MedicalBox", QuarryZone.Magazine, 58f, 45f), C("DuffelBag", QuarryZone.Magazine, 58f, 7f, 30f),
            C("ScrapPile", QuarryZone.Magazine, 77f, 23f), C("Footlocker", QuarryZone.Magazine, 63f, 34f), C("Toolbox", QuarryZone.Magazine, 72f, -22.4f), C("Suitcase", QuarryZone.Magazine, 77f, -1.6f),

            // only in some raids (Variants)
            C("SupplyCrate", QuarryZone.TurquoiseLake, -45f, -53.4f, 0f, "camp_lake"), C("AmmoCan", QuarryZone.Magazine, 74f, 12f, 0f, "camp_rim"),
            C("AmmoCan", QuarryZone.Garage, 1.4f, -83.6f, 0f, "wreck_road"), C("AmmoCan", QuarryZone.CrusherPlant, 33f, -41f, 0f, "wreck_belt"),
            C("Suitcase", QuarryZone.TurquoiseLake, -17.4f, -38.6f, 0f, "sunday"), C("WeaponCase", QuarryZone.DrillField, 23.3f, 39.7f, 200f, "smugglers"),
            C("WeaponCase", QuarryZone.WeighStation, -32.6f, -60f, 0f, "stash_tires"), C("WeaponCase", QuarryZone.CrusherPlant, 84.4f, -80f, 270f, "stash_block"),
            C("WeaponCase", QuarryZone.Canteen, 36.4f, 82f, 200f, "stash_rim"), C("WeaponCase", QuarryZone.CableStation, -70f, 83.6f, 200f, "stash_trail"),
        };

        // Containers of a zone with tier 1 or 2 get extra items from Loot_Tier<n>.
        public static int LootTier(QuarryZone zone)
        {
            switch (zone)
            {
                case QuarryZone.WeighStation:
                case QuarryZone.TurquoiseLake: return 0;
                case QuarryZone.StatueYard:
                case QuarryZone.CableStation:
                case QuarryZone.Canteen:
                case QuarryZone.Magazine: return 2;
                default: return 1;
            }
        }

        // How hard a zone is for veterans and champions (SquadTiers).
        public static float Difficulty(QuarryZone zone)
        {
            switch (zone)
            {
                case QuarryZone.WeighStation: return 0.3f;
                case QuarryZone.TurquoiseLake: return 0.35f;
                case QuarryZone.PitFloor:
                case QuarryZone.Garage: return 0.5f;
                case QuarryZone.DrillField: return 0.55f;
                case QuarryZone.CrusherPlant:
                case QuarryZone.StatueYard:
                case QuarryZone.CableStation: return 0.6f;
                case QuarryZone.Canteen: return 0.65f;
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

        // meters to the edge of the nearest way on the same level, below 0 on it
        public static float ToWay(Vector2 p)
        {
            float best = float.MaxValue;
            foreach (SuburbsLayout.Road road in Roads)
                best = Mathf.Min(best, road.DistanceTo(p) - road.HalfWidth);
            return best;
        }

        // The floor of a building one can enter, else the ground.
        public static float StandHeight(Vector2 p) => QuarryPlan.GroundAt(p.x, p.y) + MapFloor.StandHeight(System.Array.Exists(Structures, s => s.InRoom(p)));
    }
}
