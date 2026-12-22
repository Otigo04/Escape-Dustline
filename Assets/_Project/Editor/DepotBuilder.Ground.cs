using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Layout = Dustline.Raid.DepotLayout;
using Road = Dustline.Raid.SuburbsLayout.Road;

namespace Dustline.EditorTools
{
    // The ground of Tungelheim Depot: yards, roads, ballast, sleepers and rails, crossings, puddles and oil, the
    // platforms, and the woods around it.
    public static partial class DepotBuilder
    {
        // The layers of the ground. Two that meet are 2 mm apart, closer ones flicker: yards, verge 0.012, paths 0.014 and
        // streets 0.016 (SuburbsGeometry), the marks of GroundDetail (HeightOf: 0.018, 0.02, 0.024), ballast, water, oil, tram.
        const float YardHeight = 0.007f, PatchHeight = 0.0095f, RingHeight = 0.0117f, BallastHeight = 0.022f, WetHeight = 0.026f, OilHeight = 0.028f, TramHeight = 0.031f;
        const float RailGauge = 0.76f, SleeperEvery = 0.8f, RailChunk = 44f, VergeWidth = 1f;

        static void BuildGround(Transform level)
        {
            float size = Layout.Half * 2f + 4f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Ground";
            go.transform.SetParent(level, false);
            go.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            go.transform.localScale = new Vector3(size, 0.2f, size);
            go.GetComponent<Renderer>().sharedMaterial = Mat("Depot_Meadow", new Color(0.32f, 0.38f, 0.27f));
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);

            foreach (SuburbsLayout.Patch patch in Layout.Patches)
                Quad(level, "Ground " + patch.Id, patch.Area, Layout.LowPatch(patch) ? YardHeight : PatchHeight, PatchMaterial(patch.Id));
            // the roundhouse stands on gravel; cobbles where the engines are turned, a dark ring along the gates
            var middle = new Vector2(DepotPlan.Turntable.x, DepotPlan.Turntable.z);
            Disc(level, "roundhouse", middle, 22.5f, YardHeight, Gravel());
            Disc(level, "roundhouse yard", middle, DepotPlan.ArenaRadius - 1.6f, PatchHeight, Mat("Depot_Yard", new Color(0.45f, 0.43f, 0.41f)));
            RoadMesh.Ring(middle, DepotPlan.TurntableRadius, DepotPlan.TurntableRadius + 1.6f, 48, out Vector3[] v, out int[] t);
            Flat(level, "Ground roundhouse ring", v, t, RingHeight, Gravel());

            SuburbsGeometry.BuildRoads(level, Layout.Roads, Layout.Patches, Layout.Half, ground,
                Mat("Depot_Verge", new Color(0.42f, 0.41f, 0.36f)), Mat("Depot_Road", new Color(0.24f, 0.25f, 0.28f)),
                Dirt(), Mat("Depot_Square", new Color(0.55f, 0.5f, 0.44f)), "Verge", 1.4f);
            Wet(level);
        }

        static Material Gravel() => Mat("Depot_Gravel", new Color(0.4f, 0.38f, 0.37f));
        static Material Dirt() => Mat("Depot_Dirt", new Color(0.4f, 0.34f, 0.28f));

        static Material PatchMaterial(string id)
        {
            switch (id)
            {
                case "forecourt": return Mat("Depot_Asphalt", new Color(0.27f, 0.28f, 0.31f));
                case "goods_yard":
                case "goods_apron": return Mat("Depot_Yard", new Color(0.45f, 0.43f, 0.41f));
                case "coal_yard": return Mat("Depot_Coal", new Color(0.16f, 0.16f, 0.18f));
                case "gardens": return Mat("Depot_Garden", new Color(0.33f, 0.27f, 0.2f));
                case "platform_side": return Mat("Depot_Tiles", new Color(0.62f, 0.66f, 0.62f));
                case "station_place":
                case "square":
                case "pub_yard": return Mat("Depot_Square", new Color(0.55f, 0.5f, 0.44f));
                default: return Gravel();
            }
        }

