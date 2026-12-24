using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Dustline.Raid;
using Dustline.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Layout = Dustline.Raid.CheckpointLayout;

namespace Dustline.EditorTools
{
    // Builds Checkpoint Zero (Raid_Checkpoint.unity) from CheckpointLayout: a fresh copy of Raid.unity every time, emptied of
    // Valeria, then the ground from the queue to the cherry trees, the river, the wall with its storeys and its walk, The Eye,
    // the places, fences, the cars on the way of the tank, dressing, containers, exits, the NavMesh and all squads. What moves
    // at the border (searchlights, guns, gate, mines, belt, raft, cable, visa desks) and the events are not in the scene: the
    // game puts them up. A model that is missing stands in as a grey box of the size it should have and is named in
    // LastReport. Paulingo waits on
    // his plaza, his prefab comes from CheckpointEnemyBuilder. Safe to run again.
    // Ground, river, vault: CheckpointBuilder.Ground.cs. Wall and tower: CheckpointBuilder.Wall.cs. Places, fences, cars and
    // dressing: CheckpointBuilder.Places.cs.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class CheckpointBuilder
    {
        const string SourceScene = "Assets/_Project/Scenes/Raid.unity";
        const string TutorialScene = "Assets/_Project/Scenes/Raid_Tutorial.unity";
        const string TargetScene = "Assets/_Project/Scenes/" + CheckpointPlan.SceneName + ".unity";
        const string NavMeshAsset = "Assets/_Project/Scenes/" + CheckpointPlan.SceneName + "_NavMesh.asset";
        // three files, so none gets too big for GitHub
        const string WallMeshes = CheckpointKit.Folder + "/Generated/CheckpointWall.asset";
        const string PieceMeshes = CheckpointKit.Folder + "/Generated/CheckpointPieces.asset";
        const string GroundMeshes = CheckpointKit.Folder + "/Generated/CheckpointGround.asset";
        const string MaterialFolder = "Assets/_Project/Art/Materials/Checkpoint";
        const string PaletteTexture = MaterialFolder + "/CheckpointPalette.png";
        const string PaletteMaterial = MaterialFolder + "/CheckpointPalette.mat";
        const string ContainerFolder = "Assets/_Project/Prefabs/Containers";
        const string EnemyFolder = "Assets/_Project/Prefabs/Enemies";
        public const string LevelRoot = "Checkpoint Level";
        const string StandInEnemy = "Enemy_Raider";
        const float EnemyHeight = 1.1f, CameraBack = 10f;

        static readonly string[] OldContent =
        {
            "Tutorial", "Raid Forest", "Raid Props", "Raid Environment", "Ground (Placeholder)", "Raid Bounds", "Containers", "Loot", "Valeria Level", LevelRoot
        };

        static readonly SortedSet<string> notes = new SortedSet<string>();
        static SuburbsMeshStore walls, pieces, ground;

        // What the last build found. Starts with "OK" or "PROBLEMS".
        public static string LastReport { get; private set; } = "not built yet";

        [MenuItem("Dustline/Build Checkpoint Zero")]
        public static void Build()
        {
            notes.Clear();
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    LastReport = $"PROBLEMS\nSave or discard the changes in {SceneManager.GetSceneAt(i).name} first, then build Checkpoint Zero again.";
                    Debug.LogError(LastReport);
                    return;
                }

            LastReport = "PROBLEMS\nthe build stopped with an error, see the console";
            // a mistake in the lists must not stop the build, the report names it
            Step("layout check", () =>
            {
                foreach (string problem in CheckpointCheck.Problems())
                    notes.Add("layout: " + problem);
            });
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
            walls = SuburbsAssetStore.Create(WallMeshes);
            pieces = SuburbsAssetStore.Create(PieceMeshes);
            ground = SuburbsAssetStore.Create(GroundMeshes);
            SuburbsPalette.Begin(PaletteTexture, PaletteMaterial);
            ClipScan.Begin("Checkpoint");
            try
            {
                Step("ground", () => BuildGround(level.transform));
                Step("river", () => BuildRiver(level.transform));
                Step("ground textures", () => GroundLook.Apply(level.transform, StoreGround));
                Step("boundary", () => BuildBoundary(level.transform));
                Step("vault", () => BuildVault(level.transform));
                Step("wall", () => PlaceWall(level.transform));
                Step("tower", () => PlaceTower(level.transform));
                Step("wall ends and wire", () => PlaceWallEnds(level.transform));
                Step("places", () => PlaceLandmarks(level.transform));
                Step("fences", () => PlaceFences(level.transform));
                Step("cars for the tank", () => PlaceCrushables(level.transform));
                Step("dressing", () => PlaceDressing(level.transform));
                Step("small things", () => PlaceSmallThings(level.transform));
                Step("backdrop", () => PlaceBackdrop(level.transform));
                Step("edge", () => MapBorderBuilder.Build(level.transform, Core.SceneNames.RaidCheckpoint));
                Step("containers", () => PlaceContainers(scene));
            }
            finally
            {
                // also after an error: the palette must be written, or everything built so far has the wrong colors
                SuburbsPalette.End();
                ClipScan.End();
            }

            level.AddComponent<CheckpointAmbience>();
            // three storeys: sight, shots and blasts stay on theirs
            new GameObject("Floor Tracker").AddComponent<FloorTracker>().transform.SetParent(level.transform, false);
            Step("keep free", () => KeepFree(level.transform));
            level.AddComponent<RaidVariants>().Setup(Layout.Variants);
            Step("start", () => PlaceStart(scene));
            Step("exits", () => PlaceExits(scene));
            Step("NavMesh", () => BakeNavMesh(level));
            // on the baked NavMesh, so nobody starts inside a car
            Step("enemies", () => PlaceEnemies(scene, look));
            if (keep != null)
                Object.DestroyImmediate(keep);
            AddToBuildSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Report(level);
            ClipScan.Scene("Checkpoint");
            MinimapBaker.BakeOne(Core.SceneNames.RaidCheckpoint);
        }

