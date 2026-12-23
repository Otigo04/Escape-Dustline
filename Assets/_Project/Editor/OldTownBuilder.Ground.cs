using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Layout = Dustline.Raid.OldTownLayout;

namespace Dustline.EditorTools
{
    // The ground of Old Tungelheim as flat sheets side by side, its gutters and puddles a few millimeters above, the boxes that
    // carry and close it, the old city wall, the strong rooms, the tunnel, and what is kept free of breakable things.
    public static partial class OldTownBuilder
    {
        // over the ground, at least 2 mm apart, all below the floors of the houses (MapFloor.Top)
        const float GutterHeight = 0.004f, PuddleHeight = 0.008f;
        // The pieces of the tunnel lie lower, so that the platforms (0.2 m high) end at 0 like every floor. In the track one
        // walks on the sleepers.
        const float TunnelGround = -0.4f, TunnelDrop = -0.2f, Sleepers = -0.08f;
        const float North = 110f, South = -102f, East = 124f, West = -114f;

        static Material GroundMaterial(Layout.GroundKind kind)
        {
            switch (kind)
            {
                case Layout.GroundKind.Street: return Mat("OldTown_Street", new Color(0.46f, 0.44f, 0.42f));
                case Layout.GroundKind.Square: return Mat("OldTown_Square", new Color(0.62f, 0.57f, 0.5f));
                case Layout.GroundKind.Court: return Mat("OldTown_Court", new Color(0.52f, 0.51f, 0.5f));
                case Layout.GroundKind.Lawn: return Mat("OldTown_Lawn", new Color(0.49f, 0.52f, 0.31f));
                default: return Mat("OldTown_Paving", new Color(0.66f, 0.62f, 0.55f));
            }
        }

