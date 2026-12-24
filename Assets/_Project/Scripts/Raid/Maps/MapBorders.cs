#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using static Dustline.Raid.MapBorder;

namespace Dustline.Raid
{
    // What each map has around it (MapBorder): which stretch of its edge is a wood, a bank, rocks, a fence, a wall or a field
    // hedge, which roads leave it, what grows there.
    public static class MapBorders
    {
        // the walls of the tutorial
        public const float TutorialHalf = 19.5f;

        public static readonly Course Valeria = new Course
        {
            Scene = Core.SceneNames.Raid, HalfX = ValeriaLayout.Half, HalfZ = ValeriaLayout.Half, Seed = 11,
            Stretches = new[]
            {
                new Stretch('N', -99f, -24f, Style.Wood), new Stretch('N', -24f, 2f, Style.Wall), new Stretch('N', 2f, 34f, Style.Bank), new Stretch('N', 34f, 99f, Style.Rocks),
                new Stretch('E', 28f, 99f, Style.Rocks), new Stretch('E', -20f, 28f, Style.Fence), new Stretch('E', -99f, -20f, Style.Bank),
                new Stretch('S', -99f, -34f, Style.Wood), new Stretch('S', -34f, 8f, Style.Hedge), new Stretch('S', 8f, 34f, Style.Fence), new Stretch('S', 34f, 99f, Style.Bank),
                new Stretch('W', -99f, -24f, Style.Wood), new Stretch('W', -24f, 6f, Style.Wall), new Stretch('W', 6f, 34f, Style.Hedge), new Stretch('W', 34f, 99f, Style.Wood),
            },
            Ways = Leaving(ValeriaLayout.Roads, ValeriaLayout.Half, ValeriaLayout.Half),
        };

        public static readonly Course Suburbs = new Course
        {
            Scene = Core.SceneNames.RaidSuburbs, HalfX = SuburbsLayout.Half, HalfZ = SuburbsLayout.Half, Seed = 13, Else = Style.Fence,
            Stretches = new[]
            {
                new Stretch('N', -99f, 60f, Style.Bank), new Stretch('N', 60f, 99f, Style.Wood),
                new Stretch('E', 20f, 99f, Style.Wood), new Stretch('E', -4f, 20f, Style.Wall), new Stretch('E', -45f, -4f, Style.Fence), new Stretch('E', -99f, -45f, Style.Bank),
                new Stretch('S', -99f, -40f, Style.Wood), new Stretch('S', -40f, 0f, Style.Hedge), new Stretch('S', 0f, 56f, Style.Wall), new Stretch('S', 56f, 99f, Style.Wood),
                new Stretch('W', -99f, -40f, Style.Wood), new Stretch('W', -40f, 0f, Style.Fence), new Stretch('W', 0f, 40f, Style.Hedge), new Stretch('W', 40f, 99f, Style.Wood),
            },
            Ways = With(Leaving(SuburbsLayout.Roads, SuburbsLayout.Half, SuburbsLayout.Half),
                // the old railway along the north edge
                new Way(new[] { new Vector2(-112f, 78.5f), new Vector2(112f, 78.5f) }, 1.9f, WayKind.Free)),
        };

