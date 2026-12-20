using System.IO;
using System.Linq;
using Dustline.Raid;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Dustline.EditorTools
{
    // Builds the greybox of Tungelheim Suburbs from SuburbsLayout: boxes for what is solid, hollow houses with a door
    // for what you can enter, the start, three exits, containers and enemy squads, then bakes the NavMesh. The scene is a
    // copy of Raid.unity (player, camera, HUD and RaidManager come along), emptied of Valeria. Safe to run again.
    public static class SuburbsBuilder
    {
        const string SourceScene = "Assets/_Project/Scenes/Raid.unity";
        const string TargetScene = "Assets/_Project/Scenes/Raid_Suburbs.unity";
        const string NavMeshAsset = "Assets/_Project/Scenes/Raid_Suburbs_NavMesh.asset";
        const string MaterialFolder = "Assets/_Project/Art/Materials";
        const string ContainerFolder = "Assets/_Project/Prefabs/Containers";
        const string EnemyFolder = "Assets/_Project/Prefabs/Enemies";
        const string LevelRoot = "Suburbs Level";
        const float WallThickness = 0.3f;
        const float EnemyHeight = 1.1f;

        // Valeria content that does not belong into the new scene
        static readonly string[] Valeria =
        {
            "Tutorial", "Raid Forest", "Raid Props", "Raid Environment", "Ground (Placeholder)", "Raid Bounds", "Containers", LevelRoot
        };

        [MenuItem("Dustline/Build Suburbs (Greybox)")]
        public static void Build()
        {
            // no save dialog: it would block the Editor when the builder runs from the command line
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    Debug.LogError($"Save or discard the changes in {SceneManager.GetSceneAt(i).name} first, then build the Suburbs again.");
                    return;
                }
            }

            if (!File.Exists(TargetScene) && !AssetDatabase.CopyAsset(SourceScene, TargetScene))
            {
                Debug.LogError("Could not copy " + SourceScene);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);
            Clear(scene);

            var level = new GameObject(LevelRoot);
            SceneManager.MoveGameObjectToScene(level, scene);
            BuildGround(level.transform);
            BuildBoundary(level.transform);
            Material wall = Grey("Wall", new Color(0.62f, 0.6f, 0.56f));
            foreach (SuburbsLayout.Building b in SuburbsLayout.Buildings)
            {
                if (b.Enterable)
                    BuildHollow(level.transform, b.Id, b.Center, b.LocalSize, b.Yaw, Height(b.Kind), DoorWidth(b.Kind), wall);
                else
                    BuildSolid(level.transform, b.Id, b.Footprint, Height(b.Kind), wall);
            }

            foreach (SuburbsLayout.Plot p in SuburbsLayout.Plots)
                BuildHollow(level.transform, p.Id, p.Center, p.HouseSize, p.Yaw, 3f, 2f, wall);

            foreach (SuburbsLayout.Blocker b in SuburbsLayout.Blockers)
                BuildSolid(level.transform, b.Id, b.Area, b.Id == "pond" ? 0.8f : 2f, Grey("Blocker", new Color(0.35f, 0.45f, 0.55f)));

            PlaceStart(scene);
            PlaceExtractions(scene);
            PlaceContainers(scene);
            PlaceEnemies(scene);
            BakeNavMesh(level);
            AddToBuildSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            string problems = SuburbsNavCheck.Run();
            if (problems.Length > 0)
                Debug.LogWarning("Suburbs greybox built, but:\n" + problems);
            else
                Debug.Log("Suburbs greybox built, everything reachable.");
        }

        static void Clear(Scene scene)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                if (Valeria.Contains(go.name))
                    Object.DestroyImmediate(go);

            // ground loot of the old map
            GameObject loot = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Loot");
            if (loot != null)
                foreach (Transform child in loot.transform.Cast<Transform>().ToArray())
                    Object.DestroyImmediate(child.gameObject);
        }

        // ----- geometry -----

        static void BuildGround(Transform parent)
        {
            float size = SuburbsLayout.Half * 2f + 4f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Ground";
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, -0.1f, 0f);
            go.transform.localScale = new Vector3(size, 0.2f, size);
            go.GetComponent<Renderer>().sharedMaterial = Grey("Ground", new Color(0.55f, 0.47f, 0.35f));
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        static void BuildBoundary(Transform parent)
        {
            float h = SuburbsLayout.Half, span = h * 2f + 2f;
            var sides = new[] { ("N", 0f, h + 0.5f, span, 1f), ("S", 0f, -h - 0.5f, span, 1f), ("E", h + 0.5f, 0f, 1f, span), ("W", -h - 0.5f, 0f, 1f, span) };
            foreach (var (name, x, z, sx, sz) in sides)
            {
                GameObject wall = Slab(parent, "Boundary_" + name, x, z, sx, sz, 4f, Grey("Wall", Color.grey));
                wall.GetComponent<Renderer>().enabled = false;
            }
        }

        static void BuildSolid(Transform parent, string name, Rect area, float height, Material material) =>
            Slab(parent, name, area.center.x, area.center.y, area.width, area.height, height, material);

        // four walls, the front one (local +z) with a door gap in the middle, no roof (the greybox is looked into from
        // above). The walls hang under one object that carries the position and the turn.
        static void BuildHollow(Transform parent, string id, Vector3 center, Vector2 size, float yaw, float h, float door, Material material)
        {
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
        }

        static float DoorWidth(BuildingKind kind) =>
            kind == BuildingKind.Supermarket || kind == BuildingKind.School || kind == BuildingKind.Gym || kind == BuildingKind.Barn ? 4f : 2f;

        // a solid box that is never walkable, not even on its top, so no NavMesh islands form on roofs and walls
        static GameObject Slab(Transform parent, string name, float cx, float cz, float sx, float sz, float height, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(cx, height * 0.5f, cz);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(sx, height, sz);
            go.GetComponent<Renderer>().sharedMaterial = material;
            var modifier = go.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = 1; // built-in "Not Walkable"
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        static float Height(BuildingKind kind)
        {
            switch (kind)
            {
                case BuildingKind.GasStation: return 4f;
                case BuildingKind.Supermarket:
                case BuildingKind.School:
                case BuildingKind.Gym:
                case BuildingKind.Church: return 5f;
                case BuildingKind.Villa:
                case BuildingKind.VillaLarge:
                case BuildingKind.Barn: return 4f;
                case BuildingKind.BusShelter: return 2.5f;
                default: return 3f;
            }
        }

        static Material Grey(string name, Color color)
        {
            string path = $"{MaterialFolder}/Greybox_{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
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
            Vector3 moved = new Vector3(SuburbsLayout.PlayerStart.x, p.y, SuburbsLayout.PlayerStart.z);
            player.transform.position = moved;

            // the follow camera keeps the offset it has in the scene, so it moves along with the player
            GameObject camera = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Main Camera");
            if (camera != null)
                camera.transform.position += moved - p;
        }

        // the first Extraction Zone of the copied scene is the template, the others are clones of it
        static void PlaceExtractions(Scene scene)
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

            for (int i = 0; i < SuburbsLayout.Extractions.Length; i++)
            {
                SuburbsLayout.Extraction e = SuburbsLayout.Extractions[i];
                GameObject zone = i == 0 ? template : Object.Instantiate(template);
                zone.name = "Extraction Zone " + e.Name;
                zone.transform.position = new Vector3(e.Position.x, template.transform.position.y, e.Position.z);
            }

            RaidSceneryBuilder.MarkExits(scene);
        }

        static void PlaceContainers(Scene scene)
        {
            var group = new GameObject("Containers");
            SceneManager.MoveGameObjectToScene(group, scene);
            foreach (SuburbsLayout.ContainerSpot spot in SuburbsLayout.Containers)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ContainerFolder}/Container_{spot.Model}.prefab");
                if (prefab == null)
                {
                    Debug.LogWarning($"Prefab for {spot.Model} is missing. Run Dustline > Build Containers first.");
                    continue;
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.transform.SetParent(group.transform, false);
                instance.transform.position = new Vector3(spot.X, 0.02f, spot.Z);
                instance.transform.rotation = Quaternion.Euler(0f, spot.Yaw, 0f) * instance.transform.rotation;
            }
        }

        static void PlaceEnemies(Scene scene)
        {
            GameObject group = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Enemies");
            if (group == null)
            {
                group = new GameObject("Enemies");
                SceneManager.MoveGameObjectToScene(group, scene);
            }

            GameObject keep = ScavengerLook();
            Characters.EnemyAvatar look = keep != null ? keep.GetComponent<Characters.EnemyAvatar>() : null;

            foreach (Transform child in group.transform.Cast<Transform>().ToArray())
                Object.DestroyImmediate(child.gameObject);

            foreach (SuburbsLayout.Squad squad in SuburbsLayout.Squads)
            {
                int total = squad.Members.Sum(m => m.Count);
                int index = 0;
                foreach (SuburbsLayout.Member member in squad.Members)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{member.Prefab}.prefab");
                    for (int i = 0; i < member.Count; i++, index++)
                    {
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                        instance.transform.SetParent(group.transform, false);
                        instance.name = $"{squad.Id}_{member.Prefab}_{index}";
                        // spread along x, centered on the post, the warlord model stands taller (see CombatContentBuilder.SetUpRaid)
                        float height = member.Prefab == "Enemy_Warlord" ? EnemyHeight * 1.45f : EnemyHeight;
                        instance.transform.position = squad.Position + new Vector3((index - (total - 1) * 0.5f) * 1.6f, height, 0f);
                        instance.transform.rotation = Quaternion.Euler(0f, 210f, 0f);
                        if (look != null && instance.GetComponent<Characters.EnemyAvatar>() == null)
                            EditorUtility.CopySerialized(look, instance.AddComponent<Characters.EnemyAvatar>());
                    }
                }
            }

            if (keep != null)
                Object.DestroyImmediate(keep);
        }

        // The scavenger prefab has no avatar, the scavengers in Valeria carry it (see CombatContentBuilder). Copies the
        // look of one of them onto a temporary object, which the caller destroys. Null if Valeria has none.
        static GameObject ScavengerLook()
        {
            Scene valeria = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Additive);
            try
            {
                Characters.EnemyAvatar source = valeria.GetRootGameObjects()
                    .Where(g => g.name == "Enemies")
                    .SelectMany(g => g.GetComponentsInChildren<Characters.EnemyAvatar>(true))
                    .FirstOrDefault(a => IsPrefab(a.gameObject, SuburbsLayout.Scavenger));
                if (source == null)
                {
                    Debug.LogWarning("No scavenger with an avatar in Valeria, the new scavengers stay plain capsules.");
                    return null;
                }

                var keep = new GameObject("Avatar Template");
                EditorUtility.CopySerialized(source, keep.AddComponent<Characters.EnemyAvatar>());
                return keep;
            }
            finally
            {
                EditorSceneManager.CloseScene(valeria, true);
            }
        }

        static bool IsPrefab(GameObject instance, string prefabName)
        {
            GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(instance);
            return source != null && source.name == prefabName;
        }

        // ----- NavMesh and settings -----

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
            if (scenes.Any(s => s.path == TargetScene))
                return;

            scenes.Add(new EditorBuildSettingsScene(TargetScene, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
