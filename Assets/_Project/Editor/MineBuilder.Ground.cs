using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using Dustline.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Layout = Dustline.Raid.MineLayout;

namespace Dustline.EditorTools
{
    // Ground, rock and lake of Hollow Mine. All of it is cut into chunks: a mesh takes only four of the lamps at once.
    public static partial class MineBuilder
    {
        const float Chunk = 8f, GroundChunk = 4f, Fine = 0.8f;
        const string GroundFolder = MaterialFolder + "/";

        // ----- ground -----

        // Flat sheets over each other, each with a soft outline of its own. Returns what the NavMesh is baked on.
        static GameObject BuildGround(Transform level)
        {
            Transform root = Group(level, "Mine Ground");
            Material Earth(string name, string texture, float r, float g, float b) => GroundLook.Paint(GroundFolder + name + ".mat", texture, new Color(r, g, b));

            // wherever the rock might leave a gap, and a little under it
            Lay(root, "Ground Dirt", Earth("Mine_Dirt", "dirt", 0.77f, 0.81f, 0.99f), 0f, (x, z) => MineWalls.Open(x, z) + 0.9f);
            // dark and wet around the lake and here and there on its ways
            Lay(root, "Ground Damp", Earth("Mine_Damp", "dirt", 0.42f, 0.5f, 0.68f), 0.008f, (x, z) =>
                Mathf.Max(MinePlan.InLake(x, z, 1.3f) ? 0.5f : -0.5f, Wet(x, z) * 0.9f + MineWalls.Noise(x, z, 5f) - 1f));
            // coal dust where they loaded and stamped
            Lay(root, "Ground Coal", Earth("Mine_Coal", "gravel", 0.4f, 0.42f, 0.48f), 0.012f, (x, z) =>
                Mathf.Max(Near(x, z, MineZone.OreMill), Near(x, z, MineZone.CartYard)) * 0.75f + MineWalls.Noise(x + 90f, z, 4.5f) - 1.15f);
            // trodden by a hundred years of boots
            Lay(root, "Ground Path", Earth("Mine_Path", "dirt", 0.95f, 1f, 1f), 0.016f, (x, z) =>
                1.05f + 0.9f * (MineWalls.Noise(x, z, 2.4f) - 0.5f) - ToWay(new Vector2(x, z)));
            Lay(root, "Ground Gravel", Earth("Mine_Gravel", "gravel", 0.72f, 0.7f, 0.74f), 0.022f, (x, z) =>
                1.15f + 0.6f * (MineWalls.Noise(x, z, 1.6f) - 0.5f) - MineDressing.ToRails(new Vector2(x, z)));
            // dark water in a damp rim, cut fine: with the coarse grid a puddle was a blue shard
            float Puddle(float x, float z) =>
                !MinePlan.InLake(x, z, 1f)
                    ? Mathf.Min(MineWalls.Noise(x + 13f, z + 57f, 3.6f) + 0.05f * (MineWalls.Noise(x, z, 0.9f) - 0.5f) + 0.1f * Wet(x, z) - 0.86f,
                        // rounded off at the walls and the rails, not cut
                        0.2f * (MinePlan.Depth(x, z) - 0.9f), 0.2f * (MineDressing.ToRails(new Vector2(x, z)) - 1.8f)) : -0.3f;
            Lay(root, "Puddle Rim", Earth("Mine_PuddleRim", "dirt", 0.5f, 0.53f, 0.66f), 0.025f, (x, z) => Puddle(x, z) + 0.05f, Fine / 4f);
            Lay(root, "Water Puddle", Earth("Mine_Puddle", "water", 0.3f, 0.33f, 0.38f), 0.03f, Puddle, Fine / 4f);
            BuildLake(level, root);

            // one box to stand on, everywhere
            var floor = Group(level, "Ground Floor").gameObject;
            var box = floor.AddComponent<BoxCollider>();
            box.size = new Vector3(MineWalls.End * 2f, 1f, MineWalls.End * 2f);
            box.center = Vector3.down * 0.5f;
            LeaveOut(floor);

            var vertices = new List<Vector3>();
            foreach (var (a, b, c) in MineWalls.Floor())
            {
                // seen from above with the clock
                vertices.Add(Layout.On(a));
                vertices.Add(Layout.On(c));
                vertices.Add(Layout.On(b));
            }
            var walked = Group(level, "Walked").gameObject;
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(Enumerable.Range(0, vertices.Count).ToArray(), 0);
            walked.AddComponent<MeshCollider>().sharedMesh = mesh;
            return walked;
        }

        // 1 at the lake, 0 far from it
        static float Wet(float x, float z) => Mathf.Clamp01(1f - (new Vector2(x, z) - MinePlan.LakeCenter).magnitude / 26f);

        static float Near(float x, float z, MineZone zone)
        {
            MinePlan.Chamber c = MinePlan.Of(zone);
            float dx = (x - c.Center.x) / c.Radius.x, dz = (z - c.Center.y) / c.Radius.y;
            return Mathf.Clamp01(1.4f - dx * dx - dz * dz);
        }

