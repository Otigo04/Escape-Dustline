using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Kind = Dustline.Raid.HarborLayout.GroundKind;
using Layout = Dustline.Raid.HarborLayout;
using Road = Dustline.Raid.SuburbsLayout.Road;
using Surface = Dustline.Raid.HarborLayout.Surface;

namespace Dustline.EditorTools
{
    // The land of Rust Harbor as flat sheets side by side, and in thin layers above them what is trodden, paved, painted and
    // wet. The water below its edge, the edge of the quay, the walks over the lagoon, the boxes that carry and close the map,
    // and what is kept free of breakable things.
    public static partial class HarborBuilder
    {
        // over the ground, at least 2 mm apart (the yellow lines 1 mm above the white ones and below the puddles), all below the
        // floors of the houses (MapFloor.Top)
        const float PatchHeight = 0.0026f, WayHeight = 0.0048f, WayStep = 0.0022f, StreetEdgeHeight = 0.0116f, StreetHeight = 0.0138f, MarkHeight = 0.016f, WarningHeight = 0.0171f, PuddleHeight = 0.0182f;
        const float QuayDeep = 1.9f, SandSlope = 3.4f;
        // the kit builds the wall of the quay this far before its origin, the coping reaches as far behind it
        const float QuayFace = 0.5f;
        // a corner stone reaches this far along both edges, the coping starts behind it
        const float QuayCorner = 1f;

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        static Material GroundMaterial(Kind kind)
        {
            switch (kind)
            {
                case Kind.Quay: return Mat("Harbor_Quay", Hex(0xB9BDB6));
                case Kind.Cobbles: return Mat("Harbor_Cobbles", Hex(0x7E8482));
                case Kind.Paving: return Mat("Harbor_Paving", Hex(0x8D8490));
                case Kind.Asphalt: return Mat("Harbor_Asphalt", Hex(0x50565A));
                case Kind.Gravel: return Mat("Harbor_Gravel", Hex(0x9A948A));
                case Kind.Sand: return Mat("Harbor_Sand", Hex(0xD8C08C));
                case Kind.WetSand: return Mat("Harbor_WetSand", Hex(0x9A8259));
                case Kind.Soil: return Mat("Harbor_Soil", Hex(0x7A6753));
                case Kind.Moss: return Mat("Harbor_Moss", Hex(0x5B7438));
                default: return Mat("Harbor_Slab", Hex(0xA9ADA8));
            }
        }

        static float[] Cuts(IEnumerable<float> edges, float half) =>
            edges.Append(-half).Append(half).Select(v => Mathf.Round(Mathf.Clamp(v, -half, half) * 100f) / 100f).Distinct().OrderBy(v => v).ToArray();

        static float Next(System.Random random, float a, float b) => a + (float)random.NextDouble() * (b - a);

        static bool InGrove(Vector2 at, float reach) => (at - Layout.Flat(HarborPlan.BossHome)).magnitude < HarborPlan.ArenaRadius + reach;

        static void BuildGround(Transform level)
        {
            // cut along every edge of every area and of the water, so no two sheets lie on each other
            Layout.Cells(Layout.OutsideX, Layout.OutsideZ, out float[] wetX, out float[] wetZ);
            float[] xs = Cuts(Layout.Ground.SelectMany(g => new[] { g.Area.xMin, g.Area.xMax }).Concat(wetX), Layout.OutsideX);
            float[] zs = Cuts(Layout.Ground.SelectMany(g => new[] { g.Area.yMin, g.Area.yMax }).Concat(wetZ), Layout.OutsideZ);
            var sheets = new SortedDictionary<Kind, Quads>();
            for (int k = 1; k < zs.Length; k++)
                for (int i = 1; i < xs.Length; i++)
                {
                    var middle = new Vector2((xs[i - 1] + xs[i]) * 0.5f, (zs[k - 1] + zs[k]) * 0.5f);
                    if (Layout.IsWet(middle))
                        continue;
                    Kind kind = Layout.GroundAt(middle);
                    if (!sheets.TryGetValue(kind, out Quads quads))
                        sheets[kind] = quads = new Quads();
                    quads.Add(xs[i - 1], zs[k - 1], xs[i], zs[k]);
                }
            foreach (var sheet in sheets)
                Sheet(level, "Ground " + sheet.Key, sheet.Value, 0f, GroundMaterial(sheet.Key));

            var random = new System.Random(1955);
            BuildPatches(level, random);
            BuildWays(level, random);
            BuildMarks(level, random);
            BuildPuddles(level, random);
            BuildFloor(level);
        }

