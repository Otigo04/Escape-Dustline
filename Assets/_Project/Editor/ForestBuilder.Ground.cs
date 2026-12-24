using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Layout = Dustline.Raid.ForestLayout;
using Road = Dustline.Raid.SuburbsLayout.Road;

namespace Dustline.EditorTools
{
    // The ground of Blackpine Forest: snow, trodden clearings, needles below the trees, the lake and its brook with their rims of
    // frost, ways with wheel tracks and the sled run between two banks. No footprints: those are made in the game.
    public static partial class ForestBuilder
    {
        // The layers of the ground: the floors of the buildings lie at MapFloor.Top (0.02), so everything stays below.
        const float DeepHeight = 0.0025f, NeedleHeight = 0.0045f, ClearingHeight = 0.0065f, FrostHeight = 0.0085f, IceHeight = 0.0105f;
        const float EdgeHeight = 0.0122f, PathHeight = 0.0138f, RoadHeight = 0.0154f, RutHeight = 0.017f, RunHeight = 0.0184f;

        static Material Snow() => Mat("Forest_Snow", new Color(0.9f, 0.93f, 0.97f));
        static Material Frost() => Mat("Forest_Frost", new Color(0.96f, 0.98f, 1f));

        static void BuildGround(Transform level)
        {
            // the ground beyond it begins right at the edge (MapBorder)
            float size = Layout.Half * 2f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Ground";
            go.transform.SetParent(level, false);
            go.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            go.transform.localScale = new Vector3(size, 0.2f, size);
            go.GetComponent<Renderer>().sharedMaterial = Snow();
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);

            var random = new System.Random(ForestDressing.Seed + 1);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);

            // deep fresh snow in soft patches
            var deep = new Shapes();
            for (int i = 0; i < 90; i++)
            {
                Vector2 at = new Vector2(Next(-86f, 86f), Next(-86f, 86f)), radius = new Vector2(Next(3f, 8f), Next(2f, 5f));
                // beyond the edge the ground is not level
                if (Mathf.Abs(at.x) + radius.x * 1.3f < Layout.Half && Mathf.Abs(at.y) + radius.y * 1.3f < Layout.Half)
                    deep.Blob(at, radius, 26, 0.3f, random);
            }
            deep.Lay(level, "Ground Deep Snow", DeepHeight, Mat("Forest_Deep", new Color(0.95f, 0.97f, 1f)));

            // the old trees let hardly any snow through
            var needles = new Shapes();
            foreach (PropSpot tree in ForestDressing.Generate())
                if (ForestKit.IsTree(tree.Piece) && tree.Piece != "Forest_Pine_D" && !tree.Piece.StartsWith("Forest_Birch"))
                {
                    float r = ForestKit.Info(tree.Piece).Radius * Next(0.62f, 0.9f);
                    needles.Blob(Layout.Flat(tree.Position), new Vector2(r, r * Next(0.8f, 1.1f)), 16, 0.22f, random);
                }
            needles.Lay(level, "Ground Needles", NeedleHeight, Mat("Forest_Needles", new Color(0.7f, 0.68f, 0.68f)));

            var packed = new Shapes();
            foreach (Layout.Clearing c in Layout.Clearings)
                if (c.Packed)
                    packed.Blob(c.Center, c.Radius * 0.97f, 44, 0.05f, random);
            packed.Lay(level, "Ground Clearings", ClearingHeight, Mat("Forest_Packed", new Color(0.84f, 0.87f, 0.92f)));

            // the lake and the brook, frost around both
            var frost = new Shapes();
            frost.Blob(ForestPlan.LakeCenter, ForestPlan.LakeRadius + Vector2.one * 1.3f, 72, 0.022f, random);
            frost.Way(Layout.Brook, Layout.Brook.HalfWidth * 2f + 1.5f, 0f, 0.3f);
            frost.Lay(level, "Ground Frost", FrostHeight, Frost());
            var ice = new Shapes();
            ice.Blob(ForestPlan.LakeCenter, ForestPlan.LakeRadius, 72, 0.012f, random);
            ice.Way(Layout.Brook, Layout.Brook.HalfWidth * 2f, 0f, 0.3f);
            ice.Lay(level, "Ground Ice", IceHeight, Mat("Forest_Ice", new Color(0.55f, 0.7f, 0.79f)));