        public static readonly Course Harvest = Golden(new Course
        {
            Scene = Core.SceneNames.RaidHarvest, HalfX = HarvestLayout.Half, HalfZ = HarvestLayout.Half, Seed = 17, Else = Style.Hedge, Density = 0.85f,
            Tall = "Birch*3 Beech*3 Oak*3 Scots", Shrubs = "Hazel*2 Thorn*4 Bramble*3 Fern", Small = "Grass*8 Flowers*2 Fern",
            Stretches = new[]
            {
                new Stretch('N', -99f, -50f, Style.Wood), new Stretch('N', -50f, 10f, Style.Fence), new Stretch('N', 10f, 50f, Style.Hedge), new Stretch('N', 50f, 99f, Style.Wood),
                new Stretch('E', 40f, 99f, Style.Wood), new Stretch('E', 0f, 40f, Style.Wall), new Stretch('E', -50f, 0f, Style.Hedge), new Stretch('E', -99f, -50f, Style.Fence),
                new Stretch('S', -99f, -50f, Style.Fence), new Stretch('S', -50f, 0f, Style.Hedge), new Stretch('S', 0f, 44f, Style.Bank), new Stretch('S', 44f, 99f, Style.Wood),
                new Stretch('W', -99f, -50f, Style.Wood), new Stretch('W', -50f, -10f, Style.Hedge), new Stretch('W', -10f, 30f, Style.Fence), new Stretch('W', 30f, 60f, Style.Hedge), new Stretch('W', 60f, 99f, Style.Wood),
            },
            Ways = With(Leaving(HarvestLayout.Roads, HarvestLayout.Half, HarvestLayout.Half), new Way(Onward(HarvestLayout.Rails, HarvestLayout.Half, HarvestLayout.Half), 1.7f, WayKind.Free)),
        });

        public static readonly Course Depot = Evening(new Course
        {
            Scene = Core.SceneNames.RaidDepot, HalfX = DepotLayout.Half, HalfZ = DepotLayout.Half, Seed = 19,
            Tall = "Birch*5 Beech*2 Spruce_B*2 Snag", Young = "Young_Leaf*3 Sapling*4 Young_Spruce", Shrubs = "Hazel*2 Thorn*3 Bramble*5 Fern",
            Stretches = new[]
            {
                new Stretch('N', -99f, -40f, Style.Bank), new Stretch('N', -40f, 20f, Style.Wall), new Stretch('N', 20f, 99f, Style.Bank),
                new Stretch('E', 20f, 99f, Style.Bank), new Stretch('E', -70f, 20f, Style.Wood), new Stretch('E', -99f, -70f, Style.Rocks),
                new Stretch('S', -99f, -40f, Style.Bank), new Stretch('S', -40f, 30f, Style.Wall), new Stretch('S', 30f, 99f, Style.Wood),
                new Stretch('W', -99f, -40f, Style.Wood), new Stretch('W', -40f, 30f, Style.Bank), new Stretch('W', 30f, 99f, Style.Wood),
            },
            Ways = With(Leaving(DepotLayout.Roads, DepotLayout.Half, DepotLayout.Half), Tracks()),
        });

        public static readonly Course Forest = Snowy(new Course
        {
            Scene = Core.SceneNames.RaidForest, HalfX = ForestLayout.Half, HalfZ = ForestLayout.Half, Seed = 23, Density = 1.1f, Relief = 1.25f,
            Tall = "Spruce_A*5 Spruce_B*5 Snag", Young = "Young_Spruce*5 Sapling", Shrubs = "Thorn*2 Young_Spruce*3 Bramble*2 Rock_A", Small = "Grass*3 Reed",
            Stretches = new[]
            {
                new Stretch('N', -99f, -50f, Style.Rocks), new Stretch('N', -50f, 0f, Style.Bank), new Stretch('N', 0f, 60f, Style.Rocks), new Stretch('N', 60f, 99f, Style.Bank),
                new Stretch('E', 30f, 99f, Style.Rocks), new Stretch('E', -20f, 30f, Style.Bank), new Stretch('E', -60f, -20f, Style.Rocks),
                new Stretch('S', -60f, -20f, Style.Rocks), new Stretch('S', 20f, 60f, Style.Bank), new Stretch('W', -50f, -10f, Style.Bank), new Stretch('W', 20f, 60f, Style.Rocks),
            },
            Ways = With(Leaving(ForestLayout.Roads, ForestLayout.Half, ForestLayout.Half), new Way(Onward(ForestLayout.Brook.Points, ForestLayout.Half, ForestLayout.Half), ForestLayout.Brook.HalfWidth + 0.2f, WayKind.Free)),
            // the cable of the gondola comes in low
            Keep = p => p.x > ForestLayout.Half && Mathf.Abs(p.y - ForestLayout.GondolaFrom.y) < 3f,
        });