        // Darker ground here and there, so nothing is one plain colour: repairs in the concrete, wind in the sand, shade in the forest.
        static void BuildPatches(Transform level, System.Random random)
        {
            foreach (var (name, material, color, count, kind, area) in new[]
                     {
                         ("Slab Dark", "SlabDark", 0x8D938F, 90, Kind.Slab, Rect.MinMaxRect(-60f, -94f, 114f, 94f)), ("Gravel Dark", "Track", 0x857F74, 70, Kind.Gravel, Rect.MinMaxRect(-66f, -94f, 90f, 94f)),
                         ("Sand Dark", "SandDark", 0xC4AA76, 80, Kind.Sand, Rect.MinMaxRect(-130f, -120f, -60f, -48f)), ("Moss Dark", "MossDark", 0x44592C, 130, Kind.Moss, Rect.MinMaxRect(30f, -120f, 150f, -20f))
                     })
            {
                var patches = new Quads();
                var taken = new List<Vector3>();
                for (int i = 0; i < 3000 && taken.Count < count; i++)
                {
                    var at = new Vector2(Next(random, area.xMin, area.xMax), Next(random, area.yMin, area.yMax));
                    var radius = new Vector2(Next(random, 1.6f, 4.6f), Next(random, 1.3f, 3.4f));
                    float reach = radius.x * 1.3f;
                    if (!Even(at, reach, kind) || InGrove(at, reach) || taken.Exists(t => new Vector2(t.x - at.x, t.y - at.y).magnitude < t.z + reach + 0.8f))
                        continue;
                    taken.Add(new Vector3(at.x, at.y, reach));
                    patches.Blob(at, radius, 26, 0.3f, random);
                }
                Sheet(level, "Ground " + name, patches, PatchHeight, Mat("Harbor_" + material, Hex(color)));
            }
        }

        // Trodden ways by what they lead over, each kind a hair above the other; streets with a kerb of paving.
        static void BuildWays(Transform level, System.Random random)
        {
            var trodden = new SortedDictionary<int, Quads>();
            var edges = new Quads();
            var streets = new Quads();
            var anchor = new Quads();
            foreach (Road way in Layout.Ways)
            {
                if (way.Kind == RoadKind.Path)
                {
                    Kind on = Layout.GroundAt(way.Points[way.Points.Length / 2]);
                    int look = on == Kind.Moss ? 0 : on == Kind.Sand || on == Kind.WetSand ? 1 : 2;
                    if (!trodden.TryGetValue(look, out Quads path))
                        trodden[look] = path = new Quads();
                    path.Band(way.Points, way.Width, 0f, 0.16f, random);
                    continue;
                }
                edges.Band(way.Points, way.Width + 0.7f, 0f, 0f, random);
                (way.Id == "anchor_street" ? anchor : streets).Band(way.Points, way.Width, 0f, 0f, random);
            }
            foreach (var path in trodden)
            {
                var (name, color) = path.Key == 0 ? ("Path", 0x6A5440) : path.Key == 1 ? ("SandDark", 0xC4AA76) : ("Track", 0x857F74);
                Sheet(level, "Ground Way " + name, path.Value, WayHeight + path.Key * WayStep, Mat("Harbor_" + name, Hex(color)));
            }
            Sheet(level, "Ground Street Edge", edges, StreetEdgeHeight, Mat("Harbor_StreetEdge", Hex(0xB4B0A8)));
            Sheet(level, "Ground Streets", streets, StreetHeight, Mat("Harbor_Street", Hex(0x444A4E)));
            Sheet(level, "Ground Anchor Street", anchor, StreetHeight, Mat("Harbor_AnchorStreet", Hex(0x6E6478)));
        }

