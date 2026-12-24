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
using Layout = Dustline.Raid.DepotLayout;

namespace Dustline.EditorTools
{
    // Builds Tungelheim Depot (Raid_Depot.unity) from DepotLayout: a fresh copy of Raid.unity every time, emptied of Valeria,
    // then ground, roads, rails, platforms, buildings, the Nordstern, the roundhouse, wagons, props and dressing,
    // containers, exits, the NavMesh and the squads. The trains are not in the scene: DepotDirector sends them.
    // What it finds by name (signals, barriers, the board, wagons, stalls, the turntable) keeps the name of its model.
    // A model that is missing stands in as a grey box and is named in LastReport. Safe to run again.
    // Ground, rails and platforms: DepotBuilder.Ground.cs.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class DepotBuilder
    {
        const string SourceScene = "Assets/_Project/Scenes/Raid.unity";
        const string TutorialScene = "Assets/_Project/Scenes/Raid_Tutorial.unity";
        const string TargetScene = "Assets/_Project/Scenes/Raid_Depot.unity";
        const string NavMeshAsset = "Assets/_Project/Scenes/Raid_Depot_NavMesh.asset";
        // two files, so none gets too big for GitHub: what stands, and the ground with the forest
        const string PieceMeshes = DepotKit.Folder + "/Generated/DepotPieces.asset";
        const string GroundMeshes = DepotKit.Folder + "/Generated/DepotGround.asset";
        const string MaterialFolder = "Assets/_Project/Art/Materials/Depot";
        const string PaletteTexture = MaterialFolder + "/DepotPalette.png";
        const string PaletteMaterial = MaterialFolder + "/DepotPalette.mat";
        const string ContainerFolder = "Assets/_Project/Prefabs/Containers";
        const string EnemyFolder = "Assets/_Project/Prefabs/Enemies";
        public const string LevelRoot = "Depot Level";
        const string StandInEnemy = "Enemy_Raider";
        const float EnemyHeight = 1.1f, CameraBack = 10f;

        static readonly string[] OldContent =
        {
            "Tutorial", "Raid Forest", "Raid Props", "Raid Environment", "Ground (Placeholder)", "Raid Bounds", "Containers", "Loot", "Valeria Level", LevelRoot
        };

        static readonly SortedSet<string> notes = new SortedSet<string>();
        static readonly List<PropSpot> interior = new List<PropSpot>();
        static SuburbsMeshStore pieces, ground;

        // What the last build found. Starts with "OK" or "PROBLEMS".
        public static string LastReport { get; private set; } = "not built yet";

        [MenuItem("Dustline/Build Tungelheim Depot")]
        public static void Build()
        {
            notes.Clear();
            interior.Clear();
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    LastReport = $"PROBLEMS\nSave or discard the changes in {SceneManager.GetSceneAt(i).name} first, then build Tungelheim Depot again.";
                    Debug.LogError(LastReport);
                    return;
                }

            foreach (string problem in DepotCheck.Problems())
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
            SuburbsPalette.Begin(PaletteTexture, PaletteMaterial);
            ClipScan.Begin("Depot");
            try
            {
                BuildGround(level.transform);
                BuildRails(level.transform);
                BuildBoundary(level.transform);
                GroundLook.Apply(level.transform, StoreGround);
                BuildFloors(level.transform);
                PlaceStructures(level.transform);
                PlaceRoundhouse(level.transform);
                PlaceWagons(level.transform);
                PlaceDressing(level.transform);
                BuildGroundDetail(level.transform);
                PowerLines.Build(level.transform, DepotDressing.Generate(), StorePiece);
                MapBorderBuilder.Build(level.transform, Core.SceneNames.RaidDepot);
                PlaceContainers(scene);
            }
            finally
            {
                // also after an error: the palette must be written, or everything built so far has the wrong colors
                SuburbsPalette.End();
                ClipScan.End();
            }

            level.AddComponent<DepotAmbience>();
            KeepTracksFree(level.transform);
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
            ClipScan.Scene("Depot");
            MinimapBaker.BakeOne(Core.SceneNames.RaidDepot);
        }

