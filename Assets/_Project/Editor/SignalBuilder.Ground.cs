using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Layout = Dustline.Raid.SignalLayout;

namespace Dustline.EditorTools
{
    // The ground of Signal Mountain: the levels and slopes one walks on, the stains, yards, lines and ways on them, the lake, the
    // faces with their rock, and what lies around the map.
    public static partial class SignalBuilder
    {
        // Above the ground of their level, all below the floors of the houses (0.02).
        const float PatchHeight = 0.0025f, WayEdge = 0.0085f, PathHeight = 0.0105f, RoadHeight = 0.0125f, YardEdge = 0.0145f, YardHeight = 0.0165f, LineHeight = 0.0185f;

        static void BuildGround(Transform level)
        {
            for (int i = 0; i < SignalPlan.Levels; i++)
            {
                SignalGround.Surface flat = SignalGround.Level(i);
                GameObject sheet = Sheet(level, "Ground Level " + i, flat.Vertices, flat.Triangles, 0f, GroundOf(i));
                sheet.AddComponent<MeshCollider>().sharedMesh = sheet.GetComponent<MeshFilter>().sharedMesh;
                // once more a little lower: closes the hairlines where three pieces meet
                Sheet(level, "Ground Below " + i, flat.Vertices, flat.Triangles, -0.03f, GroundOf(i));
            }
            SignalGround.Surface slopes = SignalGround.Slopes();
            GameObject walked = Sheet(level, "Slopes", slopes.Vertices, slopes.Triangles, 0f, Mat("Signal_Slope", new Color(0.65f, 0.61f, 0.5f)));
            walked.AddComponent<MeshCollider>().sharedMesh = walked.GetComponent<MeshFilter>().sharedMesh;
            SignalGround.Surface outside = SignalGround.Outside();
            Sheet(level, "Ground Outside", outside.Vertices, outside.Triangles, -0.01f, GroundOf(3));
            BuildLake(level);

            var random = new System.Random(SignalDressing.Seed + 7);
            // dry and dark grass: a rim between the colours, and its own tint for the green foot and the pale heights
            var bare = new Shapes();
            var grass = new Dictionary<string, Shapes>();
            foreach (SignalDressing.Patch p in SignalDressing.Patches())
            {
                var at = new Vector2(p.Center.x, p.Center.z);
                if (p.Kind == SignalDressing.Bare)
                {
                    bare.Blob(at, p.Radius, 20, 0.2f, random);
                    continue;
                }
                string name = (p.Kind == SignalDressing.Dry ? "Dry" : "Dark") + (SignalPlan.LevelAt(at.x, at.y) >= 2 ? "High" : "");
                int shape = random.Next();
                foreach (bool rim in new[] { true, false })
                {
                    string layer = rim ? name + "Rim" : name;
                    if (!grass.TryGetValue(layer, out Shapes shapes))
                        grass[layer] = shapes = new Shapes();
                    // the same outline twice
                    shapes.Blob(at, p.Radius * (rim ? 1f : 0.7f), 24, 0.16f, new System.Random(shape));
                }
            }
            bare.Lay(level, "Ground Bare", PatchHeight, Mat("Signal_Bare", new Color(0.6f, 0.6f, 0.56f)));
            foreach (var pair in grass)
                pair.Value.Lay(level, "Ground " + pair.Key, PatchHeight + (pair.Key.EndsWith("Rim") ? 0.001f : 0.003f) + (pair.Key.StartsWith("Dry") ? 0.001f : 0f),
                    Mat("Signal_" + pair.Key, new Color(0.6f, 0.63f, 0.44f)));

            var edge = new Shapes();
            var path = new Shapes();
            var road = new Shapes();
            foreach (SuburbsLayout.Road r in Layout.Roads)
            {
                float width = r.HalfWidth * 2f;
                edge.Way(r, width + 1.1f);
                (r.Kind == RoadKind.Street ? road : path).Way(r, width);
            }
            foreach (Layout.Landing l in Layout.Landings)
            {
                edge.Piece(l.Corners(0.55f));
                (l.Street ? road : path).Piece(l.Corners(0f));
            }
            edge.Lay(level, "Ground Way Edge", WayEdge, Mat("Signal_Edge", new Color(0.61f, 0.59f, 0.45f)));
            path.Lay(level, "Ground Paths", PathHeight, Mat("Signal_Path", new Color(0.7f, 0.65f, 0.52f)));
            road.Lay(level, "Ground Road", RoadHeight, Mat("Signal_Road", new Color(0.65f, 0.61f, 0.53f)));

            var kerb = new Shapes();
            var paved = new Shapes();
            var worn = new Shapes();
            var white = new Shapes();
            var red = new Shapes();
            foreach (Layout.Yard y in Layout.Yards)
            {
                if (y.Paved)
                {
                    kerb.Blob(y.Center, y.Radius, 56, 0f, random);
                    paved.Blob(y.Center, y.Radius - Vector2.one * 0.5f, 56, 0f, random);
                }
                else
                    worn.Blob(y.Center, y.Radius, 44, 0.06f, random);
                for (int i = 0; i < y.Rings; i++)
                    (i == 1 ? red : white).Ring(y.Center, y.Radius * new[] { 0.42f, 0.68f, 0.9f }[i], 0.3f);
            }
            worn.Lay(level, "Ground Worn", YardEdge, Mat("Signal_Path", new Color(0.7f, 0.65f, 0.52f)));
            kerb.Lay(level, "Ground Kerb", YardEdge, Mat("Signal_Kerb", new Color(0.55f, 0.56f, 0.55f)));
            paved.Lay(level, "Ground Paved", YardHeight, Mat("Signal_Paved", new Color(0.7f, 0.7f, 0.67f)));
            white.Lay(level, "Ground Lines", LineHeight, Mat("Signal_Line", new Color(0.91f, 0.89f, 0.83f)));
            red.Lay(level, "Ground Lines Red", LineHeight, Mat("Signal_LineRed", new Color(0.76f, 0.34f, 0.29f)));
        }

