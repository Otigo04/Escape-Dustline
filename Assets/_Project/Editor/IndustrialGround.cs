using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // Everything flat of the Industrial Zone: textured concrete, asphalt, ballast, slag and trodden earth by zone
    // (GroundLook), the slab roads with their joints and gutters, the floors of the halls with yellow walkway lines, and
    // the marks on all of it (GroundDetail shapes: cracks, oil, puddles, rust, tire tracks). The collider's top is exactly
    // 0 and so is everything that stands on it; the painted layers lie up to 3 cm below, so nothing ever looks sunk.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class IndustrialGround
    {
        const string MaterialFolder = "Assets/_Project/Art/Materials/Industrial";
        const int Seed = 2112;
        const float Beyond = 34f;
        // layers, deepest first
        const float Base = -0.03f, Patch = -0.027f, Plates = -0.024f, Blotch = -0.021f, RoadBase = -0.017f, RoadSlab = -0.014f, RoadBlotch = -0.0125f,
            Marks = -0.01f, HallBase = -0.007f, HallSlab = -0.005f, HallMarks = -0.003f, Pool = -0.001f;

        enum Cover { Concrete, Cobbles, Asphalt, Ballast, Scale, Earth, Slag }

        readonly struct Zone
        {
            public readonly Rect Area;
            public readonly Cover Cover;

            public Zone(float xMin, float xMax, float zMin, float zMax, Cover cover)
            {
                Area = Rect.MinMaxRect(xMin, zMin, xMax, zMax);
                Cover = cover;
            }
        }

        // layout, section 7
        static readonly Zone[] zones =
        {
            new Zone(-108.5f, -66f, -108.5f, -62f, Cover.Concrete), new Zone(-108.5f, -66f, -54f, -28f, Cover.Cobbles),
            new Zone(-108.5f, -66f, -28f, -8f, Cover.Asphalt), new Zone(-108.5f, -66f, -8f, 62f, Cover.Ballast),
            new Zone(-58f, 14f, -108.5f, -62f, Cover.Asphalt), new Zone(14f, 82f, -108.5f, -62f, Cover.Concrete),
            new Zone(82f, 108.5f, -108.5f, 28f, Cover.Ballast), new Zone(-58f, 6f, -54f, -4f, Cover.Concrete),
            new Zone(14f, 70f, -54f, -4f, Cover.Concrete), new Zone(-58f, 6f, 4f, 58f, Cover.Concrete),
            new Zone(14f, 70f, 4f, 58f, Cover.Scale), new Zone(-108.5f, 20f, 62f, 108.5f, Cover.Earth),
            new Zone(20f, 108.5f, 62f, 108.5f, Cover.Slag), new Zone(78f, 108.5f, 28f, 62f, Cover.Slag),
        };

        sealed class Paint
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<int> Triangles = new List<int>();
        }

        static readonly Dictionary<(Transform, string, Color32), Paint> paints = new Dictionary<(Transform, string, Color32), Paint>();
        // the textured surfaces: material name and chunk
        static readonly Dictionary<(Transform, string, string), Paint> cloths = new Dictionary<(Transform, string, string), Paint>();
        static readonly List<Mesh> temporary = new List<Mesh>();
        static System.Random random;
        static Transform ground;

        public static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        static float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);

        // the collider everything stands on
        public static void BuildFloor(Transform floors)
        {
            float size = IndustrialLayout.Half * 2f + 4f;
            IndustrialBuildingAssembler.Floor(floors, "Deck_L0", new Vector3(0f, -0.25f, 0f), new Vector3(size, 0.5f, size));
        }

        // before the buildings: UpperFloor collects into the same lists
        public static void Begin(Transform level)
        {
            random = new System.Random(Seed);
            paints.Clear();
            cloths.Clear();
            ground = new GameObject("Ground").transform;
            ground.SetParent(level, false);
        }

        public static void Build(Transform level)
        {
            float far = IndustrialLayout.Half + Beyond;
            Cloth(Rect.MinMaxRect(-far, -far, far, far), Base, "Asphalt");
            foreach (Zone zone in zones)
                Lay(zone);
            foreach (IndustrialLayout.Road road in IndustrialLayout.Roads)
                Lay(road);
            foreach (IndustrialLayout.Building b in IndustrialLayout.Buildings)
                LayHall(b);
            Walkways();
            Stains();
            Lights();
            Emit();
            GroundLook.Apply(level, m => IndustrialChunkMerger.Store(m, "Ind_Ground"));
            GroundDetailBuilder.Build(level, Details(), false, m => IndustrialChunkMerger.Store(m, "Ind_Ground"));
        }

        // after IndustrialChunkMerger.End: the meshes were copied into the chunks
        public static void Cleanup()
        {
            foreach (Mesh mesh in temporary)
                Object.DestroyImmediate(mesh);
            temporary.Clear();
            paints.Clear();
            cloths.Clear();
        }

        // ----- zones -----

        static void Lay(Zone zone)
        {
            Rect a = zone.Area;
            switch (zone.Cover)
            {
                case Cover.Concrete:
                    Cloth(a, Patch, "Concrete");
                    Patches(a, 90f, 1.6f, 4.5f, "Road", "Dirt", "Scale");
                    Joints(a, 5f, Hex(0x2C2D2E));
                    Strips(a, 16f, Blotch, 0.1f, 1.8f, Hex(0x4C4F35));
                    break;
                case Cover.Cobbles:
                    Cloth(a, Patch, "Cobbles");
                    Patches(a, 120f, 1.2f, 3f, "Dirt", "Gravel");
                    break;
                case Cover.Asphalt:
                    Cloth(a, Patch, "Asphalt");
                    Patches(a, 100f, 1.5f, 4.5f, "Road", "Gravel", "Scale");
                    break;
                case Cover.Ballast:
                    Cloth(a, Patch, "Gravel");
                    Patches(a, 60f, 1.5f, 5f, "Dirt", "Slag");
                    Crumbs(a, 0.35f, Blotch, 0.08f, 0.2f, Hex(0x5E5750), Hex(0x332E2C), Hex(0x6A635A));
                    break;
                case Cover.Scale:
                    Cloth(a, Patch, "Scale");
                    Patches(a, 60f, 1.4f, 4.4f, "Concrete", "Slag", "Road");
                    Joints(a, 4f, Hex(0x2A2625));
                    break;
                case Cover.Earth:
                    Cloth(a, Patch, "Dirt");
                    Patches(a, 45f, 1.6f, 5.5f, "Gravel", "Slag", "Scale");
                    // coal dust towards the piles
                    Patches(Rect.MinMaxRect(-16f, 64f, 20f, 108f), 16f, 2f, 5f, "Slag");
                    Crumbs(a, 0.3f, Blotch, 0.05f, 0.16f, Hex(0x7C8A8C), Hex(0x6E4630), Hex(0x2F2823));
                    break;
                case Cover.Slag:
                    Cloth(a, Patch, "Slag");
                    Patches(a, 40f, 1.4f, 4.6f, "Scale", "Gravel", "Asphalt");
                    Crumbs(a, 0.35f, Blotch, 0.06f, 0.18f, Hex(0x4B4648), Hex(0x6E4630), Hex(0x1F1D1F));
                    break;
            }
        }

        static void Lay(IndustrialLayout.Road road)
        {
            // the visible road goes on outside of the gates
            Rect a = road.Area;
            const float on = 14f;
            if (road.AlongX)
                a = Rect.MinMaxRect(a.xMin <= -IndustrialLayout.Half ? a.xMin - on : a.xMin, a.yMin, a.xMax >= IndustrialLayout.Half ? a.xMax + on : a.xMax, a.yMax);
            else
                a = Rect.MinMaxRect(a.xMin, a.yMin <= -IndustrialLayout.Half ? a.yMin - on : a.yMin, a.xMax, a.yMax);
            Rect gutter = road.AlongX ? Rect.MinMaxRect(a.xMin, a.yMin - 0.4f, a.xMax, a.yMax + 0.4f) : Rect.MinMaxRect(a.xMin - 0.4f, a.yMin, a.xMax + 0.4f, a.yMax);
            // roads along x lie a hair higher, so crossings do not flicker
            float up = road.AlongX ? 0.0008f : 0f;
            Fill(gutter, RoadBase + up, Hex(0x242528));
            float length = road.AlongX ? a.width : a.height;
            Cloth(a, RoadSlab + up, "Road");
            // the joints of the concrete slabs, 4 m apart and along the middle
            int slabs = Mathf.Max(1, Mathf.RoundToInt(length / 4f));
            Color joint = Hex(0x232427);
            for (int i = 1; i < slabs; i++)
            {
                float d = length / slabs * i;
                Fill(road.AlongX ? Rect.MinMaxRect(a.xMin + d - 0.03f, a.yMin, a.xMin + d + 0.03f, a.yMax) : Rect.MinMaxRect(a.xMin, a.yMin + d - 0.03f, a.xMax, a.yMin + d + 0.03f), RoadBlotch - 0.0004f + up, joint);
            }
            Fill(road.AlongX ? Rect.MinMaxRect(a.xMin, road.At - 0.025f, a.xMax, road.At + 0.025f) : Rect.MinMaxRect(road.At - 0.025f, a.yMin, road.At + 0.025f, a.yMax), RoadBlotch - 0.0004f + up, joint);
            // whole slabs were replaced or have sunk
            for (int i = 0; i < slabs; i++)
                foreach (float half in new[] { -2f, 2f })
                {
                    float roll = Next(0f, 1f), d = length / slabs * (i + 0.5f), size = length / slabs * 0.5f - 0.04f;
                    if (roll > 0.24f)
                        continue;
                    Vector2 c = road.AlongX ? new Vector2(a.xMin + d, road.At + half) : new Vector2(road.At + half, a.yMin + d);
                    Cloth(road.AlongX ? Rect.MinMaxRect(c.x - size, c.y - 1.95f, c.x + size, c.y + 1.95f) : Rect.MinMaxRect(c.x - 1.95f, c.y - size, c.x + 1.95f, c.y + size), RoadSlab + 0.0006f + up,
                        roll < 0.12f ? "Asphalt" : roll < 0.19f ? "Concrete" : "Scale");
                }

            // four worn tracks of the trucks, darker, with gaps
            Color worn = Hex(0x43464A);
            foreach (float at in new[] { -2.9f, -1.1f, 1.1f, 2.9f })
                for (float d = 1f; d < length - 3f; d += Next(3.2f, 5.5f))
                {
                    if (Next(0f, 1f) < 0.25f)
                        continue;
                    float along = d + 1.5f;
                    Vector2 p = road.AlongX ? new Vector2(a.xMin + along, road.At + at + Next(-0.1f, 0.1f)) : new Vector2(road.At + at + Next(-0.1f, 0.1f), a.yMin + along);
                    Mark(GroundMark.Rut, p, RoadBlotch + up, (road.AlongX ? 90f : 0f) + Next(-1.5f, 1.5f), 0.42f, Next(2.4f, 4.6f), worn);
                }
        }

        // ----- halls -----

        static bool Tiled(string id) => FloorKind(id) == "Tiles";

        // concrete screed in the halls, tiles where it was washed and cooked, boards in the offices
        public static string FloorKind(string id)
        {
            switch (id)
            {
                case "washhouse": case "canteen": case "social_block": case "lab": case "cold_store": return "Tiles";
                case "admin": case "gatehouse": case "wh_office": case "scrap_office": case "signal_box": return "Planks";
                default: return "Floor";
            }
        }

        // The covering of an upper floor that is no grating: called by the assembler, a hair above the deck.
        public static void UpperFloor(Transform level, Rect area, float top, string building) => Cloth(area, top + 0.004f, FloorKind(building), level);

        static void LayHall(IndustrialLayout.Building b)
        {
            Rect inside = Shrink(b.Footprint, 0.2f);
            if (b.Id == "cooling_tower_a")
            {
                Disc(b.Footprint.center, 7.6f, HallBase, Hex(0x3A3B3D));
                return;
            }
            string kind = FloorKind(b.Id);
            Cloth(inside, HallBase, kind);
            if (kind == "Floor")
                Joints(inside, 6f, Hex(0x3A3B3C), HallSlab);
            Rect worn = Shrink(b.Footprint, 2f);
            if (worn.width > 6f && worn.height > 6f && kind == "Floor")
                Patches(worn, 70f, 1f, 3f, HallSlab + 0.0006f, "Concrete", "Scale", "Road");

            // the way in is worn and dirty
            foreach (IndustrialLayout.Opening d in b.Doors)
            {
                Vector2 at = IndustrialBuildingAssembler.DoorPoint(b, d), into = -IndustrialBuildingAssembler.Direction(d.Side);
                float yaw = Mathf.Atan2(into.x, into.y) * Mathf.Rad2Deg;
                Piece(at + into * 1.5f, HallMarks - 0.0004f, yaw, d.Width * 0.7f, 2f, kind == "Floor" ? "Road" : "Floor");
                Piece(at - into * 1.7f, Marks - 0.0036f, yaw, d.Width * 0.8f, 2.4f, "Road");
                // warning stripes on the threshold of the big gates
                if (d.Width >= 4f)
                    for (float s = -d.Width * 0.5f + 0.3f; s < d.Width * 0.5f - 0.1f; s += 0.7f)
                        Mark(GroundMark.Repair, at + new Vector2(-into.y, into.x) * s - into * 0.7f, Marks + 0.001f, yaw + 32f, 0.24f, 0.75f, Hex(0xA98329));
            }
        }

        // yellow lines on both sides of the main lanes, inside the halls only, worn away here and there
        static void Walkways()
        {
            Color yellow = Hex(0xA98329), faded = Hex(0x7E6A38);
            foreach (IndustrialLayout.Lane lane in IndustrialLayout.Lanes)
                for (int i = 1; i < lane.Points.Length; i++)
                {
                    Vector2 from = lane.Points[i - 1], to = lane.Points[i], along = (to - from).normalized, side = new Vector2(-along.y, along.x);
                    float yaw = Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg;
                    for (float d = 0.5f; d < Vector2.Distance(from, to); d += 1f)
                        foreach (float s in new[] { -1f, 1f })
                        {
                            Vector2 p = from + along * d + side * s * (lane.Width * 0.5f - 0.12f);
                            if (Next(0f, 1f) < 0.86f && InHall(p, 0.6f) && !InLane(p, lane))
                                Mark(GroundMark.Rut, p, HallMarks, yaw, 0.12f, 1.02f, Next(0f, 1f) < 0.7f ? yellow : faded);
                        }
                }
        }

        static bool InHall(Vector2 p, float margin) => IndustrialLayout.Buildings.Any(b => b.Id != "cooling_tower_a" && Shrink(b.Footprint, margin).Contains(p));

        // a line does not run across the lane it meets
        static bool InLane(Vector2 p, IndustrialLayout.Lane own) => IndustrialLayout.Lanes.Any(l => l != own && ToLane(p, l) < l.Width * 0.5f - 0.3f);

        public static float ToLane(Vector2 p, IndustrialLayout.Lane lane)
        {
            float best = float.MaxValue;
            for (int i = 1; i < lane.Points.Length; i++)
            {
                Vector2 a = lane.Points[i - 1], ab = lane.Points[i] - a;
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.001f, ab.sqrMagnitude))));
            }
            return best;
        }

        // ----- what the work left on the ground -----

        static void Stains()
        {
            Color rust = Hex(0x54362A), oil = Hex(0x222225);
            foreach (IndustrialLayout.Block block in IndustrialLayout.Blocks)
            {
                Vector2 c = block.Area.center;
                bool rusty = block.Piece.StartsWith("Container") || block.Piece.StartsWith("Car_") || block.Piece.StartsWith("Wagon") || block.Piece.StartsWith("Coil") ||
                             block.Piece.StartsWith("Slab") || block.Piece.StartsWith("Slag");
                if (block.Radius > 0f)
                    Disc(c, block.Radius + 0.9f, Blotch + 0.001f, block.Piece.StartsWith("Coal") ? Hex(0x232223) : block.Zone == IndustrialZone.Refinery ? Hex(0x2C2D2F) : Hex(0x35312F));
                // run-off along the edges
                int count = Mathf.RoundToInt((block.Area.width + block.Area.height) * 0.45f);
                for (int i = 0; i < count; i++)
                {
                    bool alongX = Next(0f, 1f) < block.Area.width / (block.Area.width + block.Area.height);
                    float side = Next(0f, 1f) < 0.5f ? -1f : 1f, out_ = Next(0.5f, 1.1f);
                    var p = alongX ? new Vector2(Next(block.Area.xMin, block.Area.xMax), c.y + side * (block.Area.height * 0.5f + out_))
                        : new Vector2(c.x + side * (block.Area.width * 0.5f + out_), Next(block.Area.yMin, block.Area.yMax));
                    Stain(GroundMark.Mud, p, Blotch + 0.002f, alongX ? 0f : 90f, Next(0.4f, 0.9f), Next(0.9f, 2f), rusty ? rust : Hex(0x2D2C2C));
                }
            }

            // a machine loses oil beside it
            foreach (IndustrialLayout.Building b in IndustrialLayout.Buildings)
                foreach (IndustrialLayout.Fixture f in b.Fixtures)
                {
                    bool office = b.Zone == IndustrialZone.Gate || f.Piece.StartsWith("Desk") || f.Piece.StartsWith("Wall") || f.Piece.StartsWith("Canteen") || f.Piece.StartsWith("Bunk");
                    if (f.Floor != 0 || office)
                        continue;
                    int count = 1 + Mathf.RoundToInt(f.Area.width * f.Area.height / 14f);
                    for (int i = 0; i < Mathf.Min(6, count); i++)
                    {
                        float s = Next(0.6f, 1.8f);
                        float beside = s * 0.6f + 0.1f;
                        var p = new Vector2(Next(f.Area.xMin - 0.4f, f.Area.xMax + 0.4f), Next(0f, 1f) < 0.5f ? f.Area.yMin - beside : f.Area.yMax + beside);
                        if (Shrink(b.Footprint, 1f).Contains(p))
                            Stain(GroundMark.Oil, p, HallMarks + 0.0005f, Next(0f, 360f), s, s * Next(0.6f, 1.2f), i % 3 == 0 ? rust : oil);
                    }
                }

            // yellow and black where the tracks cross a road
            foreach (IndustrialLayout.Road road in IndustrialLayout.Roads.Where(r => r.AlongX))
                foreach (IndustrialLayout.Track track in IndustrialLayout.Tracks)
                    if (track.From < road.At && track.To > road.At)
                        foreach (float side in new[] { -2.1f, 2.1f })
                            for (float z = -3.4f; z < 3.6f; z += 0.95f)
                                Mark(GroundMark.Repair, new Vector2(track.X + side, road.At + z), RoadBlotch + 0.0016f, 90f + 30f, 0.3f, 0.8f, Hex(0xA98329));
        }

        // Warm pools under the lamps of the halls: they carry their light at night and go out with the power (the objects
        // are named Light_*).
        static void Lights()
        {
            foreach (IndustrialLayout.Building b in IndustrialLayout.Buildings)
            {
                if (b.Id == "cooling_tower_a")
                    continue;
                Rect a = Shrink(b.Footprint, 2.5f);
                int nx = Mathf.Max(1, Mathf.RoundToInt(a.width / 8f)), nz = Mathf.Max(1, Mathf.RoundToInt(a.height / 8f));
                for (int x = 0; x < nx; x++)
                    for (int z = 0; z < nz; z++)
                    {
                        // some lamps died long ago
                        if (Next(0f, 1f) < 0.35f)
                            continue;
                        var p = new Vector2(a.xMin + (x + 0.5f) * a.width / nx, a.yMin + (z + 0.5f) * a.height / nz);
                        Color floor = Tiled(b.Id) ? Hex(0x7A7566) : FloorKind(b.Id) == "Planks" ? Hex(0x6A563F) : Hex(0x665F54);
                        // small steps, so it reads as light and not as a carpet
                        for (int ring = 0; ring < 4; ring++)
                            Disc(p, 1.9f - ring * 0.42f, Pool - 0.0012f + ring * 0.0004f, Color.Lerp(floor, Hex(0x5B5D5E), 0.88f - ring * 0.13f), "Light_Pools " + b.Id);
                    }
            }
        }

        // Cracks, repairs, puddles, oil and lane marks in the shapes and colors all maps share.
        static List<GroundSpot> Details()
        {
            var spots = new List<GroundSpot>();
            void Add(GroundMark mark, Vector2 at, float height, float yaw, float width, float length) =>
                AddSpot(new GroundSpot(mark, at, height, yaw, new Vector2(width, length), random.Next()));
            // lines, cracks and grass may run below a thing, a puddle that is cut off looks broken
            void AddSpot(GroundSpot spot)
            {
                if (spot.Mark != GroundMark.Puddle && spot.Mark != GroundMark.Oil && spot.Mark != GroundMark.Repair || Free(spot))
                    spots.Add(spot);
            }

            foreach (IndustrialLayout.Road road in IndustrialLayout.Roads)
                for (float d = 2f; d < road.To - road.From - 2f; d += 2.6f)
                {
                    float room = 3.2f, off = Next(-room, room), along = road.From + d + Next(-0.8f, 0.8f), yaw = road.AlongX ? 90f : 0f;
                    Vector2 at = road.AlongX ? new Vector2(along, road.At + off) : new Vector2(road.At + off, along);
                    Vector2 middle = road.AlongX ? new Vector2(road.From + d, road.At) : new Vector2(road.At, road.From + d);
                    bool crossing = IndustrialLayout.Roads.Any(r => r != road && r.Area.Contains(middle)) || IndustrialLayout.Tracks.Any(t => Mathf.Abs(t.X - middle.x) < 2.5f && middle.y < t.To);
                    if (!crossing && Next(0f, 1f) < 0.45f)
                        Add(GroundMark.LaneMark, middle, Marks, yaw, 0.14f, Next(1f, 1.6f));
                    float roll = Next(0f, 1f);
                    if (roll < 0.34f)
                        Add(GroundMark.Crack, at, Marks + 0.0008f, yaw + Next(-70f, 70f), 0.08f, Next(1.4f, 3.4f));
                    else if (roll < 0.47f)
                        Add(GroundMark.Repair, at, Marks - 0.0006f, yaw + Next(-4f, 4f), Next(0.9f, 1.8f), Next(1.1f, 2.4f));
                    else if (roll < 0.6f)
                        Add(GroundMark.Puddle, at, Marks + 0.001f, yaw, Next(0.7f, 1.4f), Next(1.2f, 2.4f));
                    else if (roll < 0.75f)
                        Add(GroundMark.Oil, at, Marks + 0.0012f, Next(0f, 360f), Next(0.5f, 1f), Next(0.7f, 1.5f));
                }

            foreach (Zone zone in zones)
            {
                bool hard = zone.Cover == Cover.Concrete || zone.Cover == Cover.Asphalt || zone.Cover == Cover.Scale || zone.Cover == Cover.Cobbles;
                int count = Mathf.RoundToInt(zone.Area.width * zone.Area.height / 16f);
                for (int i = 0; i < count; i++)
                {
                    float size = Next(0.7f, 2f);
                    var at = new Vector2(Next(zone.Area.xMin + 1f, zone.Area.xMax - 1f), Next(zone.Area.yMin + 1f, zone.Area.yMax - 1f));
                    if (Covered(at, 0.3f))
                        continue;
                    float roll = Next(0f, 1f);
                    if (roll < 0.4f && hard)
                        Add(GroundMark.Crack, at, Marks - 0.003f, Next(0f, 360f), 0.07f, size * 1.7f);
                    else if (roll < 0.58f)
                        Add(GroundMark.Puddle, at, Marks - 0.0028f, Next(0f, 360f), size * 0.8f, size * 1.2f);
                    else if (roll < 0.76f)
                        Add(GroundMark.Oil, at, Marks - 0.0026f, Next(0f, 360f), size * 0.7f, size * 0.8f);
                    else if (roll < 0.88f && zone.Cover == Cover.Asphalt)
                        Add(GroundMark.Repair, at, Marks - 0.0032f, Next(0f, 1f) < 0.5f ? 0f : 90f, size, size * 1.4f);
                }
            }
            // dry grass only where nobody walks: along the walls of the houses and the works
            foreach (IndustrialLayout.Building b in IndustrialLayout.Buildings)
                for (float d = 0f; d < b.Footprint.width + b.Footprint.height; d += Next(0.8f, 3.4f))
                {
                    Rect f = b.Footprint;
                    // the two sides the camera sees
                    Vector2 at = d < f.width ? new Vector2(f.xMin + d, f.yMin - Next(0.08f, 0.3f)) : new Vector2(f.xMin - Next(0.08f, 0.3f), f.yMin + d - f.width);
                    if (b.Id != "cooling_tower_a" && b.Doors.All(o => Vector2.Distance(at, IndustrialBuildingAssembler.DoorPoint(b, o)) > o.Width * 0.5f + 0.6f))
                        Add(GroundMark.TuftDry, at, Marks, 0f, Next(0.25f, 0.6f), Next(0.12f, 0.28f));
                }
            for (float d = -IndustrialLayout.Inner; d < IndustrialLayout.Inner; d += Next(0.7f, 2.6f))
            {
                Add(GroundMark.TuftDry, new Vector2(d, IndustrialLayout.Inner - Next(0.1f, 0.9f)), Marks, 0f, Next(0.3f, 0.8f), Next(0.15f, 0.34f));
                Add(GroundMark.TuftDry, new Vector2(IndustrialLayout.Inner - Next(0.1f, 0.9f), d), Marks, 0f, Next(0.3f, 0.8f), Next(0.15f, 0.34f));
            }
            return spots;
        }

        static bool Covered(Vector2 p, float margin) =>
            IndustrialLayout.Buildings.Any(b => Shrink(b.Footprint, -margin).Contains(p)) || IndustrialLayout.Blocks.Any(b => Shrink(b.Area, -margin).Contains(p));

        // ----- brushes -----

        static Rect Shrink(Rect r, float by) => Rect.MinMaxRect(r.xMin + by, r.yMin + by, r.xMax - by, r.yMax - by);

        static Paint At(Vector2 p, Color color, string name)
        {
            // one mesh per 32 m, named Ground: the OcclusionFader leaves it alone
            string chunk = name ?? $"Ground {Mathf.FloorToInt(p.x / 32f)} {Mathf.FloorToInt(p.y / 32f)}";
            Color32 key = color;
            key.a = 255;
            if (!paints.TryGetValue((ground, chunk, key), out Paint paint))
                paints[(ground, chunk, key)] = paint = new Paint();
            return paint;
        }

        static void Fill(Rect r, float y, Color color) => Quad(At(r.center, color, null), r, y);

        static void Quad(Paint p, Rect r, float y)
        {
            int n = p.Vertices.Count;
            p.Vertices.Add(new Vector3(r.xMin, y, r.yMin));
            p.Vertices.Add(new Vector3(r.xMin, y, r.yMax));
            p.Vertices.Add(new Vector3(r.xMax, y, r.yMax));
            p.Vertices.Add(new Vector3(r.xMax, y, r.yMin));
            p.Triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
        }

        // A textured rectangle. Where neighbours of one kind meet, the texture runs on (GroundLook lays it out by the world).
        static void Cloth(Rect r, float y, string kind, Transform parent = null)
        {
            Paint p = Weave(r.center, kind, parent);
            Quad(p, r, y);
        }

        static Paint Weave(Vector2 at, string kind, Transform parent)
        {
            var key = (parent != null ? parent : ground, $"Ground {kind} {Mathf.FloorToInt(at.x / 64f)} {Mathf.FloorToInt(at.y / 64f)}", kind);
            if (!cloths.TryGetValue(key, out Paint paint))
                cloths[key] = paint = new Paint();
            return paint;
        }

        static void Joints(Rect area, float every, Color color, float y = Plates)
        {
            int nx = Mathf.Max(1, Mathf.RoundToInt(area.width / every)), nz = Mathf.Max(1, Mathf.RoundToInt(area.height / every));
            for (int i = 1; i < nx; i++)
                Fill(new Rect(area.xMin + area.width * i / nx - 0.02f, area.yMin, 0.04f, area.height), y, color);
            for (int i = 1; i < nz; i++)
                Fill(new Rect(area.xMin, area.yMin + area.height * i / nz - 0.02f, area.width, 0.04f), y, color);
        }

        static void Patches(Rect area, float every, float from, float to, params string[] kinds) => Patches(area, every, from, to, Blotch, kinds);

        // uneven textured patches, one per so many square meters, never the same kind twice in a row
        static void Patches(Rect area, float every, float from, float to, float y, params string[] kinds)
        {
            int count = Mathf.RoundToInt(area.width * area.height / every), last = -1;
            for (int i = 0; i < count; i++)
            {
                int kind = random.Next(kinds.Length);
                if (kind == last)
                    kind = (kind + 1) % kinds.Length;
                last = kind;
                float size = Mathf.Min(Next(from, to), Mathf.Min(area.width, area.height) * 0.45f), half = size * 0.8f;
                var at = new Vector2(Next(area.xMin + half, area.xMax - half), Next(area.yMin + half, area.yMax - half));
                if (y < HallBase && Covered(at, 0f))
                    continue;
                Piece(at, y, Next(0f, 360f), size, size * Next(1f, 1.5f), kinds[kind]);
            }
        }

        // A patch of another covering. Never on another patch: they share one height.
        static void Piece(Vector2 at, float y, float yaw, float width, float length, string kind)
        {
            var spot = new GroundSpot(GroundMark.Mud, at, y, yaw, new Vector2(width, length), random.Next());
            if (!IndustrialSpace.Patch(Outline(spot)))
                return;
            Paint p = Weave(at, kind, null);
            GroundDetail.Shape(spot, p.Vertices, p.Triangles);
        }

        static IndustrialSpace.Shape Outline(GroundSpot spot)
        {
            var points = new List<Vector3>();
            GroundDetail.Shape(spot, points, new List<int>());
            return IndustrialSpace.Of("stain", points);
        }

        static bool Free(GroundSpot spot) => IndustrialSpace.Mark(Outline(spot));

        // A mark that only shows where it lies free.
        static void Stain(GroundMark shape, Vector2 at, float y, float yaw, float width, float length, Color color)
        {
            var spot = new GroundSpot(shape, at, y, yaw, new Vector2(width, length), random.Next());
            if (!Free(spot))
                return;
            Paint p = At(at, color, null);
            GroundDetail.Shape(spot, p.Vertices, p.Triangles);
        }

        static void Strips(Rect area, float every, float y, float width, float length, Color color)
        {
            int count = Mathf.RoundToInt(area.width * area.height / every);
            for (int i = 0; i < count; i++)
            {
                // on the joints of the 3.5 m plates
                int nx = Mathf.Max(1, Mathf.RoundToInt(area.width / 3.5f)), nz = Mathf.Max(1, Mathf.RoundToInt(area.height / 3.5f));
                bool alongX = Next(0f, 1f) < 0.5f;
                var at = alongX ? new Vector2(Next(area.xMin + 1f, area.xMax - 1f), area.yMin + random.Next(1, nz) * area.height / nz)
                    : new Vector2(area.xMin + random.Next(1, nx) * area.width / nx, Next(area.yMin + 1f, area.yMax - 1f));
                if (!Covered(at, 0f))
                    Mark(GroundMark.Rut, at, y, alongX ? 90f : 0f, width * Next(0.7f, 1.5f), length * Next(0.4f, 1.2f), color);
            }
        }

        // small angular bits: ballast, broken glass
        static void Crumbs(Rect area, float perSquare, float y, float from, float to, params Color[] tones)
        {
            int count = Mathf.RoundToInt(area.width * area.height * perSquare);
            for (int i = 0; i < count; i++)
            {
                var at = new Vector2(Next(area.xMin + 0.2f, area.xMax - 0.2f), Next(area.yMin + 0.2f, area.yMax - 0.2f));
                float size = Next(from, to), turn = Next(0f, 6.28f);
                Color tone = tones[random.Next(tones.Length)];
                if (Covered(at, 0f))
                    continue;
                Paint p = At(at, tone, null);
                for (int k = 0; k < 3; k++)
                {
                    float t = turn - k * 2.094f;
                    p.Triangles.Add(p.Vertices.Count);
                    p.Vertices.Add(new Vector3(at.x + Mathf.Cos(t) * size, y, at.y + Mathf.Sin(t) * size));
                }
            }
        }

        static void Mark(GroundMark shape, Vector2 at, float y, float yaw, float width, float length, Color color)
        {
            Paint p = At(at, color, null);
            GroundDetail.Shape(new GroundSpot(shape, at, y, yaw, new Vector2(width, length), random.Next()), p.Vertices, p.Triangles);
        }

        static void Disc(Vector2 at, float radius, float y, Color color, string name = null)
        {
            Paint p = At(at, color, name);
            int middle = p.Vertices.Count;
            const int corners = 20;
            p.Vertices.Add(new Vector3(at.x, y, at.y));
            for (int i = 0; i < corners; i++)
            {
                float t = -i * Mathf.PI * 2f / corners;
                p.Vertices.Add(new Vector3(at.x + Mathf.Cos(t) * radius, y, at.y + Mathf.Sin(t) * radius));
            }
            for (int i = 0; i < corners; i++)
                p.Triangles.AddRange(new[] { middle, middle + 1 + i, middle + 1 + (i + 1) % corners });
        }

        static void Emit()
        {
            foreach (var pair in paints)
            {
                Mesh mesh = Sew("Paint", pair.Value);
                temporary.Add(mesh);
                IndustrialChunkMerger.Add(pair.Key.Item1, pair.Key.Item2, "Ind_Ground", false, false, mesh, 0, IndustrialKit.Tint(pair.Key.Item3), Matrix4x4.identity);
            }

            foreach (var pair in cloths)
            {
                Mesh mesh = Sew(pair.Key.Item2, pair.Value);
                IndustrialChunkMerger.Store(mesh, "Ind_Ground");
                var go = new GameObject(mesh.name);
                go.transform.SetParent(pair.Key.Item1, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = Surface(pair.Key.Item3);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            }
        }

        static Mesh Sew(string name, Paint paint)
        {
            var mesh = new Mesh { name = name, indexFormat = paint.Vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(paint.Vertices);
            mesh.SetNormals(Enumerable.Repeat(Vector3.up, paint.Vertices.Count).ToList());
            mesh.SetTriangles(paint.Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Industrial_Asphalt and so on; the texture and its tint come from GroundLook, by name. The color is only seen
        // when a texture is missing.
        static Material Surface(string kind)
        {
            string path = $"{MaterialFolder}/Industrial_{kind}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            System.IO.Directory.CreateDirectory(MaterialFolder);
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", Hex(kind == "Gravel" ? 0x4A423C : kind == "Dirt" ? 0x4A3D31 : kind == "Slag" ? 0x2C2A2C : kind == "Asphalt" ? 0x333438 : 0x4B4C4C));
            material.SetFloat("_Smoothness", 0.05f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
