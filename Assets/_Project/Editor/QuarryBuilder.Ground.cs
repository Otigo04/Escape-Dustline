using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Layout = Dustline.Raid.QuarryLayout;
using Road = Dustline.Raid.SuburbsLayout.Road;

namespace Dustline.EditorTools
{
    // The ground of Kestrel Quarry: three levels of pale stone with dust, dry grass and worn yards, the bowl of the lake, the
    // ways with their ruts, the faces between the levels, the ramps, the heaps, and the plain and plateaus around the map.
    // What is seen and what is walked on are apart: boxes carry the player, open below the ramps.
    public static partial class QuarryBuilder
    {
        // The layers of the ground, above the ground of their level. The floors of the buildings lie at MapFloor.Top (0.02), so
        // everything stays below.
        const float DustHeight = 0.0025f, DryHeight = 0.0045f, YardHeight = 0.0065f, GravelHeight = 0.0085f;
        const float EdgeHeight = 0.0105f, PathHeight = 0.0125f, RoadHeight = 0.0145f, RutHeight = 0.0165f;
        const float High = World.Storeys.Height, WallChunk = 32f;
        const string WaterSheet = "Ground Water", DeepSheet = "Ground Water Deep";

        // around the lake, with a ground of its own
        static readonly Rect LakeBox = Rect.MinMaxRect(-72f, -46f, -20f, -10f);

        static Material Stone(int level) => level == 0 ? Mat("Quarry_Stone", new Color(0.75f, 0.68f, 0.53f)) : level == 1 ? Mat("Quarry_Terrace", new Color(0.8f, 0.73f, 0.58f)) : Mat("Quarry_Rim", new Color(0.8f, 0.74f, 0.56f));
        static Material Worn() => Mat("Quarry_Edge", new Color(0.69f, 0.62f, 0.48f));
        static Material Gravel() => Mat("Quarry_Gravel", new Color(0.7f, 0.62f, 0.49f));