        // Paint that has mostly gone: a yellow line along the quay, hatching before the gangways and the landings, the middle of
        // the roads, the pitch of Boxtown.
        static void BuildMarks(Transform level, System.Random random)
        {
            var warn = new Quads();
            var paint = new Quads();
            bool Clear(Vector2 at) => !Layout.IsWet(at) && (Layout.GroundAt(at) == Kind.Quay || Layout.GroundAt(at) == Kind.Slab);
            foreach (Layout.Edge e in Layout.Edges)
            {
                if (e.Of != Surface.Land || Layout.IsBeach(e))
                    continue;
                Vector2 along = (e.To - e.From).normalized, inner = -e.Out;
                for (float d = 1.2f; d < e.Length - 3f; d += 3.4f)
                {
                    Vector2 a = e.From + along * (d + Next(random, 0f, 0.3f)) + inner * 1.2f, b = a + along * Next(random, 2.4f, 3f) + inner * 0.16f;
                    if (random.NextDouble() > 0.16 && Clear(a) && Clear(b))
                        warn.Add(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
                }
            }
            foreach (Layout.Prop way in Layout.Gangways)
                for (int i = 0; i < 6; i++)
                    warn.Add(way.X - 1.5f + i * 0.54f, way.Z - 5.2f, way.X - 1.2f + i * 0.54f, way.Z - 4.3f);
            foreach (HarborPlan.Landing landing in HarborPlan.Landings)
                if (landing.Id != "barge" && landing.Id != "beach")
                    for (int i = -2; i <= 2; i++)
                        paint.Add(landing.Land.x + i * 0.5f - 0.12f, landing.Land.z - 0.5f, landing.Land.x + i * 0.5f + 0.12f, landing.Land.z + 0.5f);
            foreach (Road way in Layout.Ways)
                if (way.Id == "harbor_road" || way.Id == "east_road")
                    for (int i = 1; i < way.Points.Length; i++)
                    {
                        Vector2 from = way.Points[i - 1], along = (way.Points[i] - from).normalized, side = new Vector2(-along.y, along.x) * 0.07f;
                        // the corners are rounded, no dash there
                        for (float d = 3f; d < (way.Points[i] - from).magnitude - 4f; d += 5f)
                            if (random.NextDouble() > 0.2)
                                paint.Strip(from + along * d, from + along * (d + 2.2f), side);
                    }
            Rect pitch = Layout.Pitch;
            foreach (float z in new[] { pitch.yMin + 0.4f, pitch.yMax - 0.4f })
                paint.Add(pitch.xMin + 0.4f, z - 0.06f, pitch.xMax - 0.4f, z + 0.06f);
            foreach (float x in new[] { pitch.xMin + 0.4f, pitch.center.x, pitch.xMax - 0.4f })
                paint.Add(x - 0.06f, pitch.yMin + 0.5f, x + 0.06f, pitch.yMax - 0.5f);
            Sheet(level, "Ground Warning", warn, WarningHeight, Mat("Harbor_Warning", Hex(0xC79A2C)));
            Sheet(level, "Ground Paint", paint, MarkHeight, Mat("Harbor_Paint", Hex(0xC9C6BB)));
        }

        // it is always a little wet here, never across an edge
        static void BuildPuddles(Transform level, System.Random random)
        {
            bool AtKerb(Vector2 at, float reach) => Layout.Ways.Any(w => w.Kind != RoadKind.Path && Enumerable.Range(1, w.Points.Length - 1).Any(k => Mathf.Abs(Layout.SegmentDistance(at, w.Points[k - 1], w.Points[k]) - w.HalfWidth) < reach + 0.5f));
            var puddles = new Quads();
            var wet = new List<Vector3>();
            for (int i = 0; i < 3600 && wet.Count < 96; i++)
            {
                Vector2 at = new Vector2(Next(random, -64f, 113f), Next(random, -92f, 92f)), radius = new Vector2(Next(random, 0.6f, 2f), Next(random, 0.45f, 1.2f));
                Kind kind = Layout.GroundAt(at);
                float reach = radius.x * 1.35f + 0.4f;
                if (kind == Kind.Sand || kind == Kind.Soil || !Even(at, reach, kind) || InGrove(at, reach) || Layout.Landmarks.Any(m => Layout.Grown(m.Area, reach).Contains(at)) || AtKerb(at, reach) ||
                    wet.Exists(t => new Vector2(t.x - at.x, t.y - at.y).magnitude < t.z + reach + 3f))
                    continue;
                wet.Add(new Vector3(at.x, at.y, reach));
                puddles.Blob(at, radius, 22, 0.28f, random);
            }
            Sheet(level, "Ground Puddles", puddles, PuddleHeight, Mat("Harbor_Puddle", Hex(0x7F9FB2)));
        }

        // What carries: thick boxes under the land, thin ones under the walks and huts over the lagoon. The ships bring their decks.
        static void BuildFloor(Transform level)
        {
            GameObject floor = Group(level, "Ground Floor").gameObject;
            Layout.Cells(Layout.HalfX, Layout.HalfZ, out float[] xs, out float[] zs);
            for (int k = 1; k < zs.Length; k++)
            {
                Surface At(int i) => Layout.SurfaceAt(new Vector2((xs[i] + xs[i + 1]) * 0.5f, (zs[k - 1] + zs[k]) * 0.5f));
                int from = 0;
                for (int i = 1; i < xs.Length; i++)
                {
                    if (i < xs.Length - 1 && At(i) == At(from))
                        continue;
                    Surface of = At(from);
                    float x1 = xs[from], x2 = xs[i];
                    from = i;
                    if (of != Surface.Land && of != Surface.Walk)
                        continue;
                    float top = of == Surface.Walk ? MapFloor.Top : 0f, deep = of == Surface.Walk ? 0.3f : 1f;
                    var box = floor.AddComponent<BoxCollider>();
                    box.center = new Vector3((x1 + x2) * 0.5f, top - deep * 0.5f, (zs[k - 1] + zs[k]) * 0.5f);
                    box.size = new Vector3(x2 - x1, deep, zs[k] - zs[k - 1]);
                }
            }
        }

        // all of a round patch lies on one kind of ground
        static bool Even(Vector2 at, float reach, Kind kind)
        {
            for (int k = 0; k < 12; k++)
            {
                Vector2 p = at + new Vector2(Mathf.Cos(k * Mathf.PI / 6f), Mathf.Sin(k * Mathf.PI / 6f)) * reach;
                if (Layout.IsWet(p) || Layout.GroundAt(p) != kind)
                    return false;
            }
            return !Layout.IsWet(at) && Layout.GroundAt(at) == kind;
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

            // from a to b, side to both sides
            public void Strip(Vector2 a, Vector2 b, Vector2 side)
            {
                int v = Vertices.Count;
                foreach (Vector2 p in new[] { a + side, b + side, b - side, a - side })
                    Vertices.Add(new Vector3(p.x, 0f, p.y));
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

        // ----- the water -----

        // One sheet below everything that is wet, darker where the boats go. Walls of stone at the quay, sand that slopes away at
        // the beach. Both run on far beyond the map.
        static void BuildWater(Transform level)
        {
            Layout.Cells(Layout.OutsideX, Layout.OutsideZ, out float[] xs, out float[] zs);
            var water = new Quads();
            for (int k = 1; k < zs.Length; k++)
                for (int i = 1; i < xs.Length; i++)
                    if (Layout.IsWet(new Vector2((xs[i - 1] + xs[i]) * 0.5f, (zs[k - 1] + zs[k]) * 0.5f)))
                        water.Add(xs[i - 1], zs[k - 1], xs[i], zs[k]);
            Sheet(level, "Ground Water", water, HarborPlan.WaterY, Mat("Harbor_Water", Hex(0x2E8C8A)));
            var random = new System.Random(77);
            var deep = new Quads();
            deep.Band(new[] { new Vector2(-Layout.OutsideX + 1f, -14f), new Vector2(-112f, -15f), new Vector2(-70f, -12f), new Vector2(-46f, -12.4f), new Vector2(-12f, -12.4f), new Vector2(4f, -6f), new Vector2(16f, -4f) }, 9f, 0f, 0.6f, random);
            Sheet(level, "Ground Water Deep", deep, HarborPlan.WaterY + 0.02f, Mat("Harbor_WaterDeep", Hex(0x1E5F60)));

            var stone = new Faces();
            var sand = new Faces();
            var flat = new Quads();
            foreach (Layout.Edge e in Layout.EdgesOf(Layout.OutsideX, Layout.OutsideZ))
            {
                if (e.Of != Surface.Land)
                    continue;
                Vector3 a = new Vector3(e.From.x, 0f, e.From.y), b = new Vector3(e.To.x, 0f, e.To.y), away = new Vector3(e.Out.x, 0f, e.Out.y);
                if (Layout.IsBeach(e))
                {
                    sand.Add(a, b, away * SandSlope + Vector3.down * QuayDeep, Vector3.up + away * 0.4f);
                    // where it reaches the water it runs out in shallow tongues, no ruled line
                    PondBuilder.Bank(e.From, e.To, e.Out, SandSlope * -HarborPlan.WaterY / QuayDeep, flat.Vertices, flat.Triangles);
                }
                else
                    // a little behind the wall of the kit
                    stone.Add(a - away * 0.04f, b - away * 0.04f, Vector3.down * QuayDeep, away);
            }
            stone.Lay(level, "Ground Quay Wall", Mat("Harbor_QuayWall", Hex(0x7E8482)));
            sand.Lay(level, "Ground Shore Slope", GroundMaterial(Kind.WetSand));
            Sheet(level, "Ground Shore Edge", flat, HarborPlan.WaterY + 0.012f, GroundMaterial(Kind.WetSand));

            // Nobody swims: a low edge along everything that ends at the water, to shoot over.
            Transform edge = Group(level, "Water Edge");
            const float Tall = 0.5f, Thick = 0.3f;
            foreach (Layout.Edge e in Layout.Edges)
            {
                Vector2 middle = e.Middle - e.Out * (Thick * 0.5f);
                bool alongX = Mathf.Abs(e.Out.y) > 0.5f;
                Block(edge, "Water Edge", new Vector3(middle.x, Tall * 0.5f, middle.y), alongX ? new Vector3(e.Length, Tall, Thick) : new Vector3(Thick, Tall, e.Length));
            }
        }

        // Upright or leaning sheets, seen from one side.
        sealed class Faces
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<int> triangles = new List<int>();

            // from a to b, and from there by down
            public void Add(Vector3 a, Vector3 b, Vector3 down, Vector3 seenFrom)
            {
                int v = vertices.Count;
                vertices.AddRange(new[] { a, b, b + down, a + down });
                bool right = Vector3.Dot(Vector3.Cross(b - a, down), seenFrom) > 0f;
                triangles.AddRange(right ? new[] { v, v + 1, v + 2, v, v + 2, v + 3 } : new[] { v, v + 2, v + 1, v, v + 3, v + 2 });
            }

            public void Lay(Transform level, string name, Material material)
            {
                if (vertices.Count == 0)
                    return;
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                StoreGround(mesh);
                DepotFold.Show(level, mesh, material, ShadowCastingMode.Off);
            }
        }

        // ----- the edge of the quay -----

        // Coping and wall of the kit along the land, steps where the boats land, a corner where the land juts out.
        static void PlaceQuay(Transform level)
        {
            Transform root = Group(level, "Quay");
            var chunks = new Chunks();
            foreach (Layout.Edge e in Layout.Edges)
            {
                if (e.Of != Surface.Land || Layout.IsBeach(e))
                    continue;
                Vector2 along = (e.To - e.From).normalized;
                bool first = Layout.Juts(e.From, -along, e.Out), last = Layout.Juts(e.To, along, e.Out);
                Vector2 from = e.From + (first ? along * QuayCorner : Vector2.zero), to = e.To - (last ? along * QuayCorner : Vector2.zero);
                float length = (to - from).magnitude;
                int count = Mathf.Max(1, Mathf.RoundToInt(length / 4f));
                float part = length / count;
                for (int i = 0; i < count; i++)
                {
                    Vector2 at = from + along * (part * (i + 0.5f));
                    bool steps = HarborPlan.Landings.Any(l => l.Id != "barge" && (Layout.Flat(l.Water) - at).magnitude < 3.6f && Mathf.Abs(Vector2.Dot(Layout.Flat(l.Water) - at, along)) <= part * 0.5f);
                    Lay(root, chunks, steps ? "Quay_Steps" : "Quay_Edge_4", at - e.Out * QuayFace, e.Yaw, new Vector3(part / 4f, 1f, 1f));
                    // a rail along the mole, but not where one lands, shoots or looks out
                    if (!steps && HarborPlan.Mole.Contains(at - e.Out * 0.5f) && HarborPlan.Landings.All(l => (Layout.Flat(l.Land) - at).magnitude > 6f) && HarborPlan.Harpoons.All(h => (Layout.Flat(h.at) - at).magnitude > 5f))
                        Lay(root, chunks, "Quay_Rail_4", at - e.Out * 0.3f, e.Yaw, new Vector3(part / 4f, 1f, 1f));
                    if (!steps && i % 5 == 2)
                        Lay(root, chunks, "Quay_Ladder", at - e.Out * QuayFace, e.Yaw, Vector3.one);
                }
                // once per corner: from the side that runs west to east
                if (Mathf.Abs(e.Out.y) < 0.5f)
                    continue;
                foreach (var (juts, end, side) in new[] { (first, e.From, -along), (last, e.To, along) })
                    if (juts)
                        Lay(root, chunks, "Quay_Corner", end - e.Out * QuayFace - side * QuayFace, side.x < 0f ? (e.Out.y < 0f ? 0f : 90f) : e.Out.y > 0f ? 180f : 270f, Vector3.one);
            }
            chunks.Lay(root, "Chunk Quay");
        }

        // One piece, stretched along its own axes, folded into its chunk. Without collision: boxes of the map carry and block.
        static void Lay(Transform root, Chunks chunks, string piece, Vector2 at, float yaw, Vector3 stretch, float height = 0f)
        {
            Transform holder = Group(root, piece);
            GameObject placed = Place(piece, Vector3.zero, 0f, holder);
            foreach (Collider c in placed.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);
            holder.localScale = stretch;
            holder.SetPositionAndRotation(new Vector3(at.x, height, at.y), Quaternion.Euler(0f, yaw, 0f));
            Glows(holder, root);
            Settle(placed, false);
            Fold(holder, chunks.At(new Vector3(at.x, 0f, at.y), Chunk, true));
            Object.DestroyImmediate(holder.gameObject);
        }

        // ----- the walks over the lagoon -----

        // Rows of planks along the longer side of the walk, stretched to fill it.
        static void Planks(Transform root, Chunks chunks, string piece, Rect area)
        {
            Vector3 size = HarborKit.Info(piece).Size;
            bool alongX = area.width >= area.height;
            float length = alongX ? area.width : area.height, wide = alongX ? area.height : area.width;
            int count = Mathf.Max(1, Mathf.RoundToInt(length / 4f)), rows = Mathf.Max(1, Mathf.RoundToInt(wide / size.z));
            float part = length / count, row = wide / rows;
            for (int i = 0; i < count; i++)
                for (int r = 0; r < rows; r++)
                {
                    float u = part * (i + 0.5f), v = row * (r + 0.5f);
                    Lay(root, chunks, piece, alongX ? new Vector2(area.xMin + u, area.yMin + v) : new Vector2(area.xMin + v, area.yMin + u), alongX ? 0f : 90f, new Vector3(part / 4f, 1f, row / size.z));
                }
        }

        static void PlaceBoardwalks(Transform level)
        {
            Transform root = Group(level, "Boardwalks");
            var chunks = new Chunks();
            foreach (Layout.Boardwalk walk in Layout.Boardwalks)
                Planks(root, chunks, "Dock_Plank_4", walk.Area);
            int number = 0;
            foreach (Layout.Edge e in Layout.Edges)
            {
                // the huts have walls of their own
                if (e.Of != Surface.Walk || e.Length < 2.4f || !Layout.Boardwalks.Any(w => w.Area.Contains(e.Middle - e.Out * 0.2f)))
                    continue;
                Vector2 along = (e.To - e.From).normalized;
                int count = Mathf.Max(1, Mathf.RoundToInt(e.Length / 4f));
                float part = e.Length / count;
                for (int i = 0; i < count; i++)
                {
                    Vector2 at = e.From + along * (part * (i + 0.5f)) - e.Out * 0.12f;
                    // here and there somebody took the rail away to get at his boat
                    bool gone = ++number % 6 == 4;
                    Lay(root, chunks, gone ? "Dock_Post" : "Dock_Rail_4", at, e.Yaw, gone ? Vector3.one : new Vector3(part / 4f, 1f, 1f));
                }
            }
            chunks.Lay(root, "Chunk Boardwalks");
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

        // ----- what stays free -----

        // Nothing that breaks is put onto the ways and the ring around the basin, onto landings, exits and starts, below nets,
        // before guns and doors, where the liner lands, or into the grove of the boss (DestructibleScatter).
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
            void Course(Vector2[] way, float radius)
            {
                for (int i = 1; i < way.Length; i++)
                    for (float d = 0f; d < (way[i] - way[i - 1]).magnitude; d += 3f)
                    {
                        Vector2 p = Vector2.MoveTowards(way[i - 1], way[i], d);
                        Keep(Layout.At(p.x, p.y), radius);
                    }
            }

            Course(Layout.QuayRing, Layout.RingWidth * 0.5f + 0.5f);
            foreach (Road way in Layout.Ways)
                Course(way.Points, way.HalfWidth + 0.4f);
            // the walks are narrow
            foreach (Layout.Boardwalk walk in Layout.Boardwalks)
            {
                Rect a = walk.Area;
                if (Mathf.Min(a.width, a.height) < 5f)
                    Course(a.width > a.height ? new[] { new Vector2(a.xMin, a.center.y), new Vector2(a.xMax, a.center.y) } : new[] { new Vector2(a.center.x, a.yMin), new Vector2(a.center.x, a.yMax) }, 2f);
            }
            foreach (HarborPlan.Landing landing in HarborPlan.Landings)
                Keep(landing.Land, 3.5f);
            foreach (Vector3 net in HarborPlan.FishNets)
                Keep(net, 3.4f);
            foreach (var (at, _) in HarborPlan.Harpoons.Concat(HarborPlan.WaterCannons))
                Keep(at, 2.4f);
            foreach (Layout.Prop way in Layout.Gangways)
                Keep(Layout.At(way.X, way.Z - 5f), 2.6f);
            foreach (Layout.Prop stair in Layout.BoxStairs)
                Keep(Layout.At(stair.X - 4f, stair.Z), 2.6f);
            Keep(Layout.LinerGangway, 3.4f);
            Keep(HarborPlan.LampSwitch, 2f);
            Keep(Layout.SafeSpot.at, 2.4f);
            Keep(Layout.VaultSpot.Inside(0f, 1f), 2.4f);
            Keep(HarborPlan.GertrudeAt, 6f);
            foreach (Vector3 at in Layout.BloomSpots)
                Keep(at, 2.6f);
            foreach (ValeriaLayout.Exit e in Layout.Exits)
                Keep(e.Position, 3f);
            foreach (Vector2 start in Layout.PlayerStarts)
                Keep(Layout.At(start.x, start.y), 2.5f);
            foreach (Layout.Door d in Layout.Doors)
                Keep(Layout.At(d.Step.x, d.Step.y), 1.8f);
            Keep(HarborPlan.BossHome, HarborPlan.ArenaRadius + 1f);
        }
    }
}