        // to the middle of the nearest tunnel; the arena has no way through it
        static float ToWay(Vector2 p)
        {
            float best = float.MaxValue;
            foreach (MinePlan.Tunnel t in MinePlan.Tunnels)
                for (int i = 1; i < t.Points.Length; i++)
                    best = Mathf.Min(best, MapBorder.Distance(p, t.Points[i - 1], t.Points[i]) + (t.Width < 5f ? 0.3f : 0f));
            // it thins out over the first steps into the arena instead of ending at once
            float into = Mathf.Clamp01((22f - Vector2.Distance(p, MinePlan.Of(MineZone.GreatDark).Center)) / 11f);
            return best + into * (1.1f + 1.6f * MineWalls.Noise(p.x + 31f, p.y, 1.7f));
        }

        // One sheet where field is above 0, cut along its outline, a mesh per chunk.
        static void Lay(Transform root, string name, Material material, float height, System.Func<float, float, float> field, float grid = Fine)
        {
            int side = Mathf.CeilToInt((MinePlan.Half + 6f) * 2f / grid), cells = Mathf.RoundToInt(GroundChunk / grid);
            float from = -side * grid * 0.5f;
            var values = new float[(side + 1) * (side + 1)];
            for (int i = 0; i < values.Length; i++)
                values[i] = field(from + i % (side + 1) * grid, from + i / (side + 1) * grid);
            var chunks = new SortedDictionary<(int, int), List<Vector3>>();
            var cut = new List<Vector3>();
            for (int z = 0; z < side; z++)
                for (int x = 0; x < side; x++)
                {
                    cut.Clear();
                    for (int c = 0; c < 4; c++)
                    {
                        // with the clock, seen from above
                        (int ax, int az) = Corner(x, z, c);
                        (int bx, int bz) = Corner(x, z, (c + 1) % 4);
                        float a = values[az * (side + 1) + ax], b = values[bz * (side + 1) + bx];
                        var pa = new Vector3(from + ax * grid, height, from + az * grid);
                        if (a > 0f)
                            cut.Add(pa);
                        if (a > 0f != b > 0f)
                            cut.Add(Vector3.Lerp(pa, new Vector3(from + bx * grid, height, from + bz * grid), a / (a - b)));
                    }
                    if (cut.Count < 3)
                        continue;
                    var key = (x / cells, z / cells);
                    if (!chunks.TryGetValue(key, out var list))
                        chunks[key] = list = new List<Vector3>();
                    for (int t = 2; t < cut.Count; t++)
                    {
                        list.Add(cut[0]);
                        list.Add(cut[t - 1]);
                        list.Add(cut[t]);
                    }
                }
            foreach (var chunk in chunks)
                Sheet(root, $"{name} {chunk.Key.Item1} {chunk.Key.Item2}", chunk.Value, material);
        }

        static (int, int) Corner(int x, int z, int c) => c == 0 ? (x, z) : c == 1 ? (x, z + 1) : c == 2 ? (x + 1, z + 1) : (x + 1, z);