        static void Report(GameObject level)
        {
            string nav = DepotNavCheck.Run();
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
                Debug.Log("Tungelheim Depot built. " + LastReport);
            else
                Debug.LogWarning("Tungelheim Depot built. " + LastReport);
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

        // ----- buildings -----

        static void PlaceStructures(Transform level)
        {
            Transform root = Group(level, "Buildings");
            foreach (Layout.Structure s in Layout.Structures)
            {
                bool own = IsOwn(s.Model);
                Vector3 at = s.Floor > 0f ? s.Center + Vector3.up * DepotPlan.RailTop : s.Center;
                GameObject placed = own ? PlaceOwn(s.Model, at, s.Yaw, root) : SuburbsKitPlacer.TryPlace(s.Model, at, s.Yaw, root);
                if (placed == null)
                {
                    notes.Add("no model for building " + s.Model);
                    StandIn(root, s);
                    continue;
                }

                // the station keeps the name of its model, the board looks there for the clocks
                placed.name = s.Id == "station" ? s.Model : s.Id;
                if (!own)
                {
                    BuildingFloors.Lower(placed, s.Center, s.Yaw, s.Size);
                    string theme = s.Model.StartsWith("House_") ? "House" : s.Model;
                    GroundLook.LayFloor(placed, s.Yaw, theme, StorePiece);
                    // a building with a floor plan is furnished by its model
                    if (s.Enterable && HousePlans.Of(s.Model) == null)
                        interior.AddRange(InteriorDressing.Plan(placed, s.Center, s.Yaw, s.Size, theme, Layout.Containers.Where(c => s.Inside(c.Position, 0f)).Select(c => c.Position),
                            s.Id, true, s.Doors.Select(d => d.At.x).ToArray()));
                }

                ClipScan.Note("building", placed);
                DepotFold.Movers(placed, StorePiece);
                if (s.Enterable)
                {
                    if (own)
                        MergeHall(placed, s);
                    else
                        DepotFold.Merge(placed, SuburbsMeshMerge.BuildingGroups(s.Center, s.Yaw, s.Size), StorePiece);
                    AddCutaway(placed, s);
                    HouseShade.Rooms(placed, Layout.MapId, s.Id);
                }
                else
                    DepotFold.Merge(placed, _ => "Piece", StorePiece);
                placed.AddComponent<CameraRig.FadeGroup>();
            }
        }

        static bool IsOwn(string piece) => DepotKit.Has(piece) || HarvestKit.Has(piece) || ValeriaKit.Has(piece);

        static Transform Group(Transform level, string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(level, false);
            return root;
        }

        // A grey box; for a carriage only its floor, so the ways through the train stay the same.
        static void StandIn(Transform root, Layout.Structure s)
        {
            Material material = Mat("Depot_StandIn", new Color(0.55f, 0.55f, 0.56f));
            if (s.Enterable && s.Floor <= 0f && s.Doors.Length == 1)
            {
                SuburbsGeometry.BuildHollow(root, s.Id, s.Center, s.Size, s.Yaw, 3f, s.Doors[0].Width);
                return;
            }
            float height = s.Floor > 0f ? s.Floor : s.Enterable ? 0.02f : s.Height;
            GameObject box = SuburbsGeometry.Slab(root, s.Id, s.Center.x, s.Center.z, s.Size.x, s.Size.y, height, material);
            box.transform.rotation = Quaternion.Euler(0f, s.Yaw, 0f);
            if (s.Enterable)
                Object.DestroyImmediate(box.GetComponent<NavMeshModifier>());
        }

        static void AddCutaway(GameObject building, Layout.Structure s)
        {
            Renderer Part(string name)
            {
                Transform t = building.transform.Find(name);
                return t != null ? t.GetComponent<Renderer>() : null;
            }

            Renderer roof = Part(DepotFold.Roof);
            building.AddComponent<BuildingCutaway>().Setup(s.Center, s.Yaw, s.Size, roof,
                Part("Wall_Front"), Part("Wall_Back"), Part("Wall_Left"), Part("Wall_Right"), Part("Inside"));
            // clock hands and lit windows go with the roof
            Renderer[] with = building.GetComponentsInChildren<Renderer>(true)
                .Where(r => r != roof && (r.name.StartsWith(DepotFold.Roof) || r.name.StartsWith("Glow_"))).ToArray();
            if (roof != null && with.Length > 0)
                building.AddComponent<RoofParts>().Setup(roof, with);
        }

        // The halls and carriages of the kit are one body with a roof. Their walls are sorted out triangle by triangle, so the two
        // on the camera side can turn to ghosts while the player is inside.
        static void MergeHall(GameObject hall, Layout.Structure s)
        {
            // the chairs of a carriage stand right at its thin walls
            float wall = s.Floor > 0f ? 0.35f : 0.9f;
            float hx = s.Size.x * 0.5f, hz = s.Size.y * 0.5f;
            Quaternion toLocal = Quaternion.Euler(0f, -s.Yaw, 0f);
            var temporary = new List<Mesh>();
            var groups = new Dictionary<string, Dictionary<Material, List<CombineInstance>>>();
            Matrix4x4 toHall = hall.transform.worldToLocalMatrix;
            foreach (MeshRenderer renderer in hall.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!DepotFold.Plain(renderer, hall.transform))
                    continue;
                string whole = DepotFold.Under(renderer.transform, hall.transform, DepotFold.Roof) ? DepotFold.Roof : DepotFold.Under(renderer.transform, hall.transform, "Floor") ? "Inside" : null;
                Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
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
                DepotFold.Drop(renderer);
            }

            foreach (var group in groups.OrderBy(g => g.Key))
                DepotFold.Add(hall.transform, $"{hall.name} {group.Key}", group.Key, group.Value, StorePiece, true);
            foreach (Mesh mesh in temporary)
                Object.DestroyImmediate(mesh);
            DepotFold.Prune(hall.transform);

            void Add(string group, Material material, CombineInstance part)
            {
                if (!groups.TryGetValue(group, out var byMaterial))
                    groups[group] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                if (!byMaterial.TryGetValue(material, out var list))
                    byMaterial[material] = list = new List<CombineInstance>();
                list.Add(part);
            }
        }

