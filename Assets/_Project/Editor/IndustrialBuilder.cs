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
using UnityEngine.SceneManagement;
using Layout = Dustline.Raid.IndustrialLayout;

namespace Dustline.EditorTools
{
    // Builds the Industrial Zone (Raid_Industrial.unity) from IndustrialLayout: a fresh copy of Raid.unity every time,
    // emptied of Valeria, then ground, works wall, buildings with their floors, machines, props, stories, containers,
    // exits, the NavMesh and the squads. Works with any number of models: what is missing stands in as a box and is named
    // in LastReport. The hazards, events, the vault door and the train make themselves at the start of a raid
    // (IndustrialDirector) and only find their models here. Safe to run again.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class IndustrialBuilder
    {
        const string SourceScene = "Assets/_Project/Scenes/Raid.unity";
        const string TutorialScene = "Assets/_Project/Scenes/Raid_Tutorial.unity";
        const string TargetScene = "Assets/_Project/Scenes/Raid_Industrial.unity";
        const string EdgeTexture = "Assets/_Project/Art/Materials/Industrial/IndustrialEdge.png", EdgeMaterial = "Assets/_Project/Art/Materials/Industrial/IndustrialEdge.mat";
        const string NavMeshAsset = "Assets/_Project/Scenes/Raid_Industrial_NavMesh.asset";
        const string ContainerFolder = "Assets/_Project/Prefabs/Containers";
        const string EnemyFolder = "Assets/_Project/Prefabs/Enemies";
        const string LevelRoot = "Industrial Level";
        const string StandInEnemy = "Enemy_Raider";
        const float EnemyHeight = 1.1f, CameraBack = 10f;

        static readonly string[] OldContent =
        {
            "Tutorial", "Raid Forest", "Raid Props", "Raid Environment", "Ground (Placeholder)", "Raid Bounds", "Containers", "Loot", "Valeria Level", LevelRoot
        };

        static readonly SortedSet<string> notes = new SortedSet<string>();

        // What the last build found: the nav check, missing models, sizes. Starts with "OK" or "PROBLEMS".
        public static string LastReport { get; private set; } = "not built yet";

        [MenuItem("Dustline/Build Industrial")]
        public static void Build()
        {
            notes.Clear();
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    LastReport = $"PROBLEMS\nSave or discard the changes in {SceneManager.GetSceneAt(i).name} first, then build the Industrial Zone again.";
                    Debug.LogError(LastReport);
                    return;
                }

            LastReport = "PROBLEMS\nthe build stopped with an error, see the console";
            var watch = System.Diagnostics.Stopwatch.StartNew();
            // copied over the old file, so the scene keeps its GUID and nothing of an earlier build is left
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            File.Copy(SourceScene, TargetScene, true);
            AssetDatabase.ImportAsset(TargetScene, ImportAssetOptions.ForceUpdate);
            Scene scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);
            Characters.EnemyAvatar look = ScavengerLook(out GameObject keep);
            Clear(scene);

            var level = new GameObject(LevelRoot);
            SceneManager.MoveGameObjectToScene(level, scene);
            IReadOnlyCollection<string> noStory;
            string[] missing, misfits;
            string clutter;
            IndustrialKit.Begin();
            IndustrialChunkMerger.Begin();
            try
            {
                IndustrialSpace.Begin();
                IndustrialBuildingAssembler.Begin(level.transform);
                IndustrialDresser.Begin(level.transform);
                IndustrialGround.BuildFloor(IndustrialBuildingAssembler.Floors);

                // the ground first: the assembler lays the upper floors with it
                IndustrialGround.Begin(level.transform);
                var buildings = new GameObject("Buildings").transform;
                buildings.SetParent(level.transform, false);
                foreach (Layout.Building b in Layout.Buildings)
                    if (b.Id == "cooling_tower_a")
                        IndustrialBuildingAssembler.AssembleTower(b, buildings);
                    else
                        IndustrialBuildingAssembler.Assemble(b, buildings);
                IndustrialBuildingAssembler.AssembleCatwalk(Layout.Catwalk, buildings);

                // from what cannot move to what can: everything later makes room for what stands already
                IndustrialDresser.Boundary();
                IndustrialDresser.Fixtures();
                IndustrialDresser.Blocks();
                IndustrialDresser.Movers();
                foreach (Vector2 box in Layout.FuseBoxes)
                    IndustrialSpace.Add(IndustrialSpace.Of("fuse box", new Rect(box.x - 0.6f, box.y - 0.45f, 1.2f, 0.9f), 0f, 1.8f));
                IndustrialDresser.Rails();
                IndustrialDresser.Scenery();
                noStory = IndustrialStories.Build();
                PlaceContainers(scene);
                IndustrialDresser.Props();
                clutter = IndustrialClutter.Build();
                // the stains last, they only go where the floor is free
                IndustrialGround.Build(level.transform);
                IndustrialDresser.Decals();
                IndustrialClutter.Stains();
                foreach (string left in IndustrialDresser.LeftOut)
                    notes.Add("no room for " + left);
            }
            finally
            {
                // also after an error: the palette and the temporary meshes must not stay behind
                IndustrialChunkMerger.End();
                IndustrialGround.Cleanup();
                missing = IndustrialKit.Missing.ToArray();
                misfits = IndustrialKit.Misfits.ToArray();
                IndustrialKit.End();
            }

