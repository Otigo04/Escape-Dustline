using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Layout = Dustline.Raid.CheckpointLayout;
using Road = Dustline.Raid.SuburbsLayout.Road;

namespace Dustline.EditorTools
{
    // The ground of Checkpoint Zero as flat sheets side by side, and in thin layers above them what is trodden, paved, painted
    // and wet; the river between its banks, the boxes that carry and close the map, the strong room, and what is kept free of
    // breakable things.
    public static partial class CheckpointBuilder
    {
        // over the ground, at least 2 mm apart, all below the floors of the houses (MapFloor.Top)
        const float TroddenHeight = 0.0028f, WornHeight = 0.0052f, PathHeight = 0.0078f, StreetEdgeHeight = 0.0102f, StreetHeight = 0.0126f, MarkHeight = 0.015f, PuddleHeight = 0.0176f;
        // the river is full to the brim: raft, boat and piers are built for a water line at 0
        const float WaterHeight = -0.06f, BedHeight = -1.1f, BankSlope = 2.2f;

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        static Material GroundMaterial(Layout.GroundKind kind)
        {
            switch (kind)
            {
                case Layout.GroundKind.Concrete: return Mat("Checkpoint_Concrete", Hex(0xA9ADA8));
                case Layout.GroundKind.Cobbles: return Mat("Checkpoint_Cobbles", Hex(0x7E8482));
                case Layout.GroundKind.Mud: return Mat("Checkpoint_Mud", Hex(0x7A6753));
                case Layout.GroundKind.Strip: return Mat("Checkpoint_Strip", Hex(0x7F9A4E));
                case Layout.GroundKind.Bank: return Mat("Checkpoint_Bank", Hex(0x8D8F78));
                case Layout.GroundKind.Quay: return Mat("Checkpoint_Quay", Hex(0xD8D2C0));
                case Layout.GroundKind.Lawn: return Mat("Checkpoint_Lawn", Hex(0x8FB05A));
                case Layout.GroundKind.Paving: return Mat("Checkpoint_Paving", Hex(0xD9C9A8));
                case Layout.GroundKind.Road: return Mat("Checkpoint_Road", Hex(0x50565A));
                default: return Mat("Checkpoint_Meadow", Hex(0x748763));
            }
        }

        static void BuildGround(Transform level)
        {
            // cut along every edge of every area, so no two sheets lie on each other; the river stays open
            float[] Cuts(IEnumerable<float> edges, float half) =>
                edges.Append(-half).Append(half).Select(v => Mathf.Round(Mathf.Clamp(v, -half, half) * 100f) / 100f).Distinct().OrderBy(v => v).ToArray();
            float[] xs = Cuts(Layout.Ground.SelectMany(g => new[] { g.Area.xMin, g.Area.xMax }), Layout.OutsideX);
            float[] zs = Cuts(Layout.Ground.SelectMany(g => new[] { g.Area.yMin, g.Area.yMax }), Layout.OutsideZ);
            var sheets = new SortedDictionary<Layout.GroundKind, Quads>();
            for (int k = 1; k < zs.Length; k++)
                for (int i = 1; i < xs.Length; i++)
                {
                    var middle = new Vector2((xs[i - 1] + xs[i]) * 0.5f, (zs[k - 1] + zs[k]) * 0.5f);
                    if (middle.x > CheckpointPlan.RiverWest && middle.x < CheckpointPlan.RiverEast)
                        continue;
                    Layout.GroundKind kind = Layout.GroundAt(middle);
                    if (!sheets.TryGetValue(kind, out Quads quads))
                        sheets[kind] = quads = new Quads();
                    quads.Add(xs[i - 1], zs[k - 1], xs[i], zs[k]);
                }
            foreach (var sheet in sheets)
                Sheet(level, "Ground " + sheet.Key, sheet.Value, 0f, GroundMaterial(sheet.Key));

            var random = new System.Random(1961);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);

