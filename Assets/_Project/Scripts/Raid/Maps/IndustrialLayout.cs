using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    public enum IndustrialZone { Gate, Warehouses, RailYard, Factory, Refinery, Scrapyard, PowerPlant, Foundry }

    public enum IndustrialWall { Brick, Metal, Concrete }

    // Everything fixed about the Industrial Zone, as plain data. Meters, centered on (0, 0), x east, z north. Rect.x is
    // world x, Rect.y is world z. Floor 0 lies on y 0, floor 1 on y 4, floor 2 on y 8. The camera looks from the south
    // west, the player starts in that corner. The tables are generated from
    // docs/superpowers/specs/2026-12-21-layout-industrial-entwurf.md, which is checked by a grid search: change both.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class IndustrialLayout
    {
        // the wall around the works stands between Inner and Half
        public const float Half = 110f, Inner = 108.5f, StoreyHeight = 4f;

        public static readonly Vector3 PlayerStart = new Vector3(-100f, 0f, -100f);
        // one of these is rolled per raid (RaidSpawns), the first is PlayerStart
        public static readonly Vector2[] PlayerStarts =
        {
            new Vector2(-100f, -100f), new Vector2(105f, 13f), new Vector2(-105f, 105f), new Vector2(7f, 53f), new Vector2(81f, -83f), new Vector2(-59f, -15f)
        };

        // A door or gate in an outer wall on the ground floor: At is its middle on the axis of that wall.
        public readonly struct Opening
        {
            public readonly DoorSide Side;
            public readonly float At, Width;

            public Opening(DoorSide side, float at, float width)
            {
                Side = side;
                At = at;
                Width = width;
            }
        }

        // A piece of upper floor. The stairs below cut their hole into it.
        public readonly struct Plate
        {
            public readonly int Floor;
            public readonly Rect Area;

            public Plate(int floor, Rect area)
            {
                Floor = floor;
                Area = area;
            }
        }

        // A ramp from one floor to the next, 7 m long, going up towards a side.
        public readonly struct Stair
        {
            public readonly int From;
            public readonly Rect Area;
            public readonly DoorSide Up;

            public Stair(int from, Rect area, DoorSide up)
            {
                From = from;
                Area = area;
                Up = up;
            }
        }

        // A machine, shelf or inner wall that belongs to a building.
        public readonly struct Fixture
        {
            public readonly string Piece;
            public readonly Rect Area;
            public readonly int Floor;

            public Fixture(string piece, Rect area, int floor)
            {
                Piece = piece;
                Area = area;
                Floor = floor;
            }
        }

        public sealed class Building
        {
            public string Id, Name;
            public IndustrialZone Zone;
            public IndustrialWall Wall;
            public Rect Footprint;
            public int Storeys;
            public Opening[] Doors;
            public Plate[] Plates;
            public Stair[] Stairs;
            public Fixture[] Fixtures;
        }

        // At is x for a road along z and z for a road along x.
        public sealed class Road
        {
            public string Id, Name;
            public bool AlongX;
            public float At, From, To, Width;

            public Rect Area => AlongX
                ? Rect.MinMaxRect(From, At - Width * 0.5f, To, At + Width * 0.5f)
                : Rect.MinMaxRect(At - Width * 0.5f, From, At + Width * 0.5f, To);
        }

        public readonly struct Track
        {
            public readonly string Id;
            public readonly float X, From, To;

            public Track(string id, float x, float from, float to)
            {
                Id = id;
                X = x;
                From = from;
                To = to;
            }
        }

        public sealed class Lane
        {
            public string Name;
            public float Width;
            public Vector2[] Points;
        }

        // Something solid in the open. Radius > 0: round, Area is the square around it.
        public sealed class Block
        {
            public string Piece;
            public IndustrialZone Zone;
            public Rect Area;
            public float Radius;
        }

        public readonly struct Prop
        {
            public readonly string Piece;
            public readonly IndustrialZone Zone;
            public readonly Vector2 At;
            public readonly int Floor;
            public readonly float Yaw;

            public Prop(string piece, IndustrialZone zone, float x, float z, int floor, float yaw)
            {
                Piece = piece;
                Zone = zone;
                At = new Vector2(x, z);
                Floor = floor;
                Yaw = yaw;
            }
        }

        // Kind is the container prefab without "Container_". Variant: only in raids that roll it.
        public sealed class Container
        {
            public string Kind;
            public IndustrialZone Zone;
            public Vector2 At;
            public int Floor;
            public string Variant;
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
            public string Id;
            public IndustrialZone Zone;
            public Vector2 At;
            public int Floor;
            public Member[] Members;
            public SquadRoutine Routine;
            public Vector2[] Way;
            public bool Boss;
            public string Variant;
        }

        public sealed class Exit
        {
            public string Id, Name;
            public Vector2 At;
            public ExitRule Rule;
            public float OpensAfter;
            // not on the map until the player has been there once
            public bool Hidden;
        }

        public enum HazardKind { SlagChannel, FurnaceHeat, CastingLine, Conveyor, Transformer, Steam, Gas, Press, Train, Fire }

        // Radius > 0: a circle, Area is the square around it.
        public sealed class Hazard
        {
            public string Id;
            public HazardKind Kind;
            public Rect Area;
            public float Radius;
            public int Floor;
        }

        public readonly struct EventSpot
        {
            public readonly IndustrialEvent Kind;
            public readonly Vector2 At;

            public EventSpot(IndustrialEvent kind, Vector2 at)
            {
                Kind = kind;
                At = at;
            }
        }

        public sealed class Story
        {
            public string Id;
            public Vector2 At;
            public int Floor;
            public float Radius;
        }

        public readonly struct QuestSpot
        {
            public readonly string Id;
            public readonly Vector2 At;
            public readonly float Radius;
            public readonly int Floor;

            public QuestSpot(string id, Vector2 at, float radius, int floor)
            {
                Id = id;
                At = at;
                Radius = radius;
                Floor = floor;
            }
        }

        // 25 buildings and the broken cooling tower you can walk into (round, its wall is the Block of the same radius).
        public static readonly Building[] Buildings =
        {
            new Building
            {
                Id = "gatehouse", Name = "Gatehouse", Zone = IndustrialZone.Gate, Wall = IndustrialWall.Brick,
                Footprint = Area(-76f, -67f, -107f, -99f), Storeys = 1,
                Doors = new[]
                {
                    new Opening(DoorSide.East, -103f, 2f),
                    new Opening(DoorSide.North, -73f, 2f),
                },
                Plates = new Plate[0],
                Stairs = new Stair[0],
                Fixtures = new[] { new Fixture("Desk_Guard", Area(-74.5f, -72.5f, -104f, -103f), 0) },
            },
            new Building
            {
                Id = "washhouse", Name = "Washhouse", Zone = IndustrialZone.Gate, Wall = IndustrialWall.Brick,
                Footprint = Area(-104f, -82f, -82f, -70f), Storeys = 1,
                Doors = new[]
                {
                    new Opening(DoorSide.South, -93f, 3f),
                    new Opening(DoorSide.East, -76f, 2.5f),
                    new Opening(DoorSide.North, -101f, 2f),
                },
                Plates = new Plate[0],
                Stairs = new Stair[0],
                Fixtures = new[]
                {
                    new Fixture("Locker_Row", Area(-100.6f, -99.4f, -76.5f, -71.5f), 0),
                    new Fixture("Locker_Row", Area(-96.1f, -94.9f, -76.5f, -71.5f), 0),
                    new Fixture("Bench_Long", Area(-91f, -87f, -74.3f, -73.7f), 0),
                    new Fixture("Bench_Long", Area(-91f, -87f, -78.8f, -78.2f), 0),
                    new Fixture("Shower_Wall", Area(-87f, -84f, -76.5f, -76.2f), 0),
                },
            },
            new Building
            {
                Id = "wh_a", Name = "Warehouse 1", Zone = IndustrialZone.Warehouses, Wall = IndustrialWall.Metal,
                Footprint = Area(-54f, -4f, -102f, -70f), Storeys = 2,
                Doors = new[]
                {
                    new Opening(DoorSide.South, -40f, 5f),
                    new Opening(DoorSide.South, -18f, 5f),
                    new Opening(DoorSide.West, -88f, 5f),
                    new Opening(DoorSide.East, -92f, 5f),
                    new Opening(DoorSide.North, -46f, 3f),
                    new Opening(DoorSide.North, -14f, 5f),
                },
                Plates = new[]
                {
                    new Plate(1, Area(-54f, -4f, -78f, -70f)),
                    new Plate(1, Area(-12f, -4f, -102f, -78f)),
                },
                Stairs = new[]
                {
                    new Stair(0, Area(-51.8f, -44.8f, -76f, -73.6f), DoorSide.East),
                    new Stair(0, Area(-11.4f, -9f, -88f, -81f), DoorSide.North),
                },
                Fixtures = new[]
                {
                    new Fixture("Rack_High", Area(-51f, -43f, -83.7f, -82.3f), 0),
                    new Fixture("Rack_High", Area(-51f, -43f, -88.7f, -87.3f), 0),
                    new Fixture("Rack_High", Area(-51f, -43f, -93.7f, -92.3f), 0),
                    new Fixture("Rack_High", Area(-40f, -32f, -83.7f, -82.3f), 0),
                    new Fixture("Rack_High", Area(-40f, -32f, -88.7f, -87.3f), 0),
                    new Fixture("Rack_High", Area(-40f, -32f, -93.7f, -92.3f), 0),
                    new Fixture("Rack_High", Area(-29f, -21f, -83.7f, -82.3f), 0),
                    new Fixture("Rack_High", Area(-29f, -21f, -88.7f, -87.3f), 0),
                    new Fixture("Rack_High", Area(-29f, -21f, -93.7f, -92.3f), 0),
                    new Fixture("Loading_Bay_Office", Area(-30f, -22f, -76f, -71f), 0),
                    new Fixture("Rack_Low", Area(-40f, -34f, -74.6f, -73.4f), 1),
                    new Fixture("Rack_Low", Area(-31f, -25f, -74.6f, -73.4f), 1),
                    new Fixture("Rack_Low", Area(-22f, -16f, -74.6f, -73.4f), 1),
                    new Fixture("Crate_Stack", Area(-8.5f, -5.5f, -100f, -97f), 1),
                },
            },
            new Building
            {
                Id = "wh_office", Name = "Warehouse Office", Zone = IndustrialZone.Warehouses, Wall = IndustrialWall.Metal,
                Footprint = Area(-1.5f, 5.5f, -80f, -70f), Storeys = 1,
                Doors = new[]
                {
                    new Opening(DoorSide.West, -75f, 2f),
                    new Opening(DoorSide.South, 2f, 2f),
                },
                Plates = new Plate[0],
                Stairs = new Stair[0],
                Fixtures = new[] { new Fixture("Desk_Office", Area(1.5f, 4f, -73.5f, -72.3f), 0) },
            },
            new Building
            {
                Id = "cold_store", Name = "Cold Store", Zone = IndustrialZone.RailYard, Wall = IndustrialWall.Concrete,
                Footprint = Area(16f, 38f, -80f, -64f), Storeys = 1,
                Doors = new[]
                {
                    new Opening(DoorSide.South, 22f, 3f),
                    new Opening(DoorSide.North, 32f, 3f),
                    new Opening(DoorSide.East, -72f, 3f),
                },
                Plates = new Plate[0],
                Stairs = new Stair[0],
                Fixtures = new[]
                {
                    new Fixture("Rack_Cold", Area(19.75f, 23.25f, -71.15f, -69.85f), 0),
                    new Fixture("Rack_Cold", Area(19.75f, 23.25f, -75.65f, -74.35f), 0),
                    new Fixture("Rack_Cold", Area(25.75f, 29.25f, -71.15f, -69.85f), 0),
                    new Fixture("Rack_Cold", Area(25.75f, 29.25f, -75.65f, -74.35f), 0),
                    new Fixture("Rack_Cold", Area(31.75f, 35.25f, -71.15f, -69.85f), 0),
                    new Fixture("Rack_Cold", Area(31.75f, 35.25f, -75.65f, -74.35f), 0),
                },
            },
            new Building
            {
                Id = "truck_shop", Name = "Truck Shop", Zone = IndustrialZone.RailYard, Wall = IndustrialWall.Metal,
                Footprint = Area(56f, 78f, -80f, -64f), Storeys = 1,
                Doors = new[]
                {
                    new Opening(DoorSide.West, -72f, 5f),
                    new Opening(DoorSide.South, 70f, 5f),
                    new Opening(DoorSide.North, 64f, 3f),
                },
                Plates = new Plate[0],
                Stairs = new Stair[0],
                Fixtures = new[]
                {
                    new Fixture("Truck_Lifted", Area(62f, 71f, -75f, -72f), 0),
                    new Fixture("Workbench_Long", Area(72f, 77f, -65.8f, -64.8f), 0),
                    new Fixture("Tire_Rack", Area(76f, 77.4f, -78f, -73f), 0),
                },
            },
            new Building
            {
                Id = "signal_box", Name = "Signal Box", Zone = IndustrialZone.RailYard, Wall = IndustrialWall.Brick,
                Footprint = Area(101f, 108f, -80f, -64f), Storeys = 2,
                Doors = new[]
                {
                    new Opening(DoorSide.West, -66.5f, 2f),
                    new Opening(DoorSide.South, 103f, 2f),
                },
                Plates = new[] { new Plate(1, Area(101f, 108f, -80f, -64f)) },
                Stairs = new[] { new Stair(0, Area(105f, 107.4f, -77f, -70f), DoorSide.North) },
                Fixtures = new[]
                {
                    new Fixture("Relay_Cabinet", Area(101.6f, 102.6f, -78f, -74f), 0),
                    new Fixture("Lever_Frame", Area(101.8f, 102.8f, -76f, -70f), 1),
                },
            },
            new Building
            {
                Id = "admin", Name = "Administration", Zone = IndustrialZone.Gate, Wall = IndustrialWall.Brick,
                Footprint = Area(-104f, -72f, -50f, -34f), Storeys = 3,
                Doors = new[]
                {
                    new Opening(DoorSide.South, -88f, 4f),
                    new Opening(DoorSide.East, -42f, 2.5f),
                    new Opening(DoorSide.North, -98f, 2.5f),
                },
                Plates = new[]
                {
                    new Plate(1, Area(-104f, -72f, -50f, -34f)),
                    new Plate(2, Area(-104f, -72f, -50f, -34f)),
                },
                Stairs = new[]
                {
                    new Stair(0, Area(-85f, -78f, -37f, -34.6f), DoorSide.East),
                    new Stair(1, Area(-95f, -88f, -37f, -34.6f), DoorSide.West),
                },
                Fixtures = new[]
                {
                    new Fixture("Wall_In", Area(-94f, -93.8f, -49.6f, -44.6f), 0),
                    new Fixture("Wall_In", Area(-82f, -81.8f, -49.6f, -44.6f), 0),
                    new Fixture("Reception", Area(-91f, -86f, -44f, -42.8f), 0),
                    new Fixture("Desk_Office", Area(-101f, -98.6f, -47f, -45.8f), 0),
                    new Fixture("Desk_Office", Area(-78f, -75.6f, -47f, -45.8f), 0),
                    new Fixture("Wall_In", Area(-94f, -93.8f, -49.6f, -44f), 1),
                    new Fixture("Wall_In", Area(-82f, -81.8f, -49.6f, -44f), 1),
                    new Fixture("Desk_Office", Area(-100.2f, -97.8f, -47.6f, -46.4f), 1),
                    new Fixture("Desk_Office", Area(-89.2f, -86.8f, -47.6f, -46.4f), 1),
                    new Fixture("Desk_Office", Area(-78.2f, -75.8f, -47.6f, -46.4f), 1),
                    new Fixture("Meeting_Table", Area(-92f, -84f, -46f, -43.6f), 2),
                    new Fixture("Wall_In", Area(-79f, -78.8f, -49.6f, -42f), 2),
                    new Fixture("File_Shelves", Area(-103.4f, -102.6f, -48f, -42f), 2),
                },
            },
            new Building
            {
                Id = "canteen", Name = "Canteen", Zone = IndustrialZone.Gate, Wall = IndustrialWall.Brick,
                Footprint = Area(-105.5f, -85.5f, -26f, -12f), Storeys = 1,
                Doors = new[]
                {
                    new Opening(DoorSide.East, -19f, 3f),
                    new Opening(DoorSide.North, -95.5f, 3f),
                    new Opening(DoorSide.South, -102.5f, 2f),
                },
                Plates = new Plate[0],
                Stairs = new Stair[0],
                Fixtures = new[]
                {
                    new Fixture("Canteen_Table", Area(-101.8f, -99.2f, -23f, -22f), 0),
                    new Fixture("Canteen_Table", Area(-101.8f, -99.2f, -19f, -18f), 0),
                    new Fixture("Canteen_Table", Area(-96.8f, -94.2f, -23f, -22f), 0),
                    new Fixture("Canteen_Table", Area(-96.8f, -94.2f, -19f, -18f), 0),
                    new Fixture("Canteen_Table", Area(-91.8f, -89.2f, -23f, -22f), 0),
                    new Fixture("Canteen_Table", Area(-91.8f, -89.2f, -19f, -18f), 0),
                    new Fixture("Serving_Counter", Area(-99.5f, -89.5f, -14.6f, -13.6f), 0),
                },
            },
            new Building
            {
                Id = "fire_station", Name = "Fire Station", Zone = IndustrialZone.Gate, Wall = IndustrialWall.Brick,
                Footprint = Area(-80f, -68f, -28f, -14f), Storeys = 1,
                Doors = new[]
                {
                    new Opening(DoorSide.East, -21f, 5f),
                    new Opening(DoorSide.North, -78f, 2f),
                },
                Plates = new Plate[0],
                Stairs = new Stair[0],
                Fixtures = new[]
                {
                    new Fixture("Fire_Truck", Area(-78.5f, -71f, -23.5f, -20.7f), 0),
                    new Fixture("Hose_Rack", Area(-79.4f, -78.4f, -19f, -15f), 0),
                },
            },
            new Building
            {
                Id = "assembly", Name = "Assembly Hall", Zone = IndustrialZone.Factory, Wall = IndustrialWall.Metal,
                Footprint = Area(-55f, 3f, -50f, -8f), Storeys = 2,
                Doors = new[]
                {
                    new Opening(DoorSide.South, -40f, 6f),
                    new Opening(DoorSide.South, -8f, 5f),
                    new Opening(DoorSide.North, -26f, 6f),
                    new Opening(DoorSide.West, -30f, 5f),
                    new Opening(DoorSide.East, -20f, 5f),
                },
                Plates = new[]
                {
                    new Plate(1, Area(-55f, 3f, -16f, -8f)),
                    new Plate(1, Area(-5f, 3f, -50f, -16f)),
                    new Plate(1, Area(-55f, -47f, -50f, -16f)),
                },
                Stairs = new[]
                {
                    new Stair(0, Area(-44f, -37f, -14.6f, -12.2f), DoorSide.West),
                    new Stair(0, Area(-4.4f, -2f, -40f, -33f), DoorSide.North),
                    new Stair(0, Area(-54.4f, -52f, -43f, -36f), DoorSide.North),
                },
                Fixtures = new[]
                {
                    new Fixture("Conveyor_Long", Area(-38f, -14f, -41.8f, -40.2f), 0),
                    new Fixture("Conveyor_Long", Area(-38f, -14f, -31.8f, -30.2f), 0),
                    new Fixture("Press_Big", Area(-46f, -42f, -26f, -22f), 0),
                    new Fixture("Press_Big", Area(-46f, -42f, -39.5f, -35.5f), 0),
                    new Fixture("Robot_Arm", Area(-32f, -30f, -37f, -35f), 0),
                    new Fixture("Robot_Arm", Area(-21f, -19f, -37f, -35f), 0),
                    new Fixture("Car_Body", Area(-36.2f, -31.8f, -24f, -22f), 0),
                    new Fixture("Car_Body", Area(-27.2f, -22.8f, -24f, -22f), 0),
                    new Fixture("Car_Body", Area(-18.2f, -13.8f, -24f, -22f), 0),
                    new Fixture("Cable_Drum_Big", Area(-49.6f, -47.6f, -21f, -19f), 0),
                    new Fixture("Break_Room", Area(-18f, -10f, -13.5f, -8.4f), 0),
                    new Fixture("Office_Box", Area(-20f, -13f, -13.5f, -8.4f), 1),
                    new Fixture("Crate_Stack", Area(-50f, -48f, -48f, -45f), 1),
                    new Fixture("Locker_Row", Area(1f, 2.4f, -46f, -41f), 1),
                    new Fixture("Parts_Shelf", Area(-32f, -25f, -9.8f, -8.6f), 1),
                },
            },
            new Building
            {
                Id = "machine_hall", Name = "Machine Hall", Zone = IndustrialZone.Factory, Wall = IndustrialWall.Metal,
                Footprint = Area(18f, 66f, -50f, -28f), Storeys = 1,
                Doors = new[]
                {
                    new Opening(DoorSide.West, -39f, 5f),
                    new Opening(DoorSide.South, 42f, 5f),
                    new Opening(DoorSide.East, -33f, 5f),
                    new Opening(DoorSide.North, 30f, 4f),
                    new Opening(DoorSide.North, 56f, 4f),
                },
                Plates = new Plate[0],
                Stairs = new Stair[0],
                Fixtures = new[]
                {
                    new Fixture("Lathe", Area(23f, 27f, -35.4f, -33.6f), 0),
                    new Fixture("Lathe", Area(32f, 36f, -35.4f, -33.6f), 0),
                    new Fixture("Lathe", Area(48f, 52f, -35.4f, -33.6f), 0),
                    new Fixture("Lathe", Area(57f, 61f, -35.4f, -33.6f), 0),
                    new Fixture("Mill_Machine", Area(23.7f, 26.3f, -44.9f, -42.3f), 0),
                    new Fixture("Mill_Machine", Area(32.7f, 35.3f, -44.9f, -42.3f), 0),
                    new Fixture("Mill_Machine", Area(48.7f, 51.3f, -44.9f, -42.3f), 0),
                    new Fixture("Mill_Machine", Area(57.7f, 60.3f, -44.9f, -42.3f), 0),
                    new Fixture("Conveyor_Long", Area(27f, 39f, -40.3f, -38.7f), 0),
                    new Fixture("Conveyor_Long", Area(46f, 58f, -40.3f, -38.7f), 0),
                },
            },
            new Building
            {
                Id = "social_block", Name = "Social Block", Zone = IndustrialZone.Factory, Wall = IndustrialWall.Concrete,
                Footprint = Area(18f, 42f, -22f, -8f), Storeys = 2,
                Doors = new[]
                {
                    new Opening(DoorSide.North, 30f, 3f),
                    new Opening(DoorSide.West, -15f, 2.5f),
                    new Opening(DoorSide.South, 38f, 2.5f),
                },
                Plates = new[] { new Plate(1, Area(18f, 42f, -22f, -8f)) },
                Stairs = new[] { new Stair(0, Area(20f, 27f, -10.8f, -8.4f), DoorSide.West) },
                Fixtures = new[]
                {
                    new Fixture("Locker_Row", Area(22.9f, 24.1f, -21f, -16f), 0),
                    new Fixture("Locker_Row", Area(27.9f, 29.1f, -21f, -16f), 0),
                    new Fixture("Wall_In", Area(33f, 33.2f, -21.6f, -15f), 0),
                    new Fixture("Bench_Long", Area(36f, 40f, -13f, -12.4f), 0),
                    new Fixture("Wall_In", Area(30f, 30.2f, -21.6f, -15f), 1),
                    new Fixture("Canteen_Table", Area(34f, 36.6f, -18f, -17f), 1),
                    new Fixture("Sofa", Area(38.6f, 40f, -20f, -17f), 1),
                    new Fixture("Bunk_Bed", Area(20f, 22f, -21f, -20f), 1),
                    new Fixture("Bunk_Bed", Area(24.5f, 26.5f, -21f, -20f), 1),
                },
            },
            new Building
            {
                Id = "lab", Name = "Test Lab", Zone = IndustrialZone.Factory, Wall = IndustrialWall.Concrete,
                Footprint = Area(48f, 66f, -22f, -8f), Storeys = 1,
                Doors = new[]
                {
                    new Opening(DoorSide.West, -14f, 2.5f),
                    new Opening(DoorSide.South, 60f, 2.5f),
                    new Opening(DoorSide.East, -12f, 2.5f),
                },
                Plates = new Plate[0],
                Stairs = new Stair[0],
                Fixtures = new[]
                {
                    new Fixture("Lab_Bench", Area(52f, 56f, -13.6f, -12.4f), 0),
                    new Fixture("Lab_Bench", Area(52f, 56f, -17.6f, -16.4f), 0),
                    new Fixture("Lab_Bench", Area(59f, 63f, -13.6f, -12.4f), 0),
                    new Fixture("Lab_Bench", Area(59f, 63f, -17.6f, -16.4f), 0),
                },
            },
            new Building
            {
                Id = "turbine_hall", Name = "Turbine Hall", Zone = IndustrialZone.PowerPlant, Wall = IndustrialWall.Brick,
                Footprint = Area(-104f, -68f, 12f, 38f), Storeys = 3,
                Doors = new[]
                {
                    new Opening(DoorSide.South, -86f, 5f),
                    new Opening(DoorSide.East, 18f, 4f),
                    new Opening(DoorSide.North, -74f, 4f),
                    new Opening(DoorSide.West, 34f, 2.5f),
                },
                Plates = new[]
                {
                    new Plate(1, Area(-104f, -68f, 30f, 38f)),
                    new Plate(1, Area(-76f, -68f, 12f, 30f)),
                    new Plate(2, Area(-104f, -68f, 30f, 38f)),
                },
                Stairs = new[]
                {
                    new Stair(0, Area(-101.6f, -94.6f, 30.6f, 33f), DoorSide.East),
                    new Stair(0, Area(-75.4f, -73f, 14f, 21f), DoorSide.North),
                    new Stair(1, Area(-88f, -81f, 35f, 37.4f), DoorSide.West),
                },
                Fixtures = new[]
                {
                    new Fixture("Turbine", Area(-99f, -90f, 16f, 20f), 0),
                    new Fixture("Turbine", Area(-99f, -90f, 23f, 27f), 0),
                    new Fixture("Generator", Area(-84f, -79f, 23f, 27f), 0),
                    new Fixture("Pump_Block", Area(-91f, -87f, 33.5f, 36f), 0),
                    new Fixture("Switch_Panel_Row", Area(-90f, -82f, 30.6f, 31.4f), 1),
                    new Fixture("Control_Desk", Area(-90f, -82f, 32.5f, 33.8f), 2),
                    new Fixture("Server_Rack_Row", Area(-103.4f, -102.4f, 31f, 36f), 2),
                },
            },
            new Building
            {
                Id = "switchgear", Name = "Switchgear House", Zone = IndustrialZone.PowerPlant, Wall = IndustrialWall.Concrete,
                Footprint = Area(-104f, -88f, -2f, 7f), Storeys = 1,
                Doors = new[]
                {
                    new Opening(DoorSide.East, 2.5f, 3f),
                    new Opening(DoorSide.North, -98f, 2f),
                },
                Plates = new Plate[0],
                Stairs = new Stair[0],
                Fixtures = new[]
                {
                    new Fixture("Switch_Panel_Row", Area(-100.75f, -97.25f, 1f, 2f), 0),
                    new Fixture("Switch_Panel_Row", Area(-94.75f, -91.25f, 1f, 2f), 0),
                },
            },
            new Building
            {
                Id = "pump_house", Name = "Pump House", Zone = IndustrialZone.Refinery, Wall = IndustrialWall.Concrete,
                Footprint = Area(-13f, 3f, 8f, 22f), Storeys = 1,
                Doors = new[]
                {
                    new Opening(DoorSide.East, 15f, 3f),
                    new Opening(DoorSide.West, 18f, 3f),
                    new Opening(DoorSide.South, -5f, 3f),
                },
                Plates = new Plate[0],
                Stairs = new Stair[0],
                Fixtures = new[]
                {
                    new Fixture("Pump_Block", Area(-10.5f, -7.5f, 11f, 13f), 0),
                    new Fixture("Pump_Block", Area(-10.5f, -7.5f, 17.5f, 19.5f), 0),
                    new Fixture("Pump_Block", Area(-3f, 0f, 11f, 13f), 0),
                    new Fixture("Pump_Block", Area(-3f, 0f, 17.5f, 19.5f), 0),
                },
            },
            new Building
            {
                Id = "rolling_mill", Name = "Rolling Mill", Zone = IndustrialZone.Factory, Wall = IndustrialWall.Metal,
                Footprint = Area(17f, 67f, 8f, 44f), Storeys = 2,
                Doors = new[]
                {
                    new Opening(DoorSide.West, 18f, 6f),
                    new Opening(DoorSide.South, 42f, 6f),
                    new Opening(DoorSide.East, 30f, 6f),
                    new Opening(DoorSide.North, 28f, 4f),
                    new Opening(DoorSide.North, 56f, 6f),
                },
                Plates = new[]
                {
                    new Plate(1, Area(17f, 67f, 36f, 44f)),
                    new Plate(1, Area(59f, 67f, 8f, 36f)),
                },
                Stairs = new[]
                {
                    new Stair(0, Area(38f, 45f, 37.4f, 39.8f), DoorSide.West),
                    new Stair(0, Area(59.6f, 62f, 12f, 19f), DoorSide.North),
                },
                Fixtures = new[]
                {
                    new Fixture("Roller_Line", Area(24f, 54f, 24f, 27f), 0),
                    new Fixture("Roll_Stand", Area(29f, 33f, 21.5f, 23.8f), 0),
                    new Fixture("Roll_Stand", Area(29f, 33f, 27.2f, 29.5f), 0),
                    new Fixture("Roll_Stand", Area(41f, 45f, 21.5f, 23.8f), 0),
                    new Fixture("Roll_Stand", Area(41f, 45f, 27.2f, 29.5f), 0),
                    new Fixture("Reheat_Furnace", Area(24f, 34f, 31f, 35.5f), 0),
                    new Fixture("Coil_Row", Area(45f, 54.5f, 33f, 35.5f), 0),
                    new Fixture("Coil_Row", Area(24f, 34f, 14f, 16.4f), 0),
                    new Fixture("Slab_Stack", Area(48f, 54f, 13f, 16f), 0),
                    new Fixture("Office_Box", Area(20f, 27f, 38f, 43.4f), 1),
                    new Fixture("Crane_Cab", Area(63f, 66f, 24f, 27f), 1),
                    new Fixture("Parts_Shelf", Area(49f, 57f, 42.2f, 43.4f), 1),
                },
            },
            new Building
            {
                Id = "engine_shed", Name = "Engine Shed", Zone = IndustrialZone.RailYard, Wall = IndustrialWall.Brick,
                Footprint = Area(82f, 96f, -36f, -10f), Storeys = 1,
                Doors = new[]
                {
                    new Opening(DoorSide.South, 86f, 4f),
                    new Opening(DoorSide.South, 92f, 4f),
                    new Opening(DoorSide.West, -20f, 3f),
                    new Opening(DoorSide.North, 89f, 3f),
                },
                Plates = new Plate[0],
                Stairs = new Stair[0],
                Fixtures = new[]
                {
                    new Fixture("Locomotive", Area(84.4f, 87.6f, -24f, -13f), 0),
                    new Fixture("Rail_Buffer", Area(90.8f, 93.2f, -13f, -12f), 0),
                    new Fixture("Workbench_Long", Area(94f, 95.4f, -30f, -25f), 0),
                },
            },
            new Building
            {
                Id = "sand_house", Name = "Sand House", Zone = IndustrialZone.RailYard, Wall = IndustrialWall.Metal,
                Footprint = Area(80f, 92f, 8f, 22f), Storeys = 1,
                Doors = new[]
                {
                    new Opening(DoorSide.West, 15f, 3f),
                    new Opening(DoorSide.South, 88f, 3f),
                },
                Plates = new Plate[0],
                Stairs = new Stair[0],
                Fixtures = new[]
                {
                    new Fixture("Sand_Bin", Area(81f, 86f, 18f, 21.4f), 0),
                    new Fixture("Parts_Shelf", Area(90.4f, 91.6f, 11f, 17f), 0),
                },
            },
            new Building
            {
                Id = "ore_bunker", Name = "Ore Bunker", Zone = IndustrialZone.Foundry, Wall = IndustrialWall.Concrete,
                Footprint = Area(89f, 107f, 30f, 58f), Storeys = 1,
                Doors = new[]
                {
                    new Opening(DoorSide.South, 98f, 5f),
                    new Opening(DoorSide.West, 36f, 4f),
                    new Opening(DoorSide.West, 52f, 3f),
                },
                Plates = new Plate[0],
                Stairs = new Stair[0],
                Fixtures = new[]
                {
                    new Fixture("Rail_Buffer", Area(96.8f, 99.2f, 54f, 55f), 0),
                    new Fixture("Ore_Hopper", Area(101.5f, 106f, 33f, 39f), 0),
                    new Fixture("Ore_Hopper", Area(101.5f, 106f, 45f, 51f), 0),
                    new Fixture("Ore_Pile_S", Area(90.8f, 94.1f, 42f, 46f), 0),
                },
            },
            new Building
            {
                Id = "press_shed", Name = "Press Shed", Zone = IndustrialZone.Scrapyard, Wall = IndustrialWall.Metal,
                Footprint = Area(-104f, -82f, 88f, 102f), Storeys = 1,
                Doors = new[]
                {
                    new Opening(DoorSide.South, -93f, 5f),
                    new Opening(DoorSide.East, 95f, 3f),
                },
                Plates = new Plate[0],
                Stairs = new Stair[0],
                Fixtures = new[]
                {
                    new Fixture("Car_Press", Area(-97f, -90f, 94.5f, 100f), 0),
                    new Fixture("Tool_Rack", Area(-103.4f, -102.4f, 90f, 96f), 0),
                },
            },
            new Building
            {
                Id = "scrap_office", Name = "Scrapyard Office", Zone = IndustrialZone.Scrapyard, Wall = IndustrialWall.Metal,
                Footprint = Area(-34f, -22f, 96f, 104f), Storeys = 1,
                Doors = new[]
                {
                    new Opening(DoorSide.South, -28f, 2f),
                    new Opening(DoorSide.West, 101f, 2f),
                },
                Plates = new Plate[0],
                Stairs = new Stair[0],
                Fixtures = new[] { new Fixture("Desk_Office", Area(-27f, -24.6f, 101f, 102.2f), 0) },
            },
            new Building
            {
                Id = "foundry_hall", Name = "Foundry", Zone = IndustrialZone.Foundry, Wall = IndustrialWall.Brick,
                Footprint = Area(22f, 82f, 70f, 104f), Storeys = 2,
                Doors = new[]
                {
                    new Opening(DoorSide.South, 34f, 6f),
                    new Opening(DoorSide.South, 66f, 6f),
                    new Opening(DoorSide.West, 84f, 6f),
                    new Opening(DoorSide.East, 78f, 4f),
                },
                Plates = new[]
                {
                    new Plate(1, Area(22f, 82f, 96f, 104f)),
                    new Plate(1, Area(74f, 82f, 70f, 96f)),
                },
                Stairs = new[]
                {
                    new Stair(0, Area(34f, 41f, 96.6f, 99f), DoorSide.East),
                    new Stair(0, Area(74.6f, 77f, 84f, 91f), DoorSide.North),
                },
                Fixtures = new[]
                {
                    new Fixture("Blast_Furnace", Area(48f, 57f, 87f, 95.5f), 0),
                    new Fixture("Ladle_Big", Area(40f, 44f, 84f, 88f), 0),
                    new Fixture("Ladle_Big", Area(62f, 66f, 84f, 88f), 0),
                    new Fixture("Casting_Line", Area(28f, 44f, 76f, 78.4f), 0),
                    new Fixture("Casting_Line", Area(52f, 68f, 76f, 78.4f), 0),
                    new Fixture("Mold_Stack", Area(24f, 28f, 89f, 93f), 0),
                    new Fixture("Slag_Channel", Area(50.5f, 52.5f, 81f, 87f), 0),
                    new Fixture("Pillar_Big", Area(33f, 34.4f, 86f, 87.4f), 0),
                    new Fixture("Pillar_Big", Area(70f, 71.4f, 86f, 87.4f), 0),
                    new Fixture("Office_Box", Area(24f, 31f, 98f, 103.4f), 1),
                    new Fixture("Switch_Panel_Row", Area(58f, 68f, 102.4f, 103.2f), 1),
                    new Fixture("Crate_Stack", Area(79f, 81f, 72f, 75f), 1),
                },
            },
            new Building
            {
                Id = "foreman_tower", Name = "Foreman's Tower", Zone = IndustrialZone.Foundry, Wall = IndustrialWall.Brick,
                Footprint = Area(86f, 106f, 84f, 104f), Storeys = 3,
                Doors = new[]
                {
                    new Opening(DoorSide.South, 96f, 3f),
                    new Opening(DoorSide.West, 100f, 3f),
                },
                Plates = new[]
                {
                    new Plate(1, Area(86f, 106f, 84f, 104f)),
                    new Plate(2, Area(86f, 106f, 84f, 104f)),
                },
                Stairs = new[]
                {
                    new Stair(0, Area(103f, 105.4f, 86.5f, 93.5f), DoorSide.North),
                    new Stair(1, Area(88f, 95f, 101f, 103.4f), DoorSide.East),
                },
                Fixtures = new[]
                {
                    new Fixture("Vault_Wall", Area(86.4f, 93f, 90f, 90.4f), 0),
                    new Fixture("Vault_Wall", Area(92.6f, 93f, 85f, 87f), 0),
                    new Fixture("Desk_Office", Area(97f, 99.4f, 96f, 97.2f), 0),
                    new Fixture("Bunk_Bed", Area(87f, 89f, 86f, 87f), 1),
                    new Fixture("Bunk_Bed", Area(91f, 93f, 86f, 87f), 1),
                    new Fixture("Canteen_Table", Area(96f, 98.6f, 90f, 91f), 1),
                    new Fixture("Foreman_Desk", Area(95f, 99f, 93f, 94.6f), 2),
                    new Fixture("Trophy_Shelf", Area(86.6f, 87.4f, 87f, 94f), 2),
                },
            },
            new Building
            {
                Id = "cooling_tower_a", Name = "Cooling Tower A", Zone = IndustrialZone.PowerPlant, Wall = IndustrialWall.Concrete,
                Footprint = Area(-106f, -90f, 41f, 57f), Storeys = 1,
                Doors = new[] { new Opening(DoorSide.East, 49f, 3.5f) },
                Plates = new Plate[0],
                Stairs = new Stair[0],
                Fixtures = new Fixture[0],
            },
        };

        // The pipe bridge in the open: plates and stairs without walls.
        public static readonly Building Catwalk = new Building
        {
            Id = "catwalk", Name = "Pipe Bridge", Zone = IndustrialZone.Refinery, Wall = IndustrialWall.Metal,
            Footprint = Area(-40.6f, -1f, 5f, 56f), Storeys = 2,
            Doors = new Opening[0],
            Plates = new[]
            {
                new Plate(1, Area(-40.6f, -37.4f, 12f, 56f)),
                new Plate(1, Area(-37.4f, -8f, 38f, 41f)),
            },
            Stairs = new[]
            {
                new Stair(0, Area(-40.2f, -37.8f, 5f, 12f), DoorSide.North),
                new Stair(0, Area(-8f, -1f, 38.3f, 40.7f), DoorSide.West),
            },
            Fixtures = new Fixture[0],
        };

        public static readonly Road[] Roads =
        {
            new Road { Id = "A", Name = "Works Avenue", AlongX = false, At = -62f, From = -110f, To = 62f, Width = 8f },
            new Road { Id = "B", Name = "Middle Way", AlongX = false, At = 10f, From = -58f, To = 62f, Width = 8f },
            new Road { Id = "C", Name = "Crane Street", AlongX = false, At = 74f, From = -58f, To = 62f, Width = 8f },
            new Road { Id = "S1", Name = "South Street", AlongX = true, At = -58f, From = -110f, To = 110f, Width = 8f },
            new Road { Id = "S2", Name = "Hall Street", AlongX = true, At = 0f, From = -62f, To = 110f, Width = 8f },
            new Road { Id = "S3", Name = "Mill Street", AlongX = true, At = 62f, From = -66f, To = 78f, Width = 8f },
        };

        // rails along z; G1 is the line of the freight train
        public static readonly Track[] Tracks =
        {
            new Track("G1", 98f, -110f, 54f),
            new Track("G2", 92f, -110f, -13f),
            new Track("G3", 86f, -110f, -13f),
        };

        // Kept free of everything solid.
        public static readonly Lane[] Lanes =
        {
            new Lane { Name = "Start Path", Width = 4.5f, Points = new[] { new Vector2(-100f, -100f), new Vector2(-100f, -90f), new Vector2(-62f, -90f) } },
            new Lane { Name = "Loading Lane South", Width = 4.5f, Points = new[] { new Vector2(-62f, -105.25f), new Vector2(8f, -105.25f), new Vector2(8f, -62f) } },
            new Lane { Name = "Through the Warehouse", Width = 4.5f, Points = new[] { new Vector2(-17.8f, -105f), new Vector2(-17.8f, -80f), new Vector2(-14f, -79f), new Vector2(-14f, -62f) } },
            new Lane { Name = "Container Lane North", Width = 4.5f, Points = new[] { new Vector2(10f, -82.4f), new Vector2(81.2f, -82.4f), new Vector2(81.2f, -58f) } },
            new Lane { Name = "Container Lane Middle", Width = 4.5f, Points = new[] { new Vector2(10f, -99.5f), new Vector2(81.2f, -99.5f), new Vector2(81.2f, -106.2f), new Vector2(95f, -106.2f), new Vector2(97.8f, -100f), new Vector2(97.8f, -58f) } },
            new Lane { Name = "Workshop Lane", Width = 4.5f, Points = new[] { new Vector2(52.3f, -82.4f), new Vector2(52.3f, -58f) } },
            new Lane { Name = "Administration", Width = 4f, Points = new[] { new Vector2(-88f, -58f), new Vector2(-88f, -47f) } },
            new Lane { Name = "Parking Yard", Width = 4.5f, Points = new[] { new Vector2(-62f, -31f), new Vector2(-82.75f, -31f), new Vector2(-82.75f, -11.5f), new Vector2(-62f, -11.5f) } },
            new Lane { Name = "Power Plant South", Width = 4.5f, Points = new[] { new Vector2(-82.75f, -11.5f), new Vector2(-82.75f, -9.3f), new Vector2(-85.75f, -6.3f), new Vector2(-85.75f, 10f), new Vector2(-86f, 20f) } },
            new Lane { Name = "Turbine Hall East", Width = 4f, Points = new[] { new Vector2(-62f, 18f), new Vector2(-70.5f, 18f) } },
            new Lane { Name = "Cooling Tower Lane", Width = 4.5f, Points = new[] { new Vector2(-62f, 40.25f), new Vector2(-86.75f, 40.25f), new Vector2(-86.75f, 75.75f), new Vector2(-78.4f, 75.75f), new Vector2(-78.4f, 85f), new Vector2(-93f, 85f), new Vector2(-93f, 91f) } },
            new Lane { Name = "Cooling Tower A", Width = 3.5f, Points = new[] { new Vector2(-86.75f, 49f), new Vector2(-98f, 49f) } },
            new Lane { Name = "Scrap Lane West", Width = 4.5f, Points = new[] { new Vector2(-69f, 62f), new Vector2(-69f, 78f), new Vector2(-54f, 78f), new Vector2(-54f, 86f) } },
            new Lane { Name = "Scrap Lane North", Width = 4.5f, Points = new[] { new Vector2(-78.4f, 85f), new Vector2(-69f, 85f), new Vector2(-69f, 78f) } },
            new Lane { Name = "Scrap Gate", Width = 4.5f, Points = new[] { new Vector2(-48f, 62f), new Vector2(-48f, 80.5f), new Vector2(-36f, 77.3f), new Vector2(-14.5f, 77.3f), new Vector2(-14.5f, 62f) } },
            new Lane { Name = "Coal Yard", Width = 4.5f, Points = new[] { new Vector2(-14.5f, 77.3f), new Vector2(-14.5f, 86.5f), new Vector2(-6f, 86.5f) } },
            new Lane { Name = "Foundry West", Width = 4.5f, Points = new[] { new Vector2(10f, 62f), new Vector2(10f, 72f), new Vector2(15.8f, 80f), new Vector2(15.8f, 84f), new Vector2(26f, 84f) } },
            new Lane { Name = "Through the Assembly", Width = 4.5f, Points = new[] { new Vector2(-40f, -58f), new Vector2(-40f, -46f), new Vector2(-8f, -46f), new Vector2(-8f, -20f), new Vector2(10f, -20f) } },
            new Lane { Name = "Assembly North", Width = 4.5f, Points = new[] { new Vector2(-26f, 0f), new Vector2(-26f, -19f) } },
            new Lane { Name = "Machine Hall", Width = 4.5f, Points = new[] { new Vector2(42f, -58f), new Vector2(42f, -47.4f) } },
            new Lane { Name = "Works Lane", Width = 4.5f, Points = new[] { new Vector2(10f, -25f), new Vector2(74f, -25f) } },
            new Lane { Name = "Lab Lane", Width = 4.5f, Points = new[] { new Vector2(45f, -25f), new Vector2(45f, 0f) } },
            new Lane { Name = "Refinery North South", Width = 4.5f, Points = new[] { new Vector2(-22.4f, 0f), new Vector2(-22.4f, 62f) } },
            new Lane { Name = "Refinery East", Width = 4.5f, Points = new[] { new Vector2(-22.4f, 25.5f), new Vector2(10f, 25.5f) } },
            new Lane { Name = "Through the Rolling Mill", Width = 4.5f, Points = new[] { new Vector2(10f, 18f), new Vector2(20f, 18.9f), new Vector2(57f, 18.9f), new Vector2(57f, 30f), new Vector2(74f, 30f) } },
            new Lane { Name = "Rolling Mill South", Width = 4.5f, Points = new[] { new Vector2(42f, 0f), new Vector2(42f, 18.9f) } },
            new Lane { Name = "Slab Yard", Width = 4.5f, Points = new[] { new Vector2(57f, 30f), new Vector2(57f, 38f), new Vector2(56f, 46.4f), new Vector2(74f, 46.4f) } },
            new Lane { Name = "Slab Yard West", Width = 4.5f, Points = new[] { new Vector2(56f, 46.4f), new Vector2(51f, 47f), new Vector2(51f, 62f) } },
            new Lane { Name = "Foundry South", Width = 4.5f, Points = new[] { new Vector2(34f, 62f), new Vector2(34f, 73.1f), new Vector2(47.6f, 73.1f), new Vector2(47.6f, 80f) } },
            new Lane { Name = "Foundry Southeast", Width = 4.5f, Points = new[] { new Vector2(66f, 62f), new Vector2(66f, 73.1f), new Vector2(79.3f, 73.1f), new Vector2(79.3f, 78f) } },
            new Lane { Name = "Slag Yard", Width = 4f, Points = new[] { new Vector2(79.5f, 78f), new Vector2(92f, 76.6f), new Vector2(104f, 76.6f) } },
            new Lane { Name = "Foreman's Tower", Width = 3f, Points = new[] { new Vector2(96f, 76.6f), new Vector2(96f, 86f) } },
            new Lane { Name = "Track Path", Width = 4.5f, Points = new[] { new Vector2(98f, -58f), new Vector2(98f, 36f) } },
            new Lane { Name = "Ore Bunker", Width = 4f, Points = new[] { new Vector2(74f, 36f), new Vector2(91f, 36f) } },
            new Lane { Name = "Bunker Yard", Width = 4.5f, Points = new[] { new Vector2(83.5f, 36f), new Vector2(83.5f, 62f), new Vector2(74f, 62f) } },
        };

        public static readonly Block[] Blocks =
        {
            new Block { Piece = "Container_Stack", Zone = IndustrialZone.RailYard, Area = Area(19.9f, 32.1f, -107f, -102f) },
            new Block { Piece = "Container_Stack", Zone = IndustrialZone.RailYard, Area = Area(37.9f, 50.1f, -107f, -102f) },
            new Block { Piece = "Container_Stack", Zone = IndustrialZone.RailYard, Area = Area(55.9f, 68.1f, -107f, -102f) },
            new Block { Piece = "Container_Stack", Zone = IndustrialZone.RailYard, Area = Area(16.9f, 29.1f, -97f, -92f) },
            new Block { Piece = "Container_Stack", Zone = IndustrialZone.RailYard, Area = Area(34.9f, 47.1f, -97f, -92f) },
            new Block { Piece = "Container_Stack", Zone = IndustrialZone.RailYard, Area = Area(59.9f, 72.1f, -97f, -92f) },
            new Block { Piece = "Container_Stack", Zone = IndustrialZone.RailYard, Area = Area(23.9f, 36.1f, -87.25f, -84.75f) },
            new Block { Piece = "Container_Stack", Zone = IndustrialZone.RailYard, Area = Area(42.4f, 54.6f, -87.25f, -84.75f) },
            new Block { Piece = "Container_Stack", Zone = IndustrialZone.RailYard, Area = Area(60.9f, 73.1f, -87.25f, -84.75f) },
            new Block { Piece = "Container_Stack", Zone = IndustrialZone.RailYard, Area = Area(45.75f, 48.25f, -79.1f, -66.9f) },
            new Block { Piece = "Crane_Leg", Zone = IndustrialZone.RailYard, Area = Area(52f, 53.6f, -105.3f, -103.7f) },
            new Block { Piece = "Crane_Leg", Zone = IndustrialZone.RailYard, Area = Area(52f, 53.6f, -95.3f, -93.7f) },
            new Block { Piece = "Crane_Leg", Zone = IndustrialZone.RailYard, Area = Area(76f, 77.6f, -105.3f, -103.7f) },
            new Block { Piece = "Crane_Leg", Zone = IndustrialZone.RailYard, Area = Area(76f, 77.6f, -95.3f, -93.7f) },
            new Block { Piece = "Wagon_Box", Zone = IndustrialZone.RailYard, Area = Area(84.5f, 87.5f, -104f, -92f) },
            new Block { Piece = "Wagon_Box", Zone = IndustrialZone.RailYard, Area = Area(90.5f, 93.5f, -98f, -86f) },
            new Block { Piece = "Wagon_Ore", Zone = IndustrialZone.RailYard, Area = Area(84.5f, 87.5f, -88f, -76f) },
            new Block { Piece = "Wagon_Ore", Zone = IndustrialZone.RailYard, Area = Area(90.5f, 93.5f, -52f, -40f) },
            new Block { Piece = "Wagon_Tank", Zone = IndustrialZone.RailYard, Area = Area(90.5f, 93.5f, -80f, -68f) },
            new Block { Piece = "Platform", Zone = IndustrialZone.RailYard, Area = Area(102f, 108f, -48f, -14f) },
            new Block { Piece = "Transformer", Zone = IndustrialZone.PowerPlant, Area = Area(-83f, -79f, -3f, 1f) },
            new Block { Piece = "Transformer", Zone = IndustrialZone.PowerPlant, Area = Area(-75.5f, -71.5f, -3f, 1f) },
            new Block { Piece = "Transformer", Zone = IndustrialZone.PowerPlant, Area = Area(-79.2f, -75.2f, 4.4f, 8.4f) },
            new Block { Piece = "Truck_Parked", Zone = IndustrialZone.Warehouses, Area = Area(-38f, -28f, -67.6f, -64.8f) },
            new Block { Piece = "Truck_Parked", Zone = IndustrialZone.Warehouses, Area = Area(-24f, -17f, -67.6f, -64.8f) },
            new Block { Piece = "Column_Block", Zone = IndustrialZone.Refinery, Area = Area(-18f, -6f, 29f, 35f) },
            new Block { Piece = "Heat_Exchanger", Zone = IndustrialZone.Refinery, Area = Area(-20f, -16.4f, 9f, 14f) },
            new Block { Piece = "Slab_Stack", Zone = IndustrialZone.Factory, Area = Area(20f, 28f, 48f, 52f) },
            new Block { Piece = "Slab_Stack", Zone = IndustrialZone.Factory, Area = Area(59f, 66f, 49f, 54f) },
            new Block { Piece = "Coil_Row", Zone = IndustrialZone.Factory, Area = Area(33f, 45f, 48f, 51f) },
            new Block { Piece = "Coil_Row", Zone = IndustrialZone.Factory, Area = Area(33f, 45f, 54f, 57f) },
            new Block { Piece = "Car_Wall", Zone = IndustrialZone.Scrapyard, Area = Area(-76f, -72f, 68f, 82f) },
            new Block { Piece = "Car_Wall", Zone = IndustrialZone.Scrapyard, Area = Area(-76f, -72f, 88f, 104f) },
            new Block { Piece = "Car_Wall", Zone = IndustrialZone.Scrapyard, Area = Area(-66f, -44f, 103.5f, 107f) },
            new Block { Piece = "Car_Wall", Zone = IndustrialZone.Scrapyard, Area = Area(-42f, -38.5f, 84f, 100f) },
            new Block { Piece = "Car_Wall", Zone = IndustrialZone.Scrapyard, Area = Area(-42f, -38.5f, 69f, 74.8f) },
            new Block { Piece = "Car_Wall", Zone = IndustrialZone.Scrapyard, Area = Area(-66f, -54f, 67f, 70.5f) },
            new Block { Piece = "Car_Wall", Zone = IndustrialZone.Scrapyard, Area = Area(-104f, -92f, 70f, 73.5f) },
            new Block { Piece = "Car_Wall", Zone = IndustrialZone.Scrapyard, Area = Area(-100f, -84f, 79f, 82f) },
            new Block { Piece = "Car_Wall", Zone = IndustrialZone.Scrapyard, Area = Area(-32f, -20f, 70f, 73.5f) },
            new Block { Piece = "Car_Wall", Zone = IndustrialZone.Scrapyard, Area = Area(-34f, -18f, 81f, 84f) },
            new Block { Piece = "Magnet_Crane", Zone = IndustrialZone.Scrapyard, Area = Area(-62f, -58f, 84f, 88f) },
            new Block { Piece = "Slag_Wall", Zone = IndustrialZone.Foundry, Area = Area(83f, 108.4f, 66f, 67f) },
            new Block { Piece = "Slag_Wall", Zone = IndustrialZone.Foundry, Area = Area(82f, 83f, 66f, 70f) },
            new Block { Piece = "Slag_Pot", Zone = IndustrialZone.Foundry, Area = Area(88f, 91f, 71f, 74f) },
            new Block { Piece = "Slag_Pot", Zone = IndustrialZone.Foundry, Area = Area(86f, 89f, 79f, 82f) },
            new Block { Piece = "Monument_Clock", Zone = IndustrialZone.Gate, Area = Area(-77f, -75f, -7.5f, -5.5f) },
            new Block { Piece = "Bus_Shelter", Zone = IndustrialZone.Gate, Area = Area(-90f, -85f, -107f, -104.6f) },
            new Block { Piece = "Bike_Shed", Zone = IndustrialZone.Gate, Area = Area(-107f, -105f, -92f, -85f) },
            new Block { Piece = "Weighbridge_Hut", Zone = IndustrialZone.Gate, Area = Area(-57.5f, -55f, -98f, -94f) },
            Round("Tank_Big", IndustrialZone.Refinery, -48f, 13f, 6f),
            Round("Tank_Big", IndustrialZone.Refinery, -48f, 30f, 6f),
            Round("Tank_Big", IndustrialZone.Refinery, -48f, 48f, 6f),
            Round("Tank_Mid", IndustrialZone.Refinery, -30f, 13f, 5f),
            Round("Tank_Mid", IndustrialZone.Refinery, -30f, 28f, 5f),
            Round("Tank_Mid", IndustrialZone.Refinery, -30f, 50f, 5f),
            Round("Cooling_Tower_B", IndustrialZone.PowerPlant, -76f, 50f, 7.5f),
            Round("Coal_Pile", IndustrialZone.Scrapyard, -6f, 76f, 5.5f),
            Round("Coal_Pile", IndustrialZone.Scrapyard, 4f, 90f, 6.5f),
            Round("Silo", IndustrialZone.Scrapyard, 14f, 100f, 3.5f),
            Round("Silo", IndustrialZone.Scrapyard, 6f, 102f, 3.5f),
            Round("Slag_Heap", IndustrialZone.Scrapyard, -8f, 97f, 5f),
            Round("Column", IndustrialZone.Refinery, -18f, 46f, 1.8f),
            Round("Column", IndustrialZone.Refinery, -13f, 51f, 1.8f),
            Round("Column", IndustrialZone.Refinery, -8f, 46f, 1.8f),
            Round("Flare_Stack", IndustrialZone.Refinery, 0f, 52f, 1.5f),
            Round("Cooling_Tower_Broken", IndustrialZone.PowerPlant, -98f, 49f, 8f),
        };

        public static readonly Container[] Containers =
        {
            new Container { Kind = "Suitcase", Zone = IndustrialZone.Gate, At = new Vector2(-103.25f, -107.75f), Floor = 0 },
            new Container { Kind = "Toolbox", Zone = IndustrialZone.Gate, At = new Vector2(-74.25f, -100.5f), Floor = 0 },
            new Container { Kind = "Footlocker", Zone = IndustrialZone.Gate, At = new Vector2(-103f, -71.75f), Floor = 0 },
            new Container { Kind = "DuffelBag", Zone = IndustrialZone.Gate, At = new Vector2(-83.25f, -78.25f), Floor = 0 },
            new Container { Kind = "Footlocker", Zone = IndustrialZone.Gate, At = new Vector2(-103f, -36.25f), Floor = 0 },
            new Container { Kind = "Suitcase", Zone = IndustrialZone.Gate, At = new Vector2(-74.25f, -49f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Gate, At = new Vector2(-73.25f, -36.25f), Floor = 1 },
            new Container { Kind = "MedicalBox", Zone = IndustrialZone.Gate, At = new Vector2(-103f, -49f), Floor = 1 },
            new Container { Kind = "WeaponCase", Zone = IndustrialZone.Gate, At = new Vector2(-103f, -35.25f), Floor = 2 },
            new Container { Kind = "Footlocker", Zone = IndustrialZone.Gate, At = new Vector2(-75.25f, -48.75f), Floor = 2 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Gate, At = new Vector2(-87.75f, -13.25f), Floor = 0 },
            new Container { Kind = "MedicalBox", Zone = IndustrialZone.Gate, At = new Vector2(-69.75f, -26.75f), Floor = 0 },
            new Container { Kind = "Toolbox", Zone = IndustrialZone.Gate, At = new Vector2(-77f, -15.25f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Warehouses, At = new Vector2(-52.75f, -101f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Warehouses, At = new Vector2(-31.5f, -88.25f), Floor = 0 },
            new Container { Kind = "AmmoCan", Zone = IndustrialZone.Warehouses, At = new Vector2(-21.25f, -72.25f), Floor = 0 },
            new Container { Kind = "ScrapPile", Zone = IndustrialZone.Warehouses, At = new Vector2(-5.5f, -79.25f), Floor = 0 },
            new Container { Kind = "WeaponCase", Zone = IndustrialZone.Warehouses, At = new Vector2(-5.75f, -71.5f), Floor = 1 },
            new Container { Kind = "Footlocker", Zone = IndustrialZone.Warehouses, At = new Vector2(-53f, -71.25f), Floor = 1 },
            new Container { Kind = "DuffelBag", Zone = IndustrialZone.Warehouses, At = new Vector2(4.25f, -71.75f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Warehouses, At = new Vector2(-27.25f, -66.25f), Floor = 0, Variant = "truck_loot" },
            new Container { Kind = "Toolbox", Zone = IndustrialZone.Warehouses, At = new Vector2(-56.75f, -93.25f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.RailYard, At = new Vector2(17f, -79f), Floor = 0 },
            new Container { Kind = "MedicalBox", Zone = IndustrialZone.RailYard, At = new Vector2(36.75f, -65.25f), Floor = 0 },
            new Container { Kind = "Toolbox", Zone = IndustrialZone.RailYard, At = new Vector2(57f, -65.25f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.RailYard, At = new Vector2(76.75f, -79f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.RailYard, At = new Vector2(33.75f, -107.75f), Floor = 0 },
            new Container { Kind = "WeaponCase", Zone = IndustrialZone.RailYard, At = new Vector2(71.75f, -107.75f), Floor = 0 },
            new Container { Kind = "AmmoCan", Zone = IndustrialZone.RailYard, At = new Vector2(49.75f, -88f), Floor = 0 },
            new Container { Kind = "ScrapPile", Zone = IndustrialZone.RailYard, At = new Vector2(16.25f, -91.5f), Floor = 0 },
            new Container { Kind = "Footlocker", Zone = IndustrialZone.RailYard, At = new Vector2(104f, -79f), Floor = 0 },
            new Container { Kind = "WeaponCase", Zone = IndustrialZone.RailYard, At = new Vector2(106.75f, -65.25f), Floor = 1 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.RailYard, At = new Vector2(88.25f, -98.25f), Floor = 0, Variant = "wagon_open_a" },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.RailYard, At = new Vector2(89.5f, -46.25f), Floor = 0, Variant = "wagon_open_b" },
            new Container { Kind = "Toolbox", Zone = IndustrialZone.RailYard, At = new Vector2(83f, -11.25f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.RailYard, At = new Vector2(94.75f, -34.75f), Floor = 0 },
            new Container { Kind = "ScrapPile", Zone = IndustrialZone.RailYard, At = new Vector2(81f, 17.25f), Floor = 0 },
            new Container { Kind = "DuffelBag", Zone = IndustrialZone.RailYard, At = new Vector2(101f, -31.25f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Factory, At = new Vector2(-53.75f, -49f), Floor = 0 },
            new Container { Kind = "Toolbox", Zone = IndustrialZone.Factory, At = new Vector2(-46.25f, -34.75f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Factory, At = new Vector2(1.75f, -10.25f), Floor = 0 },
            new Container { Kind = "AmmoCan", Zone = IndustrialZone.Factory, At = new Vector2(-19.25f, -9.5f), Floor = 0 },
            new Container { Kind = "WeaponCase", Zone = IndustrialZone.Factory, At = new Vector2(-21.25f, -9.5f), Floor = 1 },
            new Container { Kind = "Footlocker", Zone = IndustrialZone.Factory, At = new Vector2(1.75f, -48.75f), Floor = 1 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Factory, At = new Vector2(-54f, -17.75f), Floor = 1 },
            new Container { Kind = "Toolbox", Zone = IndustrialZone.Factory, At = new Vector2(19f, -49f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Factory, At = new Vector2(64.75f, -29.25f), Floor = 0 },
            new Container { Kind = "ScrapPile", Zone = IndustrialZone.Factory, At = new Vector2(39.75f, -39.75f), Floor = 0 },
            new Container { Kind = "Footlocker", Zone = IndustrialZone.Factory, At = new Vector2(21.75f, -21f), Floor = 0 },
            new Container { Kind = "DuffelBag", Zone = IndustrialZone.Factory, At = new Vector2(40.75f, -9.25f), Floor = 0 },
            new Container { Kind = "MedicalBox", Zone = IndustrialZone.Factory, At = new Vector2(40.75f, -21f), Floor = 1 },
            new Container { Kind = "Footlocker", Zone = IndustrialZone.Factory, At = new Vector2(23.25f, -21f), Floor = 1 },
            new Container { Kind = "MedicalBox", Zone = IndustrialZone.Factory, At = new Vector2(64.75f, -21f), Floor = 0 },
            new Container { Kind = "WeaponCase", Zone = IndustrialZone.Factory, At = new Vector2(49f, -9.25f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.PowerPlant, At = new Vector2(-103f, 13f), Floor = 0 },
            new Container { Kind = "Toolbox", Zone = IndustrialZone.PowerPlant, At = new Vector2(-69.25f, 36.75f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.PowerPlant, At = new Vector2(-69.25f, 13f), Floor = 1 },
            new Container { Kind = "WeaponCase", Zone = IndustrialZone.PowerPlant, At = new Vector2(-69.25f, 36.75f), Floor = 2 },
            new Container { Kind = "Footlocker", Zone = IndustrialZone.PowerPlant, At = new Vector2(-102.25f, 30.5f), Floor = 2 },
            new Container { Kind = "Toolbox", Zone = IndustrialZone.PowerPlant, At = new Vector2(-103f, 5.75f), Floor = 0 },
            new Container { Kind = "ScrapPile", Zone = IndustrialZone.PowerPlant, At = new Vector2(-98.5f, 55.25f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Refinery, At = new Vector2(-12f, 20.75f), Floor = 0 },
            new Container { Kind = "Toolbox", Zone = IndustrialZone.Refinery, At = new Vector2(1.75f, 9f), Floor = 0 },
            new Container { Kind = "ScrapPile", Zone = IndustrialZone.Refinery, At = new Vector2(-52.25f, 35.5f), Floor = 0 },
            new Container { Kind = "AmmoCan", Zone = IndustrialZone.Refinery, At = new Vector2(-26f, 32.25f), Floor = 0 },
            new Container { Kind = "WeaponCase", Zone = IndustrialZone.Refinery, At = new Vector2(-39.75f, 14f), Floor = 1 },
            new Container { Kind = "MedicalBox", Zone = IndustrialZone.Refinery, At = new Vector2(-39.25f, 55f), Floor = 1 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Factory, At = new Vector2(18f, 9f), Floor = 0 },
            new Container { Kind = "Toolbox", Zone = IndustrialZone.Factory, At = new Vector2(65.75f, 42.75f), Floor = 0 },
            new Container { Kind = "AmmoCan", Zone = IndustrialZone.Factory, At = new Vector2(34.75f, 34.75f), Floor = 0 },
            new Container { Kind = "WeaponCase", Zone = IndustrialZone.Factory, At = new Vector2(18f, 42.75f), Floor = 1 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Factory, At = new Vector2(65.75f, 9f), Floor = 1 },
            new Container { Kind = "ScrapPile", Zone = IndustrialZone.Factory, At = new Vector2(32f, 54.75f), Floor = 0, Variant = "camp_slabs" },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Foundry, At = new Vector2(90f, 56.75f), Floor = 0 },
            new Container { Kind = "Toolbox", Zone = IndustrialZone.Foundry, At = new Vector2(105.75f, 41.75f), Floor = 0 },
            new Container { Kind = "ScrapPile", Zone = IndustrialZone.Scrapyard, At = new Vector2(-103f, 100.75f), Floor = 0 },
            new Container { Kind = "Toolbox", Zone = IndustrialZone.Scrapyard, At = new Vector2(-83.25f, 89f), Floor = 0 },
            new Container { Kind = "WeaponCase", Zone = IndustrialZone.Scrapyard, At = new Vector2(-23.25f, 102.75f), Floor = 0 },
            new Container { Kind = "ScrapPile", Zone = IndustrialZone.Scrapyard, At = new Vector2(-66.25f, 71.25f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Scrapyard, At = new Vector2(-44.25f, 102.5f), Floor = 0 },
            new Container { Kind = "ScrapPile", Zone = IndustrialZone.Scrapyard, At = new Vector2(-83.5f, 82f), Floor = 0 },
            new Container { Kind = "ScrapPile", Zone = IndustrialZone.Scrapyard, At = new Vector2(-100.25f, 74.25f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Scrapyard, At = new Vector2(15.5f, 95.75f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Foundry, At = new Vector2(23f, 71f), Floor = 0 },
            new Container { Kind = "AmmoCan", Zone = IndustrialZone.Foundry, At = new Vector2(80.75f, 102.75f), Floor = 0 },
            new Container { Kind = "WeaponCase", Zone = IndustrialZone.Foundry, At = new Vector2(77f, 71.25f), Floor = 1 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Foundry, At = new Vector2(32.75f, 101.5f), Floor = 1 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Foundry, At = new Vector2(44.75f, 102.75f), Floor = 0 },
            new Container { Kind = "WeaponCase", Zone = IndustrialZone.Foundry, At = new Vector2(87f, 85f), Floor = 0 },
            new Container { Kind = "WeaponCase", Zone = IndustrialZone.Foundry, At = new Vector2(87f, 88.75f), Floor = 0 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Foundry, At = new Vector2(104.75f, 102.75f), Floor = 1 },
            new Container { Kind = "WeaponCase", Zone = IndustrialZone.Foundry, At = new Vector2(104.75f, 85f), Floor = 2 },
            new Container { Kind = "Footlocker", Zone = IndustrialZone.Foundry, At = new Vector2(96.75f, 95.25f), Floor = 2 },
            new Container { Kind = "SupplyCrate", Zone = IndustrialZone.Foundry, At = new Vector2(106f, 71.5f), Floor = 0 },
            // the crates of the zone (IndustrialContainerBuilder), and a little more of the usual
            new Container { Kind = "ToolCabinet", Zone = IndustrialZone.Factory, At = new Vector2(1.35f, -49f), Floor = 0 },
            new Container { Kind = "ToolCabinet", Zone = IndustrialZone.Factory, At = new Vector2(-43.75f, -9f), Floor = 0 },
            new Container { Kind = "ToolCabinet", Zone = IndustrialZone.RailYard, At = new Vector2(62.25f, -79f), Floor = 0 },
            new Container { Kind = "ToolCabinet", Zone = IndustrialZone.RailYard, At = new Vector2(31.9f, -79f), Floor = 0 },
            new Container { Kind = "ToolCabinet", Zone = IndustrialZone.Warehouses, At = new Vector2(-42.6f, -71f), Floor = 0 },
            new Container { Kind = "ToolCabinet", Zone = IndustrialZone.Gate, At = new Vector2(-92.35f, -49f), Floor = 0 },
            new Container { Kind = "ToolCabinet", Zone = IndustrialZone.Scrapyard, At = new Vector2(-88.45f, 101f), Floor = 0 },
            new Container { Kind = "ToolCabinet", Zone = IndustrialZone.PowerPlant, At = new Vector2(-94.85f, 37f), Floor = 0 },
            new Container { Kind = "ControlCabinet", Zone = IndustrialZone.PowerPlant, At = new Vector2(-79.35f, 13f), Floor = 0 },
            new Container { Kind = "ControlCabinet", Zone = IndustrialZone.PowerPlant, At = new Vector2(-89.95f, 37f), Floor = 1 },
            new Container { Kind = "ControlCabinet", Zone = IndustrialZone.Refinery, At = new Vector2(0.4f, 21f), Floor = 0 },
            new Container { Kind = "ControlCabinet", Zone = IndustrialZone.Foundry, At = new Vector2(97.85f, 103f), Floor = 0 },
            new Container { Kind = "ControlCabinet", Zone = IndustrialZone.Factory, At = new Vector2(2f, -24.3f), Floor = 1 },
            new Container { Kind = "ControlCabinet", Zone = IndustrialZone.Factory, At = new Vector2(18f, 39.1f), Floor = 0 },
            new Container { Kind = "ControlCabinet", Zone = IndustrialZone.RailYard, At = new Vector2(19.35f, -65f), Floor = 0 },
            new Container { Kind = "HazmatDrum", Zone = IndustrialZone.Refinery, At = new Vector2(-10.55f, 9.15f), Floor = 0 },
            new Container { Kind = "HazmatDrum", Zone = IndustrialZone.Refinery, At = new Vector2(-6f, 20.85f), Floor = 0 },
            new Container { Kind = "HazmatDrum", Zone = IndustrialZone.PowerPlant, At = new Vector2(-69.15f, 21.45f), Floor = 0 },
            new Container { Kind = "HazmatDrum", Zone = IndustrialZone.Foundry, At = new Vector2(58.2f, 71.15f), Floor = 0 },
            new Container { Kind = "HazmatDrum", Zone = IndustrialZone.Scrapyard, At = new Vector2(-97.2f, 89.15f), Floor = 0 },
            new Container { Kind = "HazmatDrum", Zone = IndustrialZone.Warehouses, At = new Vector2(-5.15f, -97.85f), Floor = 0 },
            new Container { Kind = "HazmatDrum", Zone = IndustrialZone.Factory, At = new Vector2(64.85f, -47.4f), Floor = 0 },
            new Container { Kind = "PayrollSafe", Zone = IndustrialZone.Gate, At = new Vector2(-83.75f, -35.1f), Floor = 2 },
            new Container { Kind = "PayrollSafe", Zone = IndustrialZone.Factory, At = new Vector2(-53.9f, -45.05f), Floor = 1 },
            new Container { Kind = "PayrollSafe", Zone = IndustrialZone.Foundry, At = new Vector2(80.9f, 101.65f), Floor = 1 },
            new Container { Kind = "PayrollSafe", Zone = IndustrialZone.Warehouses, At = new Vector2(-23.55f, -71.1f), Floor = 1 },
            new Container { Kind = "ArmoredCrate", Zone = IndustrialZone.Foundry, At = new Vector2(90.1f, 32.5f), Floor = 0 },
            new Container { Kind = "ArmoredCrate", Zone = IndustrialZone.Foundry, At = new Vector2(105.05f, 56.9f), Floor = 0 },
            new Container { Kind = "ArmoredCrate", Zone = IndustrialZone.Factory, At = new Vector2(39.8f, 42.9f), Floor = 1 },
            new Container { Kind = "ArmoredCrate", Zone = IndustrialZone.RailYard, At = new Vector2(106.25f, -65.1f), Floor = 0 },
            new Container { Kind = "ArmoredCrate", Zone = IndustrialZone.PowerPlant, At = new Vector2(-69.1f, 32.8f), Floor = 1 },
            new Container { Kind = "ArmoredCrate", Zone = IndustrialZone.Scrapyard, At = new Vector2(-32.9f, 98.15f), Floor = 0 },
            new Container { Kind = "DuffelBag", Zone = IndustrialZone.Refinery, At = new Vector2(-11.95f, 14.05f), Floor = 0 },
            new Container { Kind = "DuffelBag", Zone = IndustrialZone.Scrapyard, At = new Vector2(-25.15f, 97.05f), Floor = 0 },
            new Container { Kind = "MedicalBox", Zone = IndustrialZone.Foundry, At = new Vector2(64.55f, 103f), Floor = 0 },
            new Container { Kind = "AmmoCan", Zone = IndustrialZone.PowerPlant, At = new Vector2(-103.15f, 26.65f), Floor = 0 },
        };

        public static readonly Squad[] Squads =
        {
            new Squad { Id = "gate_guard", Zone = IndustrialZone.Gate, At = new Vector2(-71f, -93f), Floor = 0, Members = new[] { new Member("Enemy_Riveter", 2) }, Routine = SquadRoutine.Camp, Way = new Vector2[0] },
            new Squad { Id = "south_patrol", Zone = IndustrialZone.Gate, At = new Vector2(-88f, -58f), Floor = 0, Members = new[] { new Member("Enemy_Raider", 1), new Member("Enemy_Ripper", 1) }, Routine = SquadRoutine.Patrol, Way = new Vector2[] { new Vector2(-102f, -58f), new Vector2(-70f, -58f), new Vector2(-62f, -76f), new Vector2(-70f, -58f) } },
            new Squad { Id = "admin_ground", Zone = IndustrialZone.Gate, At = new Vector2(-90f, -40f), Floor = 0, Members = new[] { new Member("Enemy_Overseer", 1), new Member("Enemy_Raider", 1), new Member("Enemy_Shotgunner", 1) }, Routine = SquadRoutine.Guard, Way = new Vector2[0] },
            new Squad { Id = "admin_top", Zone = IndustrialZone.Gate, At = new Vector2(-98f, -40f), Floor = 2, Members = new[] { new Member("Enemy_Rifleman", 1), new Member("Enemy_Stormer", 1) }, Routine = SquadRoutine.Guard, Way = new Vector2[0] },
            new Squad { Id = "wh_floor", Zone = IndustrialZone.Warehouses, At = new Vector2(-30f, -90f), Floor = 0, Members = new[] { new Member("Enemy_Loader", 1), new Member("Enemy_Riveter", 1), new Member("Enemy_Rifleman", 1) }, Routine = SquadRoutine.Patrol, Way = new Vector2[] { new Vector2(-42f, -80f), new Vector2(-16f, -80f), new Vector2(-16f, -97f), new Vector2(-42f, -97f) } },
            new Squad { Id = "wh_gallery", Zone = IndustrialZone.Warehouses, At = new Vector2(-8f, -86f), Floor = 1, Members = new[] { new Member("Enemy_Shotgunner", 1), new Member("Enemy_Riveter", 1) }, Routine = SquadRoutine.Patrol, Way = new Vector2[] { new Vector2(-6f, -94f), new Vector2(-6f, -76f), new Vector2(-22f, -72f) } },
            new Squad { Id = "container_yard", Zone = IndustrialZone.RailYard, At = new Vector2(40f, -90f), Floor = 0, Members = new[] { new Member("Enemy_Riveter", 1), new Member("Enemy_Drone", 1), new Member("Enemy_Ripper", 1) }, Routine = SquadRoutine.Patrol, Way = new Vector2[] { new Vector2(34f, -90f), new Vector2(56f, -90f), new Vector2(56f, -82f), new Vector2(34f, -82f) } },
            new Squad { Id = "rail_south", Zone = IndustrialZone.RailYard, At = new Vector2(103f, -57f), Floor = 0, Members = new[] { new Member("Enemy_Engineer", 1), new Member("Enemy_Rifleman", 1) }, Routine = SquadRoutine.Camp, Way = new Vector2[0] },
            new Squad { Id = "assembly", Zone = IndustrialZone.Factory, At = new Vector2(-20f, -27f), Floor = 0, Members = new[] { new Member("Enemy_Overseer", 1), new Member("Enemy_Loader", 1), new Member("Enemy_Welder", 1), new Member("Enemy_Riveter", 1) }, Routine = SquadRoutine.Patrol, Way = new Vector2[] { new Vector2(-38f, -27f), new Vector2(-10f, -26f), new Vector2(-10f, -46f), new Vector2(-38f, -46f) } },
            new Squad { Id = "assembly_gallery", Zone = IndustrialZone.Factory, At = new Vector2(-30f, -12f), Floor = 1, Members = new[] { new Member("Enemy_Engineer", 1), new Member("Enemy_Riveter", 1) }, Routine = SquadRoutine.Guard, Way = new Vector2[0] },
            new Squad { Id = "machine_hall", Zone = IndustrialZone.Factory, At = new Vector2(42f, -31f), Floor = 0, Members = new[] { new Member("Enemy_Welder", 1), new Member("Enemy_Riveter", 1), new Member("Enemy_Raider", 1) }, Routine = SquadRoutine.Patrol, Way = new Vector2[] { new Vector2(24f, -31f), new Vector2(60f, -31f), new Vector2(63f, -47f), new Vector2(24f, -47f) } },
            new Squad { Id = "boss_dynamo", Zone = IndustrialZone.PowerPlant, At = new Vector2(-87f, 21f), Floor = 0, Members = new[] { new Member("Enemy_Dynamo", 1), new Member("Enemy_Electrician", 2) }, Routine = SquadRoutine.Guard, Way = new Vector2[0], Boss = true },
            new Squad { Id = "refinery", Zone = IndustrialZone.Refinery, At = new Vector2(-24f, 21f), Floor = 0, Members = new[] { new Member("Enemy_Slagger", 1), new Member("Enemy_Gasser", 1), new Member("Enemy_Riveter", 1) }, Routine = SquadRoutine.Patrol, Way = new Vector2[] { new Vector2(-24f, 6f), new Vector2(-24f, 41f), new Vector2(-35f, 41f), new Vector2(-35f, 6f) } },
            new Squad { Id = "rolling_mill", Zone = IndustrialZone.Factory, At = new Vector2(40f, 20f), Floor = 0, Members = new[] { new Member("Enemy_Slagger", 1), new Member("Enemy_Welder", 1), new Member("Enemy_Loader", 1) }, Routine = SquadRoutine.Patrol, Way = new Vector2[] { new Vector2(22f, 20f), new Vector2(56f, 20f), new Vector2(56f, 30f), new Vector2(37f, 30.6f) } },
            new Squad { Id = "ore_gate", Zone = IndustrialZone.Foundry, At = new Vector2(87f, 52f), Floor = 0, Members = new[] { new Member("Enemy_Electrician", 1), new Member("Enemy_Raider", 1) }, Routine = SquadRoutine.Guard, Way = new Vector2[0] },
            new Squad { Id = "coal_yard", Zone = IndustrialZone.Scrapyard, At = new Vector2(-2f, 84f), Floor = 0, Members = new[] { new Member("Enemy_Drone", 2), new Member("Enemy_Slagger", 1) }, Routine = SquadRoutine.Patrol, Way = new Vector2[] { new Vector2(-14f, 72f), new Vector2(12f, 76f), new Vector2(12f, 94f), new Vector2(-2f, 100f) } },
            new Squad { Id = "boss_compactor", Zone = IndustrialZone.Scrapyard, At = new Vector2(-54f, 86f), Floor = 0, Members = new[] { new Member("Enemy_Compactor", 1), new Member("Enemy_Ripper", 2) }, Routine = SquadRoutine.Guard, Way = new Vector2[0], Boss = true },
            new Squad { Id = "boss_foreman", Zone = IndustrialZone.Foundry, At = new Vector2(46f, 81f), Floor = 0, Members = new[] { new Member("Enemy_Foreman", 1), new Member("Enemy_Overseer", 1), new Member("Enemy_Loader", 1) }, Routine = SquadRoutine.Guard, Way = new Vector2[0], Boss = true },
            new Squad { Id = "tower", Zone = IndustrialZone.Foundry, At = new Vector2(96f, 95f), Floor = 1, Members = new[] { new Member("Enemy_Overseer", 1), new Member("Enemy_Stormer", 1) }, Routine = SquadRoutine.Guard, Way = new Vector2[0] },
            new Squad { Id = "camp_canteen", Zone = IndustrialZone.Gate, At = new Vector2(-88f, -24.5f), Floor = 0, Members = new[] { new Member("Enemy_Raider", 1), new Member("Enemy_Ripper", 1), new Member("Enemy_Ranged", 1) }, Routine = SquadRoutine.Camp, Way = new Vector2[0], Variant = "camp_canteen" },
            new Squad { Id = "camp_lab", Zone = IndustrialZone.Factory, At = new Vector2(57f, -19.5f), Floor = 0, Members = new[] { new Member("Enemy_Gasser", 2) }, Routine = SquadRoutine.Guard, Way = new Vector2[0], Variant = "camp_lab" },
            new Squad { Id = "camp_catwalk", Zone = IndustrialZone.Refinery, At = new Vector2(-39f, 30f), Floor = 1, Members = new[] { new Member("Enemy_Riveter", 1), new Member("Enemy_Electrician", 1) }, Routine = SquadRoutine.Patrol, Way = new Vector2[] { new Vector2(-39f, 18f), new Vector2(-39f, 54f), new Vector2(-14f, 39.5f) }, Variant = "camp_catwalk" },
            new Squad { Id = "camp_slabs", Zone = IndustrialZone.Factory, At = new Vector2(52f, 54f), Floor = 0, Members = new[] { new Member("Enemy_Loader", 1), new Member("Enemy_Welder", 1) }, Routine = SquadRoutine.Camp, Way = new Vector2[0], Variant = "camp_slabs" },
            new Squad { Id = "camp_control", Zone = IndustrialZone.PowerPlant, At = new Vector2(-80f, 32f), Floor = 2, Members = new[] { new Member("Enemy_Engineer", 1), new Member("Enemy_Rifleman", 1) }, Routine = SquadRoutine.Guard, Way = new Vector2[0], Variant = "camp_control" },
        };

        public static readonly Exit[] Exits =
        {
            new Exit { Id = "gate_barrier", Name = "Main Gate", At = new Vector2(-62f, -104f), Rule = ExitRule.OpensAfter, OpensAfter = 300f },
            new Exit { Id = "rail_end", Name = "Rail Tunnel", At = new Vector2(95f, -105f), Rule = ExitRule.Always },
            new Exit { Id = "cooling_tunnel", Name = "Cooling Tunnel", At = new Vector2(-98f, 49f), Rule = ExitRule.CallIn },
            new Exit { Id = "furnace_vent", Name = "Furnace Vent", At = new Vector2(104f, 77f), Rule = ExitRule.Always, Hidden = true },
        };

        public static readonly Hazard[] Hazards =
        {
            new Hazard { Id = "slag_channel", Kind = HazardKind.SlagChannel, Area = Area(50.5f, 52.5f, 72f, 81f), Floor = 0 },
            new Hazard { Id = "furnace_heat", Kind = HazardKind.FurnaceHeat, Area = Around(52.5f, 85f, 4.5f), Radius = 4.5f, Floor = 0 },
            new Hazard { Id = "casting_east", Kind = HazardKind.CastingLine, Area = Area(52f, 68f, 78.6f, 80.6f), Floor = 0 },
            new Hazard { Id = "conv_a1", Kind = HazardKind.Conveyor, Area = Area(-38f, -14f, -41.8f, -40.2f), Floor = 0 },
            new Hazard { Id = "conv_a2", Kind = HazardKind.Conveyor, Area = Area(-38f, -14f, -31.8f, -30.2f), Floor = 0 },
            new Hazard { Id = "conv_m1", Kind = HazardKind.Conveyor, Area = Area(27f, 39f, -40.3f, -38.7f), Floor = 0 },
            new Hazard { Id = "conv_m2", Kind = HazardKind.Conveyor, Area = Area(46f, 58f, -40.3f, -38.7f), Floor = 0 },
            new Hazard { Id = "trafo", Kind = HazardKind.Transformer, Area = Area(-83.5f, -71f, -3.5f, 8.8f), Floor = 0 },
            new Hazard { Id = "steam_1", Kind = HazardKind.Steam, Area = Around(-24f, 21f, 1.6f), Radius = 1.6f, Floor = 0 },
            new Hazard { Id = "steam_2", Kind = HazardKind.Steam, Area = Around(-34f, 40f, 1.6f), Radius = 1.6f, Floor = 0 },
            new Hazard { Id = "steam_3", Kind = HazardKind.Steam, Area = Around(-86f, 29f, 1.6f), Radius = 1.6f, Floor = 0 },
            new Hazard { Id = "steam_4", Kind = HazardKind.Steam, Area = Around(30f, 29f, 1.6f), Radius = 1.6f, Floor = 0 },
            new Hazard { Id = "gas_cold", Kind = HazardKind.Gas, Area = Area(17f, 24f, -79f, -66f), Floor = 0 },
            new Hazard { Id = "gas_lab", Kind = HazardKind.Gas, Area = Area(49f, 53f, -21f, -10f), Floor = 0 },
            new Hazard { Id = "gas_pool", Kind = HazardKind.Gas, Area = Around(-39f, 54.5f, 3f), Radius = 3f, Floor = 0 },
            new Hazard { Id = "press", Kind = HazardKind.Press, Area = Area(-97f, -90f, 92f, 94.5f), Floor = 0 },
            new Hazard { Id = "train", Kind = HazardKind.Train, Area = Area(96.4f, 99.6f, -110f, 30f), Floor = 0 },
            new Hazard { Id = "fire_flare", Kind = HazardKind.Fire, Area = Around(-4f, 52f, 2.2f), Radius = 2.2f, Floor = 0 },
        };

        public static readonly EventSpot[] EventSpots =
        {
            new EventSpot(IndustrialEvent.NightFreight, new Vector2(98f, -30f)),
            new EventSpot(IndustrialEvent.ShiftSiren, new Vector2(30f, -5f)),
            new EventSpot(IndustrialEvent.Blackout, new Vector2(-98f, 2.5f)),
            new EventSpot(IndustrialEvent.ToxicLeak, new Vector2(-22f, 38f)),
            new EventSpot(IndustrialEvent.MagnetDrop, new Vector2(-50f, 92f)),
            new EventSpot(IndustrialEvent.Tapping, new Vector2(52f, 79.5f)),
        };

        public static readonly Story[] Stories =
        {
            new Story { Id = "last_bus", At = new Vector2(-96.25f, -104.25f), Floor = 0, Radius = 2f },
            new Story { Id = "time_clock", At = new Vector2(-77.75f, -95.25f), Floor = 0, Radius = 1.2f },
            new Story { Id = "picket_line", At = new Vector2(-55.25f, -53f), Floor = 0, Radius = 1f },
            new Story { Id = "driverless_truck", At = new Vector2(-33.25f, -69f), Floor = 0, Radius = 1.2f },
            new Story { Id = "rack_barricade", At = new Vector2(-50.25f, -79.85f), Floor = 0, Radius = 1.6f },
            new Story { Id = "driver_camp", At = new Vector2(39.75f, -78.75f), Floor = 0, Radius = 1.5f },
            new Story { Id = "half_container", At = new Vector2(73.75f, -90.25f), Floor = 0, Radius = 1.6f },
            new Story { Id = "switchman", At = new Vector2(104.75f, -69f), Floor = 1, Radius = 1f },
            new Story { Id = "relief_train", At = new Vector2(102.25f, -9.75f), Floor = 0, Radius = 1.8f },
            new Story { Id = "directors_farewell", At = new Vector2(-98.25f, -46.25f), Floor = 2, Radius = 1.4f },
            new Story { Id = "canteen_menu", At = new Vector2(-88.25f, -16.25f), Floor = 0, Radius = 1f },
            new Story { Id = "fire_brigade", At = new Vector2(-70.25f, -16.25f), Floor = 0, Radius = 1.2f },
            new Story { Id = "half_car", At = new Vector2(-26.25f, -25f), Floor = 0, Radius = 0.8f },
            new Story { Id = "belt_birthday", At = new Vector2(-13.25f, -42.75f), Floor = 0, Radius = 1.4f },
            new Story { Id = "locker_14", At = new Vector2(25.75f, -13.75f), Floor = 0, Radius = 1f },
            new Story { Id = "test_9", At = new Vector2(63.75f, -15.25f), Floor = 0, Radius = 1f },
            new Story { Id = "hand_power", At = new Vector2(-79.25f, 33.75f), Floor = 1, Radius = 1.2f },
            new Story { Id = "chalk_crosses", At = new Vector2(-94.75f, 45.25f), Floor = 0, Radius = 1.4f },
            new Story { Id = "patched_leak", At = new Vector2(-39.25f, 21.75f), Floor = 0, Radius = 1.2f },
            new Story { Id = "flare_watch", At = new Vector2(4.75f, 54.75f), Floor = 0, Radius = 1.2f },
            new Story { Id = "last_slab", At = new Vector2(45f, 15.5f), Floor = 0, Radius = 1.2f },
            new Story { Id = "wedding", At = new Vector2(-36.25f, 81f), Floor = 0, Radius = 1.6f },
            new Story { Id = "bear_trap", At = new Vector2(-90f, 75.75f), Floor = 0, Radius = 1.2f },
            new Story { Id = "coal_children", At = new Vector2(11.75f, 85.75f), Floor = 0, Radius = 1.2f },
            new Story { Id = "foundry_bell", At = new Vector2(31.25f, 74.75f), Floor = 0, Radius = 1.2f },
            new Story { Id = "rivet_wall", At = new Vector2(99.75f, 89.75f), Floor = 2, Radius = 1f },
        };

        // the places of quests.places.json, for the nav check
        public static readonly QuestSpot[] QuestSpots =
        {
            new QuestSpot("i_gate_lodge", new Vector2(-70f, -103f), 4f, 0),
            new QuestSpot("i_locker_room", new Vector2(26f, -18f), 4f, 0),
            new QuestSpot("i_control_room", new Vector2(-86f, 32f), 4f, 2),
            new QuestSpot("i_rail_yard", new Vector2(104f, -68f), 4f, 0),
            new QuestSpot("i_foreman_office", new Vector2(97f, 97f), 4f, 2),
            new QuestSpot("i_vault", new Vector2(89f, 87.5f), 2.5f, 0),
        };

        public static readonly MapVariant[] Variants =
        {
            new MapVariant("camp_canteen", 0.55f),
            new MapVariant("camp_lab", 0.5f),
            new MapVariant("camp_catwalk", 0.45f),
            new MapVariant("camp_slabs", 0.5f),
            new MapVariant("camp_control", 0.5f),
            new MapVariant("wagon_open_a", 1f, "wagon"),
            new MapVariant("wagon_open_b", 1f, "wagon"),
            new MapVariant("truck_loot", 0.5f),
        };

        public static readonly Vector2[] ReinforcementSpots =
        {
            new Vector2(-104f, -58f), new Vector2(104f, -58f), new Vector2(104f, 0f), new Vector2(-104f, 62f), new Vector2(-14f, 70f), new Vector2(74f, 62f), new Vector2(10f, -100f),
        };

        // The Dynamo's shield hangs on these three.
        public static readonly Vector2[] FuseBoxes = { new Vector2(-102f, 21f), new Vector2(-80f, 14f), new Vector2(-81.5f, 29.2f) };

        public static Prop[] Props => IndustrialProps.All;

        public static Vector3 World(Vector2 at, int floor) => new Vector3(at.x, floor * StoreyHeight, at.y);

        // Which bonus table (Loot_Tier1..3) a container rolls. The way up pays: one more on floors 1 and 2.
        public static int LootTier(IndustrialZone zone, int floor)
        {
            int tier = zone == IndustrialZone.Gate ? 1 : zone == IndustrialZone.PowerPlant || zone == IndustrialZone.Foundry ? 3 : 2;
            return Mathf.Min(3, tier + (floor > 0 ? 1 : 0));
        }

        public static float Difficulty(IndustrialZone zone)
        {
            switch (zone)
            {
                case IndustrialZone.Gate: return 0.25f;
                case IndustrialZone.Warehouses: return 0.45f;
                case IndustrialZone.RailYard: return 0.5f;
                case IndustrialZone.Scrapyard: return 0.7f;
                case IndustrialZone.PowerPlant: return 0.8f;
                case IndustrialZone.Foundry: return 0.95f;
                default: return 0.6f;
            }
        }

        // the squad of a SquadBrain object in the scene ("Squad <id>"), null if it is none of these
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
                    yield return World(squad.At, squad.Floor);
        }

        static Rect Area(float xMin, float xMax, float zMin, float zMax) => Rect.MinMaxRect(xMin, zMin, xMax, zMax);

        static Rect Around(float x, float z, float radius) => Rect.MinMaxRect(x - radius, z - radius, x + radius, z + radius);

        static Block Round(string piece, IndustrialZone zone, float x, float z, float radius) =>
            new Block { Piece = piece, Zone = zone, Area = Around(x, z, radius), Radius = radius };
    }
}
