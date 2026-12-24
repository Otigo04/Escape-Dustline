using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Dustline.Raid;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Layout = Dustline.Raid.HarvestLayout;

namespace Dustline.EditorTools
{
    // Builds Harvest Fields (Raid_Harvest.unity) from HarvestLayout: a fresh copy of Raid.unity every time, emptied of
    // Valeria, then ground, roads, rails, buildings, props and dressing, containers, exits, the NavMesh and
    // the squads. The living crop is not in the scene: CropField draws it at runtime, here lies only the soil under it.
    // A model that is missing stands in as a box and is named in LastReport. Safe to run again.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HarvestBuilder
    {
        const string SourceScene = "Assets/_Project/Scenes/Raid.unity";
        const string TutorialScene = "Assets/_Project/Scenes/Raid_Tutorial.unity";
        const string TargetScene = "Assets/_Project/Scenes/Raid_Harvest.unity";
        const string NavMeshAsset = "Assets/_Project/Scenes/Raid_Harvest_NavMesh.asset";
        // two files, so none gets too big for GitHub: what stands, and the ground with the forest
        const string PieceMeshes = "Assets/_Project/Art/Models/Harvest/Generated/HarvestPieces.asset";
        const string GroundMeshes = "Assets/_Project/Art/Models/Harvest/Generated/HarvestGround.asset";
        const string MaterialFolder = "Assets/_Project/Art/Materials/Harvest";
        const string PaletteTexture = MaterialFolder + "/HarvestPalette.png";
        const string PaletteMaterial = MaterialFolder + "/HarvestPalette.mat";
        const string ContainerFolder = "Assets/_Project/Prefabs/Containers";
        const string EnemyFolder = "Assets/_Project/Prefabs/Enemies";
        public const string LevelRoot = "Harvest Level";
        const string StandInEnemy = "Enemy_Raider";
        const float EnemyHeight = 1.1f, CameraBack = 10f;
        // The layers of the ground: the floors of the buildings lie at MapFloor.Top (0.02), so everything stays below.
        const float SoilHeight = 0.007f, PatchHeight = 0.0095f, BareHeight = 0.0115f, BallastHeight = 0.013f;
        // The marks of GroundDetail between them, at least 2 mm from every other layer they can meet, or they flicker: earth and
        // stains on the meadow, earth on fields and yards (BareHeight), earth, grass and stains on the ways (0.014, 0.016).
        const float MeadowEarth = 0.0025f, MeadowStain = 0.0045f, WayEarth = 0.018f, WayGrass = 0.02f, Stain = 0.022f;

        static readonly string[] OldContent =
        {
            "Tutorial", "Raid Forest", "Raid Props", "Raid Environment", "Ground (Placeholder)", "Raid Bounds", "Containers", "Loot", "Valeria Level", LevelRoot
        };

        static readonly SortedSet<string> notes = new SortedSet<string>();
        static readonly List<PropSpot> interior = new List<PropSpot>();
        static SuburbsMeshStore pieces, ground;

        // What the last build found. Starts with "OK" or "PROBLEMS".
        public static string LastReport { get; private set; } = "not built yet";

        [MenuItem("Dustline/Build Harvest Fields")]
        public static void Build()
        {
            notes.Clear();
            interior.Clear();
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    LastReport = $"PROBLEMS\nSave or discard the changes in {SceneManager.GetSceneAt(i).name} first, then build Harvest Fields again.";
                    Debug.LogError(LastReport);
                    return;
                }

            LastReport = "PROBLEMS\nthe build stopped with an error, see the console";
            // copied over the old file, so the scene keeps its GUID and nothing of an earlier build is left
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            File.Copy(SourceScene, TargetScene, true);
            AssetDatabase.ImportAsset(TargetScene, ImportAssetOptions.ForceUpdate);
            Scene scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);
            Characters.EnemyAvatar look = ScavengerLook(out GameObject keep);
            Clear(scene);

            var level = new GameObject(LevelRoot);
            SceneManager.MoveGameObjectToScene(level, scene);
            Directory.CreateDirectory(Path.GetDirectoryName(PieceMeshes));
            Directory.CreateDirectory(MaterialFolder);
            pieces = SuburbsAssetStore.Create(PieceMeshes);
            ground = SuburbsAssetStore.Create(GroundMeshes);
            SuburbsPalette.Begin(PaletteTexture, PaletteMaterial);
            ClipScan.Begin("Harvest");
            try
            {
                BuildGround(level.transform);
                BuildRails(level.transform);
                BuildBlockers(level.transform);
                BuildBoundary(level.transform);
                GroundLook.Apply(level.transform, StoreGround);
                PlaceStructures(level.transform);
                PlacePivot(level.transform);
                PlaceDressing(level.transform);
                BuildGroundDetail(level.transform);
                PowerLines.Build(level.transform, HarvestDressing.Generate(), StorePiece);
                PlantForest(level.transform);
                MapEdgeBuilder.Plant(level.transform, MapEdges.Harvest, new MapEdgeBuilder.Colors(0x5E6A34, 0x7F8743, 0xA89B52, 0x7A6F5C, 0x958871, 0xB0A287), StoreGround);
                PlaceContainers(scene);
            }
            finally
            {
                // also after an error: the palette must be written, or everything built so far has the wrong colors
                SuburbsPalette.End();
                ClipScan.End();
            }