        static void BuildGround(Transform level)
        {
            BuildLevels(level);
            BuildLake(level);
            BuildOutside(level);

            var random = new System.Random(QuarryDressing.Seed + 1);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            // a patch keeps to one level, off the ramps and out of the water
            bool Even(Vector2 at, Vector2 radius)
            {
                float ground = QuarryPlan.GroundAt(at.x, at.y);
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI / 8f;
                    Vector2 p = at + new Vector2(Mathf.Cos(a) * radius.x, Mathf.Sin(a) * radius.y) * 1.35f;
                    if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) > Layout.Half || QuarryPlan.GroundAt(p.x, p.y) != ground || QuarryPlan.LakeShare(p.x, p.y) < 1.02f)
                        return false;
                }
                return true;
            }

            // whole patches only: one cut by a way or a yard leaves a splinter with hard corners
            bool Open(Vector2 at, Vector2 radius)
            {
                for (int i = 0; i <= 32; i++)
                {
                    float a = i * Mathf.PI / 8f, share = i == 32 ? 0f : i < 16 ? 1.35f : 0.7f;
                    Vector2 p = at + new Vector2(Mathf.Cos(a) * radius.x, Mathf.Sin(a) * radius.y) * share;
                    foreach (Layout.Yard y in Layout.Yards)
                        if (((p - y.Center) / y.Radius).sqrMagnitude < 1f)
                            return false;
                    foreach (Road r in Layout.Roads)
                        for (int k = 0; k + 1 < r.Points.Length; k++)
                        {
                            Vector2 way = r.Points[k + 1] - r.Points[k];
                            Vector2 near = r.Points[k] + way * Mathf.Clamp01(Vector2.Dot(p - r.Points[k], way) / Mathf.Max(way.sqrMagnitude, 0.01f));
                            if (Vector2.Distance(p, near) < r.HalfWidth + 0.8f)
                                return false;
                        }
                }
                return true;
            }

            // pale dust the wind has left
            var dust = new Shapes();
            for (int i = 0; i < 420; i++)
            {
                Vector2 at = new Vector2(Next(-86f, 86f), Next(-86f, 86f)), radius = new Vector2(Next(2f, 5.5f), Next(1.6f, 3.6f));
                if (Even(at, radius) && Open(at, radius))
                    dust.Blob(at, radius, 26, 0.3f, random);
            }
            dust.Lay(level, "Ground Dust", DustHeight, Mat("Quarry_Dust", new Color(0.83f, 0.76f, 0.61f)));

            // dry grass, where the dressing plants its tufts (QuarryDressing.Dry)
            var dry = new Shapes();
            for (float x = -86f; x <= 86f; x += 2.6f)
                for (float z = -86f; z <= 86f; z += 2.6f)
                {
                    Vector2 at = new Vector2(x + Next(-0.8f, 0.8f), z + Next(-0.8f, 0.8f)), radius = new Vector2(Next(1.7f, 2.5f), Next(1.5f, 2.2f));
                    if (QuarryDressing.Dry(at) && Even(at, radius))
                        dry.Blob(at, radius, 16, 0.25f, random);
                }
            dry.Lay(level, "Ground Dry Grass", DryHeight, Mat("Quarry_Dry", new Color(0.66f, 0.6f, 0.28f)));

            var yards = new Shapes();
            foreach (Layout.Yard y in Layout.Yards)
                yards.Blob(y.Center, y.Radius * 0.95f, 44, 0.05f, random);
            yards.Lay(level, "Ground Yards", YardHeight, Worn());

            // grit around the heaps and along the foot of the faces
            var gravel = new Shapes();
            foreach (Layout.Heap h in Layout.Heaps)
                gravel.Blob(Layout.Flat(h.Position), Vector2.one * (h.Radius + 0.9f), 28, 0.12f, random);
            foreach (QuarryWalls.Solid wall in QuarryWalls.Solids().Where(w => w.Name == "cliff"))
            {
                bool alongX = wall.Size.x > wall.Size.z;
                float length = Mathf.Max(wall.Size.x, wall.Size.z);
                foreach (float side in new[] { -1f, 1f })
                    for (float d = 1.2f; d < length - 1f; d += Next(1.2f, 2.4f))
                    {
                        Vector2 foot = new Vector2(wall.Center.x, wall.Center.z) + (alongX ? new Vector2(d - length * 0.5f, side * 1.75f) : new Vector2(side * 1.75f, d - length * 0.5f));
                        float along = Next(0.9f, 1.7f);
                        Vector2 radius = alongX ? new Vector2(along, 0.62f) : new Vector2(0.62f, along);
                        if (QuarryPlan.GroundAt(foot.x, foot.y) < wall.Center.y - wall.Size.y * 0.5f + 0.1f && Even(foot, radius * 0.75f))
                            gravel.Blob(foot, radius, 14, 0.2f, random);
                    }
            }
            gravel.Lay(level, "Ground Gravel", GravelHeight, Gravel());

            // the ways: a soft edge, the worn middle, for trucks the ruts of their wheels
            var edge = new Shapes();
            var path = new Shapes();
            var road = new Shapes();
            var ruts = new Shapes();
            foreach (Road r in Layout.Roads)
            {
                float width = r.HalfWidth * 2f;
                bool street = r.Kind == RoadKind.Street;
                edge.Way(r, width + (street ? 1.3f : 0.9f), 0f, 0.3f, 0f);
                (street ? road : path).Way(r, width, 0f, 0.3f, 0.3f);
                if (street)
                    foreach (float side in width > 5.5f ? new[] { -1.9f, 1.9f } : new[] { -1.4f, 1.4f })
                        ruts.Way(r, 0.85f, side, 0.1f, 2f);
            }
            edge.Lay(level, "Ground Way Edge", EdgeHeight, Worn());
            path.Lay(level, "Ground Paths", PathHeight, Mat("Quarry_Path", new Color(0.67f, 0.6f, 0.46f)));
            road.Lay(level, "Ground Road", RoadHeight, Mat("Quarry_Road", new Color(0.62f, 0.55f, 0.42f)));
            ruts.Lay(level, "Ground Ruts", RutHeight, Mat("Quarry_Rut", new Color(0.54f, 0.47f, 0.35f)));
        }

        // ----- the levels -----

        // where a border, a ramp or the lake cuts the map, along one axis
        static float[] Cuts(bool alongX)
        {
            float edge = Layout.Half + 0.6f;
            var cuts = new List<float> { -edge, edge };
            if (alongX)
                cuts.AddRange(new[] { QuarryPlan.TerraceEast, QuarryPlan.RimEast, QuarryPlan.Vein.xMin, QuarryPlan.Vein.xMax, LakeBox.xMin, LakeBox.xMax });
            else
                cuts.AddRange(new[] { QuarryPlan.TerraceNorth, QuarryPlan.RimNorth, QuarryPlan.SouthEnd, QuarryPlan.Vein.yMin, QuarryPlan.Vein.yMax, LakeBox.yMin, LakeBox.yMax });
            foreach (QuarryPlan.Ramp r in QuarryPlan.Ramps)
            {
                Rect hole = Below(r);
                cuts.Add(alongX ? hole.xMin : hole.yMin);
                cuts.Add(alongX ? hole.xMax : hole.yMax);
            }
            return cuts.Select(c => Mathf.Round(c * 100f) / 100f).Distinct().OrderBy(c => c).ToArray();
        }

        // Below a ramp nobody walks. It starts a few steps behind its foot, so there is no gap to fall through.
        static Rect Below(QuarryPlan.Ramp r)
        {
            const float Foot = 1.5f;
            return Mathf.Abs(r.To.x - r.From.x) > 1f
                ? Rect.MinMaxRect(r.From.x + Foot, r.From.z - r.Width * 0.5f, r.To.x, r.From.z + r.Width * 0.5f)
                : Rect.MinMaxRect(r.From.x - r.Width * 0.5f, r.From.z + Foot, r.From.x + r.Width * 0.5f, r.To.z);
        }

        // The upper ground ends exactly where the top of the rock begins (z +0.8 of the cliff models), so nothing overlaps.
        static void BuildLevels(Transform level)
        {
            float[] xs = Cuts(true), zs = Cuts(false);
            var sheets = new[] { new Quads(), new Quads(), new Quads() };
            GameObject floor = Group(level, "Ground Floor").gameObject;
            for (int k = 1; k < zs.Length; k++)
            {
                // neighbours of one height become one box
                float from = 0f, to = 0f;
                int at = -1;
                void Close()
                {
                    if (at < 0)
                        return;
                    var box = floor.AddComponent<BoxCollider>();
                    box.center = new Vector3((from + to) * 0.5f, at * High - 0.5f, (zs[k - 1] + zs[k]) * 0.5f);
                    box.size = new Vector3(to - from, 1f, zs[k] - zs[k - 1]);
                    at = -1;
                }

                for (int i = 1; i < xs.Length; i++)
                {
                    var middle = new Vector2((xs[i - 1] + xs[i]) * 0.5f, (zs[k - 1] + zs[k]) * 0.5f);
                    int height = QuarryPlan.LevelAt(middle.x, middle.y);
                    bool lake = LakeBox.Contains(middle), open = lake || QuarryPlan.Ramps.Any(r => Below(r).Contains(middle));
                    if (!lake)
                        sheets[height].Add(xs[i - 1], zs[k - 1], xs[i], zs[k], 0f);
                    if (open || height != at)
                        Close();
                    if (open)
                        continue;
                    if (at < 0)
                        from = xs[i - 1];
                    at = height;
                    to = xs[i];
                }
                Close();
            }
            for (int i = 0; i < 3; i++)
                Sheet(level, new[] { "Ground Pit", "Ground Terrace", "Ground Rim" }[i], sheets[i].Vertices.ToArray(), sheets[i].Triangles.ToArray(), i * High, Stone(i));
        }

        sealed class Quads
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<int> Triangles = new List<int>();

            public void Add(float x1, float z1, float x2, float z2, float y)
            {
                int v = Vertices.Count;
                Vertices.AddRange(new[] { new Vector3(x1, y, z1), new Vector3(x1, y, z2), new Vector3(x2, y, z2), new Vector3(x2, y, z1) });
                Triangles.AddRange(new[] { v, v + 1, v + 2, v, v + 2, v + 3 });
            }
        }

        // a mesh of the ground, without collision, its normals from its shape
        static GameObject Sheet(Transform parent, string name, Vector3[] vertices, int[] triangles, float height, Material material)
        {
            var mesh = new Mesh { name = name, indexFormat = vertices.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            StoreGround(mesh);
            GameObject go = DepotFold.Show(parent, mesh, material, ShadowCastingMode.Off);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            return go;
        }

        // ----- the lake -----

        // The bowl in rings around its middle, out to the box the other ground leaves open. Up to the deep one can wade; below
        // it there is ground for a drained lake, but no NavMesh.
        static void BuildLake(Transform level)
        {
            Vector2 middle = QuarryPlan.LakeCenter;
            List<float> angles = Enumerable.Range(0, 72).Select(i => i * 5f * Mathf.Deg2Rad).ToList();
            foreach (Vector2 corner in new[] { LakeBox.min, LakeBox.max, new Vector2(LakeBox.xMin, LakeBox.yMax), new Vector2(LakeBox.xMax, LakeBox.yMin) })
                angles.Add(Mathf.Repeat(Mathf.Atan2(corner.y - middle.y, corner.x - middle.x), Mathf.PI * 2f));
            angles.Sort();

            float Edge(float way, float plus, float minus) => Mathf.Abs(way) < 1e-4f ? float.MaxValue : way > 0f ? plus / way : -minus / way;
            // the point on a ring, share of the radius; or on the edge of the box
            Vector3 On(float angle, float share, bool onBox)
            {
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float reach = onBox
                    ? Mathf.Min(Edge(way.x, LakeBox.xMax - middle.x, middle.x - LakeBox.xMin), Edge(way.y, LakeBox.yMax - middle.y, middle.y - LakeBox.yMin))
                    : share / new Vector2(way.x / QuarryPlan.LakeRadius.x, way.y / QuarryPlan.LakeRadius.y).magnitude;
                Vector2 p = middle + way * reach;
                return new Vector3(p.x, onBox ? 0f : Layout.BedAt(p.x, p.y), p.y);
            }

            GameObject Rings(string name, float[] shares, bool toBox, Material material)
            {
                var vertices = new List<Vector3>();
                var triangles = new List<int>();
                int rows = shares.Length + (toBox ? 1 : 0), n = angles.Count;
                for (int row = 0; row < rows; row++)
                    foreach (float a in angles)
                        vertices.Add(On(a, row < shares.Length ? shares[row] : 1f, row >= shares.Length));
                for (int row = 1; row < rows; row++)
                    for (int i = 0; i < n; i++)
                    {
                        int a = (row - 1) * n + i, b = (row - 1) * n + (i + 1) % n, c = row * n + i, d = row * n + (i + 1) % n;
                        triangles.AddRange(new[] { a, b, c, b, d, c });
                    }
                GameObject go = Sheet(level, name, vertices.ToArray(), triangles.ToArray(), 0f, material);
                go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                return go;
            }

            Material bed = Mat("Quarry_Bed", new Color(0.5f, 0.55f, 0.45f));
            LeaveOut(Rings("Ground Lake Bed", new[] { 0.01f, 0.25f, 0.5f, 0.7f, QuarryPlan.LakeDeep }, false, bed));
            Rings("Ground Lake Edge", new[] { QuarryPlan.LakeDeep, 0.91f, 0.96f, 1f }, false, bed);
            Rings("Ground Lake Shore", new[] { 1f }, true, Stone(0));

            // The water lies in its bowl, darker in the middle; LakeDrain lowers both. They get their names after GroundLook.
            foreach (var (name, share, lift) in new[] { (WaterSheet, 0.975f, 0f), (DeepSheet, 0.74f, 0.006f) })
            {
                RoadMesh.Disc(Vector2.zero, 1f, 72, out Vector3[] v, out int[] t);
                for (int i = 0; i < v.Length; i++)
                    v[i] = new Vector3(v[i].x * QuarryPlan.LakeRadius.x * share, 0f, v[i].z * QuarryPlan.LakeRadius.y * share);
                GameObject water = Sheet(level, name, v, t, 0f, name == WaterSheet ? Mat("Quarry_Water", new Color(0.25f, 0.72f, 0.7f)) : Mat("Quarry_WaterDeep", new Color(0.14f, 0.55f, 0.57f)));
                water.transform.localPosition = new Vector3(middle.x, Layout.WaterLevel + lift, middle.y);
                GameObjectUtility.SetStaticEditorFlags(water, 0);
            }

            // Nobody swims: a ring of boxes around the deep, low enough to shoot over. Off while the lake is drained.
            Transform deep = Group(level, LakeDrain.DeepName);
            deep.localPosition = new Vector3(middle.x, 0f, middle.y);
            SuburbsGeometry.NotWalkable(deep.gameObject);
            const int Parts = 48;
            for (int i = 0; i < Parts; i++)
            {
                Vector3 a = On(i * Mathf.PI * 2f / Parts, QuarryPlan.LakeDeep - 0.02f, false), b = On((i + 1) * Mathf.PI * 2f / Parts, QuarryPlan.LakeDeep - 0.02f, false);
                var way = new Vector3(b.x - a.x, 0f, b.z - a.z);
                var part = new GameObject("Edge");
                part.transform.SetParent(deep, false);
                part.transform.SetPositionAndRotation(new Vector3((a.x + b.x) * 0.5f, 0f, (a.z + b.z) * 0.5f), Quaternion.LookRotation(way));
                var box = part.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, -0.45f, 0f);
                box.size = new Vector3(0.4f, 1.8f, way.magnitude + 0.2f);
            }
        }

        // Water and heaps were dressed as ground; from here on they have the names the game looks for, or may fade.
        static void NameGround(Transform level)
        {
            level.Find(WaterSheet).name = LakeDrain.WaterName;
            level.Find(DeepSheet).name = LakeDrain.WaterName + " Middle";
            foreach (Transform heap in level.Find("Quarry Heaps"))
                heap.name = "Heap";
        }

        // ----- around the map -----

        static void BuildOutside(Transform level)
        {
            const float End = QuarryWalls.End, Behind = QuarryPlan.Half + QuarryWalls.HighDepth;
            float[] xs = { -End, -QuarryPlan.Half, QuarryPlan.Half, Behind, End };
            float[] zs = { -End, -QuarryPlan.Half, QuarryWalls.HighEnd, QuarryPlan.SouthEnd, QuarryWalls.TrailFrom, QuarryPlan.Half, Behind, End };
            var low = new Quads();
            var high = new Quads();
            for (int i = 1; i < xs.Length; i++)
                for (int k = 1; k < zs.Length; k++)
                {
                    float x = (xs[i - 1] + xs[i]) * 0.5f, z = (zs[k - 1] + zs[k]) * 0.5f;
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < QuarryPlan.Half)
                        continue;
                    float y = QuarryDressing.PlateauAt(x, z);
                    (y > 0f ? high : low).Add(xs[i - 1], zs[k - 1], xs[i], zs[k], y - 0.02f);
                }
            Sheet(level, "Ground Plain", low.Vertices.ToArray(), low.Triangles.ToArray(), 0f, Stone(0));
            Sheet(level, "Ground Plateau", high.Vertices.ToArray(), high.Triangles.ToArray(), 0f, Stone(2));
        }

        // Pines and bushes out there, merged. Nobody gets to them, so nothing of them collides.
        static void PlaceSurroundings(Transform level)
        {
            Transform root = Group(level, "Quarry Surroundings");
            var chunks = new Chunks();
            foreach (PropSpot spot in QuarryDressing.Outside())
            {
                GameObject piece = Place(spot.Piece, spot.Position, spot.Yaw, root);
                piece.transform.localScale *= QuarryDressing.Scale(spot);
                Fold(piece.transform, chunks.At(spot.Position, WallChunk, true));
                Object.DestroyImmediate(piece);
            }
            chunks.Lay(root, "Chunk Outside");
        }

        static void BuildBoundary(Transform level)
        {
            const float Tall = 16f;
            float h = Layout.Half, span = h * 2f + 2f;
            foreach (var (name, x, z, sx, sz) in new[] { ("N", 0f, h + 0.5f, span, 1f), ("S", 0f, -h - 0.5f, span, 1f), ("E", h + 0.5f, 0f, 1f, span), ("W", -h - 0.5f, 0f, 1f, span) })
                Block(level, "Boundary_" + name, new Vector3(x, Tall * 0.5f, z), new Vector3(sx, Tall, sz));
        }

        // a box that is only there to block
        static void Block(Transform parent, string name, Vector3 center, Vector3 size)
        {
            Transform box = Group(parent, name);
            box.localPosition = center;
            box.gameObject.AddComponent<BoxCollider>().size = size;
            SuburbsGeometry.NotWalkable(box.gameObject);
        }

        // ----- faces and ramps -----

        // The rock, merged into chunks of 32 m, and one box per stretch to block. The OcclusionFader leaves chunks alone: the
        // ground only rises away from the camera, so no face hides anybody.
        static void BuildWalls(Transform level)
        {
            Transform root = Group(level, "Quarry Walls");
            var chunks = new Chunks();
            foreach (QuarryWalls.Placed p in QuarryWalls.Pieces().Concat(QuarryWalls.Behind()))
            {
                // the scale runs along the face, whatever way the model was imported
                Transform holder = Group(root, p.Model);
                GameObject piece = Place(p.Model, Vector3.zero, 0f, holder);
                holder.localScale = p.Scale;
                // the tops of the western face reach under the edge of the ground, a little lower or the two flicker
                holder.SetPositionAndRotation(p.Position + (p.Position.x < -Layout.Half ? Vector3.down * 0.005f : Vector3.zero), Quaternion.Euler(0f, p.Yaw, 0f));
                ClipScan.Note("wall", piece);
                Fold(holder, chunks.At(p.Position, WallChunk, !p.Model.StartsWith("Quarry_Berm")));
                Object.DestroyImmediate(holder.gameObject);
            }
            chunks.Lay(root, "Chunk Wall");
            foreach (QuarryWalls.Solid s in QuarryWalls.Solids())
                Block(root, "Block " + s.Name, s.Center, s.Size);
        }

        // The models bring the way (Deck_Ramp) and what carries and holds (COL_Ramp, COL_Side_*). The buried ones are walkable in
        // the NavMesh; the rubble cuts itself out while it lies there (QuarryBlasts).
        static void BuildRamps(Transform level)
        {
            Transform root = Group(level, "Quarry Ramps");
            foreach (QuarryPlan.Ramp r in QuarryPlan.Ramps)
            {
                Vector3 way = r.To - r.From, middle = (r.From + r.To) * 0.5f;
                string model = r.Width > 7f ? "Quarry_Ramp_9" : "Quarry_Ramp_6";
                GameObject ramp = PlaceOwn(model, new Vector3(middle.x, r.From.y, middle.z), Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, root);
                if (ramp == null)
                {
                    notes.Add("no model for " + model + ", nobody gets up there");
                    continue;
                }
                ramp.name = "Ramp " + r.Id;
                ClipScan.Note("ramp", ramp);
                DepotFold.Merge(ramp, _ => "Chunk Ramp", StorePiece);
            }
        }

        // ----- heaps -----

        // Cones of crushed stone, without a model.
        static void BuildHeaps(Transform level)
        {
            const int Sides = 20;
            Transform root = Group(level, "Quarry Heaps");
            var random = new System.Random(QuarryDressing.Seed + 9);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            float[] rings = { 1f, 0.82f, 0.6f, 0.36f, 0.14f };
            foreach (Layout.Heap h in Layout.Heaps)
            {
                var vertices = new List<Vector3>();
                var triangles = new List<int>();
                for (int row = 0; row < rings.Length; row++)
                    for (int i = 0; i < Sides; i++)
                    {
                        float a = i * Mathf.PI * 2f / Sides, far = h.Radius * rings[row] * Next(0.94f, 1.05f);
                        // rounded at the top, its foot a little in the ground
                        float y = row == 0 ? -0.05f : h.Height * (1f - Mathf.Pow(rings[row], 1.25f)) * Next(0.95f, 1.04f);
                        vertices.Add(new Vector3(Mathf.Cos(a) * far, y, Mathf.Sin(a) * far));
                    }
                vertices.Add(new Vector3(0f, h.Height, 0f));
                int last = (rings.Length - 1) * Sides, top = vertices.Count - 1;
                for (int i = 0; i < Sides; i++)
                {
                    int next = (i + 1) % Sides;
                    for (int row = 1; row < rings.Length; row++)
                    {
                        int a = (row - 1) * Sides + i, b = (row - 1) * Sides + next, c = row * Sides + i, d = row * Sides + next;
                        triangles.AddRange(new[] { a, c, b, b, c, d });
                    }
                    triangles.AddRange(new[] { last + i, top, last + next });
                }
                // named as ground so it gets the texture of crushed stone (NameGround)
                GameObject heap = Sheet(root, "Ground Heap", vertices.ToArray(), triangles.ToArray(), 0f, h.Fine ? Mat("Quarry_HeapFine", new Color(0.86f, 0.79f, 0.65f)) : Gravel());
                heap.transform.position = h.Position;
                heap.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                var body = heap.AddComponent<MeshCollider>();
                body.sharedMesh = heap.GetComponent<MeshFilter>().sharedMesh;
                body.convex = true;
                SuburbsGeometry.NotWalkable(heap);
            }
        }

        // Nothing that breaks is put into the lanes of truck, rocks and buckets, on the belt, into a red zone, the water or
        // before a box (DestructibleScatter; it only uses the pit floor).
        static void KeepFree(Transform level)
        {
            Transform root = Group(level, "Keep Free");
            void Keep(Vector2 at, float radius)
            {
                Transform spot = Group(root, "Keep Free");
                spot.position = Layout.On(at);
                var blocker = new SerializedObject(spot.gameObject.AddComponent<ScatterBlocker>());
                blocker.FindProperty("radius").floatValue = radius;
                blocker.ApplyModifiedPropertiesWithoutUndo();
            }
            void Line(Vector3 from, Vector3 to, float radius)
            {
                for (float d = 0f; d < (to - from).magnitude; d += 3f)
                    Keep(Layout.Flat(Vector3.MoveTowards(from, to, d)), radius);
                Keep(Layout.Flat(to), radius);
            }

            for (int i = 1; i < Layout.HaulRoad.Length; i++)
                if (Layout.HaulRoad[i].y < 1f)
                    Line(Layout.HaulRoad[i - 1], Layout.HaulRoad[i], Layout.HaulLane * 0.5f + 0.8f);
            for (int i = 1; i < Layout.StoneTruckWay.Length; i++)
                Line(Layout.StoneTruckWay[i - 1], Layout.StoneTruckWay[i], 3.6f);
            foreach (Layout.LooseRockSpot rock in Layout.LooseRocks)
                if (rock.Impact.y < 1f)
                    Line(rock.Impact, rock.Landing, 2f);
            Line(QuarryPlan.BeltFrom, QuarryPlan.BeltTo, 2.6f);
            Keep(Layout.Flat(Layout.CrusherLever), 2f);
            Keep(Layout.Flat(Layout.CrusherThrow), 2f);
            Keep(Layout.Flat(QuarryPlan.Ropeway[QuarryPlan.Ropeway.Length - 1]), 3f);
            foreach (Layout.BlastSite site in Layout.BlastSites)
                if (site.LevelLow == 0)
                    Keep(Layout.Flat(site.Center), Layout.BlastRadius);
            foreach (Layout.BlastBoxSpot box in Layout.BlastBoxes)
                Keep(Layout.Flat(box.Position), 2f);
            foreach (Vector3 cache in Layout.FalconCaches)
                Keep(Layout.Flat(cache), 2f);
            for (float x = -24f; x <= 24f; x += 6f)
                for (float z = -18f; z <= 18f; z += 6f)
                    if (QuarryPlan.LakeShare(QuarryPlan.LakeCenter.x + x, QuarryPlan.LakeCenter.y + z) < 1.05f)
                        Keep(QuarryPlan.LakeCenter + new Vector2(x, z), 4.8f);
        }

        // Flat shapes that are laid as one mesh, facing up.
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

            // an ellipse with a soft, uneven edge; rough 0.1: up to a tenth in and out
            public void Blob(Vector2 at, Vector2 radius, int corners, float rough, System.Random random)
            {
                RoadMesh.Disc(Vector2.zero, 1f, corners, out Vector3[] v, out int[] t);
                float two = (float)random.NextDouble() * 6.283f, three = (float)random.NextDouble() * 6.283f;
                for (int i = 0; i < v.Length; i++)
                {
                    // long bulges, a little noise on top of them
                    float a = Mathf.Atan2(v[i].z, v[i].x);
                    float far = i == 0 ? 0f : 1f + (0.45f * Mathf.Sin(2f * a + two) + 0.35f * Mathf.Sin(3f * a + three) + 0.2f * ((float)random.NextDouble() * 2f - 1f)) * rough;
                    v[i] = new Vector3(at.x + v[i].x * radius.x * far, 0f, at.y + v[i].z * radius.y * far);
                }
                Add(v, t);
            }

            // Along a road, side meters beside its middle, its edge up to half of ragged in and out. Where the way ends in a
            // yard it goes on for a few steps and gets narrower until nothing is left, open meters earlier than the others.
            public void Way(Road road, float width, float side, float ragged = 0f, float open = -1f)
            {
                const float Out = 3.6f, Step = 0.45f;
                var points = new List<Vector2>();
                var left = new List<float>();
                void Nose(bool atEnd)
                {
                    road.Sample(atEnd ? road.Length : 0f, out Vector2 end, out Vector2 way);
                    if (open < 0f || !EndsOpen(road, end))
                        return;
                    var nose = new List<Vector2>();
                    for (float d = Step; d <= Out + 0.01f; d += Step)
                    {
                        Vector2 p = Beside(road, atEnd ? road.Length : 0f, side) + way * (atEnd ? d : -d);
                        if (QuarryPlan.LakeShare(p.x, p.y) < 1.01f || Mathf.Abs(QuarryPlan.GroundAt(p.x, p.y) - QuarryPlan.GroundAt(end.x, end.y)) > 0.01f)
                            break;
                        nose.Add(p);
                    }
                    List<float> thin = Enumerable.Range(1, nose.Count).Select(i => Mathf.Sqrt(Mathf.Clamp01(1f - (i * Step + open) / (nose.Count * Step)))).ToList();
                    if (!atEnd)
                    {
                        nose.Reverse();
                        thin.Reverse();
                    }
                    points.AddRange(nose);
                    left.AddRange(thin);
                }

                Nose(false);
                bool roundStart = points.Count == 0 && !AtRamp(road, false);
                for (float d = 0f; d < road.Length - 0.4f; d += 1f)
                    points.Add(Beside(road, d, side));
                points.Add(Beside(road, road.Length, side));
                while (left.Count < points.Count)
                    left.Add(1f);
                Nose(true);
                bool roundEnd = left[left.Count - 1] == 1f && !AtRamp(road, true);
                RoadMesh.Strip(points.ToArray(), width, roundStart, roundEnd, out Vector3[] v, out int[] t);
                for (int i = 0; i < points.Count; i++)
                {
                    var middle = new Vector3(points[i].x, 0f, points[i].y);
                    for (int k = i * 2; k < i * 2 + 2; k++)
                    {
                        // more uneven the thinner it gets
                        float off = (QuarryDressing.Noise(new Vector2(v[k].x, v[k].z), left[i] < 1f ? 0.8f : 1.7f) - 0.5f) * ragged * (left[i] < 1f ? 2f : 1f);
                        v[k] = middle + (v[k] - middle) * left[i] + (left[i] > 0f ? (v[k] - middle).normalized * off : Vector3.zero);
                    }
                }
                Add(v, t);
            }

            // draped over the levels
            public void Lay(Transform level, string name, float height, Material material)
            {
                if (vertices.Count > 0)
                    Sheet(level, name, vertices.Select(v => new Vector3(v.x, QuarryPlan.GroundAt(v.x, v.z), v.z)).ToArray(), triangles.ToArray(), height, material);
            }
        }

        // the models of the ramps bring their own way
        static bool AtRamp(Road road, bool atEnd)
        {
            road.Sample(atEnd ? road.Length : 0f, out Vector2 at, out _);
            return QuarryPlan.Ramps.Any(r => (Layout.Flat(r.From) - at).sqrMagnitude < 0.1f || (Layout.Flat(r.To) - at).sqrMagnitude < 0.1f);
        }

        // in a yard, not on another way, over the edge or in a building
        static bool EndsOpen(Road road, Vector2 end) =>
            Mathf.Max(Mathf.Abs(end.x), Mathf.Abs(end.y)) < Layout.Half && Layout.Yards.Any(c => c.Share(end) < 1.05f) &&
            !Layout.Roads.Any(r => r != road && r.DistanceTo(end) < r.HalfWidth) && !Layout.Structures.Any(s => s.Inside(end, 0.5f));

        static Vector2 Beside(Road road, float d, float side)
        {
            road.Sample(d, out Vector2 at, out Vector2 way);
            return at + new Vector2(way.y, -way.x) * side;
        }
    }
}