            // the ways: a soft edge, the trodden middle, for sleds and trucks two tracks
            var edge = new Shapes();
            var path = new Shapes();
            var road = new Shapes();
            var ruts = new Shapes();
            foreach (Road r in Layout.Roads)
            {
                float width = r.HalfWidth * 2f;
                bool street = r.Kind == RoadKind.Street;
                edge.Way(r, width + (street ? 1.5f : 0.9f), 0f, 0.3f, 0f);
                (street ? road : path).Way(r, width, 0f, 0.3f, 0.3f);
                if (street)
                    foreach (float side in width > 5.5f ? new[] { -2f, -0.7f, 0.7f, 2f } : new[] { -0.8f, 0.8f })
                        ruts.Way(r, 0.42f, side, 0.06f, 2f);
            }
            edge.Lay(level, "Ground Way Edge", EdgeHeight, Mat("Forest_Edge", new Color(0.86f, 0.89f, 0.94f)));
            path.Lay(level, "Ground Paths", PathHeight, Mat("Forest_Path", new Color(0.76f, 0.77f, 0.81f)));
            road.Lay(level, "Ground Road", RoadHeight, Mat("Forest_Road", new Color(0.68f, 0.7f, 0.75f)));
            ruts.Lay(level, "Ground Ruts", RutHeight, Mat("Forest_Rut", new Color(0.52f, 0.52f, 0.56f)));