        // the plain before the quarry; the rock in the north and the east is the map's own
        public static readonly Course Quarry = Dry(new Course
        {
            Scene = Core.SceneNames.RaidQuarry, HalfX = QuarryLayout.Half, HalfZ = QuarryLayout.Half, Seed = 31, Over = true, Else = Style.Own, Density = 0.55f, Relief = 1.6f,
            Tall = "Scots*4 Oak*2 Snag", Young = "Sapling*2 Young_Leaf", Shrubs = "Thorn*4 Bramble*3 Rock_A*4 Rock_B*3 Outcrop", Small = "Grass*7 Flowers",
            Fallen = false,
            // the fence is open for the haul road in the west; in the east the stone truck comes in, only its lane stays free
            Stretches = new[] { new Stretch('E', -78.5f, -69f, Style.Rocks) },
            Ways = new[]
            {
                new Way(new[] { new Vector2(-118f, -76.5f), new Vector2(-86f, -76.5f) }, 7.4f, WayKind.Street), new Way(new[] { new Vector2(86f, -73.4f), new Vector2(118f, -73.4f) }, 2.8f, WayKind.Free),
            },
            Own = QuarryPlain,
        });

        static float QuarryPlain(Vector2 p)
        {
            for (float by = 0f; by < 4.1f; by += 1f)
                foreach (Vector2 off in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
                    if (QuarryDressing.PlateauAt(p.x + off.x * by, p.y + off.y * by) > 0f)
                        return by;
            return 5f;
        }

        // ----- Rust Harbor: the port in the north and east, the beach, the jungle -----

        static float HarborLand(Vector2 p)
        {
            for (float by = 0f; by < 4.1f; by += 1f)
                foreach (Vector2 off in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
                    if (HarborLayout.IsWet(p + off * by))
                        return by;
            return 5f;
        }

        static float InJungle(Vector2 p) => Mathf.Min(p.x - 30f, -20f - p.y);
        static float OnBeach(Vector2 p) => -60f - p.x;

        public static readonly Course HarborPort = new Course
        {
            Scene = Core.SceneNames.RaidHarbor, Name = "Port", HalfX = HarborLayout.HalfX, HalfZ = HarborLayout.HalfZ, Seed = 29, Over = true, Else = Style.Yard, Density = 0.5f,
            Tall = "Palm*3 Jungle", Small = "Grass", Yard = "Pallets*4 Scrap*3 Pipes*2", Ways = Open(Leaving(HarborLayout.Ways, HarborLayout.HalfX, HarborLayout.HalfZ)),
            Own = p => Mathf.Min(HarborLand(p), -InJungle(p), p.y < 0f ? -OnBeach(p) : 9f),
            // the skyline stands there
            Keep = p => p.y > HarborLayout.HalfZ + 11f || p.x > HarborLayout.HalfX + 13f && p.y > 0f,
        };

        public static readonly Course HarborJungle = Tropical(new Course
        {
            Scene = Core.SceneNames.RaidHarbor, Name = "Jungle", HalfX = HarborLayout.HalfX, HalfZ = HarborLayout.HalfZ, Seed = 37, Over = true, Else = Style.Wood, Density = 0.8f, Relief = 1f,
            Tall = "Palm*4 Jungle*5", Young = "Palm*2 BigLeaf*5", Shrubs = "BigLeaf*4 Fern*3 Bramble*3 Hazel*2", Small = "Fern*5 Grass*3 Flowers",
            Ways = Open(Leaving(HarborLayout.Ways, HarborLayout.HalfX, HarborLayout.HalfZ)), Own = InJungle,
        });

        public static readonly Course HarborBeach = Tropical(new Course
        {
            Scene = Core.SceneNames.RaidHarbor, Name = "Beach", HalfX = HarborLayout.HalfX, HalfZ = HarborLayout.HalfZ, Seed = 41, Over = true, Else = Style.Rocks, Density = 0.7f, Relief = 1f,
            Tall = "Palm", Young = "Palm*2 BigLeaf", Shrubs = "Bramble*2 BigLeaf*2 Rock_A Rock_B", Small = "Grass*6 Reed",
            Ways = Open(Leaving(HarborLayout.Ways, HarborLayout.HalfX, HarborLayout.HalfZ)), Own = p => p.y > 0f ? -1f : Mathf.Min(HarborLand(p), OnBeach(p)),
        });

        // ----- Checkpoint Zero: meadows in the west, the strip, and the gardens on the other side of the river -----

        public static readonly Course CheckpointWest = Evening(new Course
        {
            Scene = Core.SceneNames.RaidCheckpoint, Name = "West", HalfX = CheckpointLayout.HalfX, HalfZ = CheckpointLayout.HalfZ, Seed = 43, Over = true, Else = Style.Own,
            Tall = "Birch*3 Scots*3 Spruce_A*2 Beech", Own = p => -31f - p.x,
            Ways = With(Open(Leaving(CheckpointLayout.Ways, CheckpointLayout.HalfX, CheckpointLayout.HalfZ)),
                // the queue stands on and beside the road
                new Way(new[] { new Vector2(-170f, 0f), new Vector2(-124f, 0f) }, 10f, WayKind.Free)),
        });

        public static readonly Course CheckpointStrip = Paint(new Course
        {
            Scene = Core.SceneNames.RaidCheckpoint, Name = "Strip", HalfX = CheckpointLayout.HalfX, HalfZ = CheckpointLayout.HalfZ, Seed = 47, Over = true, Else = Style.Own, Density = 0.6f,
            Tall = "Birch*3 Snag Scots", Small = "Grass*8 Flowers*3", Own = p => Mathf.Min(p.x + 9f, 45f - p.x),
            Ways = Open(Leaving(CheckpointLayout.Ways, CheckpointLayout.HalfX, CheckpointLayout.HalfZ)),
        }, Layer.Floor, "meadow", 0.94f, 0.94f, 0.8f);

        public static readonly Course CheckpointEast = Blossom(new Course
        {
            Scene = Core.SceneNames.RaidCheckpoint, Name = "East", HalfX = CheckpointLayout.HalfX, HalfZ = CheckpointLayout.HalfZ, Seed = 53, Over = true, Else = Style.Own, Density = 0.75f,
            Tall = "Birch*4 Oak*2 Beech*2", Young = "Young_Leaf*3 Sapling", Shrubs = "Thorn*5 Hazel*2 Bramble", Small = "Grass*4 Flowers*4",
            Ways = Open(Leaving(CheckpointLayout.Ways, CheckpointLayout.HalfX, CheckpointLayout.HalfZ)), Own = p => p.x - 72f,
            Keep = p => Backdrop(CheckpointLayout.Backdrop, p),
        });

        static bool Backdrop(CheckpointLayout.Prop[] props, Vector2 p)
        {
            foreach (CheckpointLayout.Prop prop in props)
                if (new Vector2(prop.Position.x - p.x, prop.Position.z - p.y).magnitude < 3.5f)
                    return true;
            return false;
        }

        // ----- Old Tungelheim: before the city wall in the west and the south lies the green -----

        public static readonly Course OldTown = Golden(new Course
        {
            Scene = Core.SceneNames.RaidOldTown, HalfX = OldTownLayout.Half + 1.1f, HalfZ = OldTownLayout.Half + 1.1f, Seed = 59, Over = true, Else = Style.Own, Density = 0.7f, Relief = 1.1f,
            Tall = "Oak*4 Beech*3 Birch*2", Young = "Young_Leaf*3 Sapling*2", Shrubs = "Thorn*4 Hazel*2 Bramble*2 Rock_A", Small = "Grass*6 Flowers*2 Fern",
            Ways = new[]
            {
                // the tram in the west, the street through the gate in the south
                new Way(new[] { new Vector2(-114f, -30f), new Vector2(-78f, -30f) }, 5.4f, WayKind.Free), new Way(new[] { new Vector2(-68f, -114f), new Vector2(-68f, -78f) }, 4.6f, WayKind.Free),
            },
            Own = p => Mathf.Max(-(OldTownLayout.Half + 1.1f) - p.x, -(OldTownLayout.Half + 1.1f) - p.y),
        });

        // the gardens behind the rows of houses in the north and the east
        public static readonly Course OldTownGardens = Golden(new Course
        {
            Scene = Core.SceneNames.RaidOldTown, Name = "Gardens", HalfX = OldTownLayout.Half + 4f, HalfZ = 54f, Seed = 67, Over = true, Else = Style.Own, Density = 0.7f, Relief = 0.5f,
            Tall = "Oak*2 Birch*2 Beech*3", Young = "Young_Leaf*3 Sapling*3", Shrubs = "Thorn*5 Hazel*3 Bramble", Small = "Grass*4 Flowers*4",
            Own = p => Mathf.Max(p.y - 54f, p.x - OldTownLayout.Half - 4f) > 0f && p.x > -OldTownLayout.Half && p.y > -OldTownLayout.Half ? Mathf.Min(HouseFree(p), Mathf.Abs(p.x - 3f) - 26f) : -1f,
            Ways = new[] { new Way(new[] { new Vector2(78f, -30f), new Vector2(114f, -30f) }, 5.4f, WayKind.Free) },
            // the great hall
            Annex = Rect.MinMaxRect(-23f, 54f, 29f, 78f),
        });

        // the same behind the great hall, which reaches farther north
        public static readonly Course OldTownHall = Golden(new Course
        {
            Scene = Core.SceneNames.RaidOldTown, Name = "Hall", HalfX = OldTownLayout.Half, HalfZ = 78f, Seed = 71, Over = true, Else = Style.Own, Density = 0.7f, Relief = 0.5f,
            Tall = "Oak*2 Birch*2 Beech*3", Young = "Young_Leaf*3 Sapling*3", Shrubs = "Thorn*5 Hazel*3 Bramble", Small = "Grass*4 Flowers*4",
            Own = p => p.y > 79f ? Mathf.Min(HouseFree(p), 27f - Mathf.Abs(p.x - 3f)) : -1f,
        });

        static float HouseFree(Vector2 p)
        {
            float best = 9f;
            foreach (var rows in new[] { OldTownLayout.FacadeRows, OldTownLayout.Skyline })
                foreach (OldTownLayout.FacadeRow row in rows)
                {
                    Rect area = row.Area;
                    best = Mathf.Min(best, Mathf.Max(Mathf.Abs(p.x - area.center.x) - area.width * 0.5f, Mathf.Abs(p.y - area.center.y) - area.height * 0.5f) - 0.8f);
                }
            return best;
        }

        // ----- the Industrial Zone: waste land around the wall -----

        public static readonly Course Industrial = Sooty(new Course
        {
            Scene = Core.SceneNames.RaidIndustrial, HalfX = IndustrialLayout.Half, HalfZ = IndustrialLayout.Half, Seed = 61, Over = true, Else = Style.Yard, Density = 0.5f,
            Tall = "Birch*3 Snag*2", Young = "Sapling*3 Young_Leaf", Shrubs = "Bramble*3 Thorn*2 Scrap*2 Rock_A", Small = "Grass*6", Yard = "Scrap*5 Pipes*3 Pallets*2",
            Stretches = new[]
            {
                new Stretch('S', -50f, 20f, Style.Own), new Stretch('W', -40f, 40f, Style.Own), new Stretch('S', -200f, -80f, Style.Own), new Stretch('W', -200f, -72f, Style.Own), new Stretch('W', 74f, 200f, Style.Own),
            },
            Ways = new[]
            {
                new Way(new[] { new Vector2(-62f, -140f), new Vector2(-62f, -108f) }, 4.4f, WayKind.Free), new Way(new[] { new Vector2(-140f, -58f), new Vector2(-108f, -58f) }, 4.4f, WayKind.Free),
                new Way(new[] { new Vector2(108f, -58f), new Vector2(140f, -58f) }, 4.4f, WayKind.Free), new Way(new[] { new Vector2(108f, 0f), new Vector2(140f, 0f) }, 4.4f, WayKind.Free),
                new Way(new[] { new Vector2(92f, -140f), new Vector2(92f, -108f) }, 9f, WayKind.Free),
            },
            // the dark halls stand there
            Keep = p => p.x > 116f || p.y > 116f,
        });

        public static readonly Course Tutorial = new Course
        {
            Scene = Core.SceneNames.RaidTutorial, HalfX = TutorialHalf, HalfZ = TutorialHalf, Seed = 7, Lift = 0.06f,
            Stretches = new[] { new Stretch('N', -99f, 0f, Style.Bank), new Stretch('E', -5f, 99f, Style.Rocks), new Stretch('S', -5f, 9f, Style.Bank) },
            Ways = new[]
            {
                // the three containers that stand half in the wood
                new Way(new[] { new Vector2(21.5f, -8.6f), new Vector2(26.4f, -9.5f) }, 1.7f, WayKind.Free), new Way(new[] { new Vector2(-21.2f, 10.6f), new Vector2(-26f, 11.4f) }, 1.7f, WayKind.Free),
                new Way(new[] { new Vector2(-8.6f, -21.6f), new Vector2(-9.4f, -26.4f) }, 1.7f, WayKind.Free),
            },
        };

        public static readonly Course[] All =
        {
            Valeria, Suburbs, Harvest, Depot, Forest, Quarry, HarborPort, HarborJungle, HarborBeach, CheckpointWest, CheckpointStrip, CheckpointEast, OldTown, OldTownGardens, OldTownHall, Industrial, Tutorial,
        };

        public static IEnumerable<Course> Of(string scene)
        {
            foreach (Course c in All)
                if (c.Scene == scene)
                    yield return c;
        }

        // ----- colors -----

        static Course Paint(Course c, Layer layer, string texture, float r, float g, float b)
        {
            c.Grounds[layer] = (texture, new Color(r, g, b));
            return c;
        }

        static Course Tint(Course c, string role, int veryDark, int dark, int middle, int light)
        {
            c.Tints[role + "_dd"] = veryDark;
            c.Tints[role + "_d"] = dark;
            c.Tints[role] = middle;
            c.Tints[role + "_l"] = light;
            return c;
        }

        // late summer: ripe grass, the first yellow leaves
        static Course Golden(Course c)
        {
            Tint(c, "leaf", 0x343719, 0x525425, 0x727232, 0x959046);
            Tint(c, "under", 0x3E3D1C, 0x5F5C2B, 0x837A3A, 0xA89A50);
            Tint(c, "birch", 0x574A1D, 0x80692A, 0xA88B38, 0xC8AC50);
            Tint(c, "grass", 0x6B5F2C, 0x7E6D33, 0xA58F45, 0xC9B162);
            Paint(c, Layer.Near, "meadow", 1.12f, 1f, 0.72f);
            Paint(c, Layer.Edge, "undergrowth", 1.14f, 0.98f, 0.72f);
            Paint(c, Layer.Floor, "forest_floor", 1f, 0.9f, 0.74f);
            Paint(c, Layer.Earth, "dirt", 0.92f, 0.82f, 0.66f);
            return Paint(c, Layer.Field, "field", 1.12f, 0.98f, 0.72f);
        }

        // a wet evening, grey green
        static Course Evening(Course c)
        {
            Tint(c, "leaf", 0x242F22, 0x34432F, 0x4A5C3E, 0x65764F);
            Tint(c, "under", 0x29331F, 0x3F4C30, 0x576640, 0x737F52);
            Tint(c, "birch", 0x373F24, 0x515A33, 0x6E7543, 0x8C9058);
            Paint(c, Layer.Near, "meadow", 0.87f, 0.93f, 0.85f);
            Paint(c, Layer.Edge, "undergrowth", 0.82f, 0.86f, 0.8f);
            Paint(c, Layer.Floor, "forest_floor", 0.76f, 0.76f, 0.76f);
            return Paint(c, Layer.Earth, "dirt", 0.64f, 0.62f, 0.6f);
        }

        // what looks up carries snow
        static Course Snowy(Course c)
        {
            Tint(c, "leaf", 0x2E3A34, 0x44544B, 0x6F8078, 0xE4EBEF);
            Tint(c, "under", 0x35332C, 0x4F4B40, 0x7B7A6C, 0xE4EBEF);
            Tint(c, "birch", 0x35332C, 0x4F4B40, 0x858475, 0xE8EEF1);
            Tint(c, "pine", 0x1B2B26, 0x28443A, 0x3F5F52, 0xDDE6EA);
            Tint(c, "grass", 0x6F6A52, 0x857D60, 0xA79D7C, 0xD8DCD8);
            foreach (var (role, color) in new[] { ("moss", 0xE4EBEF), ("moss_l", 0xEEF3F5), ("rock_l", 0xDCE4E8), ("rock", 0x7C858C), ("rock_d", 0x555D64), ("wood_l", 0xE4EBEF), ("cut", 0xE4EBEF), ("conc_l", 0xE4EBEF), ("berry", 0xA8382F), ("bloom", 0xC9C4B0) })
                c.Tints[role] = color;
            Paint(c, Layer.Near, "snow", 1f, 1f, 1f);
            Paint(c, Layer.Edge, "snow", 0.93f, 0.95f, 0.98f);
            Paint(c, Layer.Floor, "snow_needles", 1f, 1f, 1f);
            return Paint(c, Layer.Earth, "snow_packed", 0.84f, 0.85f, 0.9f);
        }

        // pale limestone and what survives on it
        static Course Dry(Course c)
        {
            Tint(c, "leaf", 0x3E4524, 0x5C6331, 0x7C7F3F, 0x98984F);
            Tint(c, "under", 0x5A5530, 0x7A7440, 0x9A9150, 0xB8AC66);
            Tint(c, "birch", 0x5C5C30, 0x7C7A3E, 0x9C964C, 0xB8AE62);
            Tint(c, "pine", 0x35402A, 0x4A5834, 0x687540, 0x858C4E);
            Tint(c, "grass", 0x8A7A3E, 0xA08C48, 0xBFA85A, 0xD9C67C);
            foreach (var (role, color) in new[] { ("rock_d", 0x9A8A6C), ("rock", 0xC4B391), ("rock_l", 0xE3D5B4), ("moss", 0xD6C8A4) })
                c.Tints[role] = color;
            Paint(c, Layer.Near, "snow_packed", 1.01f, 0.9f, 0.71f);
            Paint(c, Layer.Edge, "meadow", 1.5f, 1.2f, 1.05f);
            Paint(c, Layer.Floor, "meadow", 1.36f, 1.08f, 0.86f);
            return Paint(c, Layer.Earth, "snow_packed", 0.93f, 0.82f, 0.64f);
        }

        static Course Tropical(Course c)
        {
            Tint(c, "leaf", 0x1C4425, 0x296032, 0x3C8040, 0x62A44C);
            Tint(c, "under", 0x1F4A28, 0x2E6A36, 0x448C44, 0x72AE52);
            Tint(c, "palm", 0x1A4428, 0x276238, 0x3A8443, 0x66A850);
            Tint(c, "grass", 0x3F6A30, 0x55803A, 0x7A9E4A, 0xA6BC62);
            c.Tints["bloom"] = 0xE0576A;
            bool beach = c.Name == "Beach";
            Paint(c, Layer.Near, beach ? "snow_packed" : "meadow", beach ? 1.02f : 0.72f, beach ? 0.87f : 0.98f, beach ? 0.6f : 0.62f);
            Paint(c, Layer.Edge, beach ? "snow_packed" : "undergrowth", beach ? 0.98f : 0.74f, beach ? 0.83f : 1f, beach ? 0.57f : 0.7f);
            Paint(c, Layer.Floor, beach ? "trampled" : "forest_floor", beach ? 1.16f : 0.72f, beach ? 1.02f : 0.86f, beach ? 0.72f : 0.66f);
            return Paint(c, Layer.Earth, beach ? "snow_packed" : "dirt", beach ? 0.92f : 0.7f, beach ? 0.77f : 0.62f, beach ? 0.52f : 0.5f);
        }

        // the birches are cherries here
        static Course Blossom(Course c)
        {
            Tint(c, "birch", 0xB0707E, 0xCF8F9C, 0xE9B6BF, 0xF6DADC);
            foreach (var (role, color) in new[] { ("white", 0x5E4438), ("white_d", 0x4C362D), ("white_k", 0x3C2A24) })
                c.Tints[role] = color;
            Paint(c, Layer.Near, "lawn", 1.04f, 1.06f, 0.86f);
            Paint(c, Layer.Edge, "meadow", 0.98f, 1.06f, 0.82f);
            return Paint(c, Layer.Floor, "undergrowth", 1f, 1.06f, 0.86f);
        }

        static Course Sooty(Course c)
        {
            Tint(c, "leaf", 0x2A2D20, 0x3F4430, 0x565A3E, 0x6E7050);
            Tint(c, "under", 0x2E2C20, 0x45432F, 0x5E5A3E, 0x78714E);
            Tint(c, "birch", 0x3E3D26, 0x5A5735, 0x767045, 0x908858);
            Tint(c, "grass", 0x57502F, 0x6B6239, 0x857A48, 0xA0925A);
            foreach (var (role, color) in new[] { ("moss", 0x5C5638), ("moss_l", 0x6E6844), ("rock_d", 0x3E3D3C), ("rock", 0x5C5A56), ("rock_l", 0x7A7770) })
                c.Tints[role] = color;
            Paint(c, Layer.Near, "asphalt", 1.03f, 1.03f, 1.06f);
            Paint(c, Layer.Edge, "gravel", 0.72f, 0.7f, 0.72f);
            Paint(c, Layer.Floor, "dirt", 0.62f, 0.62f, 0.68f);
            return Paint(c, Layer.Earth, "gravel", 0.63f, 0.63f, 0.71f);
        }

        // ----- ways -----

        // the map closes its roads itself
        static Way[] Open(Way[] ways)
        {
            for (int i = 0; i < ways.Length; i++)
                ways[i] = new Way(ways[i].Points, ways[i].HalfWidth, WayKind.Free);
            return ways;
        }

        static Way[] With(Way[] ways, params Way[] more)
        {
            var list = new List<Way>(ways);
            list.AddRange(more);
            return list.ToArray();
        }

        // the lines of the depot that leave the map, with the tram
        static Way[] Tracks()
        {
            var list = new List<Way>();
            foreach (DepotLayout.Track track in DepotLayout.Tracks)
                if (Leaves(track.Points[0], DepotLayout.Half, DepotLayout.Half) || Leaves(track.Points[track.Points.Length - 1], DepotLayout.Half, DepotLayout.Half))
                    list.Add(new Way(Onward(track.Points, DepotLayout.Half, DepotLayout.Half), 1.7f, WayKind.Free));
            return list.ToArray();
        }

        static bool Leaves(Vector2 p, float halfX, float halfZ) => Mathf.Abs(p.x) > halfX - 0.5f || Mathf.Abs(p.y) > halfZ - 0.5f;

        // the roads that cross the edge, each as far as the camera sees
        public static Way[] Leaving(IEnumerable<SuburbsLayout.Road> roads, float halfX, float halfZ)
        {
            var list = new List<Way>();
            foreach (SuburbsLayout.Road road in roads)
                if (Leaves(road.Points[0], halfX, halfZ) || Leaves(road.Points[road.Points.Length - 1], halfX, halfZ))
                    list.Add(new Way(Onward(road.Points, halfX, halfZ), road.OuterHalfWidth, road.Kind == RoadKind.Street ? WayKind.Street : WayKind.Path));
            return list.ToArray();
        }
    }
}
#endif
