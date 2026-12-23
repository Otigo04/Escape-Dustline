using Dustline.Raid;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // The ground of Tungelheim Suburbs: grass with patches (square, parking lots, gardens, field), road and path bands
    // with curbs, the blockers, the invisible edge, and the greybox walls and boxes everything falls back to.
    // Ground meshes are named "Ground ..." so the OcclusionFader leaves them alone; only the base slab has a collider.
    public static class SuburbsGeometry
    {
        public const string MaterialFolder = "Assets/_Project/Art/Materials/Suburbs";
        const string RoadMeshAsset = "Assets/_Project/Art/Models/Suburbs/Generated/SuburbsGround.asset";
        public const float WallThickness = 0.3f;

        static Dustline.Raid.SuburbsMeshStore groundStore;

        public static void BuildGround(Transform level)
        {
            float size = SuburbsLayout.Half * 2f + 4f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Ground";
            go.transform.SetParent(level, false);
            go.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            go.transform.localScale = new Vector3(size, 0.2f, size);
            go.GetComponent<Renderer>().sharedMaterial = Material("Ground_Grass", new Color(0.42f, 0.47f, 0.26f));
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);

            groundStore = SuburbsAssetStore.Create(RoadMeshAsset);

            foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
                Quad(level, "Ground Garden " + plot.Id, plot.Area, 0.006f, Material("Ground_Garden", new Color(0.47f, 0.55f, 0.28f)));

            // the square, the parking lots and the schoolyard lie on top of the roads: a road that ends on them ends
            // under their clean edge instead of with a slanted cut
            foreach (SuburbsLayout.Patch patch in SuburbsLayout.Patches)
                // grass and fields lie under the ways that cross them (park, allotments)
                Quad(level, "Ground " + patch.Id, patch.Area, patch.Kind == PatchKind.Garden || patch.Kind == PatchKind.Field ? 0.01f : 0.02f, PatchMaterial(patch.Kind));

            BuildRoads(level, SuburbsLayout.Roads, SuburbsLayout.Patches, SuburbsLayout.Half, groundStore,
                Material("Ground_Curb", new Color(0.62f, 0.6f, 0.55f)), Material("Ground_Asphalt", new Color(0.29f, 0.29f, 0.3f)),
                Material("Ground_Dirt", new Color(0.55f, 0.45f, 0.32f)), Material("Ground_Sidewalk", new Color(0.56f, 0.54f, 0.5f)), "Curb", 0.8f);

            AssetDatabase.SaveAssets();
        }

        // Streets (a frame band, frame meters wider: the curb in Suburbs, the verge in Valeria; a road WithVerge gets a verge
        // of its own width) and asphalt, paths (dirt), raised sidewalks with their curb, turning circles. A band end
        // inside the map is round (no blunt rectangle where a way meets a square, a yard or another way); an end at the
        // edge runs on straight into the forest.
        public static void BuildRoads(Transform level, SuburbsLayout.Road[] roads, SuburbsLayout.Patch[] patches, float half,
            SuburbsMeshStore store, Material curb, Material asphalt, Material dirt, Material sidewalk, string frameName, float frame)
        {
            groundStore = store;
            bool Inside(Vector2 p) => Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) < half - RoadEnds.EdgeReach;
            var skip = System.Array.ConvertAll(patches, x => x.Area);
            foreach (SuburbsLayout.Road road in roads)
            {
                bool roundStart = Inside(road.Points[0]), roundEnd = Inside(road.Points[road.Points.Length - 1]);
                if (road.Kind == RoadKind.Street)
                {
                    // with a sidewalk the curb is the sidewalk's own face, without one a light band frames the asphalt
                    if (!road.HasRaisedSidewalk)
                    {
                        float around = road.Edge == RoadEdge.Verge && road.Sidewalk > 0f ? road.Sidewalk * 2f : frame;
                        Band(level, $"Ground {frameName} {road.Id}", road.Points, road.Width + around, 0.012f, curb, roundStart, roundEnd);
                    }
                    Band(level, $"Ground Road {road.Id}", road.Points, road.Width, 0.016f, asphalt, roundStart, roundEnd);
                }
                else
                {
                    Band(level, $"Ground Path {road.Id}", road.Points, road.Width, 0.014f, dirt, roundStart, roundEnd);
                }

                for (int e = 0; e < 2; e++)
                {
                    if (road.CapAt(e == 1) != EndCap.TurningCircle)
                        continue;
                    RoadEnds.EndOf(road, e == 1, out Vector2 at, out _);
                    float r = RoadEnds.TurningRadius(road);
                    RoadMesh.Ring(at, r, r + 0.4f, 28, out Vector3[] rv, out int[] rt);
                    Surface(level, $"Ground {frameName} {road.Id} turn {e}", rv, rt, 0.013f, curb, false);
                    RoadMesh.Disc(at, r, 28, out Vector3[] dv, out int[] dt);
                    Surface(level, $"Ground Road {road.Id} turn {e}", dv, dt, 0.017f, road.Kind == RoadKind.Street ? asphalt : dirt, false);
                }

                if (road.HasRaisedSidewalk)
                {
                    RoadMesh.Sidewalk(road, roads, skip, 1f, out Vector3[] sv, out int[] st);
                    if (sv.Length > 0)
                        Surface(level, $"Ground Sidewalk {road.Id}", sv, st, 0f, sidewalk, true);
                }
            }
        }

        static void Band(Transform level, string name, Vector2[] points, float width, float height, Material material, bool roundStart, bool roundEnd)
        {
            RoadMesh.Strip(points, width, roundStart, roundEnd, out Vector3[] vertices, out int[] triangles);
            Surface(level, name, vertices, triangles, height, material, false);
        }

        // a ground mesh; flat ones face up, the sidewalk gets real normals and a collider (people step onto it)
        static void Surface(Transform level, string name, Vector3[] vertices, int[] triangles, float height, Material material, bool solid)
        {
            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            if (solid)
                mesh.RecalculateNormals();
            else
            {
                var normals = new Vector3[vertices.Length];
                for (int i = 0; i < normals.Length; i++)
                    normals[i] = Vector3.up;
                mesh.normals = normals;
            }
            mesh.RecalculateBounds();
            SuburbsAssetStore.Add(groundStore, mesh);

            var go = new GameObject(name);
            go.transform.SetParent(level, false);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (solid)
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        static Material PatchMaterial(PatchKind kind)
        {
            switch (kind)
            {
                case PatchKind.Paving: return Material("Ground_Paving", new Color(0.6f, 0.56f, 0.5f));
                case PatchKind.Asphalt: return Material("Ground_Asphalt", new Color(0.29f, 0.29f, 0.3f));
                case PatchKind.Field: return Material("Ground_Field", new Color(0.62f, 0.55f, 0.3f));
                default: return Material("Ground_Garden", new Color(0.47f, 0.55f, 0.28f));
            }
        }

        static void Quad(Transform level, string name, Rect area, float height, Material material)
        {
            var points = new[] { new Vector2(area.center.x, area.yMin), new Vector2(area.center.x, area.yMax) };
            Band(level, name, points, area.width, height, material);
        }

        static void Band(Transform level, string name, Vector2[] points, float width, float height, Material material)
        {
            RoadMesh.Strip(points, width, out Vector3[] vertices, out int[] triangles);
            var normals = new Vector3[vertices.Length];
            for (int i = 0; i < normals.Length; i++)
                normals[i] = Vector3.up;

            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles, normals = normals };
            mesh.RecalculateBounds();
            SuburbsAssetStore.Add(groundStore, mesh);

            var go = new GameObject(name);
            go.transform.SetParent(level, false);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        // ----- blockers and edge -----

        const float FenceDepth = 0.2f;

        public static void BuildBlockers(Transform level)
        {
            foreach (SuburbsLayout.Blocker b in SuburbsLayout.Blockers)
            {
                Rect r = b.Area;
                if (b.Id == "pond")
                {
                    // a low invisible wall keeps people out, the water is a flat band
                    Slab(level, "pond", r.center.x, r.center.y, r.width, r.height, 0.8f, Material("Ground_Water", new Color(0.24f, 0.38f, 0.42f)))
                        .GetComponent<Renderer>().enabled = false;
                    Quad(level, "Ground Water", r, 0.02f, Material("Ground_Water", new Color(0.24f, 0.38f, 0.42f)));
                }
                else if (b.Id.StartsWith("fence"))
                {
                    // the wire fence pieces of the dressing show it, the box only blocks: no thicker than
                    // the posts, or he runs into air half a meter before the wire
                    GameObject slab = Slab(level, b.Id, r.center.x, r.center.y, r.width, FenceDepth, 2.2f, Material("Greybox_Fence", new Color(0.45f, 0.45f, 0.42f)));
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(SuburbsKit.PathOf("Fence_Wire")) != null)
                        slab.GetComponent<Renderer>().enabled = false;
                }
                else if (b.Id == "rail_embankment")
                {
                    Slab(level, b.Id, r.center.x, r.center.y, r.width, r.height, 1.4f, Material("Ground_Gravel", new Color(0.46f, 0.42f, 0.37f)));
                    RailTrack(level, r, 1.4f);
                }
                else
                {
                    GameObject slab = Slab(level, b.Id, r.center.x, r.center.y, r.width, r.height, 1f, Material("Greybox_Stone", new Color(0.62f, 0.6f, 0.56f)));
                    // a kit model of the same name stands in it (the fountain), the box only blocks
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(SuburbsKit.PathOf(char.ToUpper(b.Id[0]) + b.Id.Substring(1))) != null)
                        slab.GetComponent<Renderer>().enabled = false;
                }
            }
        }

        // two rails on sleepers along the top of the embankment, out into the forest on both sides
        static void RailTrack(Transform level, Rect bank, float top)
        {
            var track = new GameObject("Rail Track").transform;
            track.SetParent(level, false);
            Material steel = Material("Ground_Rail", new Color(0.33f, 0.32f, 0.31f));
            Material wood = Material("Ground_Sleeper", new Color(0.36f, 0.27f, 0.2f));
            float z = bank.center.y, from = bank.xMin - 20f, to = bank.xMax + 40f;
            foreach (float side in new[] { -0.72f, 0.72f })
                Deco(track, "Rail", new Vector3((from + to) * 0.5f, top + 0.16f, z + side), new Vector3(to - from, 0.12f, 0.1f), steel);

            // the sleepers as one mesh, not a hundred cubes
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh unit = cube.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(cube);
            var parts = new System.Collections.Generic.List<CombineInstance>();
            for (float x = from; x <= to; x += 1.6f)
                parts.Add(new CombineInstance { mesh = unit, transform = Matrix4x4.TRS(new Vector3(x, top + 0.05f, z), Quaternion.identity, new Vector3(0.3f, 0.1f, 2.2f)) });
            var sleepers = new Mesh { name = "Ground Sleepers", indexFormat = IndexFormat.UInt32 };
            sleepers.CombineMeshes(parts.ToArray(), true, true);
            SuburbsAssetStore.Add(groundStore, sleepers);
            var go = new GameObject("Sleepers");
            go.transform.SetParent(track, false);
            go.AddComponent<MeshFilter>().sharedMesh = sleepers;
            go.AddComponent<MeshRenderer>().sharedMaterial = wood;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        // a box without collider, only to be seen
        static void Deco(Transform parent, string name, Vector3 center, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        public static void BuildBoundary(Transform level)
        {
            float h = SuburbsLayout.Half, span = h * 2f + 2f;
            var sides = new[] { ("N", 0f, h + 0.5f, span, 1f), ("S", 0f, -h - 0.5f, span, 1f), ("E", h + 0.5f, 0f, 1f, span), ("W", -h - 0.5f, 0f, 1f, span) };
            foreach (var (name, x, z, sx, sz) in sides)
                Slab(level, "Boundary_" + name, x, z, sx, sz, 4f, Material("Greybox_Wall", Color.grey)).GetComponent<Renderer>().enabled = false;
        }

        // ----- forest around the map -----

        const string ForestMeshAsset = "Assets/_Project/Art/Models/Suburbs/Generated/SuburbsForest.asset";
        const string ForestFloorPath = "Assets/_Project/Art/Materials/ForestFloor.mat";
        const float ForestEnd = 98f, TreeSpacing = 2.8f, ForestChunk = 16f;

        // A dense pine wood beyond the edge, merged per patch into one palette-colored mesh, without shadows. On the camera side (-x/-z) the trees stay
        // low next to the edge, so they never hide the player, as in Valeria.
        public static void PlantForest(Transform level)
        {
            var pine = AssetDatabase.LoadAssetAtPath<GameObject>(SuburbsKit.PathOf("Tree_Pine"));
            if (pine == null)
            {
                Debug.LogWarning("Forest: Tree_Pine.fbx is missing, no forest around the suburbs.");
                return;
            }

            // every submesh with its own material (kit2 parts carry several materials in one mesh)
            var parts = new System.Collections.Generic.List<(Mesh mesh, int sub, Matrix4x4 local, Material material)>();
            foreach (MeshFilter filter in pine.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.name.StartsWith("COL_"))
                    continue;
                Material[] own = filter.GetComponent<MeshRenderer>().sharedMaterials;
                for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
                    parts.Add((filter.sharedMesh, sub, pine.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix,
                        own[Mathf.Min(sub, own.Length - 1)]));
            }
            if (parts.Count == 0)
                return;

            float start = SuburbsLayout.Half + 1.2f;
            var chunks = new System.Collections.Generic.Dictionary<(int, int), System.Collections.Generic.Dictionary<Material, System.Collections.Generic.List<CombineInstance>>>();
            var random = new System.Random(41);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            int steps = Mathf.CeilToInt(2f * ForestEnd / TreeSpacing);
            for (int i = 0; i <= steps; i++)
            {
                for (int j = 0; j <= steps; j++)
                {
                    float x = -ForestEnd + i * TreeSpacing + Next(-0.7f, 0.7f);
                    float z = -ForestEnd + j * TreeSpacing + Next(-0.7f, 0.7f);
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < start)
                        continue;

                    float height = Next(5f, 8f);
                    float nearSide = Mathf.Max(-x, -z) - start;
                    if (nearSide > 0f && Mathf.Max(x, z) < start)
                        height = Mathf.Min(height, 1.2f + nearSide * 0.9f);
                    float scale = height / 6.5f;
                    Matrix4x4 place = Matrix4x4.TRS(new Vector3(x, 0f, z), Quaternion.Euler(0f, Next(0f, 360f), 0f), Vector3.one * scale) *
                                      Matrix4x4.Rotate(pine.transform.rotation);
                    var key = (Mathf.FloorToInt(x / ForestChunk), Mathf.FloorToInt(z / ForestChunk));
                    if (!chunks.TryGetValue(key, out var byMaterial))
                        chunks[key] = byMaterial = new System.Collections.Generic.Dictionary<Material, System.Collections.Generic.List<CombineInstance>>();
                    foreach (var (mesh, sub, local, material) in parts)
                    {
                        if (!byMaterial.TryGetValue(material, out var list))
                            byMaterial[material] = list = new System.Collections.Generic.List<CombineInstance>();
                        list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = place * local });
                    }
                }
            }

            var root = new GameObject("Forest").transform;
            root.SetParent(level, false);
            var store = SuburbsAssetStore.Create(ForestMeshAsset);
            foreach (var pair in chunks)
            {
                string name = $"Forest {pair.Key.Item1} {pair.Key.Item2}";
                Mesh mesh = SuburbsPalette.Flatten(name, pair.Value);
                SuburbsAssetStore.Add(store, mesh);

                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = SuburbsPalette.Material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            }

            var floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            floor.name = "Forest Floor";
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.transform.SetParent(root, false);
            floor.transform.SetPositionAndRotation(new Vector3(0f, -0.05f, 0f), Quaternion.Euler(90f, 0f, 0f));
            floor.transform.localScale = new Vector3(ForestEnd * 2f + 60f, ForestEnd * 2f + 60f, 1f);
            var floorMaterial = AssetDatabase.LoadAssetAtPath<Material>(ForestFloorPath);
            if (floorMaterial != null)
                floor.GetComponent<MeshRenderer>().sharedMaterial = floorMaterial;
            floor.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            AssetDatabase.SaveAssets();
        }

        // ----- greybox pieces -----

        // four walls, the front one (local +z) with a door gap in the middle, no roof (the greybox is looked into from
        // above). The walls hang under one object that carries the position and the turn.
        public static GameObject BuildHollow(Transform parent, string id, Vector3 center, Vector2 size, float yaw, float h, float door)
        {
            Material material = Material("Greybox_Wall", new Color(0.62f, 0.6f, 0.56f));
            var group = new GameObject(id).transform;
            group.SetParent(parent, false);
            group.SetPositionAndRotation(center, Quaternion.Euler(0f, yaw, 0f));
            float t = WallThickness, hx = size.x * 0.5f, hz = size.y * 0.5f;

            Slab(group, id + "_Back", 0f, -hz + t * 0.5f, size.x, t, h, material);
            Slab(group, id + "_Left", -hx + t * 0.5f, 0f, t, size.y, h, material);
            Slab(group, id + "_Right", hx - t * 0.5f, 0f, t, size.y, h, material);
            float piece = (size.x - door) * 0.5f;
            Slab(group, id + "_Front_a", -hx + piece * 0.5f, hz - t * 0.5f, piece, t, h, material);
            Slab(group, id + "_Front_b", hx - piece * 0.5f, hz - t * 0.5f, piece, t, h, material);
            return group.gameObject;
        }

        // a solid box that is never walkable, not even on its top, so no NavMesh islands form on roofs and walls
        public static GameObject Slab(Transform parent, string name, float cx, float cz, float sx, float sz, float height, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(cx, height * 0.5f, cz);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(sx, height, sz);
            go.GetComponent<Renderer>().sharedMaterial = material;
            NotWalkable(go);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        public static void NotWalkable(GameObject go)
        {
            var modifier = go.GetComponent<NavMeshModifier>() ?? go.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = 1; // built-in "Not Walkable"
        }

        public static Material Material(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            System.IO.Directory.CreateDirectory(MaterialFolder);
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.05f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