        // One part that fails must not take the others with it: the report names it, the console has the trace.
        static void Step(string name, System.Action build)
        {
            try
            {
                build();
            }
            catch (System.Exception e)
            {
                notes.Add($"FAILED: {name}: {e.GetType().Name}: {e.Message}");
                Debug.LogException(e);
            }
        }

        static void Report(GameObject level)
        {
            string nav = CheckpointNavCheck.Run();
            foreach (string file in new[] { WallMeshes, PieceMeshes, GroundMeshes })
                if (new FileInfo(file).Length > 60L * 1024 * 1024)
                    notes.Add($"over 60 MB: {file}");
            long triangles = 0;
            MeshRenderer[] renderers = level.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToArray();
            foreach (MeshRenderer r in renderers)
                if (r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null)
                    for (int sub = 0; sub < f.sharedMesh.subMeshCount; sub++)
                        triangles += f.sharedMesh.GetIndexCount(sub) / 3;
            bool failed = notes.Any(n => n.StartsWith("FAILED") || n.StartsWith("layout: "));
            var text = new StringBuilder();
            text.AppendLine(nav.Length == 0 && !failed ? "OK, everything reachable" : "PROBLEMS\n" + nav);
            text.AppendLine($"{renderers.Length} renderers, {triangles / 1000} k triangles");
            foreach (string note in notes)
                text.AppendLine(note);
            LastReport = text.ToString();
            if (nav.Length == 0 && notes.Count == 0)
                Debug.Log("Checkpoint Zero built. " + LastReport);
            else
                Debug.LogWarning("Checkpoint Zero built. " + LastReport);
        }