            // where people waited, grass gave up
            var trodden = new Quads();
            foreach (Vector4 t in Layout.Trodden)
                trodden.Blob(new Vector2(t.x, t.y), new Vector2(t.z, t.w), 40, 0.22f, random);
            Sheet(level, "Ground Trodden", trodden, TroddenHeight, Mat("Checkpoint_Trodden", Hex(0x7A6753)));

            // darker and lighter grass, so no lawn is one plain color
            foreach (var (name, color, count, kind, x1, x2) in new[]
                     {
                         ("Ground Meadow Dark", 0x5F7352, 70, Layout.GroundKind.Meadow, -170f, -84f), ("Ground Strip Dark", 0x5B7438, 80, Layout.GroundKind.Strip, -9f, 45f), ("Ground Lawn Light", 0xA3C46A, 80, Layout.GroundKind.Lawn, 72f, 170f)
                     })
            {
                var patches = new Quads();
                var taken = new List<Vector3>();
                for (int i = 0; i < 2500 && taken.Count < count; i++)
                {
                    var at = new Vector2(Next(x1, x2), Next(-112f, 112f));
                    var radius = new Vector2(Next(1.8f, 5f), Next(1.4f, 3.6f));
                    float reach = radius.x * 1.3f;
                    if (!Even(at, reach, kind) || OnWay(at, reach) || Layout.Trodden.Any(t => new Vector2(at.x - t.x, at.y - t.y).magnitude < Mathf.Max(t.z, t.w) * 1.25f + reach) || taken.Exists(t => new Vector2(t.x - at.x, t.y - at.y).magnitude < t.z + reach + 1f))
                        continue;
                    taken.Add(new Vector3(at.x, at.y, reach));
                    patches.Blob(at, radius, 26, 0.3f, random);
                }
                Sheet(level, name, patches, TroddenHeight, Mat(name.Replace("Ground ", "Checkpoint_").Replace(" ", ""), Hex(color)));
            }

            // the safe paths through the strip: flattened grass, in the middle bare earth
            var flat = new Quads();
            var bare = new Quads();
            foreach (Layout.SafePath path in Layout.SafePaths)
                foreach (Vector2[] part in BesideTheRoad(path.Points))
                {
                    flat.Band(part, path.Width, 0f, 0.22f, random);
                    bare.Band(part, path.Width * 0.42f, 0f, 0.16f, random);
                }
            Sheet(level, "Ground Flattened", flat, WornHeight, Mat("Checkpoint_Flattened", Hex(0xA9AE6E)));
            Sheet(level, "Ground Patrol", bare, PathHeight, Mat("Checkpoint_Patrol", Hex(0x9C8259)));

            var paths = new Quads();
            var edges = new Quads();
            var streets = new Quads();
            foreach (Road way in Layout.Ways)
                if (way.Kind == RoadKind.Path)
                    paths.Band(way.Points, way.Width, 0f, 0.28f, random);
                else
                {
                    edges.Band(way.Points, way.Width + 0.7f, 0f, 0f, random);
                    streets.Band(way.Points, way.Width, 0f, 0f, random);
                }
            Sheet(level, "Ground Paths", paths, PathHeight, Mat("Checkpoint_Path", Hex(0x7F6B52)));
            Sheet(level, "Ground Street Edge", edges, StreetEdgeHeight, Mat("Checkpoint_StreetEdge", Hex(0xE9DEC2)));
            Sheet(level, "Ground Streets", streets, StreetHeight, Mat("Checkpoint_Street", Hex(0xCDBE9E)));

            BuildRoadMarks(level, random);