        static void BuildGround(Transform level)
        {
            // cut along every edge of every area, so no two sheets lie on each other
            float[] Cuts(IEnumerable<float> edges, float low, float high) =>
                edges.Append(low).Append(high).Select(v => Mathf.Round(Mathf.Clamp(v, low, high) * 100f) / 100f).Distinct().OrderBy(v => v).ToArray();
            float[] xs = Cuts(Layout.Ground.SelectMany(g => new[] { g.Area.xMin, g.Area.xMax }), West, East);
            float[] zs = Cuts(Layout.Ground.SelectMany(g => new[] { g.Area.yMin, g.Area.yMax }), South, North);
            var sheets = new SortedDictionary<Layout.GroundKind, Quads>();
            for (int k = 1; k < zs.Length; k++)
                for (int i = 1; i < xs.Length; i++)
                {
                    Layout.GroundKind kind = Layout.GroundAt(new Vector2((xs[i - 1] + xs[i]) * 0.5f, (zs[k - 1] + zs[k]) * 0.5f));
                    if (!sheets.TryGetValue(kind, out Quads quads))
                        sheets[kind] = quads = new Quads();
                    quads.Add(xs[i - 1], zs[k - 1], xs[i], zs[k]);
                }
            foreach (var sheet in sheets)
                Sheet(level, "Ground " + sheet.Key, sheet.Value, 0f, GroundMaterial(sheet.Key));

            // A row of darker stones along both sides of every street, open where another street comes in.
            var gutter = new Quads();
            const float Wide = 0.35f;
            foreach (Layout.GroundArea g in Layout.Ground)
            {
                if (g.Kind != Layout.GroundKind.Street)
                    continue;
                bool alongX = g.Area.width > g.Area.height;
                float from = alongX ? g.Area.xMin : g.Area.yMin, to = alongX ? g.Area.xMax : g.Area.yMax;
                foreach (bool high in new[] { false, true })
                {
                    float edge = alongX ? high ? g.Area.yMax - Wide : g.Area.yMin : high ? g.Area.xMax - Wide : g.Area.xMin;
                    float outside = high ? edge + Wide + 0.3f : edge - 0.3f;
                    float open = float.NaN;
                    for (float d = from; d <= to + 0.01f; d += 0.2f)
                    {
                        var beside = alongX ? new Vector2(d + 0.1f, outside) : new Vector2(outside, d + 0.1f);
                        var on = alongX ? new Vector2(d + 0.1f, edge + 0.1f) : new Vector2(edge + 0.1f, d + 0.1f);
                        // the last street of the list that holds the point owns it
                        bool line = d < to - 0.1f && Layout.GroundAt(beside) != Layout.GroundKind.Street && System.Array.FindLast(Layout.Ground, o => o.Area.Contains(on)).Id == g.Id;
                        if (line && float.IsNaN(open))
                            open = d;
                        else if (!line && !float.IsNaN(open))
                        {
                            if (alongX)
                                gutter.Add(open, edge, d, edge + Wide);
                            else
                                gutter.Add(edge, open, edge + Wide, d);
                            open = float.NaN;
                        }
                    }
                }
            }
            Sheet(level, "Ground Gutter", gutter, GutterHeight, Mat("OldTown_Gutter", new Color(0.34f, 0.33f, 0.33f)));

            // it has rained: water stands in the streets and on the squares, never across an edge
            var random = new System.Random(1788);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var puddles = new Quads();
            var taken = new List<Vector3>();
            for (int i = 0; i < 1400 && taken.Count < 64; i++)
            {
                Vector2 at = new Vector2(Next(-78f, 78f), Next(-78f, 48f)), radius = new Vector2(Next(0.6f, 1.9f), Next(0.45f, 1.1f));
                Layout.GroundKind kind = Layout.GroundAt(at);
                float reach = radius.x * 1.35f + 0.45f;
                bool even = kind != Layout.GroundKind.Paving && kind != Layout.GroundKind.Lawn && !taken.Exists(t => new Vector2(t.x - at.x, t.y - at.y).magnitude < t.z + reach + 4f);
                for (int k = 0; k < 12 && even; k++)
                    even = Layout.GroundAt(at + new Vector2(Mathf.Cos(k * Mathf.PI / 6f), Mathf.Sin(k * Mathf.PI / 6f)) * reach) == kind;
                if (!even)
                    continue;
                taken.Add(new Vector3(at.x, at.y, reach));
                puddles.Blob(at, radius, 22, 0.28f, random);
            }
            Sheet(level, "Ground Puddles", puddles, PuddleHeight, Mat("OldTown_Puddle", new Color(0.42f, 0.5f, 0.56f)));

            // around the tunnel there is nothing
            var dark = new Quads();
            dark.Add(-140f, -210f, 140f, South);
            // not called Ground: it has no texture
            Sheet(level, "Chunk Darkness", dark, TunnelGround, Mat("OldTown_Darkness", new Color(0.02f, 0.025f, 0.025f)));

            // what carries: town, hall and tunnel
            GameObject floor = Group(level, "Ground Floor").gameObject;
            void Carry(Rect r, float top)
            {
                var box = floor.AddComponent<BoxCollider>();
                box.center = new Vector3(r.center.x, top - 0.5f, r.center.y);
                box.size = new Vector3(r.width, 1f, r.height);
            }
            Carry(Rect.MinMaxRect(-81f, -81.5f, 84f, 54f), 0f);
            Carry(Rect.MinMaxRect(-20.5f, 54f, 20.5f, 75f), 0f);
            Rect t = OldTownPlan.Tunnel;
            const float half = OldTownPlan.TunnelTrackWidth * 0.5f, track = OldTownPlan.TunnelTrackZ;
            Carry(Rect.MinMaxRect(t.xMin, track + half, t.xMax, t.yMax), 0f);
            Carry(Rect.MinMaxRect(t.xMin, t.yMin, t.xMax, track - half), 0f);
            Carry(Rect.MinMaxRect(t.xMin, track - half, t.xMax, track + half), Sleepers);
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

        // Invisible, all around. The facades and the city wall have boxes of their own.
        static void BuildBoundary(Transform level)
        {
            const float Tall = 16f;
            Transform root = Group(level, "Boundary");
            void Wall(string name, float x1, float z1, float x2, float z2) =>
                Block(root, "Boundary " + name, new Vector3((x1 + x2) * 0.5f, Tall * 0.5f, (z1 + z2) * 0.5f), new Vector3(x2 - x1, Tall, z2 - z1));
            Wall("N west", -84f, 53f, -30f, 54f);
            Wall("N east", 20f, 53f, 85f, 54f);
            // between the clock tower and the hall
            Wall("tower", -22.05f, 49f, -20f, 57f);
            Wall("hall", -21f, 74.1f, 21f, 75f);
            Wall("hall west", -21f, 57f, -20.4f, 75f);
            Wall("hall east", 20.4f, 54f, 21f, 75f);
            Wall("E", 83.6f, -82f, 84.6f, 54f);
            Wall("S", -82f, -82f, 85f, -80.95f);
            Wall("W", -82f, -82f, -80.95f, 54f);
            // where the streets go on without us
            Wall("tram west", -81f, -35.5f, -80f, -24.5f);
            Wall("tram east", 80f, -35.5f, 81f, -24.5f);
            Wall("gate street", -72.5f, -81f, -63.5f, -80f);
            // the tunnel
            Rect t = OldTownPlan.Tunnel;
            Wall("tunnel N", t.xMin - 1f, t.yMax, t.xMax + 1f, t.yMax + 1f);
            Wall("tunnel S", t.xMin - 1f, t.yMin - 1f, t.xMax + 1f, t.yMin);
            Wall("tunnel W", t.xMin - 1f, t.yMin, t.xMin, t.yMax);
            Wall("tunnel E", t.xMax, t.yMin, t.xMax + 1f, t.yMax);
        }

        // ----- masonry -----

        static Material WallStone(int i) => new[]
        {
            Mat("OldTown_Wall", new Color(0.62f, 0.56f, 0.47f)), Mat("OldTown_WallDark", new Color(0.49f, 0.45f, 0.39f)), Mat("OldTown_WallLight", new Color(0.74f, 0.69f, 0.58f)), Mat("OldTown_WallTile", new Color(0.65f, 0.28f, 0.18f))
        }[i];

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

        // Stones of one piece of wall, along x; the piece is turned as a whole.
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

        // The city wall runs on the side of the camera: pieces of up to 10 m that fade one by one.
        static void BuildCityWall(Transform level)
        {
            const float Longest = 10f, Thick = Layout.CityWallThick;
            Transform root = Group(level, "City Wall");
            var random = new System.Random(77);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            foreach (Layout.CityWall w in Layout.CityWalls)
            {
                float length = (w.To - w.From).magnitude;
                int count = Mathf.Max(1, Mathf.CeilToInt(length / Longest));
                float part = length / count;
                Vector2 way = (w.To - w.From) / length;
                float body = w.Height > 2f ? w.Height - 0.7f : w.Height - 0.14f;
                for (int i = 0; i < count; i++)
                {
                    var stones = new Masonry();
                    stones.Box(0, Vector3.zero, new Vector3(part, body, Thick - 0.16f));
                    stones.Box(1, Vector3.zero, new Vector3(part, 0.35f, Thick - 0.02f));
                    stones.Box(2, Vector3.up * body, new Vector3(part, 0.14f, Thick));
                    if (w.Height > 2f)
                    {
                        // battlements, a few of them worn down
                        int teeth = Mathf.Max(1, Mathf.RoundToInt(part / 1.7f));
                        for (int k = 0; k < teeth; k++)
                        {
                            float x = -part * 0.5f + part * (k + 0.5f) / teeth, high = random.NextDouble() < 0.2 ? Next(0.12f, 0.3f) : 0.48f;
                            stones.Box(0, new Vector3(x, body + 0.14f, 0f), new Vector3(0.95f, high, Thick - 0.2f));
                            if (high > 0.4f)
                                stones.Box(2, new Vector3(x, body + 0.14f + high, 0f), new Vector3(1.03f, 0.08f, Thick - 0.1f));
                        }
                    }
                    // single stones that stand out of the plaster, on both faces
                    for (int k = 0; k < part * 1.1f; k++)
                    {
                        float wide = Next(0.34f, 0.7f), high = Next(0.18f, 0.27f);
                        var foot = new Vector3(Next(-part * 0.5f + 0.4f, part * 0.5f - 0.4f), 0.4f + 0.31f * random.Next(0, Mathf.Max(1, Mathf.FloorToInt((body - 0.65f) / 0.31f))), 0f);
                        stones.Box(random.Next(1, 3), foot, new Vector3(wide, high, Thick - 0.16f + 0.05f + 0.003f * (k % 9)));
                    }
                    Vector2 at = w.From + way * (part * (i + 0.5f));
                    GameObject piece = stones.Lay(root, $"City Wall {at.x:0} {at.y:0}", new Vector3(at.x, 0f, at.y), w.AlongX ? 0f : 90f);
                    var box = piece.AddComponent<BoxCollider>();
                    box.center = new Vector3(0f, w.Height * 0.5f, 0f);
                    box.size = new Vector3(part, w.Height, Thick);
                    SuburbsGeometry.NotWalkable(piece);
                }
            }
        }

        // The strong rooms: three walls and a roof with an edge of tiles. The leaf and what the clock or the power gives come from
        // the mechanics.
        static void BuildVaults(Transform level)
        {
            const float T = Layout.VaultWall, H = Layout.VaultHeight;
            Transform root = Group(level, "Vaults");
            foreach (Layout.Vault v in Layout.Vaults())
            {
                float wide = v.Width + T * 2f, side = v.Width * 0.5f + T * 0.5f, deep = v.Depth, back = deep + T;
                Transform vault = Group(root, "Vault " + v.Id);
                vault.SetPositionAndRotation(v.Door, Quaternion.Euler(0f, v.Yaw, 0f));
                var walls = new Masonry();
                var colliders = new List<(Vector3 center, Vector3 size)>();
                void Wall(Vector3 foot, Vector3 size)
                {
                    walls.Box(0, foot, size);
                    walls.Box(1, foot, new Vector3(size.x + 0.06f, 0.4f, size.z + 0.06f));
                    colliders.Add((foot + Vector3.up * (size.y * 0.5f), size));
                }
                foreach (float s in new[] { -side, side })
                {
                    Wall(new Vector3(s, 0f, deep * 0.5f), new Vector3(T, H, deep));
                    // corner stones beside the opening
                    for (int k = 0; k < 6; k++)
                        walls.Box(2, new Vector3(s, 0.45f + k * 0.48f, 0.12f + k % 2 * 0.06f), new Vector3(T + 0.08f, 0.4f, 0.34f + k % 2 * 0.12f));
                }
                Wall(new Vector3(0f, 0f, deep + T * 0.5f), new Vector3(wide, H, T));
                walls.Box(2, new Vector3(0f, H - 0.16f, 0.1f), new Vector3(wide + 0.1f, 0.2f, 0.36f));
                GameObject body = walls.Lay(vault, "Walls", v.Door, v.Yaw);
                foreach ((Vector3 center, Vector3 size) in colliders)
                {
                    Transform box = Group(body.transform, "Wall");
                    box.localPosition = center;
                    box.gameObject.AddComponent<BoxCollider>().size = size;
                    SuburbsGeometry.NotWalkable(box.gameObject);
                }
                // on its own: it goes while somebody is inside, and nothing below it is lost
                var roof = new Masonry();
                roof.Box(1, new Vector3(0f, H, back * 0.5f), new Vector3(wide + 0.1f, 0.14f, back + 0.1f));
                for (int k = 0; k < 4; k++)
                    roof.Box(3, new Vector3(0f, H + 0.14f + k * 0.11f, back * 0.5f + k * 0.09f), new Vector3(wide + 0.36f - k * 0.5f, 0.11f, back + 0.3f - k * 0.18f));
                roof.Lay(vault, "Roof", v.Door, v.Yaw);
            }
        }

        // ----- the tunnel -----

        // Pieces of 8 m side by side. The floor that carries and the walls that hold are boxes of ours (BuildGround,
        // BuildBoundary), so the tunnel can be walked in without any model.
        static void PlaceTunnel(Transform level)
        {
            Transform root = Group(level, "Tunnel");
            Rect t = OldTownPlan.Tunnel;
            float middle = t.center.y, platform = (t.height - OldTownPlan.TunnelTrackWidth) * 0.25f + OldTownPlan.TunnelTrackWidth * 0.5f;
            void Piece(string model, float x, float z, float yaw)
            {
                GameObject placed = Place(model, Layout.At(x, z) + Vector3.up * TunnelDrop, yaw, root);
                // they would lie on the floor or in the walls we have already
                foreach (Collider c in placed.GetComponentsInChildren<Collider>(true))
                {
                    bool flat = Walked.Any(c.name.StartsWith), edge = c.bounds.max.z > t.yMax - 0.05f || c.bounds.min.z < t.yMin + 0.05f || c.bounds.min.y > 2.2f;
                    if (flat || edge)
                        Object.DestroyImmediate(c);
                }
                ClipScan.Note("building", placed);
                Settle(placed, false);
                DepotFold.Merge(placed, r => DepotFold.Under(r.transform, placed.transform, DepotFold.Roof) ? DepotFold.Roof : "Chunk Tunnel", StorePiece);
                placed.AddComponent<CameraRig.FadeGroup>();
            }

            for (float x = t.xMin + 4f; x < t.xMax; x += 8f)
            {
                Piece("Town_Tunnel_8", x, middle, 0f);
                Piece("Town_Platform_8", x, middle + platform, 0f);
                Piece("Town_Platform_8", x, middle - platform, 180f);
            }
            Piece("Town_Tunnel_End", t.xMin - 0.5f, middle, 0f);
            Piece("Town_Tunnel_End", t.xMax + 0.5f, middle, 180f);
        }

        // ----- what stays free -----

        // Nothing that breaks is put into the way of tram and float, before doors, stairs, vaults and exits, under the ends of
        // the ways or into the hall (DestructibleScatter).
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

            for (int i = 1; i < Layout.FloatCourse.Length; i++)
                Line(Layout.FloatCourse[i - 1], Layout.FloatCourse[i], Layout.FloatLane * 0.5f + 0.9f);
            Line(Layout.At(-80f, Layout.TramNorthZ), Layout.At(80f, Layout.TramNorthZ), 2.6f);
            Line(Layout.At(OldTownPlan.Tunnel.xMin, OldTownPlan.TunnelTrackZ), Layout.At(OldTownPlan.Tunnel.xMax, OldTownPlan.TunnelTrackZ), OldTownPlan.TunnelTrackWidth * 0.5f + 0.6f);
            foreach (OldTownPlan.House h in OldTownPlan.Houses)
            {
                Keep(Layout.SouthDoor(h), 1.8f);
                Keep(Layout.NorthDoor(h), 1.8f);
            }
            foreach (OldTownPlan.TunnelStair s in OldTownPlan.Stairs)
            {
                Keep(s.Town, 2.6f);
                Keep(s.Below, 2.6f);
            }
            foreach (Layout.Vault v in Layout.Vaults())
            {
                Keep(v.Inside(0f, -1.2f), 2f);
                Keep(v.Inside(0f, 1.4f), 2.2f);
            }
            foreach (OldTownPlan.Link link in OldTownPlan.Links)
                foreach (Vector3 end in new[] { link.From, link.To })
                    Keep(end, 2.2f);
            foreach (ValeriaLayout.Exit e in Layout.Exits)
                Keep(Layout.ExitPosition(e), 3f);
            foreach (Vector2 start in Layout.PlayerStarts)
                Keep(Layout.At(start.x, start.y), 2.5f);
            Keep(Layout.FindEvent("falling_hand").Position, 3.5f);
            for (float x = OldTownPlan.Arena.xMin; x <= OldTownPlan.Arena.xMax; x += 6f)
                for (float z = OldTownPlan.Arena.yMin; z <= OldTownPlan.Arena.yMax; z += 6f)
                    Keep(Layout.At(x, z), 4.8f);
        }
    }
}
