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
        const string ContainerFolder = "Assets/_Project/Prefabs/Containers";
        const string EnemyFolder = "Assets/_Project/Prefabs/Enemies";
        const string LevelRoot = "Suburbs Level";
        const string DressingRoot = "Suburbs Dressing";
        const float EnemyHeight = 1.1f;

        // the clutter planned for the inside of each building (InteriorPlanner), placed with the dressing
        static readonly System.Collections.Generic.List<PropSpot> interior = new System.Collections.Generic.List<PropSpot>();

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
            SuburbsGeometry.BuildGround(level.transform);
            SuburbsGeometry.BuildBoundary(level.transform);
            SuburbsGeometry.BuildBlockers(level.transform);

            SuburbsMeshMerge.Begin();
            GroundLook.Apply(level.transform, SuburbsMeshMerge.Store);
            interior.Clear();
            PlaceBuildings(level.transform);
            Transform dressing = PlaceDressing(level.transform);
            DressingGuard.Clear(dressing);
            DressingGuard.Indoors(dressing, (room, chunk) => SuburbsMeshMerge.Merge(room, _ => chunk, false));
            SuburbsChunkMerger.Merge(dressing, level.transform);
            PlaceVariantProps(level.transform);
            GroundDetailBuilder.Build(level.transform, GroundDetail.Generate(GroundDetail.Suburbs(), SuburbsDressing.Seed), false, SuburbsMeshMerge.Store);
            PowerLines.Build(level.transform, SuburbsDressing.Generate(), SuburbsMeshMerge.Store);
            MapBorderBuilder.Build(level.transform, Core.SceneNames.RaidSuburbs);
            AddLife(level);
            level.AddComponent<RaidVariants>().Setup(SuburbsLayout.Variants);

            PlaceStart(scene);
            PlaceExtractions(scene);
            PlaceContainers(scene);
            SuburbsMeshMerge.End();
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

        // landmarks and houses from the kit, greybox walls where a model is still missing
        static void PlaceBuildings(Transform level)
        {
            var root = new GameObject("Buildings").transform;
            root.SetParent(level, false);
            Material wall = SuburbsGeometry.Material("Greybox_Wall", new Color(0.62f, 0.6f, 0.56f));

            foreach (SuburbsLayout.Building b in SuburbsLayout.Buildings)
            {
                GameObject placed = SuburbsKitPlacer.TryPlace(SuburbsKit.LandmarkModel(b.Kind), b.Center, b.Yaw, root);
                if (placed != null)
                {
                    placed.name = b.Id;
                    SuburbsKitPlacer.MakeRoom(placed, SuburbsKit.LandmarkModel(b.Kind), b.Yaw);
                    RoomOf(b, out Vector3 roomCenter, out Vector2 roomSize);
                    BuildingFloors.Lower(placed, roomCenter, b.Yaw, roomSize);
                    GroundLook.LayFloor(placed, b.Yaw, b.Kind.ToString(), SuburbsMeshMerge.Store);
                    // a building with a floor plan is furnished by its model
                    if (b.Enterable && HousePlans.Of(SuburbsKit.LandmarkModel(b.Kind)) == null)
                        interior.AddRange(InteriorDressing.Plan(placed, roomCenter, b.Yaw, roomSize, b.Kind.ToString(), ContainersIn(roomCenter, b.Yaw, roomSize), b.Id, false));
                    var panes = SuburbsWindowGlow.Collect(placed);
                    SuburbsMeshMerge.Merge(placed, SuburbsMeshMerge.BuildingGroups(roomCenter, b.Yaw, roomSize));
                    SuburbsWindowGlow.Attach(placed, panes);
                    placed.AddComponent<CameraRig.FadeGroup>();
                    if (b.Enterable)
                        AddCutaway(placed, roomCenter, b.Yaw, roomSize);
                        HouseShade.Rooms(placed, "suburbs", b.Id);
                }
                else if (b.Enterable)
                    SuburbsGeometry.BuildHollow(root, b.Id, b.Center, b.LocalSize, b.Yaw, Height(b.Kind), DoorWidth(b.Kind));
                else
                    SuburbsGeometry.Slab(root, b.Id, b.Center.x, b.Center.z, b.Footprint.width, b.Footprint.height, Height(b.Kind), wall);
            }

            foreach (SuburbsLayout.Plot p in SuburbsLayout.Plots)
            {
                GameObject placed = SuburbsKitPlacer.TryPlace(SuburbsKit.HouseModel(p.House, p.Palette), p.Center, p.Yaw, root);
                if (placed != null)
                {
                    placed.name = p.Id;
                    SuburbsKitPlacer.MakeRoom(placed, SuburbsKit.HouseModel(p.House, p.Palette), p.Yaw);
                    BuildingFloors.Lower(placed, p.Center, p.Yaw, p.HouseSize);
                    SwingDoorBuilder.Hang(placed, p.Center, p.Yaw, p.HouseSize, SuburbsLayout.DoorsOf(p.House));
                    GroundLook.LayFloor(placed, p.Yaw, p.Ruin ? "Ruin" : "House", SuburbsMeshMerge.Store);
                    if (HousePlans.Of(SuburbsKit.HouseModel(p.House, p.Palette)) == null)
                        interior.AddRange(InteriorDressing.Plan(placed, p.Center, p.Yaw, p.HouseSize, p.Ruin ? "Ruin" : "House", ContainersIn(p.Center, p.Yaw, p.HouseSize), p.Id, false,
                        System.Array.ConvertAll(SuburbsLayout.DoorsOf(p.House), d => d.X)));
                    var panes = SuburbsWindowGlow.Collect(placed);
                    SuburbsMeshMerge.Merge(placed, SuburbsMeshMerge.BuildingGroups(p.Center, p.Yaw, p.HouseSize));
                    SuburbsWindowGlow.Attach(placed, panes);
                    // a ruin: the roof fell in long ago
                    if (p.Ruin)
                    {
                        Transform roof = placed.transform.Find("Deco_Roof");
                        if (roof != null)
                            Object.DestroyImmediate(roof.gameObject);
                    }
                    placed.AddComponent<CameraRig.FadeGroup>();
                    AddCutaway(placed, p.Center, p.Yaw, p.HouseSize);
                    HouseShade.Rooms(placed, "suburbs", p.Id);
                }
                else
                    SuburbsGeometry.BuildHollow(root, p.Id, p.Center, p.HouseSize, p.Yaw, 3f, 2f);
            }

            // the fountain on the square stands in the fountain blocker
            SuburbsLayout.Blocker fountain = System.Array.Find(SuburbsLayout.Blockers, x => x.Id == "fountain");
            GameObject well = SuburbsKitPlacer.TryPlace("Fountain", new Vector3(fountain.Area.center.x, 0f, fountain.Area.center.y), 0f, root);
            if (well != null)
                SuburbsMeshMerge.Merge(well, r => "Piece");
        }

        static System.Collections.Generic.IEnumerable<Vector3> ContainersIn(Vector3 center, float yaw, Vector2 size)
        {
            foreach (SuburbsLayout.ContainerSpot c in SuburbsLayout.Containers)
            {
                Vector3 local = Quaternion.Euler(0f, -yaw, 0f) * (c.Position - center);
                if (Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.z) <= size.y * 0.5f)
                    yield return c.Position;
            }
        }

        // The room you can walk into. Mostly the whole footprint; the gas station's shop sits in the back left corner
        // under its canopy (see make_suburbs_kit.py, gas_station).
        static void RoomOf(SuburbsLayout.Building b, out Vector3 center, out Vector2 size)
        {
            center = b.Center;
            size = b.LocalSize;
            if (b.Kind != BuildingKind.GasStation)
                return;
            center = b.Center + Quaternion.Euler(0f, b.Yaw, 0f) * new Vector3(-2.5f, 0f, -2f);
            size = new Vector2(7f, 6f);
        }

        static void AddCutaway(GameObject building, Vector3 center, float yaw, Vector2 size)
        {
            Renderer Part(string name)
            {
                Transform t = building.transform.Find(name);
                return t != null ? t.GetComponent<Renderer>() : null;
            }

            building.AddComponent<BuildingCutaway>().Setup(center, yaw, size, Part("Deco_Roof"),
                Part("Wall_Front"), Part("Wall_Back"), Part("Wall_Left"), Part("Wall_Right"), Part("Inside"));
        }

        // smoke, lamps, laundry, leaves, crows, cats and dogs (SuburbsLife), with the animal models from the kit
        static void AddLife(GameObject level)
        {
            level.AddComponent<SuburbsLife>();
            AddAnimals(level, WildLife.Map.Suburbs);

            // beacon, wind wheel, gate leaf, neon signs, idling van, distant flashes (SuburbsAmbience)
            var ambience = new SerializedObject(level.AddComponent<SuburbsAmbience>());
            ambience.FindProperty("glowMaterial").objectReferenceValue = SuburbsWindowGlow.GlowMaterial();
            ambience.FindProperty("darkMaterial").objectReferenceValue = SuburbsGeometry.Material("Ambience_Dark", new Color(0.2f, 0.2f, 0.21f));
            ambience.ApplyModifiedPropertiesWithoutUndo();
        }

        // the animals of a map with their models from the kit (both maps)
        public static void AddAnimals(GameObject level, WildLife.Map map)
        {
            var life = new SerializedObject(level.AddComponent<WildLife>());
            life.FindProperty("map").enumValueIndex = (int)map;
            foreach (var (field, model) in new[] { ("catModel", "Cat"), ("dogModel", "Dog"), ("crowModel", "Crow"), ("henModel", "Hen") })
                life.FindProperty(field).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(SuburbsKit.PathOf(model));
            life.ApplyModifiedPropertiesWithoutUndo();
        }

        // hand-placed things on a raised sidewalk stand on its top (the dressing's own pieces know, SuburbsDressing.TryAdd)
        static Vector3 OnGround(Vector3 p) => new Vector3(p.x, SuburbsLayout.GroundHeight(p), p.z);

        static Transform PlaceDressing(Transform level)
        {
            var root = new GameObject(DressingRoot).transform;
            root.SetParent(level, false);
            var fixedProps = SuburbsLayout.Props.Where(p => p.Variant == null).Select(p => new PropSpot(p.Piece, OnGround(p.Position), p.Yaw));
            foreach (PropSpot spot in SuburbsDressing.Generate().Concat(SuburbsDressing.OnRoads()).Concat(SuburbsDressing.Stories()).Concat(fixedProps))
            {
                GameObject placed = SuburbsKitPlacer.PlaceProp(spot.Piece, spot.Position, spot.Yaw, root);
                SuburbsKitPlacer.Stretch(placed, spot);
                if (SuburbsKit.IsLifeProp(spot.Piece))
                    SuburbsWindowGlow.AttachNightGlow(placed);
            }
            foreach (PropSpot spot in interior)
            {
                GameObject placed = SuburbsKitPlacer.PlaceProp(spot.Piece, spot.Position, spot.Yaw, root);
                BuildingFloors.Seat(placed, spot.Position.y);
                if (SuburbsKit.IsLifeProp(spot.Piece))
                    SuburbsWindowGlow.AttachNightGlow(placed);
            }
            PlaceBodies(root);
            return root;
        }

        // The props of each variant (a camp, a roadblock, a stash) under one RaidVariantMark, folded into one renderer
        // ("Chunk ...", so the OcclusionFader leaves it), kept out of the dressing chunks: RaidVariants removes the whole
        // object in raids without it. Colliders stay; the NavMesh is baked with every variant in place.
        static void PlaceVariantProps(Transform level)
        {
            var root = new GameObject("Suburbs Variants").transform;
            root.SetParent(level, false);
            foreach (var group in SuburbsLayout.Props.Where(p => p.Variant != null).GroupBy(p => p.Variant))
            {
                var holder = new GameObject("Variant " + group.Key);
                holder.transform.SetParent(root, false);
                holder.AddComponent<RaidVariantMark>().Variant = group.Key;
                foreach (SuburbsLayout.Prop p in group)
                {
                    GameObject placed = SuburbsKitPlacer.PlaceProp(p.Piece, OnGround(p.Position), p.Yaw, holder.transform);
                    if (placed != null && PrefabUtility.IsPartOfPrefabInstance(placed))
                        PrefabUtility.UnpackPrefabInstance(placed, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                }
                DressingGuard.Clear(holder.transform);
                SuburbsMeshMerge.Merge(holder, r => "Chunk Variant " + group.Key);
            }
        }

        // The dead of the vignettes (SuburbsLayout.Bodies): a body under a tarp, boots sticking out, a dark stain.
        // Low, so the chunk merger folds them into the ground clutter. No collider.
        static void PlaceBodies(Transform root)
        {
            Material tarp = SuburbsGeometry.Material("Body_Tarp", new Color(0.33f, 0.4f, 0.45f));
            Material boots = SuburbsGeometry.Material("Body_Boots", new Color(0.16f, 0.13f, 0.11f));
            Material stain = SuburbsGeometry.Material("Body_Stain", new Color(0.24f, 0.12f, 0.1f));
            int n = 0;
            foreach (var (x, z, yaw) in SuburbsLayout.Bodies)
            {
                var body = new GameObject("Body " + n++);
                body.transform.SetParent(root, false);
                body.transform.SetPositionAndRotation(OnGround(new Vector3(x, 0f, z)), Quaternion.Euler(0f, yaw, 0f));
                void Part(PrimitiveType type, Vector3 at, Vector3 size, Vector3 euler, Material material)
                {
                    GameObject go = GameObject.CreatePrimitive(type);
                    Object.DestroyImmediate(go.GetComponent<Collider>());
                    go.transform.SetParent(body.transform, false);
                    go.transform.localPosition = at;
                    go.transform.localRotation = Quaternion.Euler(euler);
                    go.transform.localScale = size;
                    go.GetComponent<Renderer>().sharedMaterial = material;
                }

                // its top 3 mm above the lawn of the park
                Part(PrimitiveType.Cube, new Vector3(0.1f, 0.008f, 0f), new Vector3(1.2f, 0.01f, 2.1f), Vector3.zero, stain);
                Part(PrimitiveType.Capsule, new Vector3(0f, 0.16f, 0.1f), new Vector3(0.55f, 0.85f, 0.3f), new Vector3(90f, 0f, 0f), tarp);
                Part(PrimitiveType.Cube, new Vector3(0f, 0.05f, 0.15f), new Vector3(0.9f, 0.08f, 1.7f), new Vector3(0f, 4f, 0f), tarp);
                Part(PrimitiveType.Cube, new Vector3(-0.12f, 0.08f, -0.88f), new Vector3(0.13f, 0.16f, 0.26f), new Vector3(0f, -8f, 0f), boots);
                Part(PrimitiveType.Cube, new Vector3(0.14f, 0.08f, -0.86f), new Vector3(0.13f, 0.16f, 0.26f), new Vector3(0f, 12f, 0f), boots);
            }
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
                case BuildingKind.WaterTower: return 9f;
                default: return 3f;
            }
        }

        static float DoorWidth(BuildingKind kind) =>
            kind == BuildingKind.Supermarket || kind == BuildingKind.School || kind == BuildingKind.Gym || kind == BuildingKind.Barn ? 4f : 2f;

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
            var holders = new System.Collections.Generic.Dictionary<string, Transform>();
            foreach (SuburbsLayout.ContainerSpot spot in SuburbsLayout.Containers)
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
                // a container on a sidewalk stands on its top
                bool indoors = SuburbsLayout.Plots.Any(p => p.InsideHouse(spot.Position, 0f)) ||
                               SuburbsLayout.Buildings.Any(b => b.Enterable && b.Footprint.Contains(new Vector2(spot.X, spot.Z)));
                float ground = indoors ? MapFloor.StandHeight(true) : Mathf.Max(MapFloor.Top, SuburbsLayout.GroundHeight(spot.Position));
                instance.transform.position = new Vector3(spot.X, ground, spot.Z);
                instance.transform.rotation = Quaternion.Euler(0f, spot.Yaw, 0f) * instance.transform.rotation;
                BuildingFloors.Seat(instance, ground);
                SetLootTier(instance, RaidVariety.BonusTier(spot.Model, SuburbsLayout.LootTier(spot.Zone)));
                // 5 to 20 parts folded into a body and a lid
                ContainerMerge.Fold(instance, SuburbsMeshMerge.Store);
            }
        }

        // Containers deeper in the map roll extra items from the tier table (see SuburbsLayout.LootTier).
        static void SetLootTier(GameObject container, int tier)
        {
            var loot = container.GetComponentInChildren<Loot.LootContainer>();
            if (loot == null || tier <= 0)
                return;

            var table = AssetDatabase.LoadAssetAtPath<Loot.LootTable>($"Assets/_Project/ScriptableObjects/LootTables/Loot_Tier{tier}.asset");
            if (table == null)
            {
                Debug.LogWarning($"Loot_Tier{tier} is missing. Run Dustline > Build Combat Content first.");
                return;
            }

            var so = new SerializedObject(loot);
            so.FindProperty("bonusTable").objectReferenceValue = table;
            so.FindProperty("bonusMin").intValue = 1;
            so.FindProperty("bonusMax").intValue = tier == 1 ? 1 : 2;
            so.ApplyModifiedPropertiesWithoutUndo();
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

            var holders = new System.Collections.Generic.Dictionary<string, Transform>();
            foreach (SuburbsLayout.Squad squad in SuburbsLayout.Squads)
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
                var squadMembers = new System.Collections.Generic.List<Enemies.RangedEnemy>();
                foreach (SuburbsLayout.Member member in squad.Members)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{member.Prefab}.prefab");
                    for (int i = 0; i < member.Count; i++, index++)
                    {
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                        instance.transform.SetParent(parent, false);
                        instance.name = $"{squad.Id}_{member.Prefab}_{index}";
                        // spread along x, centered on the post; the bosses are scaled up and stand taller
                        // (see CombatContentBuilder.SetUpRaid and Captain)
                        float height = member.Prefab == "Enemy_Warlord" ? EnemyHeight * 1.45f
                            : member.Prefab == "Enemy_Captain" ? EnemyHeight * 1.35f : EnemyHeight;
                        instance.transform.position = squad.Position + new Vector3((index - (total - 1) * 0.5f) * 1.6f, height, 0f);
                        instance.transform.rotation = Quaternion.Euler(0f, 210f, 0f);
                        if (look != null && instance.GetComponent<Characters.EnemyAvatar>() == null)
                            EditorUtility.CopySerialized(look, instance.AddComponent<Characters.EnemyAvatar>());
                        squadMembers.Add(instance.GetComponent<Enemies.RangedEnemy>());
                    }
                }

                // the squad's brain: routine, round and alarms (EnemyMind, SquadBrain)
                var brain = new GameObject("Squad " + squad.Id);
                brain.transform.SetParent(parent, false);
                brain.transform.position = squad.Position;
                brain.AddComponent<Enemies.SquadBrain>().Setup(squad.Routine, squad.Waypoints, squadMembers.ToArray());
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