        // ----- the roundhouse and the yard -----

        // The turntable is not turned (its painted depth fits the camera), only the bridge on it: at the start it leads from
        // the way in to a stall. Bridge and doors move, so they are neither static nor part of the NavMesh.
        static void PlaceRoundhouse(Transform level)
        {
            Transform root = Group(level, "Roundhouse");
            GameObject table = Place("Depot_Turntable", DepotPlan.Turntable, 0f, root);
            Transform bridge = table.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("Anim_Bridge"));
            if (bridge != null)
            {
                bridge.rotation = Quaternion.Euler(0f, DepotPlan.StallAngle(Layout.BridgeStall), 0f) * bridge.rotation;
                LeaveOutOfNavMesh(bridge);
            }
            Finish(table);
            bool missing = AssetDatabase.LoadAssetAtPath<GameObject>(DepotKit.PathOf("Depot_Roundhouse_Stall")) == null;
            for (int i = 0; i < DepotPlan.Stalls; i++)
            {
                GameObject stall = Place("Depot_Roundhouse_Stall", DepotPlan.StallMouth(i), DepotPlan.StallAngle(i), root);
                if (missing)
                {
                    // the box in place of the model: a stall begins at its gate, and nobody walks into it
                    stall.transform.position += DepotPlan.StallDirection(i) * DepotPlan.StallDepth * 0.5f;
                    if (stall.GetComponent<BoxCollider>() == null)
                        stall.AddComponent<BoxCollider>();
                }
                Finish(stall);
            }
        }

        // The shunter moves them during the raid (DepotShunter): single, not static, and not in the NavMesh.
        static void PlaceWagons(Transform level)
        {
            Transform root = Group(level, "Yard Wagons");
            foreach (Layout.Wagon w in Layout.Wagons)
            {
                GameObject wagon = Place(w.Model, w.Position + Vector3.up * DepotPlan.RailTop, w.Yaw, root);
                ClipScan.Note("prop", wagon);
                DepotFold.Movers(wagon, StorePiece);
                DepotFold.Merge(wagon, _ => "Body", StorePiece, false);
                foreach (Transform t in wagon.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                LeaveOutOfNavMesh(wagon.transform);
                wagon.AddComponent<CameraRig.FadeGroup>();
            }
        }

        static void LeaveOutOfNavMesh(Transform root)
        {
            foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
            {
                var modifier = c.GetComponent<NavMeshModifier>() ?? c.gameObject.AddComponent<NavMeshModifier>();
                modifier.ignoreFromBuild = true;
            }
        }

        static void Finish(GameObject piece)
        {
            ClipScan.Note("prop", piece);
            DepotFold.Movers(piece, StorePiece);
            DepotFold.Merge(piece, _ => "Piece", StorePiece);
            piece.AddComponent<CameraRig.FadeGroup>();
        }

        // ----- pieces -----

        // A piece of the Depot, the Harvest or the Valeria kit: COL_ boxes become colliders nobody walks on, except the floors
        // of the carriages (COL_Deck) and ramps. The box keeps the turn of its part. Null without its model.
        static GameObject PlaceOwn(string piece, Vector3 position, float yaw, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DepotKit.PathOf(piece));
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
                    if (!t.name.StartsWith("COL_Deck") && !t.name.StartsWith("COL_Ramp"))
                        SuburbsGeometry.NotWalkable(t.gameObject);
                }
                else if (t.name.StartsWith("Deck_") && t.TryGetComponent(out MeshFilter deck) && t.GetComponent<Collider>() == null)
                    t.gameObject.AddComponent<MeshCollider>().sharedMesh = deck.sharedMesh;
            }
            return instance;
        }

        // Any piece of the four kits, or a grey box of its size.
        static GameObject Place(string piece, Vector3 position, float yaw, Transform parent)
        {
            GameObject placed = IsOwn(piece) ? PlaceOwn(piece, position, yaw, parent) : SuburbsKitPlacer.PlaceProp(piece, position, yaw, parent);
            if (placed != null)
            {
                DepotFold.Unpack(placed);
                placed.name = piece;
                return placed;
            }

            notes.Add("no model for " + piece);
            SuburbsKit.Piece info = DepotKit.Info(piece);
            GameObject box = SuburbsGeometry.Slab(parent, piece, position.x, position.z, info.Size.x, info.Size.z, info.Size.y, Mat("Depot_StandIn", new Color(0.55f, 0.55f, 0.56f)));
            box.transform.SetPositionAndRotation(box.transform.position + Vector3.up * position.y, Quaternion.Euler(0f, yaw, 0f));
            // nobody walks into a bridge that runs overhead
            if (!info.Solid || DepotKit.Footprint(piece).Length != 1)
                Object.DestroyImmediate(box.GetComponent<Collider>());
            return box;
        }

        // ----- dressing -----

        const float DressingChunk = 16f, TallPiece = 2.3f;

        static void PlaceDressing(Transform level)
        {
            // what the trains switch and move: signals, barriers, bells, levers
            Transform line = Group(level, "Line");
            foreach (ValeriaLayout.Prop p in Layout.LineProps)
                Finish(Place(p.Piece, p.Position, p.Yaw, line));
            foreach (var (at, yaw) in Layout.Buffers)
                Finish(Place("Depot_Buffer", new Vector3(at.x, 0f, at.y), yaw, line));

            Transform root = Group(level, "Depot Dressing");
            foreach (ValeriaLayout.Prop p in Layout.Props)
                if (p.Variant == null)
                    Place(p.Piece, OnFloor(p), p.Yaw, root);
            foreach (PropSpot spot in DepotDressing.Generate())
                SuburbsKitPlacer.Stretch(Place(spot.Piece, spot.Position, spot.Yaw, root), spot);
            foreach (PropSpot spot in interior)
                BuildingFloors.Seat(Place(spot.Piece, spot.Position, spot.Yaw, root), spot.Position.y);
            // small things cast no shadow (phones)
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                if (r.bounds.size.y < 1.4f)
                    r.shadowCastingMode = ShadowCastingMode.Off;
            DressingGuard.Clear(root);
            DressingGuard.Indoors(root, (room, chunk) =>
            {
                DepotFold.Movers(room, StorePiece);
                DepotFold.Merge(room, _ => chunk, StorePiece);
            });
            ClipScan.NoteChildren("prop", root);
            MergeDressing(root, level);
            PlaceVariantProps(level);
        }

        // on a platform, the rails, the floor of a building or the ground
        static Vector3 OnFloor(ValeriaLayout.Prop p)
        {
            float height = Layout.HeightAt(p.X, p.Z);
            if (height <= 0f)
                height = Layout.RailUnder(p.Piece, p.X, p.Z);
            return new Vector3(p.X, height > 0f ? height : MapFloor.StandHeight(Indoors(p.Position)), p.Z);
        }

        static bool Indoors(Vector3 p) => Layout.Structures.Any(s => s.Enterable && s.Inside(p, 0f));

        // The props of each variant under one RaidVariantMark, folded into one renderer; RaidVariants removes the whole object
        // in raids without it. The NavMesh is baked with every variant in place.
        static void PlaceVariantProps(Transform level)
        {
            var root = new GameObject("Depot Variants").transform;
            root.SetParent(level, false);
            foreach (var group in Layout.Props.Where(p => p.Variant != null).GroupBy(p => p.Variant))
            {
                var holder = new GameObject("Variant " + group.Key);
                holder.transform.SetParent(root, false);
                holder.AddComponent<RaidVariantMark>().Variant = group.Key;
                foreach (ValeriaLayout.Prop p in group)
                    Place(p.Piece, OnFloor(p), p.Yaw, holder.transform);
                DressingGuard.Clear(holder.transform);
                ClipScan.NoteChildren("prop", holder.transform, group.Key);
                DepotFold.Merge(holder, _ => "Chunk Variant " + group.Key, StorePiece);
            }
        }

        // As in Valeria: low clutter becomes one mesh per 16 m chunk and shadow mode ("Chunk ...", the OcclusionFader leaves it
        // alone), tall pieces stay single and fade on their own.
        static void MergeDressing(Transform dressing, Transform level)
        {
            var chunks = new Dictionary<(int x, int z, bool shadows), Dictionary<Material, List<CombineInstance>>>();
            foreach (Transform piece in dressing.Cast<Transform>().ToArray())
            {
                DepotFold.Movers(piece.gameObject, StorePiece);
                MeshRenderer[] renderers = piece.GetComponentsInChildren<MeshRenderer>(true).Where(r => DepotFold.Plain(r, piece)).ToArray();
                if (renderers.Length == 0)
                    continue;
                if (renderers.Max(r => r.bounds.max.y) - piece.position.y > TallPiece)
                {
                    DepotFold.Merge(piece.gameObject, _ => "Piece", StorePiece);
                    piece.gameObject.AddComponent<CameraRig.FadeGroup>();
                    continue;
                }

                foreach (MeshRenderer renderer in renderers)
                {
                    // by the piece, not the part: parts of one piece never land in two chunks
                    Vector3 at = piece.position;
                    var key = (Mathf.FloorToInt(at.x / DressingChunk), Mathf.FloorToInt(at.z / DressingChunk), renderer.shadowCastingMode != ShadowCastingMode.Off);
                    if (!chunks.TryGetValue(key, out var byMaterial))
                        chunks[key] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                    DepotFold.Collect(byMaterial, renderer, renderer.GetComponent<MeshFilter>().sharedMesh, renderer.localToWorldMatrix);
                    DepotFold.Drop(renderer);
                }
                DepotFold.Prune(piece);
            }

            Transform root = Group(level, "Depot Chunks");
            foreach (var pair in chunks.OrderBy(p => p.Key.x).ThenBy(p => p.Key.z).ThenBy(p => p.Key.shadows))
            {
                Mesh merged = SuburbsPalette.Flatten($"Chunk {pair.Key.x} {pair.Key.z}" + (pair.Key.shadows ? "" : " flat"), pair.Value);
                StorePiece(merged);
                DepotFold.Show(root, merged, SuburbsPalette.Material, pair.Key.shadows ? ShadowCastingMode.On : ShadowCastingMode.Off);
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
            // further back on its own axis, or the roof of the station cuts into the near plane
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
                zone.transform.position = new Vector3(e.Position.x, height + Layout.HeightAt(e.Position.x, e.Position.z), e.Position.z);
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
                float floor = spot.Position.y > 0f ? spot.Position.y : Indoors(spot.Position) ? MapFloor.StandHeight(true) : MapFloor.Top;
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
                    // beside a wagon of the yard: they are not in the NavMesh
                    if (Layout.Wagons.Any(w => Mathf.Abs(at.x - w.X) < Layout.WagonLength * 0.5f + 0.8f && Mathf.Abs(at.z - w.Position.z) < Layout.WagonWidth * 0.5f + 0.8f))
                        continue;
                    if (!NavMesh.SamplePosition(at, out NavMeshHit found, 0.5f, NavMesh.AllAreas) || taken.Any(t => (t - found.position).sqrMagnitude < 2.2f) ||
                        NavMesh.Raycast(home, found.position, out _, NavMesh.AllAreas))
                        continue;
                    Vector3 spot = Layout.On(new Vector2(found.position.x, found.position.z));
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
