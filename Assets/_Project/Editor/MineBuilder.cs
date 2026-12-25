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
using Layout = Dustline.Raid.MineLayout;

namespace Dustline.EditorTools
{
    // Builds Hollow Mine (Raid_Mine.unity) from MinePlan and MineLayout: a fresh copy of Raid.unity every time, emptied of
    // Valeria, then ground, rock and lake (MineBuilder.Ground.cs), props and dressing, the arena rocks, containers, exits, the
    // NavMesh and the squads. The ghost train, cave-ins and the rare crystal are not in the scene, MineDirector puts them up.
    // What the game finds by name keeps it: Mine_Lift with its Anim_Cage, Arena Rock 0 to 3. A model that is missing stands in
    // as a grey box and is named in LastReport. Safe to run again.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class MineBuilder
    {
        const string SourceScene = "Assets/_Project/Scenes/Raid.unity";
        const string TutorialScene = "Assets/_Project/Scenes/Raid_Tutorial.unity";
        const string TargetScene = "Assets/_Project/Scenes/Raid_Mine.unity";
        const string NavMeshAsset = "Assets/_Project/Scenes/Raid_Mine_NavMesh.asset";
        // MineMovers.asset, MinePieces and MineGlow_ next to these belong to MineContentBuilder
        const string PieceMeshes = MineKit.Folder + "/Generated/MineMapPieces.asset";
        const string GroundMeshes = MineKit.Folder + "/Generated/MineMapGround.asset";
        const string MaterialFolder = "Assets/_Project/Art/Materials/Mine/Map";
        const string PaletteTexture = MaterialFolder + "/MineMapPalette.png";
        const string PaletteMaterial = MaterialFolder + "/MineMapPalette.mat";
        const string ContainerFolder = "Assets/_Project/Prefabs/Containers";
        const string EnemyFolder = "Assets/_Project/Prefabs/Enemies";
        public const string LevelRoot = "Mine Level";
        const string StandInEnemy = "Enemy_Raider";
        const float EnemyHeight = 1.1f, CameraBack = 10f;

        static readonly string[] OldContent =
        {
            "Tutorial", "Raid Forest", "Raid Props", "Raid Environment", "Ground (Placeholder)", "Raid Bounds", "Containers", "Loot", "Valeria Level", LevelRoot
        };

        static readonly SortedSet<string> notes = new SortedSet<string>();
        static SuburbsMeshStore pieces, ground;

        // What the last build found. Starts with "OK" or "PROBLEMS".
        public static string LastReport { get; private set; } = "not built yet";

        [MenuItem("Dustline/Build Hollow Mine")]
        public static void Build()
        {
            notes.Clear();
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    LastReport = $"PROBLEMS\nSave or discard the changes in {SceneManager.GetSceneAt(i).name} first, then build Hollow Mine again.";
                    Debug.LogError(LastReport);
                    return;
                }

            foreach (string problem in MineCheck.Problems())
                notes.Add("layout: " + problem);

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
            glows.Clear();
            GameObject walked;
            SuburbsPalette.Begin(PaletteTexture, PaletteMaterial);
            ClipScan.Begin("Mine");
            try
            {
                walked = BuildGround(level.transform);
                BuildRock(level.transform);
                PlacePieces(level.transform);
                PlaceArena(level.transform);
                PlaceContainers(scene);
                LayGlow(level.transform);
            }
            finally
            {
                // also after an error: the palette must be written, or everything built so far has the wrong colors
                SuburbsPalette.End();
                ClipScan.End();
            }

            level.AddComponent<MineAmbience>().Setup(MineDressing.Lights());
            KeepFree(level.transform);
            level.AddComponent<RaidVariants>().Setup(Layout.Variants);
            PlaceStart(scene);
            PlaceExits(scene);
            BakeNavMesh(level, walked);
            // on the baked NavMesh, so nobody starts inside a rock
            PlaceEnemies(scene, look);
            if (keep != null)
                Object.DestroyImmediate(keep);
            AddToBuildSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Report(level);
            ClipScan.Scene("Mine");
            MinimapBaker.BakeOne(Core.SceneNames.RaidMine);
        }