            // the sled run: polished ice
            var run = new Shapes();
            run.Way(Layout.SledLine, ForestPlan.SledWidth, 0f);
            run.Lay(level, "Ground Sled Run", RunHeight, Mat("Forest_Run", new Color(0.7f, 0.82f, 0.9f)));
            BuildBanks(level);
            BuildIceFloor(level);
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
            // clearing it goes on for a few steps and gets narrower until nothing is left, open meters earlier than the others.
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
                        if (ForestPlan.LakeShare(p.x, p.y) < 1.01f)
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
                bool roundStart = points.Count == 0;
                for (float d = 0f; d < road.Length - 0.4f; d += 1f)
                    points.Add(Beside(road, d, side));
                points.Add(Beside(road, road.Length, side));
                while (left.Count < points.Count)
                    left.Add(1f);
                Nose(true);
                bool roundEnd = left[left.Count - 1] == 1f;
                RoadMesh.Strip(points.ToArray(), width, roundStart, roundEnd, out Vector3[] v, out int[] t);
                for (int i = 0; i < points.Count; i++)
                {
                    var middle = new Vector3(points[i].x, 0f, points[i].y);
                    for (int k = i * 2; k < i * 2 + 2; k++)
                    {
                        // more uneven the thinner it gets
                        float off = (ForestDressing.Noise(new Vector2(v[k].x, v[k].z), left[i] < 1f ? 0.8f : 1.7f) - 0.5f) * ragged * (left[i] < 1f ? 2f : 1f);
                        v[k] = middle + (v[k] - middle) * left[i] + (left[i] > 0f ? (v[k] - middle).normalized * off : Vector3.zero);
                    }
                }
                Add(v, t);
            }

            public void Lay(Transform level, string name, float height, Material material)
            {
                if (vertices.Count > 0)
                    Flat(level, name, vertices.ToArray(), triangles.ToArray(), height, material);
            }
        }

        // in a clearing, not on another way, over the edge or in a building
        static bool EndsOpen(Road road, Vector2 end) =>
            Mathf.Max(Mathf.Abs(end.x), Mathf.Abs(end.y)) < Layout.Half && Layout.Clearings.Any(c => c.Share(end) < 1.05f) &&
            !Layout.Roads.Any(r => r != road && r.DistanceTo(end) < r.HalfWidth) && !Layout.Structures.Any(s => s.Inside(Layout.On(end), 0.5f));

        static Vector2 Beside(Road road, float d, float side)
        {
            road.Sample(d, out Vector2 at, out Vector2 way);
            return at + new Vector2(way.y, -way.x) * side;
        }

        // a flat mesh facing up, without collision
        static void Flat(Transform level, string name, Vector3[] vertices, int[] triangles, float height, Material material)
        {
            var mesh = new Mesh { name = name, indexFormat = vertices.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.normals = Enumerable.Repeat(Vector3.up, vertices.Length).ToArray();
            mesh.RecalculateBounds();
            StoreGround(mesh);
            DepotFold.Show(level, mesh, material, ShadowCastingMode.Off).transform.localPosition = new Vector3(0f, height, 0f);
        }

        // Two banks of snow keep the sled in its run, open where a way crosses. Only to be seen: everybody steps over them.
        static void BuildBanks(Transform level)
        {
            Road run = Layout.SledLine;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            const float Step = 0.8f;
            foreach (float side in new[] { -1f, 1f })
            {
                bool Open(float d) => d > run.Length - 0.5f || Layout.Roads.Any(r => r.DistanceTo(Beside(run, d, side * (run.HalfWidth + 0.45f))) < r.HalfWidth + 0.7f);
                bool before = false;
                int last = 0;
                for (float d = 0.5f; d <= run.Length - 0.5f; d += Step)
                {
                    if (Open(d))
                    {
                        before = false;
                        continue;
                    }
                    // inside of a bend the bank would run back into itself and turn its dark underside up
                    if (before)
                    {
                        run.Sample(d, out _, out Vector2 way);
                        Vector2 foot = Beside(run, d, side * (run.HalfWidth + 1.05f));
                        if (Vector2.Dot(foot - new Vector2(vertices[last + 2].x, vertices[last + 2].z), way) < 0.2f)
                            continue;
                    }
                    // thin where it begins and ends
                    float height = !before || Open(d + Step) ? 0.04f : 0.26f + 0.12f * ForestDressing.Noise(Beside(run, d, side), 1.7f);
                    int v = vertices.Count;
                    foreach (var (off, y) in new[] { (0.05f, 0.012f), (0.45f, height), (1.05f, -0.01f) })
                    {
                        Vector2 p = Beside(run, d, side * (run.HalfWidth + off));
                        vertices.Add(new Vector3(p.x, y, p.y));
                    }
                    if (before)
                        for (int i = 0; i < 2; i++)
                        {
                            int a = last + i, b = v + i;
                            triangles.AddRange(side > 0f ? new[] { a, b, a + 1, a + 1, b, b + 1 } : new[] { a, a + 1, b, a + 1, b + 1, b });
                        }
                    before = true;
                    last = v;
                }
            }
            var mesh = new Mesh { name = "Ground Banks" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            StoreGround(mesh);
            DepotFold.Show(level, mesh, Frost(), ShadowCastingMode.Off);
        }

        // One walks on top of the floes, a hand above the shore: the NavMesh has to know that before LakeIce lays them.
        static void BuildIceFloor(Transform level)
        {
            var floor = new GameObject("Floor Ice");
            floor.transform.SetParent(level, false);
            for (int row = 0; row < LakeIceGrid.Rows; row++)
            {
                Vector2[] cells = Enumerable.Range(row * LakeIceGrid.Columns, LakeIceGrid.Columns).Select(LakeIceGrid.Center).Where(c => ForestPlan.OnThinIce(c.x, c.y)).ToArray();
                if (cells.Length == 0)
                    continue;
                Vector2 a = cells[0], b = cells[cells.Length - 1];
                var box = floor.AddComponent<BoxCollider>();
                box.center = new Vector3((a.x + b.x) * 0.5f, Layout.IceTop - 0.1f, a.y);
                box.size = new Vector3(b.x - a.x + LakeIceGrid.Cell, 0.2f, LakeIceGrid.Cell);
            }
        }

        // only the box stays, to block
        static void Hide(GameObject box)
        {
            Object.DestroyImmediate(box.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(box.GetComponent<MeshFilter>());
        }

        static void BuildBoundary(Transform level)
        {
            float h = Layout.Half, span = h * 2f + 2f;
            foreach (var (name, x, z, sx, sz) in new[] { ("N", 0f, h + 0.5f, span, 1f), ("S", 0f, -h - 0.5f, span, 1f), ("E", h + 0.5f, 0f, 1f, span), ("W", -h - 0.5f, 0f, 1f, span) })
                Hide(SuburbsGeometry.Slab(level, "Boundary_" + name, x, z, sx, sz, 4f, Grey()));
        }

        // Nothing that breaks is put on the run, the ice, a trap, into the clearing of the Poacher or below the cable
        // (DestructibleScatter).
        static void KeepFree(Transform level)
        {
            Transform root = Group(level, "Keep Free");
            void Keep(Vector2 at, float radius)
            {
                var go = new GameObject("Keep Free");
                go.transform.SetParent(root, false);
                go.transform.position = Layout.On(at);
                var blocker = new SerializedObject(go.AddComponent<ScatterBlocker>());
                blocker.FindProperty("radius").floatValue = radius;
                blocker.ApplyModifiedPropertiesWithoutUndo();
            }

            for (float d = 0f; d <= Layout.SledLine.Length; d += 3f)
                Keep(Beside(Layout.SledLine, d, 0f), 3.6f);
            for (float x = -30f; x <= 30f; x += 6f)
                for (float z = -24f; z <= 24f; z += 6f)
                    if (ForestPlan.LakeShare(ForestPlan.LakeCenter.x + x, ForestPlan.LakeCenter.y + z) < 1.05f)
                        Keep(ForestPlan.LakeCenter + new Vector2(x, z), 4.8f);
            foreach (Layout.Trap trap in Layout.Traps)
                Keep(trap.At, trap.Radius + 1.2f);
            foreach (Vector2 stag in Layout.StagPlaces)
                Keep(stag, 3f);
            foreach (Vector2 gift in Layout.MarketGifts)
                Keep(gift, 1.5f);
            Keep(Layout.Flat(ForestPlan.BossHome), ForestPlan.ArenaRadius + 1f);
            for (float x = Layout.GondolaWay.xMin; x <= Layout.GondolaWay.xMax; x += 4f)
                Keep(new Vector2(x, Layout.GondolaWay.center.y), 3.4f);
        }
    }
}