        static void StoreGround(Mesh mesh) => SuburbsAssetStore.Add(ground, mesh);
        static void StorePiece(Mesh mesh) => SuburbsAssetStore.Add(pieces, mesh);
        static void StoreWall(Mesh mesh) => SuburbsAssetStore.Add(walls, mesh);

        static void Clear(Scene scene)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                if (OldContent.Contains(go.name))
                    Object.DestroyImmediate(go);
            foreach (NavMeshSurface surface in Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include))
                if (surface.gameObject.scene == scene)
                    Object.DestroyImmediate(surface);
        }

        static Transform Group(Transform level, string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(level, false);
            return root;
        }

        static Material Grey() => Mat("Checkpoint_StandIn", new Color(0.55f, 0.55f, 0.56f));

        // ----- pieces -----

        // walked on, not into. CheckpointMeasures leaves the same ones out (tools/checkpoint_measures.py).
        static readonly string[] Walked = { "COL_Ramp", "COL_Deck", "COL_Floor", "COL_Platform", "COL_Stair", "COL_Step", "COL_Slab", "COL_Roof" };
        // the closed space below a stair is not walked on although it begins like one
        static readonly string[] Solid = { "COL_Stair_Below", "COL_Stair_Front" };

        // COL_ boxes become colliders nobody walks on, except the Walked ones. Null without its model.
        static GameObject PlaceOwn(string piece, Vector3 position, float yaw, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CheckpointKit.PathOf(piece));
            if (prefab == null)
                return null;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene);
            instance.transform.SetParent(parent, false);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f) * prefab.transform.rotation);
            DepotFold.Unpack(instance);
            instance.name = piece;
            foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("COL_"))
                    continue;
                // added while the mesh is still there, so the box takes its size
                if (t.GetComponent<Collider>() == null)
                    t.gameObject.AddComponent<BoxCollider>();
                // gone for good: a StoreyBuilding switches everything below it on again
                if (t.TryGetComponent(out MeshRenderer renderer))
                    DepotFold.Drop(renderer);
                if (!Walked.Any(t.name.StartsWith) || Solid.Any(t.name.StartsWith))
                    SuburbsGeometry.NotWalkable(t.gameObject);
            }
            OldTownBuilder.NameLights(instance);
            return instance;
        }

        // A piece of the kit, or a grey box of its size.
        static GameObject Place(string piece, Vector3 position, float yaw, Transform parent)
        {
            GameObject placed = PlaceOwn(piece, position, yaw, parent);
            if (placed != null)
            {
                Paint(placed, piece, position);
                return placed;
            }

            notes.Add("no model for " + piece);
            SuburbsKit.Piece info = CheckpointKit.Info(piece);
            GameObject box = SuburbsGeometry.Slab(parent, piece, position.x, position.z, info.Size.x, info.Size.z, info.Size.y, Grey());
            box.transform.SetPositionAndRotation(position + Vector3.up * (info.Size.y * 0.5f), Quaternion.Euler(0f, yaw, 0f));
            // what one walks through or below
            if (!info.Solid || CheckpointKit.Footprint(piece).Length != 1)
                Object.DestroyImmediate(box.GetComponent<Collider>());
            return box;
        }

        // The queue is full of the same few models: each car wears the colour the dressing gives it.
        static void Paint(GameObject placed, string piece, Vector3 position)
        {
            string key = piece.StartsWith("Car_") ? CheckpointDressing.PaintOf(piece, position.x, position.z) : null;
            if (key == null)
                return;
            foreach (Renderer r in placed.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = r.sharedMaterials.Select(m =>
                    m != null && m.name.StartsWith(CheckpointDressing.PaintMaterial) ? Mat("Checkpoint_" + key, CheckpointDressing.Palette[key]) : m).ToArray();
        }

        // Only what the mechanics move keeps its moving parts, everything else is folded into its body.
        static void Settle(GameObject piece, bool moves)
        {
            DepotFold.Unpack(piece);
            if (!moves)
                foreach (Transform t in piece.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Anim_"))
                        t.name = "Still_" + t.name.Substring(5);
            DepotFold.Movers(piece, StorePiece);
            foreach (Collider c in piece.GetComponentsInChildren<Collider>(true))
                if (DepotFold.Mover(c.transform, piece.transform) != null)
                    LeaveOut(c.gameObject);
        }

        // not part of the NavMesh
        static void LeaveOut(GameObject go) => (go.TryGetComponent(out NavMeshModifier has) ? has : go.AddComponent<NavMeshModifier>()).ignoreFromBuild = true;

        // a box that is only there to block
        static void Block(Transform parent, string name, Vector3 center, Vector3 size, float yaw = 0f)
        {
            Transform box = Group(parent, name);
            box.SetPositionAndRotation(center, Quaternion.Euler(0f, yaw, 0f));
            box.gameObject.AddComponent<BoxCollider>().size = size;
            SuburbsGeometry.NotWalkable(box.gameObject);
        }

        // on the floor of a house, or on its storey
        static Vector3 OnStorey(Vector3 p) => new Vector3(p.x, Layout.StandHeight(p), p.z);

        // ----- content -----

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
            // further back on its own axis, so nothing tall cuts into the near plane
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
            float height = template.transform.position.y;
            for (int i = 1; i < zones.Count; i++)
                Object.DestroyImmediate(zones[i]);
            for (int i = 0; i < Layout.Exits.Length; i++)
            {
                ValeriaLayout.Exit e = Layout.Exits[i];
                GameObject zone = i == 0 ? template : Object.Instantiate(template);
                zone.name = "Extraction Zone " + e.Name;
                zone.transform.position = e.Position + Vector3.up * height;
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
                Vector3 at = OnStorey(spot.Position);
                instance.transform.position = at;
                instance.transform.rotation = Quaternion.Euler(0f, spot.Yaw, 0f) * instance.transform.rotation;
                BuildingFloors.Seat(instance, at.y);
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

            if (!Layout.Squads.Any(s => s.Boss))
                notes.Add("no boss: CheckpointLayout.Squads has no squad for Paulingo");
            if (AssetDatabase.FindAssets("Container_CorpsePaulingo").Length == 0)
                notes.Add("Container_CorpsePaulingo is missing, run Dustline > Build Checkpoint Enemies first");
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

        // The nearest place around a post that is on the NavMesh of its floor, in sight of it, and 1.5 m from the others.
        static Vector3 FreeSpot(Vector3 post, List<Vector3> taken)
        {
            Vector3 home = OnFloor(post, 2.5f, out Vector3 near) ? near : post;
            for (int ring = 0; ring < 4; ring++)
                for (int i = 0; i < (ring == 0 ? 1 : 8); i++)
                {
                    Vector3 at = home + Quaternion.Euler(0f, i * 45f + ring * 20f, 0f) * Vector3.right * (ring * 1.6f);
                    if (!OnFloor(at, 0.5f, out Vector3 found) || taken.Any(t => Flat(t - found) < 2.2f) || NavMesh.Raycast(home, found, out _, NavMesh.AllAreas))
                        continue;
                    found.y = post.y;
                    taken.Add(found);
                    return found;
                }
            notes.Add($"no room for an enemy at {post}");
            home.y = post.y;
            taken.Add(home);
            return home;
        }

        static float Flat(Vector3 v) => v.x * v.x + v.z * v.z;

        static bool OnFloor(Vector3 at, float within, out Vector3 found)
        {
            bool hit = NavMesh.SamplePosition(at, out NavMeshHit near, within, NavMesh.AllAreas) && Mathf.Abs(near.position.y - at.y) < 0.6f;
            found = near.position;
            return hit;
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

        static Material Mat(string name, Color color, float smoothness = 0.05f)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            Directory.CreateDirectory(MaterialFolder);
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
