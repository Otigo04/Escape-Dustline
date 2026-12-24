using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Raid;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Dustline.EditorTools
{
    // Builds Valeria Village (Raid.unity) from ValeriaLayout: ground, roads, the farm, the village with chapel and ruin,
    // the guard post and the Warlord's camp from the Suburbs kit, dressing, forest, three exits with their rules,
    // containers with loot tiers, squads, the NavMesh and the minimap. The small old map lives on as Raid_Tutorial.unity
    // (copied once, before the first build) and is never touched here. Safe to run again.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ValeriaBuilder
    {
        const string TargetScene = "Assets/_Project/Scenes/Raid.unity";
        const string TutorialScene = "Assets/_Project/Scenes/Raid_Tutorial.unity";
        const string NavMeshAsset = "Assets/_Project/Scenes/Raid_NavMesh.asset";
        const string MeshAsset = "Assets/_Project/Art/Models/Valeria/Generated/ValeriaPieces.asset";
        const string MaterialFolder = "Assets/_Project/Art/Materials/Valeria";
        // one material for every merged mesh, colors in a small texture (SuburbsPalette); Valeria's own, not the Suburbs'
        const string PaletteTexture = "Assets/_Project/Art/Materials/Valeria/ValeriaPalette.png";
        const string PaletteMaterial = "Assets/_Project/Art/Materials/Valeria/ValeriaPalette.mat";
        const string ContainerFolder = "Assets/_Project/Prefabs/Containers";
        const string EnemyFolder = "Assets/_Project/Prefabs/Enemies";
        const string LevelRoot = "Valeria Level";
        const float EnemyHeight = 1.1f;

        // everything of the old map and of an earlier build
        static readonly string[] OldContent =
        {
            "Tutorial", "Raid Forest", "Raid Props", "Raid Environment", "Ground (Placeholder)", "Raid Bounds", "Containers", "Loot", LevelRoot
        };

        static SuburbsMeshStore store;
        // the clutter planned for the inside of each building (InteriorPlanner), placed with the dressing
        static readonly List<PropSpot> interior = new List<PropSpot>();

        [MenuItem("Dustline/Build Valeria")]
        public static void Build()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    Debug.LogError($"Save or discard the changes in {SceneManager.GetSceneAt(i).name} first, then build Valeria again.");
                    return;
                }
            }

            // the tutorial keeps the old map: copy it before the first build takes it apart
            if (!File.Exists(TutorialScene) && !AssetDatabase.CopyAsset(TargetScene, TutorialScene))
            {
                Debug.LogError("Could not keep the tutorial map as " + TutorialScene);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);
            // the look is copied onto a temporary object in this scene, destroyed after the enemies are placed
            Characters.EnemyAvatar look = ScavengerLook(out GameObject keep);
            Clear(scene);

            var level = new GameObject(LevelRoot);
            SceneManager.MoveGameObjectToScene(level, scene);
            Directory.CreateDirectory(Path.GetDirectoryName(MeshAsset));
            store = SuburbsAssetStore.Create(MeshAsset);
            SuburbsPalette.Begin(PaletteTexture, PaletteMaterial);
            interior.Clear();

            BuildGround(level.transform);
            BuildBlockers(level.transform);
            BuildBoundary(level.transform);
            GroundLook.Apply(level.transform, m => SuburbsAssetStore.Add(store, m));
            PlaceStructures(level.transform);
            PlaceDressing(level.transform);
            GroundDetailBuilder.Build(level.transform, GroundDetail.Generate(GroundDetail.Valeria(), ValeriaDressing.Seed), true, m => SuburbsAssetStore.Add(store, m));
            PowerLines.Build(level.transform, ValeriaDressing.Generate(), m => SuburbsAssetStore.Add(store, m));
            PlantForest(level.transform);
            MapEdgeBuilder.Plant(level.transform, MapEdges.Valeria, new MapEdgeBuilder.Colors(0x3F5B34, 0x567542, 0x708F50, 0x6E6A61, 0x8A857A, 0xA39D90), m => SuburbsAssetStore.Add(store, m));
            level.AddComponent<ValeriaLife>();
            SuburbsBuilder.AddAnimals(level, WildLife.Map.Valeria);
            level.AddComponent<RaidVariants>().Setup(ValeriaLayout.Variants);

            PlaceStart(scene);
            PlaceExits(scene);
            PlaceContainers(scene);
            PlaceEnemies(scene, look);
            if (keep != null)
                Object.DestroyImmediate(keep);
            SuburbsPalette.End();
            BakeNavMesh(level);
            AddToBuildSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            MinimapBaker.BakeOne(Core.SceneNames.Raid);

            string problems = ValeriaNavCheck.Run();
            if (problems.Length > 0)
                Debug.LogWarning("Valeria built, but:\n" + problems);
            else
                Debug.Log("Valeria built, everything reachable.");
        }

        static void Clear(Scene scene)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                if (OldContent.Contains(go.name))
                    Object.DestroyImmediate(go);
            foreach (NavMeshSurface surface in Object.FindObjectsByType<NavMeshSurface>())
                if (surface.gameObject.scene == scene)
                    Object.DestroyImmediate(surface);
        }

        // ----- ground -----

        static void BuildGround(Transform level)
        {
            float size = ValeriaLayout.Half * 2f + 4f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Ground";
            go.transform.SetParent(level, false);
            go.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            go.transform.localScale = new Vector3(size, 0.2f, size);
            go.GetComponent<Renderer>().sharedMaterial = Mat("Valeria_Meadow", new Color(0.45f, 0.5f, 0.27f));
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);

            foreach (SuburbsLayout.Patch patch in ValeriaLayout.Patches)
                // gardens and fields lie under the ways and yards that cross them, as in the Suburbs: two at one height flicker
                Quad(level, "Ground " + patch.Id, patch.Area, patch.Height, PatchMaterial(patch.Kind));

            // verge, road and dirt paths, round ends, turning circles (shared with the Suburbs, SuburbsGeometry.BuildRoads)
            SuburbsGeometry.BuildRoads(level, ValeriaLayout.Roads, ValeriaLayout.Patches, ValeriaLayout.Half, store,
                Mat("Valeria_Verge", new Color(0.5f, 0.45f, 0.33f)), Mat("Valeria_Road", new Color(0.36f, 0.34f, 0.31f)),
                Mat("Valeria_Dirt", new Color(0.55f, 0.44f, 0.3f)), Mat("Valeria_Cobbles", new Color(0.58f, 0.54f, 0.47f)), "Verge", 1.4f);
        }

        static Material PatchMaterial(PatchKind kind)
        {
            switch (kind)
            {
                case PatchKind.Paving: return Mat("Valeria_Cobbles", new Color(0.58f, 0.54f, 0.47f));
                case PatchKind.Asphalt: return Mat("Valeria_Trampled", new Color(0.44f, 0.38f, 0.29f));
                case PatchKind.Field: return Mat("Valeria_Wheat", new Color(0.7f, 0.6f, 0.32f));
                default: return Mat("Valeria_Garden", new Color(0.4f, 0.33f, 0.22f));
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
            SuburbsAssetStore.Add(store, mesh);

            var go = new GameObject(name);
            go.transform.SetParent(level, false);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        static void BuildBlockers(Transform level)
        {
            foreach (SuburbsLayout.Blocker b in ValeriaLayout.Blockers)
            {
                Rect r = b.Area;
                if (b.Id == "pond")
                {
                    PondBuilder.Build(level, Pond.Valeria, 0.028f, Mat("Valeria_Garden", new Color(0.4f, 0.33f, 0.22f)), Mat("Valeria_Water", new Color(0.24f, 0.36f, 0.38f)),
                        Mat("Valeria_WaterDeep", new Color(0.17f, 0.28f, 0.31f)), m => SuburbsAssetStore.Add(store, m));
                }
                else
                {
                    GameObject slab = SuburbsGeometry.Slab(level, b.Id, r.center.x, r.center.y, r.width, r.height, 1f, Mat("Valeria_Stone", new Color(0.6f, 0.57f, 0.52f)));
                    // the fountain in the middle of the square, the box only blocks
                    GameObject well = b.Id == "well" ? Place("Fountain", new Vector3(r.center.x, 0f, r.center.y), 0f, level) : null;
                    if (well != null)
                    {
                        slab.GetComponent<Renderer>().enabled = false;
                        // stands outside the chunks: one palette renderer instead of one per part (the kit2 pieces have up to ~28)
                        Merge(well, _ => "Piece");
                    }
                }
            }
        }

        static void BuildBoundary(Transform level)
        {
            float h = ValeriaLayout.Half, span = h * 2f + 2f;
            var sides = new[] { ("N", 0f, h + 0.5f, span, 1f), ("S", 0f, -h - 0.5f, span, 1f), ("E", h + 0.5f, 0f, 1f, span), ("W", -h - 0.5f, 0f, 1f, span) };
            foreach (var (name, x, z, sx, sz) in sides)
                SuburbsGeometry.Slab(level, "Boundary_" + name, x, z, sx, sz, 4f, Mat("Valeria_Stone", Color.grey)).GetComponent<Renderer>().enabled = false;
        }

        // ----- buildings -----

        static void PlaceStructures(Transform level)
        {
            var root = new GameObject("Buildings").transform;
            root.SetParent(level, false);
            foreach (ValeriaLayout.Structure s in ValeriaLayout.Structures)
            {
                GameObject placed = SuburbsKitPlacer.TryPlace(s.Model, s.Center, s.Yaw, root);
                if (placed == null)
                {
                    if (s.Enterable)
                        SuburbsGeometry.BuildHollow(root, s.Id, s.Center, s.Size, s.Yaw, 3f, 2f);
                    else
                        SuburbsGeometry.Slab(root, s.Id, s.Center.x, s.Center.z, s.Size.x, s.Size.y, 4f, Mat("Valeria_Stone", Color.grey));
                    continue;
                }

                placed.name = s.Id;
                SuburbsKitPlacer.MakeRoom(placed, s.Model, s.Yaw);
                BuildingFloors.Lower(placed, s.Center, s.Yaw, s.Size);
                if (s.Piece != ValeriaPiece.Landmark)
                    SwingDoorBuilder.Hang(placed, s.Center, s.Yaw, s.Size, SuburbsLayout.DoorsOf(s.House));
                GroundLook.LayFloor(placed, s.Yaw, ThemeOf(s) + s.Piece, m => SuburbsAssetStore.Add(store, m));
                // a building with a floor plan is furnished by its model
                if (s.Enterable && HousePlans.Of(s.Model) == null)
                    interior.AddRange(InteriorDressing.Plan(placed, s.Center, s.Yaw, s.Size, ThemeOf(s), ContainersIn(s), s.Id, true, s.DoorXs));
                Merge(placed, SuburbsMeshMerge.BuildingGroups(s.Center, s.Yaw, s.Size));
                // a ruin: the roof fell in long ago
                if (s.Piece == ValeriaPiece.Ruin)
                {
                    Transform roof = placed.transform.Find("Deco_Roof");
                    if (roof != null)
                        Object.DestroyImmediate(roof.gameObject);
                }

                placed.AddComponent<CameraRig.FadeGroup>();
                if (s.Enterable)
                    AddCutaway(placed, s);
            }
        }

        static string ThemeOf(ValeriaLayout.Structure s) =>
            s.Piece == ValeriaPiece.Ruin ? "Ruin" : s.Piece == ValeriaPiece.House ? "House" : s.Kind.ToString();

        static IEnumerable<Vector3> ContainersIn(ValeriaLayout.Structure s) =>
            ValeriaLayout.Containers.Where(c => s.Inside(c.Position, 0f)).Select(c => c.Position);

        static void AddCutaway(GameObject building, ValeriaLayout.Structure s)
        {
            Renderer Part(string name)
            {
                Transform t = building.transform.Find(name);
                return t != null ? t.GetComponent<Renderer>() : null;
            }

            building.AddComponent<BuildingCutaway>().Setup(s.Center, s.Yaw, s.Size, Part("Deco_Roof"),
                Part("Wall_Front"), Part("Wall_Back"), Part("Wall_Left"), Part("Wall_Right"), Part("Inside"));
        }

        // One renderer per group (roof, four walls, inside), each with one submesh per material. Like SuburbsMeshMerge, but
        // without the Suburbs palette, into Valeria's own mesh asset.
        static void Merge(GameObject piece, System.Func<Renderer, string> groupOf)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(piece))
                PrefabUtility.UnpackPrefabInstance(piece, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            var groups = new Dictionary<string, Dictionary<Material, List<CombineInstance>>>();
            Matrix4x4 toPiece = piece.transform.worldToLocalMatrix;
            foreach (MeshRenderer renderer in piece.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.enabled || renderer.name.StartsWith("COL_") || Moves(renderer.transform))
                    continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                    continue;
                string group = groupOf(renderer);
                if (group == null)
                    continue;
                if (!groups.TryGetValue(group, out var byMaterial))
                    groups[group] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                Mesh mesh = filter.sharedMesh;
                Material[] own = renderer.sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    Material source = own[Mathf.Min(sub, own.Length - 1)];
                    if (!byMaterial.TryGetValue(source, out var list))
                        byMaterial[source] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = toPiece * renderer.localToWorldMatrix });
                }

                Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(filter);
            }

            foreach (var group in groups.OrderBy(g => g.Key))
            {
                // one submesh, one material: the colors go through the palette (a draw call per group, not per color)
                Mesh merged = SuburbsPalette.Flatten($"{piece.name} {group.Key}", group.Value);
                SuburbsAssetStore.Add(store, merged);

                var go = new GameObject(group.Key);
                go.transform.SetParent(piece.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = merged;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = SuburbsPalette.Material;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            }

            foreach (Transform t in piece.GetComponentsInChildren<Transform>(true).Reverse())
                if (t != piece.transform && t.childCount == 0 && t.GetComponents<Component>().Length == 1 && !IsMark(t.name))
                    Object.DestroyImmediate(t.gameObject);
        }

        static bool Moves(Transform t)
        {
            for (; t != null; t = t.parent)
                if (t.name.StartsWith("Anim_") || t.name.StartsWith("Glow_"))
                    return true;
            return false;
        }

        static bool IsMark(string name) => name.StartsWith("Light") || name.StartsWith("Anim_") || name == "Door" || name.StartsWith("Chimney") || name.StartsWith("Wing_");

        // A piece of the Valeria kit (own folder, same rules as SuburbsKitPlacer: COL_ become colliders, never walkable),
        // else one of the Suburbs kit. Missing Valeria models stand in as a box of their catalog size.
        static GameObject Place(string piece, Vector3 position, float yaw, Transform parent)
        {
            if (!ValeriaKit.Has(piece))
                return SuburbsKitPlacer.PlaceProp(piece, position, yaw, parent);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ValeriaKit.PathOf(piece));
            if (prefab == null)
            {
                SuburbsKit.Piece info = ValeriaKit.Info(piece);
                GameObject box = SuburbsGeometry.Slab(parent, piece + " (greybox)", position.x, position.z, info.Size.x, info.Size.z, info.Size.y,
                    Mat("Valeria_Wood", new Color(0.48f, 0.36f, 0.24f)));
                box.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                return box;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene);
            instance.transform.SetParent(parent, false);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f) * prefab.transform.rotation);
            foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("COL_"))
                {
                    if (t.GetComponent<BoxCollider>() == null)
                        t.gameObject.AddComponent<BoxCollider>();
                    var renderer = t.GetComponent<MeshRenderer>();
                    if (renderer != null)
                        renderer.enabled = false;
                    SuburbsGeometry.NotWalkable(t.gameObject);
                }
                else if (!Moves(t))
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
                }
            }

            return instance;
        }

        // ----- dressing and forest -----

        static void PlaceDressing(Transform level)
        {
            var root = new GameObject("Valeria Dressing").transform;
            root.SetParent(level, false);
            foreach (ValeriaLayout.Prop p in ValeriaLayout.Props)
                if (p.Variant == null)
                    Place(p.Piece, p.Position, p.Yaw, root);
            foreach (PropSpot spot in ValeriaDressing.Generate())
                Place(spot.Piece, spot.Position, spot.Yaw, root);
            foreach (PropSpot spot in interior)
                BuildingFloors.Seat(Place(spot.Piece, spot.Position, spot.Yaw, root), spot.Position.y);
            // small things cast no shadow (phones)
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                if (r.bounds.size.y < 1.4f)
                    r.shadowCastingMode = ShadowCastingMode.Off;
            MergeDressing(root, level);
            PlaceVariantProps(level);
        }

        // The props of each variant (a camp, a roadblock, a stash) under one RaidVariantMark, folded into one renderer
        // ("Chunk ...", so the OcclusionFader leaves it), kept out of the dressing chunks: RaidVariants removes the whole
        // object in raids without it. Colliders stay; the NavMesh is baked with every variant in place.
        static void PlaceVariantProps(Transform level)
        {
            var root = new GameObject("Valeria Variants").transform;
            root.SetParent(level, false);
            foreach (var group in ValeriaLayout.Props.Where(p => p.Variant != null).GroupBy(p => p.Variant))
            {
                var holder = new GameObject("Variant " + group.Key);
                holder.transform.SetParent(root, false);
                holder.AddComponent<RaidVariantMark>().Variant = group.Key;
                foreach (ValeriaLayout.Prop p in group)
                {
                    GameObject placed = Place(p.Piece, p.Position, p.Yaw, holder.transform);
                    if (placed != null && PrefabUtility.IsPartOfPrefabInstance(placed))
                        PrefabUtility.UnpackPrefabInstance(placed, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                }
                Merge(holder, r => "Chunk Variant " + group.Key);
            }
        }

        const float DressingChunk = 16f, TallPiece = 2.3f;

        // 1300 single renderers would be far too many draw calls on a phone (like SuburbsChunkMerger, without the palette):
        // the low clutter (fences, hay, sandbags, crates, wrecks) is folded into one mesh per 16 m chunk and shadow mode,
        // one submesh per material, named "Chunk ..." so the OcclusionFader leaves it alone. Tall pieces (trees, lamps,
        // the windmill, the watchtower) can hide the player, so each stays single, folded into one renderer that fades
        // on its own. Colliders, moving parts (Anim_*) and marks (Light, Chimney) stay.
        static void MergeDressing(Transform dressing, Transform level)
        {
            foreach (Transform child in dressing.Cast<Transform>().ToArray())
                if (PrefabUtility.IsPartOfPrefabInstance(child.gameObject))
                    PrefabUtility.UnpackPrefabInstance(child.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            var chunks = new Dictionary<(int x, int z, bool shadows), Dictionary<Material, List<CombineInstance>>>();
            foreach (Transform piece in dressing.Cast<Transform>().ToArray())
            {
                MeshRenderer[] renderers = piece.GetComponentsInChildren<MeshRenderer>(true)
                    .Where(r => r.enabled && !r.name.StartsWith("COL_") && !Moves(r.transform)).ToArray();
                if (renderers.Length == 0)
                    continue;
                if (renderers.Max(r => r.bounds.max.y) > TallPiece)
                {
                    bool shadows = renderers.Any(r => r.shadowCastingMode != ShadowCastingMode.Off);
                    Merge(piece.gameObject, r => "Piece");
                    foreach (Renderer merged in piece.GetComponentsInChildren<Renderer>(true))
                        if (merged.name == "Piece" && !shadows)
                            merged.shadowCastingMode = ShadowCastingMode.Off;
                    piece.gameObject.AddComponent<CameraRig.FadeGroup>();
                    continue;
                }

                foreach (MeshRenderer renderer in renderers)
                {
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (filter == null || filter.sharedMesh == null)
                        continue;
                    Vector3 center = renderer.bounds.center;
                    var key = (Mathf.FloorToInt(center.x / DressingChunk), Mathf.FloorToInt(center.z / DressingChunk), renderer.shadowCastingMode != ShadowCastingMode.Off);
                    if (!chunks.TryGetValue(key, out var byMaterial))
                        chunks[key] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                    Mesh mesh = filter.sharedMesh;
                    Material[] own = renderer.sharedMaterials;
                    for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    {
                        Material source = own[Mathf.Min(sub, own.Length - 1)];
                        if (!byMaterial.TryGetValue(source, out var list))
                            byMaterial[source] = list = new List<CombineInstance>();
                        list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = renderer.localToWorldMatrix });
                    }

                    Object.DestroyImmediate(renderer);
                    Object.DestroyImmediate(filter);
                }

                foreach (Transform t in piece.GetComponentsInChildren<Transform>(true).Reverse())
                    if (t != piece && t.childCount == 0 && t.GetComponents<Component>().Length == 1 && !IsMark(t.name))
                        Object.DestroyImmediate(t.gameObject);
            }

            var root = new GameObject("Valeria Chunks").transform;
            root.SetParent(level, false);
            foreach (var pair in chunks.OrderBy(p => p.Key.x).ThenBy(p => p.Key.z).ThenBy(p => p.Key.shadows))
            {
                string name = $"Chunk {pair.Key.x} {pair.Key.z}" + (pair.Key.shadows ? "" : " flat");
                Mesh merged = SuburbsPalette.Flatten(name, pair.Value);
                SuburbsAssetStore.Add(store, merged);

                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = merged;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = SuburbsPalette.Material;
                renderer.shadowCastingMode = pair.Key.shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            }
        }

        const float ForestEnd = 92f, TreeSpacing = 3f, ForestChunk = 16f;

        // A wood around the valley, merged per patch and material, without shadows; low on the camera side.
        static void PlantForest(Transform level)
        {
            var pine = AssetDatabase.LoadAssetAtPath<GameObject>(SuburbsKit.PathOf("Tree_Pine"));
            if (pine == null)
                return;
            // every submesh with its own material (kit2 parts carry several materials in one mesh)
            var parts = new List<(Mesh mesh, int sub, Matrix4x4 local, Material material)>();
            foreach (MeshFilter filter in pine.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.name.StartsWith("COL_"))
                    continue;
                Material[] own = filter.GetComponent<MeshRenderer>().sharedMaterials;
                for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
                    parts.Add((filter.sharedMesh, sub, pine.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix, own[Mathf.Min(sub, own.Length - 1)]));
            }

            float start = ValeriaLayout.Half + 1.2f;
            var chunks = new Dictionary<(int, int), Dictionary<Material, List<CombineInstance>>>();
            var random = new System.Random(77);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            int steps = Mathf.CeilToInt(2f * ForestEnd / TreeSpacing);
            for (int i = 0; i <= steps; i++)
            for (int j = 0; j <= steps; j++)
            {
                float x = -ForestEnd + i * TreeSpacing + Next(-0.8f, 0.8f);
                float z = -ForestEnd + j * TreeSpacing + Next(-0.8f, 0.8f);
                if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < start)
                    continue;
                float height = Next(5f, 8f);
                float nearSide = Mathf.Max(-x, -z) - start;
                if (nearSide > 0f && Mathf.Max(x, z) < start)
                    height = Mathf.Min(height, 1.2f + nearSide * 0.9f);
                Matrix4x4 place = Matrix4x4.TRS(new Vector3(x, 0f, z), Quaternion.Euler(0f, Next(0f, 360f), 0f), Vector3.one * (height / 6.5f)) *
                                  Matrix4x4.Rotate(pine.transform.rotation);
                var key = (Mathf.FloorToInt(x / ForestChunk), Mathf.FloorToInt(z / ForestChunk));
                if (!chunks.TryGetValue(key, out var byMaterial))
                    chunks[key] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                foreach (var (mesh, sub, local, material) in parts)
                {
                    if (!byMaterial.TryGetValue(material, out var list))
                        byMaterial[material] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = place * local });
                }
            }

            var root = new GameObject("Forest").transform;
            root.SetParent(level, false);
            // one palette mesh per patch (like the Suburbs forest), not one per material
            foreach (var pair in chunks)
            {
                Mesh mesh = SuburbsPalette.Flatten($"Forest {pair.Key.Item1} {pair.Key.Item2}", pair.Value);
                SuburbsAssetStore.Add(store, mesh);
                var go = new GameObject(mesh.name);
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
            var floorMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/ForestFloor.mat");
            if (floorMaterial != null)
                floor.GetComponent<MeshRenderer>().sharedMaterial = floorMaterial;
            floor.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // ----- content -----

        static void PlaceStart(Scene scene)
        {
            GameObject player = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Player (Placeholder)");
            if (player == null)
            {
                Debug.LogWarning("No 'Player (Placeholder)' in the scene.");
                return;
            }

            Vector3 p = player.transform.position;
            var moved = new Vector3(ValeriaLayout.PlayerStart.x, p.y, ValeriaLayout.PlayerStart.z);
            player.transform.position = moved;
            GameObject camera = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Main Camera");
            if (camera != null)
                camera.transform.position += moved - p;
        }

        // the first Extraction Zone of the scene is the template, the others are clones of it
        static void PlaceExits(Scene scene)
        {
            var zones = scene.GetRootGameObjects().Where(g => g.name.StartsWith("Extraction Zone")).ToList();
            if (zones.Count == 0)
            {
                Debug.LogWarning("No 'Extraction Zone' to copy in the scene.");
                return;
            }

            GameObject template = zones[0];
            for (int i = 1; i < zones.Count; i++)
                Object.DestroyImmediate(zones[i]);

            for (int i = 0; i < ValeriaLayout.Exits.Length; i++)
            {
                ValeriaLayout.Exit e = ValeriaLayout.Exits[i];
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

        static void PlaceContainers(Scene scene)
        {
            var group = new GameObject("Containers");
            SceneManager.MoveGameObjectToScene(group, scene);
            var holders = new Dictionary<string, Transform>();
            foreach (ValeriaLayout.ContainerSpot spot in ValeriaLayout.Containers)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ContainerFolder}/Container_{spot.Model}.prefab");
                if (prefab == null)
                {
                    Debug.LogWarning($"Prefab for {spot.Model} is missing. Run Dustline > Build Containers first.");
                    continue;
                }

                Transform parent = group.transform;
                if (spot.Variant != null && !holders.TryGetValue(spot.Variant, out parent))
                {
                    var holder = new GameObject("Variant " + spot.Variant);
                    holder.transform.SetParent(group.transform, false);
                    holder.AddComponent<RaidVariantMark>().Variant = spot.Variant;
                    holders[spot.Variant] = parent = holder.transform;
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.transform.SetParent(parent, false);
                instance.transform.position = new Vector3(spot.X, MapFloor.Top, spot.Z);
                instance.transform.rotation = Quaternion.Euler(0f, spot.Yaw, 0f) * instance.transform.rotation;
                bool indoors = ValeriaLayout.Structures.Any(s => s.Enterable && s.Inside(spot.Position, 0f));
                BuildingFloors.Seat(instance, indoors ? MapFloor.StandHeight(true) : MapFloor.Top);
                SetLootTier(instance, RaidVariety.BonusTier(spot.Model, ValeriaLayout.LootTier(spot.Zone)));
                // a container is 10 to 20 small parts: folded into a body and a lid, only the body casts a shadow
                ContainerMerge.Fold(instance, m => { SuburbsAssetStore.Add(store, m); });
            }

            var loot = new GameObject("Loot");
            SceneManager.MoveGameObjectToScene(loot, scene);
        }

        static void SetLootTier(GameObject container, int tier)
        {
            var loot = container.GetComponentInChildren<Loot.LootContainer>();
            if (loot == null || tier <= 0)
                return;
            var table = AssetDatabase.LoadAssetAtPath<Loot.LootTable>($"Assets/_Project/ScriptableObjects/LootTables/Loot_Tier{tier}.asset");
            if (table == null)
            {
                Debug.LogWarning($"Loot_Tier{tier} is missing. Run Dustline > Build Suburbs Content first.");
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
            foreach (ValeriaLayout.Squad squad in ValeriaLayout.Squads)
            {
                Transform parent = group.transform;
                if (squad.Variant != null && !holders.TryGetValue(squad.Variant, out parent))
                {
                    var holder = new GameObject("Variant " + squad.Variant);
                    holder.transform.SetParent(group.transform, false);
                    holder.AddComponent<RaidVariantMark>().Variant = squad.Variant;
                    holders[squad.Variant] = parent = holder.transform;
                }

                int total = squad.Members.Sum(m => m.Count);
                int index = 0;
                var members = new List<Enemies.RangedEnemy>();
                foreach (SuburbsLayout.Member member in squad.Members)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{member.Prefab}.prefab");
                    if (prefab == null)
                    {
                        Debug.LogWarning("Missing enemy prefab " + member.Prefab);
                        continue;
                    }

                    for (int i = 0; i < member.Count; i++, index++)
                    {
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                        instance.transform.SetParent(parent, false);
                        instance.name = $"{squad.Id}_{member.Prefab}_{index}";
                        float height = member.Prefab == "Enemy_Warlord" ? EnemyHeight * 1.45f
                            : member.Prefab == "Enemy_Captain" ? EnemyHeight * 1.35f : EnemyHeight;
                        instance.transform.position = squad.Position + new Vector3((index - (total - 1) * 0.5f) * 1.6f, height, 0f);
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

        // The scavenger prefab has no avatar, the scavengers of the tutorial map carry it. Copied onto a temporary
        // object, which the caller destroys.
        static Characters.EnemyAvatar ScavengerLook(out GameObject keep)
        {
            keep = null;
            Scene tutorial = EditorSceneManager.OpenScene(TutorialScene, OpenSceneMode.Additive);
            try
            {
                Characters.EnemyAvatar source = tutorial.GetRootGameObjects()
                    .Where(g => g.name == "Enemies")
                    .SelectMany(g => g.GetComponentsInChildren<Characters.EnemyAvatar>(true))
                    .FirstOrDefault(a => IsPrefab(a.gameObject, ValeriaLayout.Scavenger));
                if (source == null)
                {
                    Debug.LogWarning("No scavenger with an avatar in the tutorial map, the scavengers stay plain.");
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

        static bool IsPrefab(GameObject instance, string prefabName)
        {
            GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(instance);
            return source != null && source.name == prefabName;
        }

        // ----- NavMesh, build settings, escalation -----

        static void BakeNavMesh(GameObject level)
        {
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
            bool changed = false;
            foreach (string path in new[] { TargetScene, TutorialScene })
            {
                if (scenes.Any(s => s.path == path))
                    continue;
                scenes.Add(new EditorBuildSettingsScene(path, true));
                changed = true;
            }

            if (changed)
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