            AddLife(level);
            level.AddComponent<RaidVariants>().Setup(Layout.Variants);
            PlaceStart(scene);
            PlaceExits(scene);
            BakeNavMesh(level);
            // on the baked NavMesh, so nobody starts inside a wreck
            PlaceEnemies(scene, look);
            if (keep != null)
                Object.DestroyImmediate(keep);
            AddToBuildSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Report(level);
            ClipScan.Scene("Harvest");
            MinimapBaker.BakeOne(Core.SceneNames.RaidHarvest);
        }

        static void Report(GameObject level)
        {
            string nav = HarvestNavCheck.Run();
            foreach (string file in new[] { PieceMeshes, GroundMeshes })
                if (new FileInfo(file).Length > 60L * 1024 * 1024)
                    notes.Add($"over 60 MB: {file}");
            long triangles = 0;
            MeshRenderer[] renderers = level.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToArray();
            foreach (MeshRenderer r in renderers)
                if (r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null)
                    for (int sub = 0; sub < f.sharedMesh.subMeshCount; sub++)
                        triangles += f.sharedMesh.GetIndexCount(sub) / 3;
            var text = new StringBuilder();
            text.AppendLine(nav.Length == 0 ? "OK, everything reachable" : "PROBLEMS\n" + nav);
            text.AppendLine($"{renderers.Length} renderers, {triangles / 1000} k triangles");
            foreach (string note in notes)
                text.AppendLine(note);
            LastReport = text.ToString();
            if (nav.Length == 0 && notes.Count == 0)
                Debug.Log("Harvest Fields built. " + LastReport);
            else
                Debug.LogWarning("Harvest Fields built. " + LastReport);
        }

        static void StoreGround(Mesh mesh) => SuburbsAssetStore.Add(ground, mesh);
        static void StorePiece(Mesh mesh) => SuburbsAssetStore.Add(pieces, mesh);

        static void Clear(Scene scene)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                if (OldContent.Contains(go.name))
                    Object.DestroyImmediate(go);
            foreach (NavMeshSurface surface in Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include))
                if (surface.gameObject.scene == scene)
                    Object.DestroyImmediate(surface);
        }

        // ----- ground -----

        static void BuildGround(Transform level)
        {
            float size = Layout.Half * 2f + 4f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Ground";
            go.transform.SetParent(level, false);
            go.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            go.transform.localScale = new Vector3(size, 0.2f, size);
            go.GetComponent<Renderer>().sharedMaterial = Mat("Harvest_Meadow", new Color(0.55f, 0.52f, 0.28f));
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);

            foreach (Layout.Field field in Layout.Fields)
                BuildField(level, field);
            foreach (SuburbsLayout.Patch patch in Layout.Patches)
                Quad(level, "Ground " + patch.Id, patch.Area, patch.Id == "fair" ? SoilHeight : PatchHeight, PatchMaterial(patch.Id));

            SuburbsGeometry.BuildRoads(level, Layout.Roads, Layout.Patches, Layout.Half, ground,
                Mat("Harvest_Verge", new Color(0.55f, 0.48f, 0.33f)), Mat("Harvest_Road", new Color(0.38f, 0.36f, 0.32f)),
                Mat("Harvest_Dirt", new Color(0.6f, 0.47f, 0.31f)), Mat("Harvest_Cobbles", new Color(0.62f, 0.57f, 0.47f)), "Verge", 1.4f);
        }

        static Material CornSoil() => Mat("Harvest_CornSoil", new Color(0.4f, 0.31f, 0.2f));

        // The soil of a field, and on it everything where no crop grows, so the paths and the pattern in the wheat can be
        // read from above (and on the minimap).
        static void BuildField(Transform level, Layout.Field field)
        {
            Material soil = field.Crop == Crop.Corn ? CornSoil() : Mat("Harvest_WheatSoil", new Color(0.62f, 0.5f, 0.3f));
            Material bare = field.Crop == Crop.Corn ? Mat("Harvest_Dirt", new Color(0.6f, 0.47f, 0.31f)) : Mat("Harvest_Threshing", new Color(0.72f, 0.6f, 0.36f));
            if (field.Outer > 0f)
            {
                RoadMesh.Disc(field.Center, field.Outer + 0.3f, 48, out Vector3[] v, out int[] t);
                Flat(level, "Ground field " + field.Id, v, t, SoilHeight, soil);
                RoadMesh.Disc(field.Center, field.Inner, 40, out v, out t);
                Flat(level, "Ground middle " + field.Id, v, t, PatchHeight, bare);
            }
            else
                Quad(level, "Ground field " + field.Id, field.Area, SoilHeight, soil);

            // the wheel tracks are rings, cells would give them teeth
            if (field.Crop == Crop.Corn)
                foreach (float track in Layout.PivotTracks)
                {
                    RoadMesh.Ring(field.Center, track - Layout.PivotTrackWidth * 0.5f, track + Layout.PivotTrackWidth * 0.5f, 96, out Vector3[] v, out int[] t);
                    Flat(level, $"Ground track {track:0}", v, t, BareHeight, bare);
                }

            // rows of cells, neighbours in one strip
            const float cell = 0.25f;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (float z = field.Area.yMin; z < field.Area.yMax - 0.01f; z += cell)
            {
                float from = float.NaN;
                for (float x = field.Area.xMin; x < field.Area.xMax + cell; x += cell)
                {
                    bool open = x < field.Area.xMax - 0.01f && field.Contains(x + cell * 0.5f, z + cell * 0.5f) && Layout.IsBare(x + cell * 0.5f, z + cell * 0.5f)
                        && !(field.Crop == Crop.Corn && Layout.OnPivotTrack(new Vector2(x + cell * 0.5f, z + cell * 0.5f)));
                    if (open && float.IsNaN(from))
                        from = x;
                    if (open || float.IsNaN(from))
                        continue;
                    int n = vertices.Count;
                    vertices.Add(new Vector3(from, 0f, z));
                    vertices.Add(new Vector3(from, 0f, z + cell));
                    vertices.Add(new Vector3(x, 0f, z + cell));
                    vertices.Add(new Vector3(x, 0f, z));
                    triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
                    from = float.NaN;
                }
            }
            if (vertices.Count > 0)
                Flat(level, "Ground bare " + field.Id, vertices.ToArray(), triangles.ToArray(), BareHeight, bare);
        }

        static Material PatchMaterial(string id)
        {
            switch (id)
            {
                case "forecourt":
                case "precinct": return Mat("Harvest_Concrete", new Color(0.68f, 0.64f, 0.56f));
                case "farmyard": return Mat("Harvest_Cobbles", new Color(0.62f, 0.57f, 0.47f));
                case "fair": return Mat("Harvest_Verge", new Color(0.55f, 0.48f, 0.33f));
                case "garden": return Mat("Harvest_Garden", new Color(0.42f, 0.33f, 0.22f));
                case "stubble": return Mat("Harvest_Stubble", new Color(0.76f, 0.64f, 0.36f));
                case "airstrip": return Mat("Harvest_Strip", new Color(0.52f, 0.55f, 0.3f));
                default: return Mat("Harvest_Gravel", new Color(0.64f, 0.58f, 0.48f));
            }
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
            Show(level, mesh, material, ShadowCastingMode.Off).transform.localPosition = new Vector3(0f, height, 0f);
        }

        static GameObject Show(Transform parent, Mesh mesh, Material material, ShadowCastingMode shadows)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        // The grain spur: ballast, sleepers and two rails, low enough to walk over.
        static void BuildRails(Transform level)
        {
            RoadMesh.Strip(Layout.Rails, 3.4f, true, false, out Vector3[] v, out int[] t);
            Flat(level, "Ground ballast", v, t, BallastHeight, Mat("Harvest_Ballast", new Color(0.45f, 0.42f, 0.38f)));

            Material wood = Mat("Harvest_Sleeper", new Color(0.33f, 0.26f, 0.2f)), steel = Mat("Harvest_Rail", new Color(0.5f, 0.45f, 0.42f)), red = Mat("Harvest_Buffer", new Color(0.6f, 0.23f, 0.18f));
            var parts = new Dictionary<Material, List<CombineInstance>> { [wood] = new List<CombineInstance>(), [steel] = new List<CombineInstance>(), [red] = new List<CombineInstance>() };
            Mesh cube = CubeMesh();
            void Box(Material material, Vector3 at, float yaw, Vector3 size) =>
                parts[material].Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), size) });

            for (int i = 1; i < Layout.Rails.Length; i++)
            {
                Vector2 a = Layout.Rails[i - 1], b = Layout.Rails[i], way = (b - a).normalized;
                float length = Vector2.Distance(a, b), yaw = Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
                var side = new Vector2(way.y, -way.x);
                Vector2 middle = (a + b) * 0.5f;
                foreach (float s in new[] { -0.72f, 0.72f })
                {
                    Vector2 at = middle + side * s;
                    Box(steel, new Vector3(at.x, 0.09f, at.y), yaw, new Vector3(0.09f, 0.1f, length + 0.02f));
                }
                for (float d = 0.4f; d < length; d += 0.8f)
                {
                    Vector2 at = a + way * d;
                    Box(wood, new Vector3(at.x, 0.03f, at.y), yaw, new Vector3(2.3f, 0.05f, 0.26f));
                }
            }
            // the buffer stop at the blind end
            Vector2 end = Layout.Rails[0];
            Box(red, new Vector3(end.x, 0.85f, end.y), 90f, new Vector3(2.4f, 0.35f, 0.3f));
            Box(wood, new Vector3(end.x, 0.35f, end.y - 0.7f), 90f, new Vector3(0.24f, 0.7f, 0.24f));
            Box(wood, new Vector3(end.x, 0.35f, end.y + 0.7f), 90f, new Vector3(0.24f, 0.7f, 0.24f));

            Mesh rails = SuburbsPalette.Flatten("Chunk Rails", parts);
            StoreGround(rails);
            Show(level, rails, SuburbsPalette.Material, ShadowCastingMode.Off);
            Hide(SuburbsGeometry.Slab(level, "Buffer Stop", end.x, end.y, 0.5f, 2.4f, 1f, wood));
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

        static void BuildBlockers(Transform level)
        {
            foreach (SuburbsLayout.Blocker b in Layout.Blockers)
            {
                Material water = Mat("Harvest_Water", new Color(0.3f, 0.4f, 0.36f));
                // the box that keeps people out, in strips as wide as the water
                const float strip = 1f;
                for (float z = b.Area.yMin; z < b.Area.yMax - 0.01f; z += strip)
                {
                    float left = float.MaxValue, right = float.MinValue;
                    for (float x = b.Area.xMin; x <= b.Area.xMax; x += 0.1f)
                        for (float row = z + 0.1f; row < z + strip; row += 0.2f)
                            if (Layout.InPond(new Vector2(x, row)))
                            {
                                left = Mathf.Min(left, x);
                                right = Mathf.Max(right, x);
                            }
                    if (right > left)
                        Hide(SuburbsGeometry.Slab(level, b.Id, (left + right) * 0.5f, z + strip * 0.5f, right - left, strip, 0.8f, water));
                }
                Pool("Ground Water " + b.Id, 0f, 0f, 0.015f, water);
                Pool("Ground Shore " + b.Id, 0.65f, 0.2f, PatchHeight, Mat("Harvest_Garden", new Color(0.42f, 0.33f, 0.22f)));
            }

            // a fan around the middle, by meters beyond the shore, give or take uneven
            void Pool(string name, float by, float uneven, float height, Material material)
            {
                const int corners = 72;
                var v = new Vector3[corners + 1];
                var t = new List<int>();
                Vector2 middle = Layout.Blockers[0].Area.center;
                v[0] = new Vector3(middle.x, 0f, middle.y);
                for (int i = 0; i < corners; i++)
                {
                    float a = i * Mathf.PI * 2f / corners;
                    Vector2 p = Layout.PondShore(a, by + uneven * Mathf.Sin(a * 11f) * Mathf.Sin(a * 4f + 1f));
                    v[i + 1] = new Vector3(p.x, 0f, p.y);
                    t.AddRange(new[] { 0, 1 + (i + 1) % corners, 1 + i });
                }
                Flat(level, name, v, t.ToArray(), height, material);
            }
        }

        static void BuildBoundary(Transform level)
        {
            float h = Layout.Half, span = h * 2f + 2f;
            foreach (var (name, x, z, sx, sz) in new[] { ("N", 0f, h + 0.5f, span, 1f), ("S", 0f, -h - 0.5f, span, 1f), ("E", h + 0.5f, 0f, 1f, span), ("W", -h - 0.5f, 0f, 1f, span) })
                Hide(SuburbsGeometry.Slab(level, "Boundary_" + name, x, z, sx, sz, 4f, Mat("Harvest_Concrete", Color.grey)));
        }

        // tongues of grass over the edges, ruts, cracks, tufts (GroundDetail), in the colors of this map
        static void BuildGroundDetail(Transform level)
        {
            var doors = new List<(Vector3, Vector3)>();
            foreach (Layout.Structure s in Layout.Structures)
                for (int i = 0; i < s.LocalDoors.Length; i++)
                    if (s.Zone != HarvestZone.Cathedral)
                        doors.Add((s.Door(i), s.Front(i)));
            List<PropSpot> props = HarvestDressing.Generate();
            foreach (ValeriaLayout.Prop p in Layout.Props)
                // indoors lies a floor, not earth
                if (p.Variant == null && !Layout.Structures.Any(s => s.Enterable && s.Inside(p.Position, 0f)))
                    props.Add(new PropSpot(p.Piece, p.Position, p.Yaw));
            var map = new GroundDetail.Map
            {
                Half = Layout.Half, Roads = Layout.Roads, Patches = Layout.Patches, Doors = doors, Props = props, Frame = 0.7f, Tufts = 0.6f,
                Covered = (p, by) =>
                {
                    var flat = new Vector2(p.x, p.z);
                    foreach (Layout.Structure s in Layout.Structures)
                        if (s.Inside(p, by))
                            return true;
                    foreach (Layout.Field f in Layout.Fields)
                        if (f.Outer > 0f ? (flat - f.Center).magnitude < f.Outer + by : new Rect(f.Area.xMin - by, f.Area.yMin - by, f.Area.width + by * 2f, f.Area.height + by * 2f).Contains(flat))
                            return true;
                    foreach (SuburbsLayout.Blocker b in Layout.Blockers)
                        if (new Rect(b.Area.xMin - 1f, b.Area.yMin - 1f, b.Area.width + 2f, b.Area.height + 2f).Contains(flat))
                            return true;
                    return false;
                },
            };
            var spots = GroundDetail.Generate(map, HarvestDressing.Seed).Where(s => !Layout.Structures.Any(b => b.Enterable && b.Inside(new Vector3(s.Position.x, 0f, s.Position.y), 0f)))
                .Select(OnOwnLayer).ToList();
            FieldEdges(spots);
            GroundDetailBuilder.Build(level, spots, true, StoreGround);
            Transform detail = level.Find("Ground Detail");
            foreach (MeshRenderer r in detail.GetComponentsInChildren<MeshRenderer>())
                if (r.sharedMaterial != null && r.sharedMaterial.name == "Valeria_Meadow")
                    r.sharedMaterial = Mat("Harvest_Meadow", new Color(0.55f, 0.52f, 0.28f));
                else if (r.sharedMaterial != null && r.sharedMaterial.name == "Valeria_Dirt")
                    r.sharedMaterial = Mat("Harvest_Dirt", new Color(0.6f, 0.47f, 0.31f));
        }

        // GroundDetail counts on the heights of Suburbs, where yards lie above the roads; here everything has its own layer. In a
        // crop field and on the trampled fairground no grass frames the ways: earth crumbles over their edges instead.
        static GroundSpot OnOwnLayer(GroundSpot s)
        {
            GroundMark mark = s.Mark;
            float height = s.Height;
            bool grass = mark == GroundMark.GrassDark || mark == GroundMark.GrassLight, way = height > BallastHeight + 0.0015f;
            if (height <= 0f)
                return s;
            if (way && grass && InField(s.Position, -0.2f))
                (mark, grass) = (GroundMark.Dirt, false);
            if (way)
                height = grass ? WayGrass
                    : mark == GroundMark.Rut || mark == GroundMark.Repair ? WayEarth
                    : mark == GroundMark.Dirt ? (s.Height >= GroundDetail.OnPaving - 0.0001f ? BareHeight : WayEarth) : Stain;
            else if (height > PatchHeight + 0.001f)
                height = height > BareHeight + 0.0005f ? Stain : BareHeight;
            else if (Layout.Patches.Any(p => p.Area.Contains(s.Position)))
                height = BareHeight;
            else
                height = height > GroundDetail.OnLawn + 0.0005f ? MeadowStain : MeadowEarth;
            return new GroundSpot(mark, s.Position, height, s.Yaw, s.Size, s.Seed);
        }

        // on the soil of a crop field or the fairground, grown by meters
        static bool InField(Vector2 p, float by)
        {
            foreach (Layout.Field f in Layout.Fields)
                if (f.Outer > 0f ? (p - f.Center).magnitude < f.Outer + by : Grown(f.Area, by).Contains(p))
                    return true;
            return Grown(Layout.FairGround, by).Contains(p);
        }

        static Rect Grown(Rect r, float by) => new Rect(r.xMin - by, r.yMin - by, r.width + by * 2f, r.height + by * 2f);

        // no straight cut between meadow and soil: tongues of grass around the crop fields, as GroundDetail lays them around yards
        static void FieldEdges(List<GroundSpot> spots)
        {
            var random = new System.Random(HarvestDressing.Seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            foreach (Layout.Field f in Layout.Fields)
            {
                bool round = f.Outer > 0f;
                float w = f.Area.width, h = f.Area.height, radius = f.Outer + 0.3f, around = round ? Mathf.PI * 2f * radius : 2f * (w + h);
                for (float d = 0f; d < around; d += Next(0.45f, 0.85f))
                {
                    Vector2 at, outward;
                    if (round)
                    {
                        outward = new Vector2(Mathf.Cos(d / radius), Mathf.Sin(d / radius));
                        at = f.Center + outward * radius;
                    }
                    else if (d < w) (at, outward) = (new Vector2(f.Area.xMin + d, f.Area.yMin), Vector2.down);
                    else if (d < w + h) (at, outward) = (new Vector2(f.Area.xMax, f.Area.yMin + d - w), Vector2.right);
                    else if (d < w * 2f + h) (at, outward) = (new Vector2(f.Area.xMax - (d - w - h), f.Area.yMax), Vector2.up);
                    else (at, outward) = (new Vector2(f.Area.xMin, f.Area.yMax - (d - w * 2f - h)), Vector2.left);
                    at += outward * Next(-0.05f, 0.12f);
                    float yaw = Mathf.Atan2(outward.y, -outward.x) * Mathf.Rad2Deg + Next(-14f, 14f);
                    var size = new Vector2(Next(0.4f, 0.8f), Next(0.7f, 1.3f));
                    int seed = random.Next();
                    var place = new Vector3(at.x, 0f, at.y);
                    if (Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.y)) < Layout.Half - 0.5f && !Layout.Roads.Any(r => r.DistanceTo(at) < r.OuterHalfWidth + 0.5f)
                        && !Layout.Patches.Any(p => Grown(p.Area, 0.5f).Contains(at)) && !Layout.Structures.Any(s => s.Inside(place, 0.5f)))
                        spots.Add(new GroundSpot(GroundMark.GrassDark, at, WayGrass, yaw, size, seed));
                }
            }
        }

        // ----- buildings -----

        static void PlaceStructures(Transform level)
        {
            var root = new GameObject("Buildings").transform;
            root.SetParent(level, false);
            foreach (Layout.Structure s in Layout.Structures)
            {
                bool own = HarvestKit.Has(s.Model) || ValeriaKit.Has(s.Model);
                GameObject placed = own ? PlaceOwn(s.Model, s.Center, s.Yaw, root) : SuburbsKitPlacer.TryPlace(s.Model, s.Center, s.Yaw, root);
                if (placed == null)
                {
                    notes.Add("no model for building " + s.Model);
                    StandIn(root, s);
                    continue;
                }

                placed.name = s.Id;
                if (!own)
                {
                    BuildingFloors.Lower(placed, s.Center, s.Yaw, s.Size);
                    string theme = s.Model.StartsWith("House_") ? "House" : s.Model;
                    GroundLook.LayFloor(placed, s.Yaw, theme, StorePiece);
                    // a building with a floor plan is furnished by its model
                    if (s.Enterable && HousePlans.Of(s.Model) == null)
                        interior.AddRange(InteriorDressing.Plan(placed, s.Center, s.Yaw, s.Size, theme, Layout.Containers.Where(c => s.Inside(c.Position, 0f)).Select(c => c.Position),
                            s.Id, true, s.LocalDoors.Select(d => d.x).ToArray()));
                }
                else if (s.Enterable)
                    // boards in the red barn, concrete in the other halls; the tent stands on the bare ground
                    GroundLook.LayFloor(placed, s.Yaw, s.Model == "RedBarn" ? "House" : "Barn", StorePiece);
                ClipScan.Note("building", placed);
                if (s.Enterable)
                {
                    if (own)
                        MergeHall(placed, s);
                    else
                        Merge(placed, SuburbsMeshMerge.BuildingGroups(s.Center, s.Yaw, s.Size));
                    AddCutaway(placed, s);
                }
                else
                    Merge(placed, _ => "Piece");
                placed.AddComponent<CameraRig.FadeGroup>();
            }
        }

        static void StandIn(Transform root, Layout.Structure s)
        {
            Material material = Mat("Harvest_StandIn", new Color(0.6f, 0.4f, 0.32f));
            if (!s.Enterable)
            {
                SuburbsGeometry.Slab(root, s.Id, s.Center.x, s.Center.z, s.Size.x, s.Size.y, s.Height, material).transform.rotation = Quaternion.Euler(0f, s.Yaw, 0f);
                return;
            }

            GameObject hall = SuburbsGeometry.BuildHollow(root, s.Id, s.Center, s.Size, s.Yaw, 3f, s.DoorWidth);
            if (s.LocalDoors.Length < 2)
                return;
            // the gate in the back wall
            Object.DestroyImmediate(hall.transform.Find(s.Id + "_Back").gameObject);
            float piece = (s.Size.x - s.DoorWidth) * 0.5f, z = -s.Size.y * 0.5f + 0.15f;
            foreach (float side in new[] { -1f, 1f })
                SuburbsGeometry.Slab(hall.transform, s.Id + "_Back", side * (s.Size.x - piece) * 0.5f, z, piece, 0.3f, 3f, material);
        }

        static void AddCutaway(GameObject building, Layout.Structure s)
        {
            Renderer Part(string name)
            {
                Transform t = building.transform.Find(name);
                return t != null ? t.GetComponent<Renderer>() : null;
            }

            building.AddComponent<BuildingCutaway>().Setup(s.Center, s.Yaw, s.Size, Part("Deco_Roof"),
                Part("Wall_Front"), Part("Wall_Back"), Part("Wall_Left"), Part("Wall_Right"), Part("Inside"));
        }

        // The halls of the Harvest kit are one body with a roof. Their walls are sorted out triangle by triangle, so the two
        // on the camera side can turn to ghosts while the player is inside.
        static void MergeHall(GameObject hall, Layout.Structure s)
        {
            Unpack(hall);
            const float wall = 1.1f;
            float hx = s.Size.x * 0.5f, hz = s.Size.y * 0.5f;
            Quaternion toLocal = Quaternion.Euler(0f, -s.Yaw, 0f);
            var temporary = new List<Mesh>();
            var groups = new Dictionary<string, Dictionary<Material, List<CombineInstance>>>();
            Matrix4x4 toHall = hall.transform.worldToLocalMatrix;
            foreach (MeshRenderer renderer in hall.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.enabled || renderer.name.StartsWith("COL_") || Moves(renderer.transform) || !renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                    continue;
                string whole = Under(renderer.transform, hall.transform, "Deco_Roof") ? "Deco_Roof" : Under(renderer.transform, hall.transform, "Floor") ? "Inside" : null;
                Mesh mesh = filter.sharedMesh;
                Material[] own = renderer.sharedMaterials;
                Matrix4x4 world = renderer.localToWorldMatrix;
                Vector3[] vertices = mesh.vertices, normals = mesh.normals;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    Material material = own[Mathf.Min(sub, own.Length - 1)];
                    if (whole != null)
                    {
                        Add(whole, material, new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = toHall * world });
                        continue;
                    }

                    var parts = new Dictionary<string, (List<Vector3> v, List<Vector3> n)>();
                    int[] triangles = mesh.GetTriangles(sub);
                    for (int i = 0; i < triangles.Length; i += 3)
                    {
                        Vector3 middle = (vertices[triangles[i]] + vertices[triangles[i + 1]] + vertices[triangles[i + 2]]) / 3f;
                        Vector3 local = toLocal * (world.MultiplyPoint3x4(middle) - s.Center);
                        float toFront = hz - local.z, toBack = hz + local.z, toRight = hx - local.x, toLeft = hx + local.x;
                        float near = Mathf.Min(Mathf.Min(toFront, toBack), Mathf.Min(toRight, toLeft));
                        string part = near > wall ? "Inside" : near == toFront ? "Wall_Front" : near == toBack ? "Wall_Back" : near == toRight ? "Wall_Right" : "Wall_Left";
                        if (!parts.TryGetValue(part, out var list))
                            parts[part] = list = (new List<Vector3>(), new List<Vector3>());
                        for (int k = 0; k < 3; k++)
                        {
                            list.v.Add(vertices[triangles[i + k]]);
                            list.n.Add(normals[triangles[i + k]]);
                        }
                    }
                    foreach (var part in parts)
                    {
                        var cut = new Mesh { indexFormat = IndexFormat.UInt32 };
                        cut.SetVertices(part.Value.v);
                        cut.SetNormals(part.Value.n);
                        cut.SetTriangles(Enumerable.Range(0, part.Value.v.Count).ToArray(), 0);
                        temporary.Add(cut);
                        Add(part.Key, material, new CombineInstance { mesh = cut, transform = toHall * world });
                    }
                }
                Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(filter);
            }

            foreach (var group in groups.OrderBy(g => g.Key))
                AddMerged(hall, group.Key, group.Value);
            foreach (Mesh mesh in temporary)
                Object.DestroyImmediate(mesh);
            Prune(hall.transform);

            void Add(string group, Material material, CombineInstance part)
            {
                if (!groups.TryGetValue(group, out var byMaterial))
                    groups[group] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                if (!byMaterial.TryGetValue(material, out var list))
                    byMaterial[material] = list = new List<CombineInstance>();
                list.Add(part);
            }
        }

        static bool Under(Transform t, Transform root, string name)
        {
            for (; t != null && t != root; t = t.parent)
                if (t.name.StartsWith(name))
                    return true;
            return false;
        }

        // ----- merging -----

        static void Unpack(GameObject piece)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(piece))
                PrefabUtility.UnpackPrefabInstance(piece, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        }

        static void AddMerged(GameObject piece, string group, Dictionary<Material, List<CombineInstance>> parts)
        {
            Mesh merged = SuburbsPalette.Flatten($"{piece.name} {group}", parts);
            StorePiece(merged);
            Show(piece.transform, merged, SuburbsPalette.Material, ShadowCastingMode.On).name = group;
        }

        // One renderer per group, one material (the palette): a draw call per group.
        static void Merge(GameObject piece, System.Func<Renderer, string> groupOf)
        {
            Unpack(piece);
            var groups = new Dictionary<string, Dictionary<Material, List<CombineInstance>>>();
            Matrix4x4 toPiece = piece.transform.worldToLocalMatrix;
            foreach (MeshRenderer renderer in piece.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.enabled || renderer.name.StartsWith("COL_") || Moves(renderer.transform) || !renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                    continue;
                string group = groupOf(renderer);
                if (!groups.TryGetValue(group, out var byMaterial))
                    groups[group] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                Collect(byMaterial, renderer, filter.sharedMesh, toPiece * renderer.localToWorldMatrix);
                Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(filter);
            }
            foreach (var group in groups.OrderBy(g => g.Key))
                AddMerged(piece, group.Key, group.Value);
            Prune(piece.transform);
        }

        static void Collect(Dictionary<Material, List<CombineInstance>> byMaterial, Renderer renderer, Mesh mesh, Matrix4x4 place)
        {
            Material[] own = renderer.sharedMaterials;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                Material source = own[Mathf.Min(sub, own.Length - 1)];
                if (!byMaterial.TryGetValue(source, out var list))
                    byMaterial[source] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = place });
            }
        }

        static void Prune(Transform root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true).Reverse())
                if (t != root && t.childCount == 0 && t.GetComponents<Component>().Length == 1 && !IsMark(t.name))
                    Object.DestroyImmediate(t.gameObject);
        }

        // The parts HarvestAmbience moves, and lamps that glow. The wheels and reels of machines that only stand here are
        // merged with the rest.
        static bool Moves(Transform t)
        {
            if (FairPart(t) != null)
                return true;
            for (; t != null; t = t.parent)
                if (new[] { "Anim_Rotor", "Anim_Cloth", "Anim_Lantern", "Anim_Sock", "Anim_Wind", "Glow_" }.Any(t.name.StartsWith))
                    return true;
            return false;
        }

        // The turning part of a ride (or the bulbs of a chain) this belongs to, for FairLife; null for everything else.
        static Transform FairPart(Transform t)
        {
            Transform part = null;
            for (; t != null; t = t.parent)
            {
                if (part == null && FairLife.IsPart(t.name))
                    part = t;
                if (part != null && t != part && FairLife.IsRide(t.name))
                    return part;
            }
            return null;
        }

        // Every part FairLife turns becomes one mesh with the palette, so a wheel with eight cabins is nine draw calls. The
        // bulbs keep their own glowing material. Nothing of it is static or in anyone's way.
        static void FoldRide(GameObject ride)
        {
            Unpack(ride);
            var parts = new Dictionary<Transform, Dictionary<Material, List<CombineInstance>>>();
            foreach (MeshRenderer renderer in ride.GetComponentsInChildren<MeshRenderer>(true))
            {
                Transform part = FairPart(renderer.transform);
                if (part == null || part.name == FairLife.Bulbs || !renderer.enabled || renderer.name.StartsWith("COL_") || !renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                    continue;
                if (!parts.TryGetValue(part, out var byMaterial))
                    parts[part] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                Collect(byMaterial, renderer, filter.sharedMesh, part.worldToLocalMatrix * renderer.localToWorldMatrix);
                Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(filter);
            }
            foreach (var pair in parts)
            {
                Mesh mesh = SuburbsPalette.Flatten($"{ride.name} {pair.Key.name}", pair.Value);
                StorePiece(mesh);
                Show(pair.Key, mesh, SuburbsPalette.Material, ShadowCastingMode.On);
            }
            foreach (Transform t in ride.GetComponentsInChildren<Transform>(true))
                if (FairPart(t) != null)
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                    foreach (Collider c in t.GetComponents<Collider>())
                        Object.DestroyImmediate(c);
                }
        }

        static bool IsMark(string name) => name.StartsWith("Light") || name.StartsWith("Spray") || name.StartsWith("Chimney");

        // ----- pieces -----

        // A piece of the Harvest or the Valeria kit: COL_ boxes become colliders nobody walks on, Deck_ parts can be walked
        // on. Null without its model.
        static GameObject PlaceOwn(string piece, Vector3 position, float yaw, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HarvestKit.PathOf(piece));
            if (prefab == null)
                return null;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene);
            instance.transform.SetParent(parent, false);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f) * prefab.transform.rotation);
            foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("COL_"))
                {
                    // added while the mesh is still there, so the box takes its size
                    if (t.GetComponent<Collider>() == null)
                        t.gameObject.AddComponent<BoxCollider>();
                    if (t.TryGetComponent(out MeshRenderer renderer))
                        renderer.enabled = false;
                    SuburbsGeometry.NotWalkable(t.gameObject);
                }
                else if (t.name.StartsWith("Deck_") && t.TryGetComponent(out MeshFilter deck) && t.GetComponent<Collider>() == null)
                    t.gameObject.AddComponent<MeshCollider>().sharedMesh = deck.sharedMesh;
            }
            return instance;
        }

        // Any piece of the three kits, or a box of its size.
        static GameObject Place(string piece, Vector3 position, float yaw, Transform parent)
        {
            bool own = HarvestKit.Has(piece) || ValeriaKit.Has(piece);
            GameObject placed = own ? PlaceOwn(piece, position, yaw, parent) : SuburbsKitPlacer.PlaceProp(piece, position, yaw, parent);
            if (placed != null)
            {
                Unpack(placed);
                placed.name = piece;
                return placed;
            }

            notes.Add("no model for " + piece);
            SuburbsKit.Piece info = HarvestKit.Info(piece);
            GameObject box = SuburbsGeometry.Slab(parent, piece, position.x, position.z, info.Size.x, info.Size.z, info.Size.y, Mat("Harvest_StandIn", new Color(0.6f, 0.4f, 0.32f)));
            box.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            // nobody walks into a bridge that runs overhead
            if (!info.Solid || HarvestKit.Footprint(piece).Length == 0)
                Object.DestroyImmediate(box.GetComponent<Collider>());
            return box;
        }

        // The irrigation arm turns through the corn (HarvestAmbience, the event "Night Shift"), so it blocks nobody and
        // is no part of the static batches.
        static void PlacePivot(Transform level)
        {
            // a root of its own whose +z runs along the arm, whatever axes the model came with (PivotSprinkler counts on it)
            var arm = new GameObject(HarvestAmbience.PivotArm);
            arm.transform.SetParent(level, false);
            GameObject model = Place(HarvestAmbience.PivotArm, Vector3.zero, 0f, arm.transform);
            model.name = "Model";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(HarvestKit.PathOf(HarvestAmbience.PivotArm)) == null)
                model.transform.localPosition += Vector3.forward * HarvestKit.Info(HarvestAmbience.PivotArm).Size.z * 0.5f;
            arm.transform.SetLocalPositionAndRotation(Layout.PivotCenter, Quaternion.Euler(0f, 20f, 0f));
            foreach (Collider c in arm.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);
            foreach (NavMeshModifier modifier in arm.GetComponentsInChildren<NavMeshModifier>(true))
                Object.DestroyImmediate(modifier);
            Merge(arm, _ => "Piece");
            foreach (Transform t in arm.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            arm.AddComponent<CameraRig.FadeGroup>();
        }

        // ----- dressing -----

        const float DressingChunk = 16f, TallPiece = 2.3f;

        static void PlaceDressing(Transform level)
        {
            var root = new GameObject("Harvest Dressing").transform;
            root.SetParent(level, false);
            foreach (ValeriaLayout.Prop p in Layout.Props)
                if (p.Variant == null)
                    Place(p.Piece, OnGround(p.Position), p.Yaw, root);
            foreach (PropSpot spot in HarvestDressing.Generate())
                Place(spot.Piece, spot.Position, spot.Yaw, root);
            foreach (PropSpot spot in interior)
                BuildingFloors.Seat(Place(spot.Piece, spot.Position, spot.Yaw, root), spot.Position.y);
            // small things cast no shadow (phones)
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                if (r.bounds.size.y < 1.4f)
                    r.shadowCastingMode = ShadowCastingMode.Off;
            ClipScan.NoteChildren("prop", root);
            MergeDressing(root, level);
            PlaceVariantProps(level);
        }

        // on the floor inside a building
        static Vector3 OnGround(Vector3 p) => new Vector3(p.x, MapFloor.StandHeight(Layout.Structures.Any(s => s.Enterable && s.Inside(p, 0f))), p.z);

        // The props of each variant under one RaidVariantMark, folded into one renderer; RaidVariants removes the whole object
        // in raids without it. The NavMesh is baked with every variant in place.
        static void PlaceVariantProps(Transform level)
        {
            var root = new GameObject("Harvest Variants").transform;
            root.SetParent(level, false);
            foreach (var group in Layout.Props.Where(p => p.Variant != null).GroupBy(p => p.Variant))
            {
                var holder = new GameObject("Variant " + group.Key);
                holder.transform.SetParent(root, false);
                holder.AddComponent<RaidVariantMark>().Variant = group.Key;
                foreach (ValeriaLayout.Prop p in group)
                    Place(p.Piece, p.Position, p.Yaw, holder.transform);
                ClipScan.NoteChildren("prop", holder.transform, group.Key);
                Merge(holder, _ => "Chunk Variant " + group.Key);
            }
        }

        // As in Valeria: low clutter becomes one mesh per 16 m chunk and shadow mode ("Chunk ...", the OcclusionFader leaves it
        // alone), tall pieces stay single and fade on their own.
        static void MergeDressing(Transform dressing, Transform level)
        {
            var chunks = new Dictionary<(int x, int z, bool shadows), Dictionary<Material, List<CombineInstance>>>();
            foreach (Transform piece in dressing.Cast<Transform>().ToArray())
            {
                if (FairLife.IsRide(piece.name))
                    FoldRide(piece.gameObject);
                MeshRenderer[] renderers = piece.GetComponentsInChildren<MeshRenderer>(true)
                    .Where(r => r.enabled && !r.name.StartsWith("COL_") && !Moves(r.transform)).ToArray();
                if (renderers.Length == 0)
                    continue;
                if (renderers.Max(r => r.bounds.max.y) > TallPiece)
                {
                    Merge(piece.gameObject, _ => "Piece");
                    piece.gameObject.AddComponent<CameraRig.FadeGroup>();
                    continue;
                }

                foreach (MeshRenderer renderer in renderers)
                {
                    if (!renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                        continue;
                    // by the piece, not the part: parts of one piece never land in two chunks
                    Vector3 at = piece.position;
                    var key = (Mathf.FloorToInt(at.x / DressingChunk), Mathf.FloorToInt(at.z / DressingChunk), renderer.shadowCastingMode != ShadowCastingMode.Off);
                    if (!chunks.TryGetValue(key, out var byMaterial))
                        chunks[key] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                    Collect(byMaterial, renderer, filter.sharedMesh, renderer.localToWorldMatrix);
                    Object.DestroyImmediate(renderer);
                    Object.DestroyImmediate(filter);
                }
                Prune(piece);
            }

            var root = new GameObject("Harvest Chunks").transform;
            root.SetParent(level, false);
            foreach (var pair in chunks.OrderBy(p => p.Key.x).ThenBy(p => p.Key.z).ThenBy(p => p.Key.shadows))
            {
                Mesh merged = SuburbsPalette.Flatten($"Chunk {pair.Key.x} {pair.Key.z}" + (pair.Key.shadows ? "" : " flat"), pair.Value);
                StorePiece(merged);
                Show(root, merged, SuburbsPalette.Material, pair.Key.shadows ? ShadowCastingMode.On : ShadowCastingMode.Off);
            }
        }

        const float ForestEnd = 118f, TreeSpacing = 3.6f, ForestChunk = 20f;

        // A windbreak around the farmland, merged per patch, without shadows; low on the camera side.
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
            var random = new System.Random(HarvestDressing.Seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            int steps = Mathf.CeilToInt(2f * ForestEnd / TreeSpacing);
            for (int i = 0; i <= steps; i++)
            for (int j = 0; j <= steps; j++)
            {
                float x = -ForestEnd + i * TreeSpacing + Next(-0.9f, 0.9f), z = -ForestEnd + j * TreeSpacing + Next(-0.9f, 0.9f);
                var flat = new Vector2(x, z);
                // the county road and the rails run on through the trees
                if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < start || Layout.Roads[0].DistanceTo(flat) < 6f || OnRails(flat, 3.4f))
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
                    Collect(byMaterial, part, part.GetComponent<MeshFilter>().sharedMesh, place * pine.transform.worldToLocalMatrix * part.transform.localToWorldMatrix);
            }

            var root = new GameObject("Forest").transform;
            root.SetParent(level, false);
            foreach (var pair in chunks)
            {
                Mesh mesh = SuburbsPalette.Flatten($"Forest {pair.Key.Item1} {pair.Key.Item2}", pair.Value);
                StoreGround(mesh);
                Show(root, mesh, SuburbsPalette.Material, ShadowCastingMode.Off);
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

        static bool OnRails(Vector2 p, float by)
        {
            for (int i = 1; i < Layout.Rails.Length; i++)
                if (new Layout.Lane(Layout.Rails[i - 1].x, Layout.Rails[i - 1].y, Layout.Rails[i].x, Layout.Rails[i].y, by * 2f).Contains(p))
                    return true;
            return false;
        }

        // ----- content -----

        static void AddLife(GameObject level)
        {
            level.AddComponent<FairLife>();
            var ambience = new SerializedObject(level.AddComponent<HarvestAmbience>());
            ambience.FindProperty("crowModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(SuburbsKit.PathOf("Crow"));
            ambience.ApplyModifiedPropertiesWithoutUndo();
        }

        static void PlaceStart(Scene scene)
        {
            GameObject player = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Player (Placeholder)");
            if (player == null)
            {
                notes.Add("no 'Player (Placeholder)' in the scene");
                return;
            }

            Vector3 p = player.transform.position;
            var moved = new Vector3(Layout.PlayerStart.x, p.y, Layout.PlayerStart.z);
            player.transform.position = moved;
            GameObject camera = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Main Camera");
            // further back on its own axis, or the tower of the Cathedral cuts into the near plane
            if (camera != null)
                camera.transform.position += moved - p - camera.transform.forward * CameraBack;
        }

        // the first Extraction Zone of the scene is the template, the others are clones of it
        static void PlaceExits(Scene scene)
        {
            var zones = scene.GetRootGameObjects().Where(g => g.name.StartsWith("Extraction Zone")).ToList();
            if (zones.Count == 0)
            {
                notes.Add("no 'Extraction Zone' to copy in the scene");
                return;
            }

            GameObject template = zones[0];
            for (int i = 1; i < zones.Count; i++)
                Object.DestroyImmediate(zones[i]);
            for (int i = 0; i < Layout.Exits.Length; i++)
            {
                ValeriaLayout.Exit e = Layout.Exits[i];
                GameObject zone = i == 0 ? template : Object.Instantiate(template);
                zone.name = "Extraction Zone " + e.Name;
                zone.transform.position = new Vector3(e.Position.x, template.transform.position.y, e.Position.z);
                var exit = zone.GetComponent<ExtractionZone>();
                exit.Locked = false;
                exit.Configure(e.Rule, e.OpensAfter, e.Name);
                EditorUtility.SetDirty(exit);
            }

            RaidSceneryBuilder.MarkExits(scene);
        }

        // Things of a variant hang below one object that RaidVariants removes in raids without it.
        static Transform Holder(Transform group, string variant, Dictionary<string, Transform> holders)
        {
            if (variant == null)
                return group;
            if (!holders.TryGetValue(variant, out Transform holder))
            {
                holder = new GameObject("Variant " + variant).transform;
                holder.SetParent(group, false);
                holder.gameObject.AddComponent<RaidVariantMark>().Variant = variant;
                holders[variant] = holder;
            }
            return holder;
        }

        static void PlaceContainers(Scene scene)
        {
            var group = new GameObject("Containers");
            SceneManager.MoveGameObjectToScene(group, scene);
            var holders = new Dictionary<string, Transform>();
            foreach (Layout.ContainerSpot spot in Layout.Containers)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ContainerFolder}/Container_{spot.Model}.prefab");
                if (prefab == null)
                {
                    notes.Add($"prefab for container {spot.Model} is missing, run Dustline > Build Containers first");
                    continue;
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.transform.SetParent(Holder(group.transform, spot.Variant, holders), false);
                bool indoors = Layout.Structures.Any(s => s.Enterable && s.Inside(spot.Position, 0f));
                float floor = indoors ? MapFloor.StandHeight(true) : MapFloor.Top;
                instance.transform.position = new Vector3(spot.X, floor, spot.Z);
                instance.transform.rotation = Quaternion.Euler(0f, spot.Yaw, 0f) * instance.transform.rotation;
                BuildingFloors.Seat(instance, floor);
                SetLootTier(instance, RaidVariety.BonusTier(spot.Model, Layout.LootTier(spot.Zone)));
                ClipScan.Note("container", instance, spot.Variant);
                ContainerMerge.Fold(instance, StorePiece);
            }

            SceneManager.MoveGameObjectToScene(new GameObject("Loot"), scene);
        }

        static void SetLootTier(GameObject container, int tier)
        {
            var loot = container.GetComponentInChildren<Loot.LootContainer>();
            if (loot == null || tier <= 0)
                return;
            var table = AssetDatabase.LoadAssetAtPath<Loot.LootTable>($"Assets/_Project/ScriptableObjects/LootTables/Loot_Tier{tier}.asset");
            if (table == null)
            {
                notes.Add($"Loot_Tier{tier} is missing");
                return;
            }

            var so = new SerializedObject(loot);
            so.FindProperty("bonusTable").objectReferenceValue = table;
            so.FindProperty("bonusMin").intValue = 1;
            so.FindProperty("bonusMax").intValue = tier == 1 ? 1 : 2;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void PlaceEnemies(Scene scene, Characters.EnemyAvatar look)
        {
            GameObject group = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Enemies");
            if (group == null)
            {
                group = new GameObject("Enemies");
                SceneManager.MoveGameObjectToScene(group, scene);
            }
            foreach (Transform child in group.transform.Cast<Transform>().ToArray())
                Object.DestroyImmediate(child.gameObject);

            var holders = new Dictionary<string, Transform>();
            foreach (Layout.Squad squad in Layout.Squads)
            {
                Transform parent = Holder(group.transform, squad.Variant, holders);
                var taken = new List<Vector3>();
                var members = new List<Enemies.RangedEnemy>();
                foreach (SuburbsLayout.Member member in squad.Members)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{member.Prefab}.prefab");
                    if (prefab == null)
                    {
                        notes.Add($"enemy prefab {member.Prefab} is missing, {StandInEnemy} takes the place");
                        prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{StandInEnemy}.prefab");
                        if (prefab == null)
                            continue;
                    }

                    for (int i = 0; i < member.Count; i++)
                    {
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                        instance.transform.SetParent(parent, false);
                        instance.name = $"{squad.Id}_{member.Prefab}_{taken.Count}";
                        // the root of an enemy is the middle of its body, the big ones are scaled up
                        instance.transform.position = FreeSpot(squad.Position, taken) + Vector3.up * EnemyHeight * prefab.transform.localScale.y;
                        instance.transform.rotation = Quaternion.Euler(0f, 210f, 0f);
                        if (look != null && instance.GetComponent<Characters.EnemyAvatar>() == null)
                            EditorUtility.CopySerialized(look, instance.AddComponent<Characters.EnemyAvatar>());
                        members.Add(instance.GetComponent<Enemies.RangedEnemy>());
                    }
                }

                var brain = new GameObject("Squad " + squad.Id);
                brain.transform.SetParent(parent, false);
                brain.transform.position = squad.Position;
                brain.AddComponent<Enemies.SquadBrain>().Setup(squad.Routine, squad.Waypoints, members.ToArray());
            }
        }

        // The nearest place around a post that is on the NavMesh, in sight of it, and 1.5 m from the others.
        static Vector3 FreeSpot(Vector3 post, List<Vector3> taken)
        {
            Vector3 home = NavMesh.SamplePosition(post, out NavMeshHit near, 2f, NavMesh.AllAreas) ? near.position : post;
            for (int ring = 0; ring < 4; ring++)
                for (int i = 0; i < (ring == 0 ? 1 : 8); i++)
                {
                    Vector3 at = home + Quaternion.Euler(0f, i * 45f + ring * 20f, 0f) * Vector3.right * (ring * 1.6f);
                    if (!NavMesh.SamplePosition(at, out NavMeshHit found, 0.5f, NavMesh.AllAreas) || taken.Any(t => (t - found.position).sqrMagnitude < 2.2f) ||
                        NavMesh.Raycast(home, found.position, out _, NavMesh.AllAreas))
                        continue;
                    var spot = new Vector3(found.position.x, 0f, found.position.z);
                    taken.Add(spot);
                    return spot;
                }
            notes.Add($"no room for an enemy at {post}");
            taken.Add(post);
            return post;
        }

        // The scavenger prefab has no avatar, the scavengers of the tutorial map carry it (see ValeriaBuilder). Copied onto
        // a temporary object, which the caller destroys.
        static Characters.EnemyAvatar ScavengerLook(out GameObject keep)
        {
            keep = null;
            if (!File.Exists(TutorialScene))
                return null;
            Scene tutorial = EditorSceneManager.OpenScene(TutorialScene, OpenSceneMode.Additive);
            try
            {
                Characters.EnemyAvatar source = tutorial.GetRootGameObjects()
                    .Where(g => g.name == "Enemies")
                    .SelectMany(g => g.GetComponentsInChildren<Characters.EnemyAvatar>(true))
                    .FirstOrDefault(a => PrefabUtility.GetCorrespondingObjectFromSource(a.gameObject)?.name == Enemies.EnemyRoster.Scavenger);
                if (source == null)
                {
                    notes.Add("no scavenger with an avatar in the tutorial map, the scavengers stay plain");
                    return null;
                }
                keep = new GameObject("Avatar Template");
                var copy = keep.AddComponent<Characters.EnemyAvatar>();
                EditorUtility.CopySerialized(source, copy);
                return copy;
            }
            finally
            {
                EditorSceneManager.CloseScene(tutorial, true);
            }
        }

        // ----- NavMesh and settings -----

        static void BakeNavMesh(GameObject level)
        {
            Physics.SyncTransforms();
            var surface = level.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            AssetDatabase.DeleteAsset(NavMeshAsset);
            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshAsset);
        }

        static void AddToBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == TargetScene))
                return;
            scenes.Add(new EditorBuildSettingsScene(TargetScene, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static Material Mat(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            Directory.CreateDirectory(MaterialFolder);
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.05f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