            // the waste land around the wall, with a palette of its own
            SuburbsPalette.Begin(EdgeTexture, EdgeMaterial);
            MapBorderBuilder.Build(level.transform, Core.SceneNames.RaidIndustrial);
            SuburbsPalette.End();

            level.AddComponent<RaidVariants>().Setup(Layout.Variants);
            new GameObject("Floor Tracker").AddComponent<FloorTracker>().transform.SetParent(level.transform, false);
            PlaceStart(scene);
            PlaceExits(scene);
            PlaceFuseBoxes(level.transform);
            BakeNavMesh(level);
            // on the baked NavMesh, so nobody starts inside a machine
            PlaceEnemies(scene, look);
            if (keep != null)
                Object.DestroyImmediate(keep);
            AddToBuildSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Report(missing, misfits, noStory, clutter, watch.Elapsed.TotalSeconds);
            MinimapBaker.BakeOne(Core.SceneNames.RaidIndustrial);
        }

        static void Report(string[] missing, string[] misfits, IReadOnlyCollection<string> noStory, string clutter, double seconds)
        {
            bool walkable = IndustrialNavCheck.Run(out string nav);
            string[] big = IndustrialChunkMerger.TooBig().ToArray();
            var text = new StringBuilder();
            text.AppendLine(walkable && big.Length == 0 ? "OK, everything reachable" : "PROBLEMS");
            text.Append(nav);
            foreach (string file in big)
                text.AppendLine("over 50 MB: " + file);
            text.AppendLine($"{IndustrialChunkMerger.Renderers} renderers, {IndustrialChunkMerger.Triangles / 1000} k triangles, {seconds:0} s");
            text.AppendLine(clutter);
            if (missing.Length > 0)
                text.AppendLine($"no model for {missing.Length} pieces: " + string.Join(", ", missing));
            if (misfits.Length > 0)
                text.AppendLine("models that do not fit well: " + string.Join(", ", misfits));
            if (noStory.Count > 0)
                text.AppendLine("left out of the stories: " + string.Join(", ", noStory));
            List<string> cuts = IndustrialSpace.Report();
            text.AppendLine($"{IndustrialSpace.Count} things checked, {cuts.Count} cut into another one");
            foreach (string cut in cuts.Take(40))
                text.AppendLine("  " + cut);
            foreach (string note in notes)
                text.AppendLine(note);
            LastReport = text.ToString();
            if (walkable && big.Length == 0 && missing.Length == 0 && noStory.Count == 0 && notes.Count == 0)
                Debug.Log("Industrial Zone built. " + LastReport);
            else
                Debug.LogWarning("Industrial Zone built. " + LastReport);
        }

        static void Clear(Scene scene)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                if (OldContent.Contains(go.name))
                    Object.DestroyImmediate(go);
            foreach (NavMeshSurface surface in Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include))
                if (surface.gameObject.scene == scene)
                    Object.DestroyImmediate(surface);
        }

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
            // further back on its own axis: the roofs here are up to 12 m high and must not cut into the near plane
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
                Layout.Exit e = Layout.Exits[i];
                GameObject zone = i == 0 ? template : Object.Instantiate(template);
                zone.name = "Extraction Zone " + e.Name;
                zone.transform.position = new Vector3(e.At.x, template.transform.position.y, e.At.y);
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
            foreach (Layout.Container spot in Layout.Containers)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ContainerFolder}/Container_{spot.Kind}.prefab");
                if (prefab == null)
                {
                    notes.Add($"prefab for container {spot.Kind} is missing, run Dustline > Build Containers first");
                    continue;
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.transform.SetParent(Holder(group.transform, spot.Variant, holders), false);
                Vector3 at = Layout.World(spot.At, spot.Floor);
                instance.transform.position = at;
                instance.transform.rotation = Quaternion.Euler(0f, BackToWall(spot) + (LooksBack(instance) ? 180f : 0f), 0f) * instance.transform.rotation;
                BuildingFloors.Seat(instance, at.y);
                SetLootTier(instance, RaidVariety.BonusTier(spot.Kind, Layout.LootTier(spot.Zone, spot.Floor)));
                IndustrialSpace.Shape seen = IndustrialSpace.OfObject("container " + spot.Kind, instance);
                Vector2? way = IndustrialSpace.WayOut(new[] { seen }, 1.2f, null, 0.16f);
                if (way == null)
                    notes.Add($"container {spot.Kind} at {spot.At} stands in something");
                else if (way.Value != Vector2.zero)
                {
                    instance.transform.position += new Vector3(way.Value.x, 0f, way.Value.y);
                    seen = IndustrialSpace.OfObject("container " + spot.Kind, instance);
                }
                IndustrialSpace.Add(seen);
                ContainerMerge.Fold(instance, m => IndustrialChunkMerger.Store(m, "Ind_Containers"));
            }

            SceneManager.MoveGameObjectToScene(new GameObject("Loot"), scene);
        }

        // The older models have their front at -Z: the hinge of the tilting lid, which is at the back, lies at +Z.
        static bool LooksBack(GameObject container)
        {
            Transform lid = container.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Lid");
            var tilt = new SerializedObject(container.GetComponent<Dustline.Loot.LootContainer>()).FindProperty("openRotation").vector3Value;
            return lid != null && Mathf.Abs(tilt.x) > 1f && container.transform.InverseTransformPoint(lid.position).z > 0.05f;
        }

        // The back to a wall closer than 2.5 m (from inside or outside), else the front to the camera with a small turn.
        static float BackToWall(Layout.Container spot)
        {
            float best = 2.5f, yaw = 200f + Mathf.Repeat(spot.At.x * 37f + spot.At.y * 53f, 50f);
            foreach (Layout.Building b in Layout.Buildings)
            {
                Rect f = b.Footprint;
                bool inside = f.Contains(spot.At);
                bool besideX = spot.At.x > f.xMin && spot.At.x < f.xMax, besideZ = spot.At.y > f.yMin && spot.At.y < f.yMax;
                Try(spot.At.y - f.yMin, besideX, 0f);
                Try(f.yMax - spot.At.y, besideX, 180f);
                Try(spot.At.x - f.xMin, besideZ, 90f);
                Try(f.xMax - spot.At.x, besideZ, 270f);

                // far: how deep inside of this wall, negative outside
                void Try(float far, bool beside, float away)
                {
                    if (!beside || far >= 0f != inside || Mathf.Abs(far) >= best)
                        return;
                    best = Mathf.Abs(far);
                    yaw = inside ? away : away + 180f;
                }
            }
            return yaw;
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

        // The boxes that feed the Dynamo; she finds the ones near her home by herself.
        static void PlaceFuseBoxes(Transform level)
        {
            var root = new GameObject("Fuse Boxes").transform;
            root.SetParent(level, false);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(IndustrialKit.Folder + "/Props/Fuse_Box.fbx");
            for (int i = 0; i < Layout.FuseBoxes.Length; i++)
            {
                Enemies.FuseBox box = Enemies.FuseBox.Create(Layout.World(Layout.FuseBoxes[i], 0), Quaternion.Euler(0f, 180f, 0f));
                box.name = "Fuse Box " + (i + 1);
                box.transform.SetParent(root, true);
                box.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                var so = new SerializedObject(box);
                so.FindProperty("model").objectReferenceValue = model;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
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
                Vector3 post = Layout.World(squad.At, squad.Floor);
                var taken = new List<Vector3>();
                var members = new List<Enemies.RangedEnemy>();
                foreach (Layout.Member member in squad.Members)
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
                        instance.transform.position = FreeSpot(post, taken) + Vector3.up * EnemyHeight * prefab.transform.localScale.y;
                        instance.transform.rotation = Quaternion.Euler(0f, 210f, 0f);
                        if (look != null && instance.GetComponent<Characters.EnemyAvatar>() == null)
                            EditorUtility.CopySerialized(look, instance.AddComponent<Characters.EnemyAvatar>());
                        members.Add(instance.GetComponent<Enemies.RangedEnemy>());
                    }
                }

                var brain = new GameObject("Squad " + squad.Id);
                brain.transform.SetParent(parent, false);
                brain.transform.position = post;
                Vector3[] way = squad.Way.Select(w => Layout.World(w, squad.Floor)).ToArray();
                brain.AddComponent<Enemies.SquadBrain>().Setup(squad.Routine, way, members.ToArray());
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
        internal static Characters.EnemyAvatar ScavengerLook(out GameObject keep)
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
                    .FirstOrDefault(a => IsPrefab(a.gameObject, "Enemy_Ranged"));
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

        static bool IsPrefab(GameObject instance, string prefabName)
        {
            GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(instance);
            return source != null && source.name == prefabName;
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
    }
}
