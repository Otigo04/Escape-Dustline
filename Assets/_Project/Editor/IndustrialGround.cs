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
    // 0 and so is everything that stands on it; the painted layers lie up to 4.5 cm below, so nothing ever looks sunk.
    // Whatever can lie on something else is at least 2 mm above it: closer, the two flicker when the camera moves.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class IndustrialGround
    {
        const string MaterialFolder = "Assets/_Project/Art/Materials/Industrial";
        const int Seed = 2112;
        const float Beyond = 34f;
        // layers, deepest first
        const float Base = -0.045f, Patch = -0.042f, Plates = -0.04f, Strip = -0.038f, Blotch = -0.036f, Crumb = -0.034f, Halo = -0.032f, RunOff = -0.03f,
            RoadBase = -0.028f, RoadSlab = -0.025f, NewSlab = -0.023f, RoadJoint = -0.021f, Worn = -0.019f,
            Threshold = -0.017f, Mended = -0.015f, Lines = -0.013f, Cracks = -0.011f, Puddles = -0.009f, Oil = -0.007f;
        // inside the halls, where none of the marks outside reach
        const float HallBase = -0.022f, HallJoint = -0.02f, HallPatch = -0.018f, HallThreshold = -0.016f, HallLine = -0.014f, HallOil = -0.012f, Pool = -0.01f;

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
                    Strips(a, 16f, Strip, 0.1f, 1.8f, Hex(0x4C4F35));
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
                    Crumbs(a, 0.35f, Crumb, 0.08f, 0.2f, Hex(0x5E5750), Hex(0x332E2C), Hex(0x6A635A));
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
                    Crumbs(a, 0.3f, Crumb, 0.05f, 0.16f, Hex(0x7C8A8C), Hex(0x6E4630), Hex(0x2F2823));
                    break;
                case Cover.Slag:
                    Cloth(a, Patch, "Slag");
                    Patches(a, 40f, 1.4f, 4.6f, "Scale", "Gravel", "Asphalt");
                    Crumbs(a, 0.35f, Crumb, 0.06f, 0.18f, Hex(0x4B4648), Hex(0x6E4630), Hex(0x1F1D1F));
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
            Fill(gutter, RoadBase, Hex(0x242528));
            float length = road.AlongX ? a.width : a.height, start = road.AlongX ? a.xMin : a.yMin;
            // two roads that cross are one surface there: same height, and the texture is laid out by the world
            Cloth(a, RoadSlab, "Road");
            Rect Part(float from, float to, float low, float high) =>
                road.AlongX ? Rect.MinMaxRect(from, road.At + low, to, road.At + high) : Rect.MinMaxRect(road.At + low, from, road.At + high, to);

            Color joint = Hex(0x232427), worn = Hex(0x494D52);
            int slabs = Mathf.Max(1, Mathf.RoundToInt(length / 4f));
            float slab = length / slabs;
            foreach (Vector2 span in Spans(road, start, start + length))
            {
                // the joints of the concrete slabs, 4 m apart and along the middle
                Fill(Part(span.x, span.y, -0.025f, 0.025f), RoadJoint, joint);
                for (int i = 0; i < slabs; i++)
                {
                    float from = start + slab * i, to = from + slab;
                    if (i > 0 && from > span.x && from < span.y)
                        Fill(Part(from - 0.03f, from + 0.03f, -road.Width * 0.5f, road.Width * 0.5f), RoadJoint, joint);
                    // whole slabs were replaced or have sunk
                    foreach (float half in new[] { -2f, 2f })
                    {
                        float roll = Next(0f, 1f);
                        if (roll < 0.24f && from >= span.x - 0.01f && to <= span.y + 0.01f)
                            Cloth(Part(from + 0.04f, to - 0.04f, half - 1.95f, half + 1.95f), NewSlab, roll < 0.12f ? "Asphalt" : roll < 0.19f ? "Concrete" : "Scale");
                    }
                }

                // where the wheels of the trucks ran, a little darker, long and with gaps
                foreach (float at in new[] { -2.9f, -1.1f, 1.1f, 2.9f })
                    for (float d = span.x + Next(0f, 6f); d < span.y - 4f;)
                    {
                        float to = Mathf.Min(span.y - 0.2f, d + Next(6f, 15f));
                        WheelTrack(road, d, to, at + Next(-0.08f, 0.08f), worn);
                        d = to + Next(2f, 9f);
                    }
            }
        }

        // The stretches of a road between the roads that cross it. Those along x run through, so nothing is painted twice.
        static IEnumerable<Vector2> Spans(IndustrialLayout.Road road, float from, float to)
        {
            if (!road.AlongX)
                foreach (IndustrialLayout.Road other in IndustrialLayout.Roads.Where(r => r.AlongX && r.From <= road.At && r.To >= road.At).OrderBy(r => r.At))
                {
                    float near = other.At - other.Width * 0.5f, far = other.At + other.Width * 0.5f;
                    if (near > from && near < to)
                        yield return new Vector2(from, near);
                    if (far > from)
                        from = far;
                }
            if (to - from > 0.5f)
                yield return new Vector2(from, to);
        }

        // An even band with soft edges that only narrows on the last half meter.
        static void WheelTrack(IndustrialLayout.Road road, float from, float to, float off, Color color)
        {
            Paint p = At(road.AlongX ? new Vector2((from + to) * 0.5f, road.At + off) : new Vector2(road.At + off, (from + to) * 0.5f), color, null);
            int steps = Mathf.Max(4, Mathf.CeilToInt((to - from) / 0.6f)), first = p.Vertices.Count;
            for (int i = 0; i <= steps; i++)
            {
                float d = Mathf.Lerp(from, to, i / (float)steps), half = i == 0 || i == steps ? 0.05f : 0.15f;
                float low = off - half - Next(0f, 0.03f), high = off + half + Next(0f, 0.03f);
                // left of the way first, so the triangles look up
                p.Vertices.Add(road.AlongX ? new Vector3(d, Worn, road.At + high) : new Vector3(road.At + low, Worn, d));
                p.Vertices.Add(road.AlongX ? new Vector3(d, Worn, road.At + low) : new Vector3(road.At + high, Worn, d));
                int n = first + i * 2;
                if (i > 0)
                    p.Triangles.AddRange(new[] { n - 2, n, n + 1, n - 2, n + 1, n - 1 });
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
                Joints(inside, 6f, Hex(0x3A3B3C), HallJoint);
            Rect worn = Shrink(b.Footprint, 2f);
            if (worn.width > 6f && worn.height > 6f && kind == "Floor")
                Patches(worn, 70f, 1f, 3f, HallPatch, "Concrete", "Scale", "Road");

            // the way in is worn and dirty
            foreach (IndustrialLayout.Opening d in b.Doors)
            {
                Vector2 at = IndustrialBuildingAssembler.DoorPoint(b, d), into = -IndustrialBuildingAssembler.Direction(d.Side);
                float yaw = Mathf.Atan2(into.x, into.y) * Mathf.Rad2Deg;
                Piece(at + into * 1.5f, HallThreshold, yaw, d.Width * 0.7f, 2f, kind == "Floor" ? "Road" : "Floor");
                Piece(at - into * 1.7f, Threshold, yaw, d.Width * 0.8f, 2.4f, "Road");
                // warning stripes on the threshold of the big gates
                if (d.Width >= 4f)
                    for (float s = -d.Width * 0.5f + 0.3f; s < d.Width * 0.5f - 0.1f; s += 0.7f)
                        Mark(GroundMark.Repair, at + new Vector2(-into.y, into.x) * s - into * 0.7f, Lines, yaw + 32f, 0.24f, 0.75f, Hex(0xA98329));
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
                                Mark(GroundMark.Rut, p, HallLine, yaw, 0.12f, 1.02f, Next(0f, 1f) < 0.7f ? yellow : faded);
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
                    Disc(c, block.Radius + 0.9f, Halo, block.Piece.StartsWith("Coal") ? Hex(0x232223) : block.Zone == IndustrialZone.Refinery ? Hex(0x2C2D2F) : Hex(0x35312F));
                // run-off along the edges
                int count = Mathf.RoundToInt((block.Area.width + block.Area.height) * 0.45f);
                for (int i = 0; i < count; i++)
                {
                    bool alongX = Next(0f, 1f) < block.Area.width / (block.Area.width + block.Area.height);
                    float side = Next(0f, 1f) < 0.5f ? -1f : 1f, out_ = Next(0.5f, 1.1f);
                    var p = alongX ? new Vector2(Next(block.Area.xMin, block.Area.xMax), c.y + side * (block.Area.height * 0.5f + out_))
                        : new Vector2(c.x + side * (block.Area.width * 0.5f + out_), Next(block.Area.yMin, block.Area.yMax));
                    Stain(GroundMark.Mud, p, RunOff, alongX ? 0f : 90f, Next(0.4f, 0.9f), Next(0.9f, 2f), rusty ? rust : Hex(0x2D2C2C));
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
                            Stain(GroundMark.Oil, p, HallOil, Next(0f, 360f), s, s * Next(0.6f, 1.2f), i % 3 == 0 ? rust : oil);
                    }
                }

            // yellow and black where the tracks cross a road
            foreach (IndustrialLayout.Road road in IndustrialLayout.Roads.Where(r => r.AlongX))
                foreach (IndustrialLayout.Track track in IndustrialLayout.Tracks)
                    if (track.From < road.At && track.To > road.At)
                        foreach (float side in new[] { -2.1f, 2.1f })
                            for (float z = -3.4f; z < 3.6f; z += 0.95f)
                                Mark(GroundMark.Repair, new Vector2(track.X + side, road.At + z), Lines, 90f + 30f, 0.3f, 0.8f, Hex(0xA98329));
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
                            Disc(p, 1.9f - ring * 0.42f, Pool + ring * 0.002f, Color.Lerp(floor, Hex(0x5B5D5E), 0.88f - ring * 0.13f), "Light_Pools " + b.Id);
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
                        Add(GroundMark.LaneMark, middle, Lines, yaw, 0.14f, Next(1f, 1.6f));
                    float roll = Next(0f, 1f);
                    if (roll < 0.34f)
                        Add(GroundMark.Crack, at, Cracks, yaw + Next(-70f, 70f), 0.08f, Next(1.4f, 3.4f));
                    else if (roll < 0.47f)
                        Add(GroundMark.Repair, at, Mended, yaw + Next(-4f, 4f), Next(0.9f, 1.8f), Next(1.1f, 2.4f));
                    else if (roll < 0.6f)
                        Add(GroundMark.Puddle, at, Puddles, yaw, Next(0.7f, 1.4f), Next(1.2f, 2.4f));
                    else if (roll < 0.75f)
                        Add(GroundMark.Oil, at, Oil, Next(0f, 360f), Next(0.5f, 1f), Next(0.7f, 1.5f));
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
                    if (roll < 0.4f && hard && !Covered(at, size))
                        Add(GroundMark.Crack, at, Cracks, Next(0f, 360f), 0.07f, size * 1.7f);
                    else if (roll < 0.58f)
                        Add(GroundMark.Puddle, at, Puddles, Next(0f, 360f), size * 0.8f, size * 1.2f);
                    else if (roll < 0.76f)
                        Add(GroundMark.Oil, at, Oil, Next(0f, 360f), size * 0.7f, size * 0.8f);
                    else if (roll < 0.88f && zone.Cover == Cover.Asphalt)
                        Add(GroundMark.Repair, at, Mended, Next(0f, 1f) < 0.5f ? 0f : 90f, size, size * 1.4f);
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
                        Add(GroundMark.TuftDry, at, Cracks, 0f, Next(0.25f, 0.6f), Next(0.12f, 0.28f));
                }
            for (float d = -IndustrialLayout.Inner; d < IndustrialLayout.Inner; d += Next(0.7f, 2.6f))
            {
                Add(GroundMark.TuftDry, new Vector2(d, IndustrialLayout.Inner - Next(0.1f, 0.9f)), Cracks, 0f, Next(0.3f, 0.8f), Next(0.15f, 0.34f));
                Add(GroundMark.TuftDry, new Vector2(IndustrialLayout.Inner - Next(0.1f, 0.9f), d), Cracks, 0f, Next(0.3f, 0.8f), Next(0.15f, 0.34f));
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
                if (y < RoadBase && Covered(at, 0f))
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