        static void Disc(Transform level, string name, Vector2 at, float radius, float height, Material material)
        {
            RoadMesh.Disc(at, radius, 48, out Vector3[] v, out int[] t);
            Flat(level, "Ground " + name, v, t, height, material);
        }

        static void Quad(Transform level, string name, Rect area, float height, Material material)
        {
            RoadMesh.Strip(new[] { new Vector2(area.center.x, area.yMin), new Vector2(area.center.x, area.yMax) }, area.width, out Vector3[] v, out int[] t);
            Flat(level, name, v, t, height, material);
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

        // It has rained: puddles in the yards, on the roads and between the sidings, oil where the engines stood.
        static void Wet(Transform level)
        {
            var random = new System.Random(DepotDressing.Seed + 1);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var water = new List<GroundSpot>();
            var oil = new List<GroundSpot>();
            List<DepotCheck.Box> solids = DepotCheck.Solids();
            void Add(List<GroundSpot> spots, Vector2 at, float yaw, float small, float big)
            {
                float size = Next(small, big), length = size * Next(1.2f, 1.8f), reach = length * 0.55f;
                if (Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.y)) > Layout.Half - 2f || Covered(new Vector3(at.x, 0f, at.y), reach) || Layout.ToTrack(at) < Layout.BallastWidth * 0.5f + reach ||
                    solids.Any(b => b.Distance(at) < reach * 0.6f) || water.Concat(oil).Any(s => (s.Position - at).magnitude < s.Size.y * 0.55f + reach))
                    return;
                spots.Add(new GroundSpot(GroundMark.Puddle, at, spots == oil ? OilHeight : WetHeight, yaw, new Vector2(size, length), random.Next()));
            }