        static void Report(GameObject level)
        {
            string nav = MineNavCheck.Run();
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
                Debug.Log("Hollow Mine built. " + LastReport);
            else
                Debug.LogWarning("Hollow Mine built. " + LastReport);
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

        static Transform Group(Transform level, string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(level, false);
            return root;
        }

        static Material Grey() => Mat("Mine_StandIn", new Color(0.4f, 0.39f, 0.42f));

        // ----- pieces -----

        // not part of the NavMesh
        static void LeaveOut(GameObject go) => (go.TryGetComponent(out NavMeshModifier has) ? has : go.AddComponent<NavMeshModifier>()).ignoreFromBuild = true;

        // A piece of the kit below an object of its own, which carries place, turn and scale. The COL_ boxes of the model become
        // colliders nobody walks on; without any, the footprint of MineKit does. A missing model is a grey box.
        static GameObject Place(string piece, Vector3 position, float yaw, Vector3 scale, Transform parent)
        {
            Transform holder = Group(parent, piece);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MineKit.PathOf(piece));
            bool boxes = false;
            if (prefab != null)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene);
                DepotFold.Unpack(model);
                model.transform.SetParent(holder, false);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = prefab.transform.rotation;
                foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                {
                    if (!t.name.StartsWith("COL_"))
                        continue;
                    // added while the mesh is still there, so the box takes its size
                    if (t.GetComponent<Collider>() == null)
                        t.gameObject.AddComponent<BoxCollider>();
                    if (t.TryGetComponent(out MeshRenderer renderer))
                        renderer.enabled = false;
                    SuburbsGeometry.NotWalkable(t.gameObject);
                    boxes = true;
                }
            }
            else
            {
                notes.Add("no model for " + piece);
                Vector3 size = MineKit.Info(piece).Size;
                // the two posts of a frame are all one needs to see of it
                Rect[] seen = MineKit.Footprint(piece);
                if (seen.Length < 2)
                    seen = new[] { new Rect(-size.x * 0.5f, -size.z * 0.5f, size.x, size.z) };
                foreach (Rect r in seen)
                    Object.DestroyImmediate(SuburbsGeometry.Slab(holder, "Stand-in", r.center.x, r.center.y, r.width, r.height, size.y, Grey()).GetComponent<Collider>());
            }
            if (!boxes)
                foreach (Rect r in MineKit.Footprint(piece))
                {
                    var box = Group(holder, "COL_Box").gameObject.AddComponent<BoxCollider>();
                    float height = MineKit.Info(piece).Size.y;
                    box.center = new Vector3(r.center.x, height * 0.5f, r.center.y);
                    box.size = new Vector3(r.width, height, r.height);
                    SuburbsGeometry.NotWalkable(box.gameObject);
                }
            holder.localScale = scale;
            holder.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return holder.gameObject;
        }

        // Taller than this it stays single and fades when the player is behind it.
        const float DressingChunk = 12f, TallPiece = 2.6f;

        static void PlacePieces(Transform level)
        {
            Transform root = Group(level, "Mine Dressing");
            foreach (ValeriaLayout.Prop p in Layout.Props)
            {
                GameObject placed = Place(p.Piece, p.Position, p.Yaw, Vector3.one, p.Piece == MineLift.Model ? level : root);
                if (p.Piece != MineLift.Model)
                    continue;
                // MineLift takes the cage away and brings it back, so nothing of it is folded or static
                DepotFold.Movers(placed, StorePiece);
                foreach (MeshRenderer r in placed.GetComponentsInChildren<MeshRenderer>(true))
                    if (DepotFold.Glows(r.transform, placed.transform))
                        r.sharedMaterials = r.sharedMaterials.Select(Glow).ToArray();
                DepotFold.Merge(placed, _ => "Piece", StorePiece, false);
                placed.AddComponent<CameraRig.FadeGroup>();
            }
            foreach (MineSpot spot in MineDressing.Generate())
                Place(spot.Piece, spot.Position, spot.Yaw, spot.Scale, root);
            ClipScan.NoteChildren("prop", root);
            MergeDressing(root, level);
        }

        // The four rocks the player hides behind. The boss finds them by name.
        static void PlaceArena(Transform level)
        {
            for (int i = 0; i < MinePlan.ArenaRocks.Length; i++)
            {
                GameObject rock = Place("Mine_ArenaRock", MinePlan.ArenaRocks[i], i * 90f, Vector3.one, level);
                rock.name = "Arena Rock " + i;
                DepotFold.Merge(rock, _ => "Piece", StorePiece, false);
                rock.AddComponent<CameraRig.FadeGroup>();
            }
        }

        // Low clutter becomes one mesh per chunk, tall pieces stay single, everything that shines goes to LayGlow.
        static void MergeDressing(Transform dressing, Transform level)
        {
            var low = new Chunks();
            foreach (Transform piece in dressing.Cast<Transform>().ToArray())
            {
                foreach (Transform t in piece.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Anim_"))
                        t.name = "Still_" + t.name.Substring(5);
                TakeGlow(piece);
                MeshRenderer[] renderers = piece.GetComponentsInChildren<MeshRenderer>(true).Where(r => DepotFold.Plain(r, piece)).ToArray();
                if (renderers.Length > 0 && renderers.Max(r => r.bounds.max.y) > TallPiece)
                {
                    DepotFold.Merge(piece.gameObject, _ => "Piece", StorePiece);
                    // there is no sun to throw a shadow
                    foreach (MeshRenderer r in piece.GetComponentsInChildren<MeshRenderer>(true))
                        r.shadowCastingMode = ShadowCastingMode.Off;
                    piece.gameObject.AddComponent<CameraRig.FadeGroup>();
                    continue;
                }
                Fold(piece, low.At(piece.position, DressingChunk, false));
                DepotFold.Prune(piece);
            }
            low.Lay(Group(level, "Mine Chunks"), "Chunk");
        }

        // ----- what shines -----

        // by chunk and material of the model
        static readonly Dictionary<(int x, int z, Material source), List<CombineInstance>> glows = new Dictionary<(int, int, Material), List<CombineInstance>>();

        static void TakeGlow(Transform piece)
        {
            foreach (MeshRenderer r in piece.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.enabled || !DepotFold.Glows(r.transform, piece) || !r.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                    continue;
                Material[] worn = r.sharedMaterials;
                for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
                {
                    var key = (Mathf.FloorToInt(piece.position.x / DressingChunk), Mathf.FloorToInt(piece.position.z / DressingChunk), worn[Mathf.Min(sub, worn.Length - 1)]);
                    if (!glows.TryGetValue(key, out var list))
                        glows[key] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = sub, transform = r.localToWorldMatrix });
                }
                DepotFold.Drop(r);
            }
        }

        static void LayGlow(Transform level)
        {
            Transform root = Group(level, "Mine Glow");
            foreach (var pair in glows.Where(g => g.Key.source != null).OrderBy(g => g.Key.source.name, System.StringComparer.Ordinal).ThenBy(g => g.Key.x).ThenBy(g => g.Key.z))
            {
                var mesh = new Mesh { name = $"Chunk Glow {pair.Key.source.name} {pair.Key.x} {pair.Key.z}", indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(pair.Value.ToArray(), true, true);
                if (mesh.vertexCount < 65000)
                    mesh.indexFormat = IndexFormat.UInt16;
                StorePiece(mesh);
                DepotFold.Show(root, mesh, Glow(pair.Key.source), ShadowCastingMode.Off);
            }
            glows.Clear();
        }

        // Its name keeps the word of the kit: CrystalSong looks for "crystal", MineAmbience for "_lamp" at the end.
        static Material Glow(Material source)
        {
            if (source == null)
                return Grey();
            Color color = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.color;
            Material glow = Mat("MineMap_" + source.name, color);
            glow.SetColor("_BaseColor", color);
            glow.EnableKeyword("_EMISSION");
            glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission; // with None URP takes _EMISSION off again
            glow.SetColor("_EmissionColor", color * (source.name.StartsWith("fungus") ? 1.1f : 2f));
            EditorUtility.SetDirty(glow);
            return glow;
        }

        sealed class Chunks : Dictionary<(int x, int z, bool shadows), Dictionary<Material, List<CombineInstance>>>
        {
            public Dictionary<Material, List<CombineInstance>> At(Vector3 at, float size, bool shadows)
            {
                var key = (Mathf.FloorToInt(at.x / size), Mathf.FloorToInt(at.z / size), shadows);
                if (!TryGetValue(key, out var byMaterial))
                    this[key] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                return byMaterial;
            }

            // one renderer each; the OcclusionFader leaves alone what is called Chunk
            public void Lay(Transform root, string name)
            {
                foreach (var pair in this.OrderBy(p => p.Key.x).ThenBy(p => p.Key.z).ThenBy(p => p.Key.shadows))
                {
                    Mesh merged = SuburbsPalette.Flatten($"{name} {pair.Key.x} {pair.Key.z}" + (pair.Key.shadows ? "" : " flat"), pair.Value);
                    StorePiece(merged);
                    DepotFold.Show(root, merged, SuburbsPalette.Material, pair.Key.shadows ? ShadowCastingMode.On : ShadowCastingMode.Off);
                }
            }
        }

        // Everything still of a piece goes into the chunk of its place.
        static void Fold(Transform piece, Dictionary<Material, List<CombineInstance>> into, bool? shadows = null)
        {
            foreach (MeshRenderer renderer in piece.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!DepotFold.Plain(renderer, piece) || shadows != null && (renderer.shadowCastingMode != ShadowCastingMode.Off) != shadows)
                    continue;
                DepotFold.Collect(into, renderer, renderer.GetComponent<MeshFilter>().sharedMesh, renderer.localToWorldMatrix);
                DepotFold.Drop(renderer);
            }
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
                instance.transform.position = spot.Position;
                instance.transform.rotation = Quaternion.Euler(0f, spot.Yaw, 0f) * instance.transform.rotation;
                BuildingFloors.Seat(instance, 0f);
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

            foreach (Layout.Squad squad in Layout.Squads)
            {
                Transform parent = group.transform;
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

        // On the floor inside of the rock's outline, which is only there for this.
        static void BakeNavMesh(GameObject level, GameObject walked)
        {
            Physics.SyncTransforms();
            var surface = level.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            AssetDatabase.DeleteAsset(NavMeshAsset);
            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshAsset);
            Object.DestroyImmediate(walked);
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