            // it has rained in the west: water stands on the road and in the yards, never across an edge
            var puddles = new Quads();
            var wet = new List<Vector3>();
            for (int i = 0; i < 2400 && wet.Count < 72; i++)
            {
                Vector2 at = new Vector2(Next(-126f, -31f), Next(-76f, 77f)), radius = new Vector2(Next(0.6f, 2.1f), Next(0.45f, 1.2f));
                Layout.GroundKind kind = Layout.GroundAt(at);
                float reach = radius.x * 1.35f + 0.4f;
                if (kind == Layout.GroundKind.Meadow || !Even(at, reach, kind) || Layout.Landmarks.Any(m => Grow(m.Area, reach).Contains(at)) || wet.Exists(t => new Vector2(t.x - at.x, t.y - at.y).magnitude < t.z + reach + 3f))
                    continue;
                wet.Add(new Vector3(at.x, at.y, reach));
                puddles.Blob(at, radius, 22, 0.28f, random);
            }
            Sheet(level, "Ground Puddles", puddles, PuddleHeight, Mat("Checkpoint_Puddle", Hex(0x7F9FB2)));

            // what carries: one box on each side of the river and one across it
            GameObject floor = Group(level, "Ground Floor").gameObject;
            foreach (Rect r in new[]
                     {
                         Rect.MinMaxRect(-Layout.HalfX - 1f, -Layout.HalfZ - 1f, CheckpointPlan.RiverWest, Layout.HalfZ + 1f), Rect.MinMaxRect(CheckpointPlan.RiverEast, -Layout.HalfZ - 1f, Layout.HalfX + 1f, Layout.HalfZ + 1f),
                         // below the deck of the bridge
                         CheckpointPlan.Bridge
                     })
            {
                var box = floor.AddComponent<BoxCollider>();
                box.center = new Vector3(r.center.x, -0.5f, r.center.y);
                box.size = new Vector3(r.width, 1f, r.height);
            }
        }