        static Material GroundOf(int level) => Mat("Signal_Ground_" + level, new[]
        {
            new Color(0.56f, 0.61f, 0.4f), new Color(0.6f, 0.65f, 0.43f), new Color(0.64f, 0.66f, 0.49f), new Color(0.67f, 0.67f, 0.55f), new Color(0.71f, 0.69f, 0.63f)
        }[level]);

        // a mesh of the ground, without collision, its normals from its shape
        static GameObject Sheet(Transform parent, string name, IReadOnlyList<Vector3> vertices, IReadOnlyList<int> triangles, float height, Material material)
        {
            var mesh = new Mesh { name = name, indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = vertices.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            StoreGround(mesh);
            GameObject go = DepotFold.Show(parent, mesh, material, ShadowCastingMode.Off);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            return go;
        }

        // ----- the lake -----

        // The bed in rings from the middle to the shore and on to the box the level leaves open. One wades along the shore; a ring of
        // boxes keeps everybody out of the deep.
        static void BuildLake(Transform level)
        {
            const float Deep = 0.72f, Sand = 1.13f;
            Vector2 middle = Layout.LakeCenter;
            Rect box = Layout.LakeBox;
            float ground = SignalPlan.GroundAt(middle.x, middle.y);
            List<float> angles = Enumerable.Range(0, 60).Select(i => i * Mathf.PI / 30f).ToList();
            foreach (Vector2 corner in new[] { box.min, box.max, new Vector2(box.xMin, box.yMax), new Vector2(box.xMax, box.yMin) })
                angles.Add(Mathf.Repeat(Mathf.Atan2(corner.y - middle.y, corner.x - middle.x), Mathf.PI * 2f));
            angles.Sort();

            Vector3 On(float angle, float share)
            {
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float reach = share / new Vector2(way.x / Layout.LakeRadius.x, way.y / Layout.LakeRadius.y).magnitude;
                Vector2 p = middle + way * reach;
                return new Vector3(p.x, ground - Layout.LakeDepth * (1f - share * share), p.y);
            }

            Vector3 OnBox(float angle)
            {
                float x = Mathf.Cos(angle), z = Mathf.Sin(angle);
                float toX = Mathf.Abs(x) < 1e-4f ? float.MaxValue : ((x > 0f ? box.xMax : box.xMin) - middle.x) / x;
                float toZ = Mathf.Abs(z) < 1e-4f ? float.MaxValue : ((z > 0f ? box.yMax : box.yMin) - middle.y) / z;
                float reach = Mathf.Min(toX, toZ);
                return new Vector3(middle.x + x * reach, ground, middle.y + z * reach);
            }

            GameObject Rings(string name, List<Vector3[]> rows, Material material)
            {
                int n = angles.Count;
                var triangles = new List<int>();
                for (int row = 1; row < rows.Count; row++)
                    for (int i = 0; i < n; i++)
                    {
                        int a = (row - 1) * n + i, b = (row - 1) * n + (i + 1) % n, c = row * n + i, d = row * n + (i + 1) % n;
                        triangles.AddRange(new[] { a, b, c, b, d, c });
                    }
                GameObject go = Sheet(level, name, rows.SelectMany(r => r).ToArray(), triangles, 0f, material);
                go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                return go;
            }

            // nobody gets into the deep, so its bed is no part of the NavMesh
            SuburbsGeometry.NotWalkable(Rings("Ground Lake Deep", new[] { 0.01f, 0.3f, 0.55f, Deep }.Select(s => angles.Select(a => On(a, s)).ToArray()).ToList(), Mat("Signal_Shore", new Color(0.73f, 0.69f, 0.56f))));
            Rings("Ground Lake Bed", new[] { Deep, 0.85f, 1f }.Select(s => angles.Select(a => On(a, s)).ToArray()).ToList(), Mat("Signal_Shore", new Color(0.73f, 0.69f, 0.56f)));
            // a strip of sand, then the ground of the level
            Vector3[] Flat(float share) => angles.Select(a => { Vector3 p = On(a, share); return new Vector3(p.x, ground, p.z); }).ToArray();
            Rings("Ground Lake Shore", new List<Vector3[]> { Flat(1f), Flat(Sand) }, Mat("Signal_Shore", new Color(0.73f, 0.69f, 0.56f)));
            Rings("Ground Lake Bank", new List<Vector3[]> { Flat(Sand), angles.Select(OnBox).ToArray() }, GroundOf(SignalPlan.LevelAt(middle.x, middle.y)));

            RoadMesh.Disc(Vector2.zero, 1f, 60, out Vector3[] v, out int[] t);
            // where the water meets its bed
            float wide = Mathf.Sqrt(1f + Layout.WaterLevel / Layout.LakeDepth);
            for (int i = 0; i < v.Length; i++)
                v[i] = new Vector3(v[i].x * Layout.LakeRadius.x * wide, 0f, v[i].z * Layout.LakeRadius.y * wide);
            GameObject water = Sheet(level, "Ground Water", v, t, 0f, Mat("Signal_Water", new Color(0.25f, 0.51f, 0.6f)));
            water.transform.localPosition = new Vector3(middle.x, ground + Layout.WaterLevel, middle.y);
            GameObjectUtility.SetStaticEditorFlags(water, 0);

            Transform ring = Group(level, "Lake Deep");
            const int Parts = 36;
            for (int i = 0; i < Parts; i++)
            {
                Vector3 a = On(i * Mathf.PI * 2f / Parts, Deep), b = On((i + 1) * Mathf.PI * 2f / Parts, Deep);
                var way = new Vector3(b.x - a.x, 0f, b.z - a.z);
                Block(ring, "Edge", new Vector3((a.x + b.x) * 0.5f, ground - 0.4f, (a.z + b.z) * 0.5f), new Vector3(0.4f, 1.8f, way.magnitude + 0.2f), Quaternion.LookRotation(way).eulerAngles.y);
            }
        }

        // ----- what blocks -----

        // a box that is only there to block, or to be walked on
        static void Block(Transform parent, string name, Vector3 center, Vector3 size, float yaw, bool walked = false)
        {
            Transform box = Group(parent, name);
            box.SetPositionAndRotation(center, Quaternion.Euler(0f, yaw, 0f));
            box.gameObject.AddComponent<BoxCollider>().size = size;
            if (!walked)
                SuburbsGeometry.NotWalkable(box.gameObject);
        }

        static void BuildBoundary(Transform level)
        {
            const float Tall = 32f, h = SignalPlan.Half, Span = h * 2f + 2f;
            foreach (var (name, x, z, sx, sz) in new[] { ("N", 0f, h + 0.5f, Span, 1f), ("S", 0f, -h - 0.5f, Span, 1f), ("E", h + 0.5f, 0f, 1f, Span), ("W", -h - 0.5f, 0f, 1f, Span) })
                Block(level, "Boundary_" + name, new Vector3(x, Tall * 0.5f - 2f, z), new Vector3(sx, Tall, sz), 0f);
        }

        // The rock of all faces, the ramps, the peaks and the clouds in chunks; one box per stretch to block. The OcclusionFader
        // leaves chunks alone: the ground only rises away from the camera, so no face hides anybody.
        static void BuildWalls(Transform level)
        {
            Transform root = Group(level, "Signal Walls");
            SignalGround.Surface faces = SignalGround.Faces();
            Sheet(root, "Faces", faces.Vertices, faces.Triangles, 0f, Mat("Signal_Rock", new Color(0.29f, 0.33f, 0.39f)));

            var chunks = new Chunks();
            void Lay(string piece, Vector3 at, float yaw, Vector3 scale, bool shadows, string kind)
            {
                // the scale runs along the face, whatever way the model was imported
                Transform holder = Group(root, piece);
                GameObject placed = Place(piece, Vector3.zero, 0f, holder);
                if (placed != null)
                {
                    holder.localScale = scale;
                    holder.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                    if (kind != null)
                        ClipScan.Note(kind, placed);
                    Fold(holder, chunks.At(at, WallChunk, shadows));
                }
                Object.DestroyImmediate(holder.gameObject);
            }

            foreach (SignalGround.Placed p in SignalGround.Cliffs())
                Lay(p.Piece, p.Position, p.Yaw, p.Scale, true, "wall");
            foreach (SignalGround.Placed p in SignalGround.Around())
                Lay(p.Piece, p.Position, p.Yaw, p.Scale, p.Piece.StartsWith("Cliff"), null);
            foreach (SignalPlan.Ramp r in SignalPlan.Ramps)
            {
                bool stairs = r.Width <= 6f;
                Lay(stairs ? "Stairs" : "Ramp", r.At(0f), r.AlongX ? 90f : 0f, new Vector3(r.Width / (stairs ? 6f : 8f), 1f, 1f), true, "ramp");
            }
            chunks.Lay(root, "Chunk Wall");

            foreach (SignalGround.Solid s in SignalGround.Solids())
                Block(root, "Block " + s.Name, s.Center, s.Size, s.Yaw, s.Name == SignalGround.BridgeDeck);
        }

        // ----- flat shapes -----

        // Laid as one mesh, facing up, draped over the levels.
        sealed class Shapes
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<int> triangles = new List<int>();

            void Add(Vector3[] v, int[] t)
            {
                int from = vertices.Count;
                vertices.AddRange(v);
                foreach (int i in t)
                    triangles.Add(from + i);
            }

            // a convex piece, clockwise seen from above
            public void Piece(Vector2[] corners) => Add(corners.Select(c => new Vector3(c.x, 0f, c.y)).ToArray(), Enumerable.Range(2, corners.Length - 2).SelectMany(i => new[] { 0, i - 1, i }).ToArray());

            // an ellipse with an uneven edge; rough 0.1: up to a tenth in and out
            public void Blob(Vector2 at, Vector2 radius, int corners, float rough, System.Random random)
            {
                RoadMesh.Disc(Vector2.zero, 1f, corners, out Vector3[] v, out int[] t);
                float two = (float)random.NextDouble() * 6.283f, three = (float)random.NextDouble() * 6.283f;
                for (int i = 0; i < v.Length; i++)
                {
                    float a = Mathf.Atan2(v[i].z, v[i].x);
                    float far = i == 0 ? 0f : 1f + (0.6f * Mathf.Sin(2f * a + two) + 0.4f * Mathf.Sin(3f * a + three)) * rough;
                    v[i] = new Vector3(at.x + v[i].x * radius.x * far, 0f, at.y + v[i].z * radius.y * far);
                }
                Add(v, t);
            }

            public void Ring(Vector2 at, Vector2 radius, float width)
            {
                RoadMesh.Ring(Vector2.zero, 1f, 2f, 64, out Vector3[] v, out int[] t);
                for (int i = 0; i < v.Length; i++)
                {
                    float share = v[i].magnitude;
                    Vector3 way = v[i] / share;
                    float more = (share - 1f) * width;
                    v[i] = new Vector3(at.x + way.x * (radius.x + more), 0f, at.y + way.z * (radius.y + more));
                }
                Add(v, t);
            }

            // along a road, its edge a little uneven
            public void Way(SuburbsLayout.Road road, float width)
            {
                var points = new List<Vector2>();
                for (float d = 0f; d < road.Length - 0.4f; d += 1f)
                {
                    road.Sample(d, out Vector2 at, out _);
                    points.Add(at);
                }
                road.Sample(road.Length, out Vector2 last, out _);
                points.Add(last);
                RoadMesh.Strip(points.ToArray(), width, !AtRamp(points[0]), !AtRamp(last), out Vector3[] v, out int[] t);
                for (int i = 0; i < points.Count; i++)
                {
                    var middle = new Vector3(points[i].x, 0f, points[i].y);
                    for (int k = i * 2; k < i * 2 + 2; k++)
                        v[k] += (v[k] - middle).normalized * ((SignalDressing.Noise(new Vector2(v[k].x, v[k].z), 1.7f) - 0.5f) * 0.4f);
                }
                Add(v, t);
            }

            public void Lay(Transform level, string name, float height, Material material)
            {
                if (vertices.Count > 0)
                    Sheet(level, name, vertices.Select(v => new Vector3(v.x, HeightOf(v), v.z)).ToArray(), triangles, height, material);
            }

            // the shelf of the pass road beyond the map lies as high as its foot
            static float HeightOf(Vector3 v) => Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.z)) > SignalPlan.Half ? 0f : SignalPlan.LevelAt(v.x, v.z) * World.Storeys.Height;
        }

        // the models of the ramps bring their own way
        static bool AtRamp(Vector2 at) => SignalPlan.Ramps.Any(r =>
            (new Vector2(r.At(0f).x, r.At(0f).z) - at).sqrMagnitude < 9f || (new Vector2(r.At(SignalPlan.Ramp.Length).x, r.At(SignalPlan.Ramp.Length).z) - at).sqrMagnitude < 9f);
    }
}