        // Flat triangles that look up; the same place is one vertex.
        static GameObject Sheet(Transform root, string name, List<Vector3> corners, Material material)
        {
            var index = new Dictionary<Vector3, int>();
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (Vector3 v in corners)
            {
                if (!index.TryGetValue(v, out int i))
                {
                    index[v] = i = vertices.Count;
                    vertices.Add(v);
                }
                triangles.Add(i);
            }
            var mesh = new Mesh { name = name, indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetNormals(Enumerable.Repeat(Vector3.up, vertices.Count).ToList());
            GroundLook.LayOut(mesh, Matrix4x4.identity);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            StoreGround(mesh);
            return DepotFold.Show(root, mesh, material, ShadowCastingMode.Off);
        }

        // ----- the lake -----

        // Black water with a paler rim, stones along its edge, and low boxes nobody gets over. A shot does.
        static void BuildLake(Transform level, Transform root)
        {
            const int Steps = 28;
            Vector3 middle = Layout.On(MinePlan.LakeCenter);
            Vector2 radius = MinePlan.LakeRadius;
            Vector3 Rim(float i, float share)
            {
                float a = i / Steps * Mathf.PI * 2f, rough = 1f + 0.025f * Mathf.Sin(a * 5f) + 0.02f * Mathf.Sin(a * 9f + 1f);
                return new Vector3(Mathf.Cos(a) * radius.x * share * rough, 0f, Mathf.Sin(a) * radius.y * share * rough);
            }
            foreach (var (name, share, height, r, g, b) in new[] { ("Water Shore", 1.02f, 0.03f, 0.32f, 0.42f, 0.46f), ("Water Black", 0.88f, 0.036f, 0.17f, 0.25f, 0.3f), ("Water Deep", 0.6f, 0.042f, 0.09f, 0.13f, 0.17f) })
            {
                var corners = new List<Vector3>();
                for (int i = 0; i < Steps; i++)
                {
                    Vector3 up = Vector3.up * height;
                    corners.Add(middle + up);
                    corners.Add(middle + up + Rim(i + 1, share));
                    corners.Add(middle + up + Rim(i, share));
                }
                Sheet(root, name, corners, GroundLook.Paint(GroundFolder + "Mine_" + name.Replace(" ", "") + ".mat", "water", new Color(r, g, b)));
            }

            var stones = new System.Random(77);
            Transform shore = Group(root, "Mine Shore");
            for (int i = 0; i < Steps; i++)
            {
                Vector3 a = middle + Rim(i, 1f), b = middle + Rim(i + 1, 1f);
                Block(level, "Water Edge", Layout.Flat(a), Layout.Flat(b), 0.4f, 0.8f, 0f);
                if (stones.NextDouble() < 0.75)
                    Place("Mine_RockSmall", Vector3.Lerp(a, b, (float)stones.NextDouble()), stones.Next(360), Vector3.one * (0.5f + 0.5f * (float)stones.NextDouble()), shore);
            }
            MergeDressing(shore, shore);
        }

        // ----- rock -----

        static void BuildRock(Transform level)
        {
            Transform root = Group(level, "Mine Rock");
            var colors = new Dictionary<MineWalls.Tone, Material>
            {
                { MineWalls.Tone.Top, Mat("Mine_RockTop", Hex(0x17131A)) },
                { MineWalls.Tone.Rim, Mat("Mine_RockRim", Hex(0x2A242C)) },
                { MineWalls.Tone.FaceA, Mat("Mine_RockA", Hex(0x4A4048)) },
                { MineWalls.Tone.FaceB, Mat("Mine_RockB", Hex(0x554A50)) },
                { MineWalls.Tone.FaceC, Mat("Mine_RockC", Hex(0x40383F)) },
                { MineWalls.Tone.Foot, Mat("Mine_RockFoot", Hex(0x352D33)) }
            };
            Dictionary<MineWalls.Tone, Vector2> uv = colors.ToDictionary(c => c.Key, c => SuburbsPalette.UV(c.Value));
            foreach (var chunk in MineWalls.Faces().GroupBy(f => (x: Mathf.FloorToInt(f.A.x / Chunk), z: Mathf.FloorToInt(f.A.z / Chunk))).OrderBy(g => g.Key.x).ThenBy(g => g.Key.z))
            {
                var vertices = new List<Vector3>();
                var normals = new List<Vector3>();
                var spots = new List<Vector2>();
                foreach (MineWalls.Face f in chunk)
                {
                    Vector3 normal = Vector3.Cross(f.B - f.A, f.C - f.A).normalized;
                    foreach (Vector3 v in new[] { f.A, f.B, f.C })
                    {
                        vertices.Add(v);
                        normals.Add(normal);
                        spots.Add(uv[f.Tone]);
                    }
                }
                var mesh = new Mesh { name = $"Chunk Rock {chunk.Key.x} {chunk.Key.z}", indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, spots);
                mesh.SetTriangles(Enumerable.Range(0, vertices.Count).ToArray(), 0);
                mesh.RecalculateBounds();
                StoreGround(mesh);
                DepotFold.Show(root, mesh, SuburbsPalette.Material, ShadowCastingMode.Off);
            }

            Transform blocks = Group(level, "Mine Walls");
            foreach (MineWalls.Edge e in MineWalls.Blocks())
                Block(blocks, "Rock", e.From, e.To, MineWalls.ColliderThick, MineWalls.ColliderHeight, MineWalls.ColliderThick * 0.5f);
        }

        // An unseen box along a line, moved to the left of it. Boxes, because the flashlight's shadows know only those.
        static void Block(Transform parent, string name, Vector2 from, Vector2 to, float thick, float height, float left)
        {
            Vector2 way = to - from;
            float length = way.magnitude;
            if (length < 0.02f)
                return;
            way /= length;
            Vector2 middle = (from + to) * 0.5f + new Vector2(-way.y, way.x) * left;
            Transform block = Group(parent, name);
            block.SetPositionAndRotation(Layout.On(middle), Quaternion.LookRotation(Layout.On(way)));
            var box = block.gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up * height * 0.5f;
            // a little longer, so no corner is open
            box.size = new Vector3(thick, height, length + 0.2f);
            SuburbsGeometry.NotWalkable(block.gameObject);
        }

        static Color Hex(int rgb) => new Color((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        // Ways, exits and the arena stay free of what other builders scatter.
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

            for (float s = 0f; s <= GhostCourse.Length; s += 3f)
                Keep(GhostCourse.Point(s), 1.8f);
            foreach (ValeriaLayout.Exit e in Layout.Exits)
                Keep(e.Position, 3f);
            Keep(MinePlan.BossHome, MinePlan.ArenaRadius);
            Keep(Layout.PowderDoor, 2.5f);
            foreach (Vector2 hut in Layout.Huts)
                Keep(Layout.On(hut), Layout.HutRoom);
        }
    }
}