        // a path that crosses the asphalt is only seen on both sides of it
        static List<Vector2[]> BesideTheRoad(Vector2[] points)
        {
            const float Road = CheckpointPlan.RoadWidth * 0.5f + 0.1f;
            var parts = new List<Vector2[]>();
            var part = new List<Vector2>();
            void Close()
            {
                if (part.Count > 1)
                    parts.Add(part.ToArray());
                part.Clear();
            }
            for (int i = 1; i < points.Length; i++)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt((points[i] - points[i - 1]).magnitude / 0.5f));
                for (int k = i == 1 ? 0 : 1; k <= steps; k++)
                {
                    Vector2 p = Vector2.Lerp(points[i - 1], points[i], (float)k / steps);
                    if (Mathf.Abs(p.y) < Road)
                        Close();
                    else
                        part.Add(p);
                }
            }
            Close();
            return parts;
        }

        static Rect Grow(Rect r, float by) => Rect.MinMaxRect(r.xMin - by, r.yMin - by, r.xMax + by, r.yMax + by);

        // all of a round patch lies on one kind of ground
        static bool Even(Vector2 at, float reach, Layout.GroundKind kind)
        {
            for (int k = 0; k < 12; k++)
                if (Layout.GroundAt(at + new Vector2(Mathf.Cos(k * Mathf.PI / 6f), Mathf.Sin(k * Mathf.PI / 6f)) * reach) != kind)
                    return false;
            return Layout.GroundAt(at) == kind;
        }

        static bool OnWay(Vector2 at, float reach)
        {
            foreach (Road way in Layout.Ways)
                for (int i = 1; i < way.Points.Length; i++)
                    if (Layout.SegmentDistance(at, way.Points[i - 1], way.Points[i]) < way.HalfWidth + reach)
                        return true;
            return Layout.OnSafePath(at, reach);
        }

        // Three worn lanes with their paint, repairs in the asphalt, the stop lines before the canopy, a single dashed line
        // through the strip. Below the canopy and on the bridge the models have their own.
        static void BuildRoadMarks(Transform level, System.Random random)
        {
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var worn = new Quads();
            var repairs = new Quads();
            foreach (float lane in new[] { -4.6f, 0f, 4.6f })
                foreach (float wheel in new[] { -0.85f, 0.85f })
                    worn.Band(new[] { new Vector2(-Layout.OutsideX, lane + wheel), new Vector2(-82.5f, lane + wheel) }, 0.55f, 0f, 0.06f, random);
            foreach (float wheel in new[] { -3.3f, -1.7f, 1.7f, 3.3f })
                worn.Band(new[] { new Vector2(-9.5f, wheel), new Vector2(45.5f, wheel) }, 0.55f, 0f, 0.08f, random);
            for (int i = 0; i < 26; i++)
            {
                float x = i < 18 ? Next(-168f, -84f) : Next(-8f, 42f), z = Next(-5.4f, 5.4f), wide = Next(1.2f, 3.6f), deep = Next(0.7f, 1.5f);
                repairs.Add(x, z - deep * 0.5f, x + wide, z + deep * 0.5f);
            }
            Sheet(level, "Ground Road Repairs", repairs, TroddenHeight, Mat("Checkpoint_Repair", Hex(0x3B4145)));
            Sheet(level, "Ground Road Worn", worn, WornHeight, Mat("Checkpoint_Worn", Hex(0x444A4E)));

            var paint = new Quads();
            var warn = new Quads();
            // paint that has mostly gone: each stretch in pieces with gaps
            void Line(Quads into, float x1, float x2, float z, float wide, float dash, float gap, float gone)
            {
                for (float x = x1; x < x2; x += dash + gap)
                    if (random.NextDouble() > gone)
                    {
                        float from = x + Next(0f, dash * 0.12f), to = Mathf.Min(x2, x + dash - Next(0f, dash * 0.12f));
                        if (to > from)
                            into.Add(from, z - wide * 0.5f, to, z + wide * 0.5f);
                    }
            }
            foreach (float z in new[] { -2.3f, 2.3f })
                Line(paint, -Layout.OutsideX, -90f, z, 0.14f, 3f, 3f, 0.12f);
            foreach (float z in new[] { -6.6f, 6.6f })
            {
                Line(paint, -Layout.OutsideX, -82f, z, 0.16f, 5f, 0.25f, 0.14f);
                Line(paint, -9.4f, 45.8f, z, 0.16f, 5f, 0.25f, 0.3f);
            }
            Line(paint, -9f, 45f, 0f, 0.14f, 3f, 3.4f, 0.2f);
            // the last meters before the booths: no changing lanes, then the line everybody waited for
            foreach (float z in new[] { -2.3f, 2.3f })
                Line(paint, -90f, -82f, z, 0.14f, 4f, 0.2f, 0f);
            warn.Add(-81.4f, -6.7f, -80.9f, 6.7f);
            for (float z = -12f; z < 12f; z += 1.6f)
                warn.Add(-79.6f, z, -78.9f, z + 0.8f);
            // hatched ground before the gate, on both sides
            foreach (float x in new[] { -34.6f, -9.3f })
                for (float z = -5f; z < 5f; z += 1.25f)
                    warn.Add(x, z, x + 1.4f, z + 0.6f);
            Sheet(level, "Ground Paint", paint, MarkHeight, Mat("Checkpoint_Paint", Hex(0xC9C6BB)));
            Sheet(level, "Ground Warning", warn, MarkHeight, Mat("Checkpoint_Warning", Hex(0xC79A2C)));
        }

        sealed class Quads
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<int> Triangles = new List<int>();

            public void Add(float x1, float z1, float x2, float z2)
            {
                int v = Vertices.Count;
                Vertices.AddRange(new[] { new Vector3(x1, 0f, z1), new Vector3(x1, 0f, z2), new Vector3(x2, 0f, z2), new Vector3(x2, 0f, z1) });
                Triangles.AddRange(new[] { v, v + 1, v + 2, v, v + 2, v + 3 });
            }

            // an ellipse with a soft, uneven edge
            public void Blob(Vector2 at, Vector2 radius, int corners, float rough, System.Random random)
            {
                RoadMesh.Disc(Vector2.zero, 1f, corners, out Vector3[] v, out int[] t);
                float two = (float)random.NextDouble() * 6.283f, three = (float)random.NextDouble() * 6.283f;
                int from = Vertices.Count;
                for (int i = 0; i < v.Length; i++)
                {
                    float a = Mathf.Atan2(v[i].z, v[i].x);
                    float far = i == 0 ? 0f : 1f + (0.55f * Mathf.Sin(2f * a + two) + 0.45f * Mathf.Sin(3f * a + three)) * rough;
                    Vertices.Add(new Vector3(at.x + v[i].x * radius.x * far, 0f, at.y + v[i].z * radius.y * far));
                }
                foreach (int i in t)
                    Triangles.Add(from + i);
            }

            // A band along a line, off meters beside its middle, cut into short steps so its edge can waver. Round at its ends.
            public void Band(Vector2[] points, float width, float off, float waver, System.Random random)
            {
                const float Step = 1.5f;
                var line = new List<Vector2>();
                for (int i = 1; i < points.Length; i++)
                {
                    float length = (points[i] - points[i - 1]).magnitude;
                    int steps = Mathf.Max(1, Mathf.RoundToInt(length / Step));
                    // points of a finer line are thinned out
                    if (length < Step * 0.9f && line.Count > 0 && i < points.Length - 1 && (points[i] - line[line.Count - 1]).magnitude < Step)
                        continue;
                    if (length < Step * 0.9f && line.Count > 0)
                    {
                        line.Add(points[i]);
                        continue;
                    }
                    for (int k = i == 1 ? 0 : 1; k <= steps; k++)
                        line.Add(Vector2.Lerp(points[i - 1], points[i], (float)k / steps));
                }
                // the corners of the plan become curves
                for (int round = 0; round < 6; round++)
                    for (int i = 1; i < line.Count - 1; i++)
                        line[i] = line[i] * 0.5f + (line[i - 1] + line[i + 1]) * 0.25f;
                int first = Vertices.Count;
                float a = (float)random.NextDouble() * 6f, b = (float)random.NextDouble() * 6f;
                for (int i = 0; i < line.Count; i++)
                {
                    Vector2 way = (line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]).normalized, side = new Vector2(-way.y, way.x);
                    int end = Mathf.Min(i, line.Count - 1 - i);
                    float half = width * 0.5f * (waver > 0f && end < 2 ? 0.55f + end * 0.3f : 1f);
                    Vector2 left = line[i] + side * (off + half + Mathf.Sin(i * 0.9f + a) * waver), right = line[i] + side * (off - half + Mathf.Sin(i * 0.7f + b) * waver);
                    Vertices.Add(new Vector3(left.x, 0f, left.y));
                    Vertices.Add(new Vector3(right.x, 0f, right.y));
                    if (i == 0)
                        continue;
                    int v = first + i * 2;
                    Triangles.AddRange(new[] { v - 2, v, v - 1, v - 1, v, v + 1 });
                }
            }
        }

        // a mesh of the ground, without collision
        static void Sheet(Transform parent, string name, Quads quads, float height, Material material)
        {
            if (quads.Vertices.Count == 0)
                return;
            var mesh = new Mesh { name = name, indexFormat = quads.Vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(quads.Vertices);
            mesh.SetTriangles(quads.Triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            StoreGround(mesh);
            DepotFold.Show(parent, mesh, material, ShadowCastingMode.Off).transform.localPosition = new Vector3(0f, height, 0f);
        }

        // ----- the river -----

        // In the west a slope of gravel, in the east a tidy quay wall. Both run on far beyond the map.
        static void BuildRiver(Transform level)
        {
            const float West = CheckpointPlan.RiverWest, East = CheckpointPlan.RiverEast, Z = Layout.OutsideZ;
            void Face(string name, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Material material)
            {
                var mesh = new Mesh { name = name, vertices = new[] { a, b, c, d }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                StoreGround(mesh);
                DepotFold.Show(level, mesh, material, ShadowCastingMode.Off);
            }

            Face("Ground Bank West", new Vector3(West, 0f, -Z), new Vector3(West, 0f, Z), new Vector3(West + BankSlope, BedHeight, Z), new Vector3(West + BankSlope, BedHeight, -Z), GroundMaterial(Layout.GroundKind.Bank));
            Face("Ground Quay Wall", new Vector3(East, BedHeight, -Z), new Vector3(East, BedHeight, Z), new Vector3(East, 0f, Z), new Vector3(East, 0f, -Z), Mat("Checkpoint_QuayWall", Hex(0xB9B3A2)));
            // light at its banks, dark where it is deep
            var water = new Quads();
            var random = new System.Random(58);
            water.Add(West + 0.4f, -Z, East, Z);
            Sheet(level, "Ground Water", water, WaterHeight, Mat("Checkpoint_Water", Hex(0x5E97A6)));
            var deep = new Quads();
            deep.Band(new[] { new Vector2((West + East) * 0.5f + 1f, -Z), new Vector2((West + East) * 0.5f - 0.6f, 0f), new Vector2((West + East) * 0.5f + 1f, Z) }, 7.5f, 0f, 0.5f, random);
            Sheet(level, "Ground Water Deep", deep, WaterHeight + 0.02f, Mat("Checkpoint_WaterDeep", Hex(0x3F7486)));

            // Nobody swims: along both banks a low edge to shoot over, open only at the bridge.
            Transform edge = Group(level, "River Edge");
            const float Tall = 0.7f, Thick = 0.3f;
            float open = CheckpointPlan.Bridge.yMax, length = Layout.HalfZ + 1f - open;
            foreach (float x in new[] { West - Thick * 0.5f, East + Thick * 0.5f })
                foreach (float side in new[] { -1f, 1f })
                    Block(edge, "River Edge", new Vector3(x, Tall * 0.5f, side * (open + length * 0.5f)), new Vector3(Thick, Tall, length));
        }

        // Invisible, all around.
        static void BuildBoundary(Transform level)
        {
            const float Tall = 16f, Thick = 1f;
            Transform root = Group(level, "Boundary");
            foreach (float side in new[] { -1f, 1f })
            {
                Block(root, side < 0f ? "Boundary S" : "Boundary N", new Vector3(0f, Tall * 0.5f, side * (Layout.HalfZ + Thick * 0.5f)), new Vector3(Layout.HalfX * 2f + 2f, Tall, Thick));
                Block(root, side < 0f ? "Boundary W" : "Boundary E", new Vector3(side * (Layout.HalfX + Thick * 0.5f), Tall * 0.5f, 0f), new Vector3(Thick, Tall, Layout.HalfZ * 2f + 2f));
            }
        }

        // ----- masonry -----

        static Mesh cube;

        // a cube of one meter around its middle, without its lower side
        static Mesh Cube()
        {
            if (cube != null)
                return cube;
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            foreach (Vector3 way in new[] { Vector3.up, Vector3.left, Vector3.right, Vector3.back, Vector3.forward })
            {
                Vector3 a = way == Vector3.up ? Vector3.forward : Vector3.up, b = Vector3.Cross(way, a);
                int from = v.Count;
                foreach (Vector3 corner in new[] { -a - b, a - b, a + b, -a + b })
                {
                    v.Add((way + corner) * 0.5f);
                    n.Add(way);
                }
                bool right = Vector3.Dot(Vector3.Cross(v[from + 1] - v[from], v[from + 2] - v[from]), way) > 0f;
                t.AddRange(right ? new[] { from, from + 1, from + 2, from, from + 2, from + 3 } : new[] { from, from + 2, from + 1, from, from + 3, from + 2 });
            }
            cube = new Mesh { name = "Cube" };
            cube.SetVertices(v);
            cube.SetNormals(n);
            cube.SetTriangles(t, 0);
            cube.RecalculateBounds();
            return cube;
        }

        // concrete, dark, light, and a warning yellow
        static Material WallStone(int i) => i == 0 ? Mat("Checkpoint_Wall", Hex(0xA9ADA8)) : i == 1 ? Mat("Checkpoint_WallDark", Hex(0x7E8482)) : i == 2 ? Mat("Checkpoint_WallLight", Hex(0xC9CBC3)) : Mat("Checkpoint_Hazard", Hex(0xE3B02E));

        // Blocks of one building, along x; the piece is turned as a whole.
        sealed class Masonry
        {
            readonly Dictionary<Material, List<CombineInstance>> parts = new Dictionary<Material, List<CombineInstance>>();

            // foot: the middle of its lower side
            public void Box(int stone, Vector3 foot, Vector3 size)
            {
                Material material = WallStone(stone);
                if (!parts.TryGetValue(material, out var list))
                    parts[material] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = Cube(), transform = Matrix4x4.TRS(foot + Vector3.up * (size.y * 0.5f), Quaternion.identity, size) });
            }

            public GameObject Lay(Transform parent, string name, Vector3 at, float yaw)
            {
                GameObject go = DepotFold.Add(parent, name, name, parts, StorePiece, true);
                go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                go.AddComponent<CameraRig.FadeGroup>();
                return go;
            }
        }

        // The strong room at the foot of the wall: three walls of concrete and a flat roof with a yellow edge. The leaf and what
        // lies inside come from the event.
        static void BuildVault(Transform level)
        {
            const float T = Layout.VaultWall, H = Layout.VaultHeight;
            OldTownLayout.Vault v = Layout.VaultSpot;
            float wide = v.Width + T * 2f, side = v.Width * 0.5f + T * 0.5f, deep = v.Depth, back = deep + T;
            Transform vault = Group(level, "Vault " + v.Id);
            vault.SetPositionAndRotation(v.Door, Quaternion.Euler(0f, v.Yaw, 0f));
            var stones = new Masonry();
            var colliders = new List<(Vector3 center, Vector3 size)>();
            void Wall(Vector3 foot, Vector3 size)
            {
                stones.Box(0, foot, size);
                stones.Box(1, foot, new Vector3(size.x + 0.08f, 0.35f, size.z + 0.08f));
                // ribs, like the big wall has them
                stones.Box(2, foot + Vector3.up * (H * 0.55f), new Vector3(size.x + 0.05f, 0.16f, size.z + 0.05f));
                colliders.Add((foot + Vector3.up * (size.y * 0.5f), size));
            }
            foreach (float s in new[] { -side, side })
            {
                Wall(new Vector3(s, 0f, deep * 0.5f), new Vector3(T, H, deep));
                // posts in warning paint beside the opening
                for (int k = 0; k < 6; k++)
                    stones.Box(k % 2 == 0 ? 3 : 1, new Vector3(s, 0.02f + k * 0.52f, 0.06f), new Vector3(T + 0.12f, 0.52f, 0.3f));
            }
            Wall(new Vector3(0f, 0f, deep + T * 0.5f), new Vector3(wide, H, T));
            GameObject body = stones.Lay(vault, "Walls", v.Door, v.Yaw);
            foreach ((Vector3 center, Vector3 size) in colliders)
            {
                Transform box = Group(body.transform, "Wall");
                box.localPosition = center;
                box.gameObject.AddComponent<BoxCollider>().size = size;
                SuburbsGeometry.NotWalkable(box.gameObject);
            }
            // on its own: it goes while somebody is inside, and nothing below it is lost
            var roof = new Masonry();
            roof.Box(2, new Vector3(0f, H, back * 0.5f), new Vector3(wide + 0.3f, 0.22f, back + 0.3f));
            roof.Box(3, new Vector3(0f, H + 0.05f, -0.12f), new Vector3(wide + 0.34f, 0.12f, 0.12f));
            roof.Box(1, new Vector3(0.7f, H + 0.22f, back * 0.6f), new Vector3(0.8f, 0.3f, 0.8f));
            roof.Lay(vault, "Roof", v.Door, v.Yaw);
        }

        // ----- what stays free -----

        // Nothing that breaks is put into the way of the tank and the belt, on the safe paths, into passages, before the vault,
        // onto exits and starts, under what lands, or onto the plaza of the boss (DestructibleScatter).
        static void KeepFree(Transform level)
        {
            Transform root = Group(level, "Keep Free");
            void Keep(Vector3 at, float radius)
            {
                Transform spot = Group(root, "Keep Free");
                spot.position = at;
                var blocker = new SerializedObject(spot.gameObject.AddComponent<ScatterBlocker>());
                blocker.FindProperty("radius").floatValue = radius;
                blocker.ApplyModifiedPropertiesWithoutUndo();
            }
            void Line(Vector3 from, Vector3 to, float radius)
            {
                for (float d = 0f; d < (to - from).magnitude; d += 3f)
                    Keep(Vector3.MoveTowards(from, to, d), radius);
                Keep(to, radius);
            }
            void Course(Vector3[] way, float radius)
            {
                for (int i = 1; i < way.Length; i++)
                    Line(way[i - 1], way[i], radius);
            }

            Course(Layout.TankCourse, Layout.TankLane * 0.5f + 0.9f);
            // where it waits, it is longer than the first point
            Keep(Layout.TankCourse[0], 6f);
            foreach (Layout.Prop mast in Layout.LineMasts())
                Keep(mast.Position, 2.5f);
            Course(Layout.BeltCourse, 2.6f);
            foreach (Layout.SafePath path in Layout.SafePaths)
                Course(System.Array.ConvertAll(path.Points, p => Layout.At(p.x, p.y)), path.Width * 0.5f + 0.4f);
            foreach (CheckpointPlan.Passage p in CheckpointPlan.Passages)
                Line(Layout.At(CheckpointPlan.WallWest - 3f, p.Z), Layout.At(CheckpointPlan.ApronEast + 3f, p.Z), p.Width * 0.5f + 1f);
            // a barrel among the mines would set them off by itself
            foreach (Rect field in CheckpointPlan.MineFields)
                for (float x = field.xMin; x <= field.xMax; x += 5f)
                    for (float z = field.yMin; z <= field.yMax; z += 5f)
                        Keep(Layout.At(x, z), 4f);
            Keep(Layout.VaultSpot.Inside(0f, -1.2f), 2.2f);
            Keep(Layout.VaultSpot.Inside(0f, 1.4f), 2.4f);
            foreach (Vector3 at in new[] { CheckpointPlan.RaftWest, CheckpointPlan.RaftEast, CheckpointPlan.EscapeLineTo, Layout.BalloonCourse[Layout.BalloonCourse.Length - 1], Layout.At(-46f, -40f) })
                Keep(at, 4.5f);
            foreach (ValeriaLayout.Exit e in Layout.Exits)
                Keep(e.Position, 3f);
            foreach (Vector2 start in Layout.PlayerStarts)
                Keep(Layout.At(start.x, start.y), 2.5f);
            foreach (Vector3 desk in CheckpointPlan.VisaDesks)
                Keep(desk, 2.5f);
            Keep(CheckpointPlan.BossHome, CheckpointPlan.ArenaRadius + 1f);
            Rect lane = CheckpointPlan.GetawayLane;
            Line(Layout.At(lane.xMin, lane.center.y), Layout.At(lane.xMax, lane.center.y), lane.height * 0.5f + 0.8f);
            foreach (Vector3 hydrant in CheckpointPlan.Hydrants)
                Keep(hydrant, 2f);
        }
    }
}