            foreach (SuburbsLayout.Patch patch in Layout.Patches)
            {
                if (patch.Id == "gardens" || patch.Id == "platform_side")
                    continue;
                Rect a = patch.Area;
                for (int i = Mathf.RoundToInt(a.width * a.height / 55f); i > 0; i--)
                    Add(i % 4 == 0 ? oil : water, new Vector2(Next(a.xMin + 1f, a.xMax - 1f), Next(a.yMin + 1f, a.yMax - 1f)), Next(0f, 180f), 0.7f, 2f);
            }
            // along the wheels of the roads
            foreach (Road road in Layout.Roads)
                for (float d = Next(4f, 10f); d < road.Length; d += Next(8f, 17f))
                {
                    road.Sample(d, out Vector2 at, out Vector2 way);
                    float side = (random.Next(2) * 2 - 1) * road.HalfWidth * Next(0.25f, 0.55f);
                    Add(water, at + new Vector2(way.y, -way.x) * side, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, 0.5f, 1.2f);
                }
            var middle = new Vector2(DepotPlan.Turntable.x, DepotPlan.Turntable.z);
            for (int i = 0; i < 26; i++)
            {
                float angle = Next(0f, 360f) * Mathf.Deg2Rad, far = Next(DepotPlan.TurntableRadius + 1.6f, DepotPlan.ArenaRadius - 1f);
                Add(i % 2 == 0 ? oil : water, middle + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * far, Next(0f, 180f), 0.7f, 1.8f);
            }
            Lay(level, "Ground Puddles", water, Mat("Depot_Puddle", new Color(0.24f, 0.3f, 0.36f)));
            Lay(level, "Ground Oil", oil, Mat("Depot_Oil", new Color(0.09f, 0.09f, 0.1f), 0.55f));
        }

        static void Lay(Transform level, string name, List<GroundSpot> spots, Material material)
        {
            if (spots.Count == 0)
                return;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (GroundSpot spot in spots)
                Pool(spot, vertices, triangles);
            Flat(level, name, vertices.ToArray(), triangles.ToArray(), 0f, material);
        }

        // A round, slightly uneven rim: water does not lie in splinters.
        static void Pool(GroundSpot spot, List<Vector3> vertices, List<int> triangles)
        {
            const int Corners = 24;
            var random = new System.Random(spot.Seed);
            float a = (float)random.NextDouble() * Mathf.PI * 2f, b = (float)random.NextDouble() * Mathf.PI * 2f;
            int middle = vertices.Count;
            vertices.Add(new Vector3(spot.Position.x, spot.Height, spot.Position.y));
            for (int i = 0; i < Corners; i++)
            {
                float t = -i * Mathf.PI * 2f / Corners, r = 0.46f + 0.05f * Mathf.Sin(2f * t + a) + 0.035f * Mathf.Sin(3f * t + b);
                Vector2 p = spot.Position + Layout.Turn(new Vector2(Mathf.Cos(t) * spot.Size.x, Mathf.Sin(t) * spot.Size.y) * r, spot.Yaw);
                vertices.Add(new Vector3(p.x, spot.Height, p.y));
                triangles.AddRange(new[] { middle, middle + 1 + i, middle + 1 + (i + 1) % Corners });
            }
        }

        // ----- rails -----

        // Every line gets ballast, sleepers and rails up to DepotPlan.RailTop, without collision. Where a road crosses,
        // planks lie between the rails instead; the tram runs in the street and is only two bright lines.
        static void BuildRails(Transform level)
        {
            Material wood = Mat("Depot_Sleeper", new Color(0.24f, 0.19f, 0.15f)), steel = Mat("Depot_Rail", new Color(0.5f, 0.5f, 0.52f)), planks = Mat("Depot_Planks", new Color(0.36f, 0.28f, 0.2f));
            var chunks = new Dictionary<(int, int), Dictionary<Material, List<CombineInstance>>>();
            Mesh cube = CubeMesh();
            void Box(Material material, Vector2 at, float y, float yaw, Vector3 size)
            {
                var key = (Mathf.FloorToInt(at.x / RailChunk), Mathf.FloorToInt(at.y / RailChunk));
                if (!chunks.TryGetValue(key, out var parts))
                    chunks[key] = parts = new Dictionary<Material, List<CombineInstance>>();
                if (!parts.TryGetValue(material, out var list))
                    parts[material] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(new Vector3(at.x, y, at.y), Quaternion.Euler(0f, yaw, 0f), size) });
            }

            var ballast = new List<Vector3>();
            var faces = new List<int>();
            foreach (Layout.Track track in Layout.Tracks)
            {
                float height = track.Tram ? TramHeight : 0.1f, y = track.Tram ? TramHeight * 0.5f : DepotPlan.RailTop - height * 0.5f;
                foreach (float s in new[] { -RailGauge, RailGauge })
                {
                    // the rail itself, not the middle of the track moved aside: no gaps on the outside of a curve
                    RoadMesh.Strip(track.Points, RailGauge * 2f, out Vector3[] edges, out _);
                    for (int i = 1; i < track.Points.Length; i++)
                    {
                        int side = s < 0f ? 0 : 1;
                        Vector2 a = new Vector2(edges[i * 2 - 2 + side].x, edges[i * 2 - 2 + side].z), b = new Vector2(edges[i * 2 + side].x, edges[i * 2 + side].z), way = (b - a).normalized;
                        // in pieces, so a long line is not drawn as a whole
                        int cuts = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / RailChunk));
                        for (int k = 0; k < cuts; k++)
                            Box(steel, Vector2.Lerp(a, b, (k + 0.5f) / cuts), y, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, new Vector3(0.09f, height, Vector2.Distance(a, b) / cuts + 0.03f));
                    }
                }
                if (track.Tram)
                    continue;

                var run = new List<Vector2>();
                void Pour(bool roundEnd)
                {
                    if (run.Count > 1)
                    {
                        RoadMesh.Strip(run.ToArray(), Layout.BallastWidth, false, roundEnd, out Vector3[] v, out int[] t);
                        faces.AddRange(t.Select(x => x + ballast.Count));
                        ballast.AddRange(v);
                    }
                    run.Clear();
                }
                bool crossing = false;
                // the ballast reaches up to the first plank, no strip of grass between them
                void Edge(float d)
                {
                    track.Line.Sample(Mathf.Clamp(d, 0f, track.Line.Length), out Vector2 at, out _);
                    if (run.Count == 0 || (run[run.Count - 1] - at).sqrMagnitude > 0.0025f)
                        run.Add(at);
                }
                for (float d = 0f; ; d += SleeperEvery)
                {
                    bool last = d >= track.Line.Length;
                    track.Line.Sample(Mathf.Min(d, track.Line.Length), out Vector2 at, out Vector2 way);
                    float yaw = Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
                    if (Layout.Roads.Any(r => r.DistanceTo(at) < r.HalfWidth + 0.5f))
                    {
                        if (run.Count > 0)
                            Edge(d - SleeperEvery * 0.5f);
                        Pour(false);
                        crossing = true;
                        // a hand lower than the rails
                        Box(planks, at, 0.045f, yaw, new Vector3(RailGauge * 2f - 0.3f, 0.09f, SleeperEvery - 0.06f));
                        foreach (float s in new[] { -1.12f, 1.12f })
                            Box(planks, at + new Vector2(way.y, -way.x) * s, 0.045f, yaw, new Vector3(0.46f, 0.09f, SleeperEvery - 0.06f));
                    }
                    else
                    {
                        if (crossing)
                            Edge(d - SleeperEvery * 0.5f);
                        crossing = false;
                        Edge(d);
                        Box(wood, at, 0.035f, yaw, new Vector3(2.4f, 0.05f, 0.27f));
                    }
                    if (last)
                        break;
                }
                Pour(true);
            }
            Flat(level, "Ground ballast", ballast.ToArray(), faces.ToArray(), BallastHeight, Mat("Depot_Ballast", new Color(0.365f, 0.353f, 0.34f)));

            Transform root = Group(level, "Rails");
            foreach (var chunk in chunks.OrderBy(c => c.Key))
            {
                Mesh rails = SuburbsPalette.Flatten($"Chunk Rails {chunk.Key.Item1} {chunk.Key.Item2}", chunk.Value);
                StoreGround(rails);
                DepotFold.Show(root, rails, SuburbsPalette.Material, ShadowCastingMode.Off);
            }
        }

        static Mesh CubeMesh()
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh mesh = cube.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(cube);
            return mesh;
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
                Hide(SuburbsGeometry.Slab(level, "Boundary_" + name, x, z, sx, sz, 4f, Mat("Depot_StandIn", new Color(0.55f, 0.55f, 0.56f))));
        }

        // Nothing that breaks is put on the lines (DestructibleScatter): a crate on the rails would stop no train.
        static void KeepTracksFree(Transform level)
        {
            Transform root = Group(level, "Keep Free");
            void Keep(Vector2 at, float radius)
            {
                var go = new GameObject("Keep Free");
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(at.x, 0f, at.y);
                var blocker = new SerializedObject(go.AddComponent<ScatterBlocker>());
                blocker.FindProperty("radius").floatValue = radius;
                blocker.ApplyModifiedPropertiesWithoutUndo();
            }

            foreach (Layout.Track track in Layout.Tracks)
            {
                if (track.Tram || track.Id.StartsWith("stall_"))
                    continue;
                for (float d = 0f; d < track.Line.Length; d += 4f)
                {
                    track.Line.Sample(d, out Vector2 at, out _);
                    if (Mathf.Abs(at.x) < Layout.Half)
                        Keep(at, 3f);
                }
            }
            // the circle of the Switchman, and where a train may tip over
            Keep(new Vector2(DepotPlan.Turntable.x, DepotPlan.Turntable.z), DepotPlan.ArenaRadius + 1f);
            for (float x = DepotWreck.Area.xMin; x <= DepotWreck.Area.xMax; x += 5f)
                Keep(new Vector2(x, DepotWreck.Area.center.y), 5.5f);
        }

        // ----- platforms -----

        // Platforms, ramps and the boards into the carriages. The colliders come from the layout, so what one walks on is
        // exactly what DepotCheck knows; the models are only what one sees.
        static void BuildFloors(Transform level)
        {
            Transform root = Group(level, "Platforms");
            foreach (Layout.Floor f in Layout.Floors)
            {
                // "Floor": the OcclusionFader leaves it alone
                var go = new GameObject("Floor " + f.Id);
                go.transform.SetParent(root, false);
                var middle = new Vector3(f.Area.center.x, 0f, f.Area.center.y);

                var walk = new GameObject("Walk");
                walk.transform.SetParent(go.transform, false);
                var box = walk.AddComponent<BoxCollider>();
                if (f.Ramp)
                {
                    float rise = f.East - f.West, angle = Mathf.Atan2(rise, f.Area.width) * Mathf.Rad2Deg;
                    Quaternion turn = Quaternion.Euler(0f, 0f, angle);
                    box.size = new Vector3(new Vector2(f.Area.width, rise).magnitude, 0.3f, f.Area.height);
                    walk.transform.SetPositionAndRotation(middle + Vector3.up * (f.West + f.East) * 0.5f - turn * Vector3.up * 0.15f, turn);
                }
                else
                {
                    float thick = f.Board ? 0.12f : f.East;
                    box.size = new Vector3(f.Area.width, thick, f.Area.height);
                    walk.transform.position = middle + Vector3.up * (f.East - thick * 0.5f);
                }

                if (f.Id.StartsWith("gangway"))
                    Look("Nordstern_Gangway", new Vector3(middle.x, DepotPlan.RailTop, NordsternZ), 270f, 1f, go.transform, true);
                else if (f.Board)
                    // on the floor of the carriage, not in it
                    Plank(middle + Vector3.up * (f.East - 0.045f), new Vector3(f.Area.width, 0.12f, f.Area.height), go.transform);
                else if (f.Ramp)
                    // its high end is at -x
                    Look("Depot_PlatformRamp", middle, f.West > f.East ? 0f : 180f, 1f, go.transform, false);
                else
                {
                    const float Length = 12f;
                    int pieces = Mathf.Max(1, Mathf.RoundToInt(f.Area.width / Length));
                    for (int i = 0; i < pieces; i++)
                        Look("Depot_Platform", new Vector3(f.Area.xMin + (i + 0.5f) * f.Area.width / pieces, 0f, middle.z), 0f, f.Area.width / pieces / Length, go.transform, false);
                }
                DepotFold.Merge(go, _ => "Floor " + f.Id, StorePiece);
            }
        }

        // the middle of the track the Nordstern stands on
        const float NordsternZ = 66f;

        // The model without its colliders, or with those of its sides; stretched along x.
        static void Look(string piece, Vector3 at, float yaw, float stretch, Transform parent, bool sides)
        {
            GameObject placed = Place(piece, at, yaw, parent);
            foreach (Collider c in placed.GetComponentsInChildren<Collider>(true))
                if (!c.name.StartsWith("COL_"))
                    Object.DestroyImmediate(c);
                else if (!sides || !c.name.StartsWith("COL_Side"))
                    Object.DestroyImmediate(c.gameObject);
            // around the model, which has the axes of its import
            var holder = new GameObject(piece);
            holder.transform.SetParent(parent, false);
            holder.transform.position = at;
            placed.transform.SetParent(holder.transform, true);
            holder.transform.localScale = new Vector3(stretch, 1f, 1f);
        }

        static void Plank(Vector3 at, Vector3 size, Transform parent)
        {
            GameObject plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(plank.GetComponent<Collider>());
            plank.name = "Board";
            plank.transform.SetParent(parent, false);
            plank.transform.position = at;
            plank.transform.localScale = size;
            plank.GetComponent<Renderer>().sharedMaterial = Mat("Depot_Planks", new Color(0.36f, 0.28f, 0.2f));
        }

        // ----- detail -----

        // under a building, a platform, the stalls or the turntable
        static bool Covered(Vector3 p, float by)
        {
            var flat = new Vector2(p.x, p.z);
            foreach (Layout.Structure s in Layout.Structures)
                if (s.Inside(p, by))
                    return true;
            foreach (Layout.Floor f in Layout.Floors)
                if (new Rect(f.Area.xMin - by, f.Area.yMin - by, f.Area.width + by * 2f, f.Area.height + by * 2f).Contains(flat))
                    return true;
            return Layout.InStalls(flat, by) || (flat - new Vector2(DepotPlan.Turntable.x, DepotPlan.Turntable.z)).magnitude < DepotPlan.TurntableRadius + by;
        }

        // tongues of grass over the edges, ruts, cracks, tufts (GroundDetail), in the colors of this map
        static void BuildGroundDetail(Transform level)
        {
            var doors = new List<(Vector3, Vector3)>();
            foreach (Layout.Structure s in Layout.Structures)
                if (s.Floor <= 0f)
                    for (int i = 0; i < s.Doors.Length; i++)
                        doors.Add((s.Door(i), s.Front(i)));
            List<PropSpot> props = DepotDressing.Generate();
            foreach (ValeriaLayout.Prop p in Layout.Props)
                if (p.Variant == null)
                    props.Add(new PropSpot(p.Piece, p.Position, p.Yaw));
            var map = new GroundDetail.Map
            {
                Half = Layout.Half, Roads = Layout.Roads, Patches = Layout.Patches, Doors = doors, Props = props, Frame = 0.7f, Tufts = 0.6f,
                Covered = (p, by) => Covered(p, by) || Layout.ToTrack(new Vector2(p.x, p.z)) < Layout.BallastWidth * 0.5f + by ||
                                     new Vector2(p.x - DepotPlan.Turntable.x, p.z - DepotPlan.Turntable.z).magnitude < 22.5f + by,
            };
            var marks = new List<GroundSpot>();
            foreach (GroundSpot spot in GroundDetail.Generate(map, DepotDressing.Seed))
                if (Shows(spot))
                    marks.Add(new GroundSpot(spot.Mark, spot.Position, HeightOf(spot), spot.Yaw, spot.Size, spot.Seed));
            GroundDetailBuilder.Build(level, marks, true, StoreGround);
            foreach (MeshRenderer r in level.Find("Ground Detail").GetComponentsInChildren<MeshRenderer>())
                if (r.sharedMaterial != null && r.sharedMaterial.name == "Valeria_Meadow")
                    r.sharedMaterial = Mat("Depot_Meadow", new Color(0.32f, 0.38f, 0.27f));
                else if (r.sharedMaterial != null && r.sharedMaterial.name == "Valeria_Dirt")
                    r.sharedMaterial = Dirt();
        }

        // GroundDetail trims every yard and way with grass, also where a building or a track lies over the edge: green cracks
        // in the ballast, grass on the floor of the bakery. The puddles are our own (Wet), and ruts end before a street.
        static bool Shows(GroundSpot spot)
        {
            if (spot.Mark == GroundMark.Tuft || spot.Mark == GroundMark.TuftDry)
                return true;
            float half = spot.Mark == GroundMark.Rut ? spot.Size.y * 0.5f : 0.35f;
            if (spot.Mark == GroundMark.Puddle || Covered(new Vector3(spot.Position.x, 0f, spot.Position.y), 0.35f) || Layout.ToTrack(spot.Position) < Layout.BallastWidth * 0.5f + half)
                return false;
            // a mark of a yard is as high as the verge of a way
            if (InYard(spot) && Layout.Roads.Any(r => r.DistanceTo(spot.Position) < r.HalfWidth + VergeWidth + spot.Size.y * 0.5f))
                return false;
            return spot.Mark != GroundMark.Rut || !Layout.Roads.Any(r => r.Kind == RoadKind.Street && r.DistanceTo(spot.Position) < r.HalfWidth + half);
        }

        // earth and mud in a field, grass in a bed: GroundDetail gives them this height
        static bool InYard(GroundSpot spot) => Mathf.Abs(spot.Height - 0.0115f) < 0.0003f;

        // The heights of GroundDetail are for the layers of Suburbs, some of them 1 mm from ours.
        static float HeightOf(GroundSpot spot)
        {
            bool field = InYard(spot);
            switch (spot.Mark)
            {
                case GroundMark.Tuft:
                case GroundMark.TuftDry: return spot.Height;
                case GroundMark.Dirt: return field ? (Layout.Patches.Any(p => p.Kind == PatchKind.Garden && p.Area.Contains(spot.Position)) ? 0.0137f : 0.0093f) : spot.Height < 0.0115f ? 0.0045f : 0.018f;
                case GroundMark.Repair: return 0.018f;
                case GroundMark.GrassLight:
                case GroundMark.GrassDark: return field ? 0.0117f : 0.02f;
                case GroundMark.Rut: return 0.02f;
                case GroundMark.Mud: return field ? 0.0117f : 0.024f;
                default: return 0.024f;
            }
        }

        const float ForestEnd = 118f, TreeSpacing = 3.6f, ForestChunk = 20f;

        // Woods around the depot, merged per patch, without shadows; low on the camera side.
        static void PlantForest(Transform level)
        {
            var pine = AssetDatabase.LoadAssetAtPath<GameObject>(SuburbsKit.PathOf("Tree_Pine"));
            if (pine == null)
            {
                notes.Add("no model for Tree_Pine, no forest");
                return;
            }
            MeshRenderer[] parts = pine.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.name.StartsWith("COL_")).ToArray();

            float start = Layout.Half + 1.6f;
            var chunks = new Dictionary<(int, int), Dictionary<Material, List<CombineInstance>>>();
            var random = new System.Random(DepotDressing.Seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            int steps = Mathf.CeilToInt(2f * ForestEnd / TreeSpacing);
            for (int i = 0; i <= steps; i++)
            for (int j = 0; j <= steps; j++)
            {
                float x = -ForestEnd + i * TreeSpacing + Next(-0.9f, 0.9f), z = -ForestEnd + j * TreeSpacing + Next(-0.9f, 0.9f);
                var flat = new Vector2(x, z);
                // roads and rails run on through the trees
                if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < start || Layout.Roads.Any(r => r.DistanceTo(flat) < r.HalfWidth + 3f) || Layout.Tracks.Any(l => l.DistanceTo(flat) < 3.4f))
                    continue;
                float height = Next(5f, 8.5f), nearSide = Mathf.Max(-x, -z) - start;
                if (nearSide > 0f && Mathf.Max(x, z) < start)
                    height = Mathf.Min(height, 1.2f + nearSide * 0.9f);
                Matrix4x4 place = Matrix4x4.TRS(new Vector3(x, 0f, z), Quaternion.Euler(0f, Next(0f, 360f), 0f), Vector3.one * (height / 6.5f)) *
                                  Matrix4x4.Rotate(pine.transform.rotation);
                var key = (Mathf.FloorToInt(x / ForestChunk), Mathf.FloorToInt(z / ForestChunk));
                if (!chunks.TryGetValue(key, out var byMaterial))
                    chunks[key] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                foreach (MeshRenderer part in parts)
                    DepotFold.Collect(byMaterial, part, part.GetComponent<MeshFilter>().sharedMesh, place * pine.transform.worldToLocalMatrix * part.transform.localToWorldMatrix);
            }

            Transform root = Group(level, "Forest");
            foreach (var pair in chunks)
            {
                Mesh mesh = SuburbsPalette.Flatten($"Forest {pair.Key.Item1} {pair.Key.Item2}", pair.Value);
                StoreGround(mesh);
                DepotFold.Show(root, mesh, SuburbsPalette.Material, ShadowCastingMode.Off);
            }

            var floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            floor.name = "Forest Floor";
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.transform.SetParent(root, false);
            floor.transform.SetPositionAndRotation(new Vector3(0f, -0.05f, 0f), Quaternion.Euler(90f, 0f, 0f));
            floor.transform.localScale = new Vector3(ForestEnd * 2f + 60f, ForestEnd * 2f + 60f, 1f);
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/ForestFloor.mat");
            if (material != null)
                floor.GetComponent<MeshRenderer>().sharedMaterial = material;
            floor.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
