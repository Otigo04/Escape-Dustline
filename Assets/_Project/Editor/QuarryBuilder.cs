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
using Layout = Dustline.Raid.QuarryLayout;

namespace Dustline.EditorTools
{
    // Builds Kestrel Quarry (Raid_Quarry.unity) from QuarryLayout: a fresh copy of Raid.unity every time, emptied of Valeria,
    // then the three levels with their faces, ramps, lake and ways, buildings, props and dressing, containers, exits, the
    // NavMesh and the squads. Rubble, buckets, belt, loose rocks, blast boxes and falcons are not in the scene:
    // QuarryDirector puts them up. What it finds by name keeps it: Lake Water, Lake Deep, the jaws and lamps of the crusher
    // and the sirens. A model that is missing stands in as a grey box and is named in LastReport. Safe to run again.
    // Ground, faces and ramps: QuarryBuilder.Ground.cs.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class QuarryBuilder
    {
        const string SourceScene = "Assets/_Project/Scenes/Raid.unity";
        const string TutorialScene = "Assets/_Project/Scenes/Raid_Tutorial.unity";
        const string TargetScene = "Assets/_Project/Scenes/Raid_Quarry.unity";
        const string NavMeshAsset = "Assets/_Project/Scenes/Raid_Quarry_NavMesh.asset";
        // two files, so none gets too big for GitHub: what stands, and the ground with what lies around it
        const string PieceMeshes = QuarryKit.Folder + "/Generated/QuarryPieces.asset";
        const string GroundMeshes = QuarryKit.Folder + "/Generated/QuarryGround.asset";
        const string MaterialFolder = "Assets/_Project/Art/Materials/Quarry";
        const string PaletteTexture = MaterialFolder + "/QuarryPalette.png";
        const string PaletteMaterial = MaterialFolder + "/QuarryPalette.mat";
        const string ContainerFolder = "Assets/_Project/Prefabs/Containers";
        const string EnemyFolder = "Assets/_Project/Prefabs/Enemies";
        public const string LevelRoot = "Quarry Level";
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

        [MenuItem("Dustline/Build Kestrel Quarry")]
        public static void Build()
        {
            notes.Clear();
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    LastReport = $"PROBLEMS\nSave or discard the changes in {SceneManager.GetSceneAt(i).name} first, then build Kestrel Quarry again.";
                    Debug.LogError(LastReport);
                    return;
                }

            foreach (string problem in QuarryCheck.Problems())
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
            ClipScan.Begin("Quarry");
            try
            {
                BuildGround(level.transform);
                BuildBoundary(level.transform);
                BuildHeaps(level.transform);
                GroundLook.Apply(level.transform, StoreGround);
                NameGround(level.transform);
                BuildWalls(level.transform);
                BuildRamps(level.transform);
                PlaceStructures(level.transform);
                PlaceDressing(level.transform);
                PlaceArena(level.transform);
                PlaceSurroundings(level.transform);
                MapBorderBuilder.Build(level.transform, Core.SceneNames.RaidQuarry);
                PlaceContainers(scene);
            }
            finally
            {
                // also after an error: the palette must be written, or everything built so far has the wrong colors
                SuburbsPalette.End();
                ClipScan.End();
            }

            level.AddComponent<QuarryAmbience>();
            // three levels: sight, shots and blasts stay on theirs
            new GameObject("Floor Tracker").AddComponent<FloorTracker>().transform.SetParent(level.transform, false);
            KeepFree(level.transform);
            level.AddComponent<RaidVariants>().Setup(Layout.Variants);
            PlaceStart(scene);
            PlaceExits(scene);
            BakeNavMesh(level);
            // on the baked NavMesh, so nobody starts inside a rock
            PlaceEnemies(scene, look);
            if (keep != null)
                Object.DestroyImmediate(keep);
            AddToBuildSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Report(level);
            ClipScan.Scene("Quarry");
            MinimapBaker.BakeOne(Core.SceneNames.RaidQuarry);
        }

        static void Report(GameObject level)
        {
            string nav = QuarryNavCheck.Run();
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
                Debug.Log("Kestrel Quarry built. " + LastReport);
            else
                Debug.LogWarning("Kestrel Quarry built. " + LastReport);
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
                GameObject placed = PlaceOwn(s.Model, s.Center, 0f, root);
                if (placed == null)
                {
                    notes.Add("no model for building " + s.Model);
                    StandIn(root, s);
                    continue;
                }

                placed.name = s.Model;
                ClipScan.Note("building", placed);
                Settle(placed, s.Id == "crusher" || s.Id == "control_hut");
                if (s.Enterable)
                {
                    MergeHall(placed, s);
                    AddCutaway(placed, s);
                }
                else
                {
                    DepotFold.Merge(placed, r => DepotFold.Under(r.transform, placed.transform, DepotFold.Roof) ? DepotFold.Roof : "Piece", StorePiece);
                    Transform roof = placed.transform.Find(DepotFold.Roof);
                    if (roof != null)
                        roof.gameObject.AddComponent<CameraRig.FadeGroup>();
                }
                placed.AddComponent<CameraRig.FadeGroup>();
            }
        }

        static Transform Group(Transform level, string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(level, false);
            return root;
        }

        static void StandIn(Transform root, Layout.Structure s)
        {
            if (s.Enterable)
            {
                // the door of the stand-in is in its front, ours looks to the camera
                SuburbsGeometry.BuildHollow(root, s.Model, s.Center, s.Size, 180f, 3f, s.Doors[0].Width);
                return;
            }
            GameObject box = SuburbsGeometry.Slab(root, s.Model, s.Center.x, s.Center.z, s.Size.x, s.Size.y, QuarryKit.Info(s.Model).Size.y, Grey());
            box.transform.position += Vector3.up * s.Center.y;
            if (QuarryKit.Footprint(s.Model).Length != 1)
                Object.DestroyImmediate(box.GetComponent<Collider>());
        }

        static Material Grey() => Mat("Quarry_StandIn", new Color(0.55f, 0.55f, 0.56f));

        static void AddCutaway(GameObject building, Layout.Structure s)
        {
            Renderer Part(string name)
            {
                Transform t = building.transform.Find(name);
                return t != null ? t.GetComponent<Renderer>() : null;
            }

            Renderer roof = Part(DepotFold.Roof);
            building.AddComponent<BuildingCutaway>().Setup(s.RoomCenter, 0f, s.Walls.size, roof,
                Part("Wall_Front"), Part("Wall_Back"), Part("Wall_Left"), Part("Wall_Right"), Part("Inside"));
            // what glows on the roof goes with it
            Renderer[] with = building.GetComponentsInChildren<Renderer>(true)
                .Where(r => r != roof && r.name.StartsWith(DepotFold.Roof)).ToArray();
            if (roof != null && with.Length > 0)
                building.AddComponent<RoofParts>().Setup(roof, with);
        }

        // A building of the kit is one body with a roof. Its walls are sorted out triangle by triangle, so the two
        // on the camera side can turn to ghosts while the player is inside.
        static void MergeHall(GameObject hall, Layout.Structure s)
        {
            const float wall = 0.7f;
            float hx = s.Walls.width * 0.5f, hz = s.Walls.height * 0.5f;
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
                        Vector3 local = world.MultiplyPoint3x4(middle) - s.RoomCenter;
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

        // ----- pieces -----

        // Only the crusher moves in the scene. The wheels and arms of all other machines are folded into their bodies.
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

        // walked on, not into: the jetty, the scale
        static readonly string[] Walked = { "COL_Ramp", "COL_Deck", "COL_Floor", "COL_Platform" };

        // COL_ boxes become colliders nobody walks on, except the Walked ones. Null without its model.
        static GameObject PlaceOwn(string piece, Vector3 position, float yaw, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(QuarryKit.PathOf(piece));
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
                    if (!Walked.Any(t.name.StartsWith))
                        SuburbsGeometry.NotWalkable(t.gameObject);
                }
                // the boards of the jetty carry, although its model has no box for them
                else if (piece == "Quarry_Jetty" && t.name.StartsWith("Floor") && t.TryGetComponent(out MeshFilter _) && t.GetComponent<Collider>() == null)
                    t.gameObject.AddComponent<BoxCollider>();
            }
            SwingDoorBuilder.Solid(instance, piece, yaw);
            return instance;
        }

        // A piece of the kit, or a grey box of its size.
        static GameObject Place(string piece, Vector3 position, float yaw, Transform parent)
        {
            GameObject placed = PlaceOwn(piece, position, yaw, parent);
            if (placed != null)
            {
                DepotFold.Unpack(placed);
                placed.name = piece;
                return placed;
            }

            notes.Add("no model for " + piece);
            SuburbsKit.Piece info = QuarryKit.Info(piece);
            GameObject box = SuburbsGeometry.Slab(parent, piece, position.x, position.z, info.Size.x, info.Size.z, info.Size.y, Grey());
            box.transform.SetPositionAndRotation(box.transform.position + Vector3.up * position.y, Quaternion.Euler(0f, yaw, 0f));
            // what one walks through or below
            if (!info.Solid || QuarryKit.Footprint(piece).Length != 1)
                Object.DestroyImmediate(box.GetComponent<Collider>());
            return box;
        }

        // ----- dressing -----

        const float DressingChunk = 22f, GroveSize = 9f, TallPiece = 2.3f;

        static void PlaceDressing(Transform level)
        {
            Transform root = Group(level, "Quarry Dressing");
            foreach (ValeriaLayout.Prop p in Layout.Props)
                if (p.Variant == null)
                    Place(p.Piece, OnFloor(p.Position) + Vector3.up * Lift(p), p.Yaw, root);
            foreach (Vector3 at in Layout.Sirens)
                Place("Quarry_Siren", at, 225f, root);
            foreach (Vector3 at in Layout.CableMasts)
                Place("Quarry_CableMast", at, Layout.CableMastYaw, root);
            Place("Quarry_HaulTruck_Wreck", Layout.LakeTruck, Layout.LakeTruckYaw, root);
            foreach (PropSpot spot in QuarryDressing.Generate())
            {
                GameObject placed = Place(spot.Piece, spot.Position, spot.Yaw, root);
                placed.transform.localScale *= QuarryDressing.Scale(spot);
                SuburbsKitPlacer.Stretch(placed, spot);
            }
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

        // the boat lies in the water, the cart stands on its rails
        static float Lift(ValeriaLayout.Prop p)
        {
            Vector2 at = Layout.Flat(p.Position);
            if (p.Piece == "Quarry_RowBoat" && QuarryPlan.LakeShare(at.x, at.y) < 1f)
                return Layout.WaterLevel - 0.18f - QuarryPlan.GroundAt(at.x, at.y);
            return p.Piece == "Quarry_MineCart" && Layout.Props.Any(t => t.Piece == "Quarry_CartTrack_4" && (Layout.Flat(t.Position) - at).sqrMagnitude < 4f) ? 0.16f : 0f;
        }

        // on the floor of a building, or on the ground of the level
        static Vector3 OnFloor(Vector3 p) => Layout.On(p.x, p.z) + Vector3.up * MapFloor.StandHeight(Indoors(p));

        static bool Indoors(Vector3 p) => Layout.Structures.Any(s => s.InRoom(Layout.Flat(p)));

        // The props of each variant under one RaidVariantMark, folded into one renderer; RaidVariants removes the whole object
        // in raids without it. The NavMesh is baked with every variant in place.
        static void PlaceVariantProps(Transform level)
        {
            Transform root = Group(level, "Quarry Variants");
            foreach (var group in Layout.Props.Where(p => p.Variant != null).GroupBy(p => p.Variant))
            {
                var holder = new GameObject("Variant " + group.Key);
                holder.transform.SetParent(root, false);
                holder.AddComponent<RaidVariantMark>().Variant = group.Key;
                foreach (ValeriaLayout.Prop p in group)
                    Settle(Place(p.Piece, OnFloor(p.Position), p.Yaw, holder.transform), false);
                DressingGuard.Clear(holder.transform);
                ClipScan.NoteChildren("prop", holder.transform, group.Key);
                DepotFold.Merge(holder, _ => "Chunk Variant " + group.Key, StorePiece);
            }
        }

        // the rocks around the yard of the Powderman: he blows them to pieces, so nothing of them is static
        static void PlaceArena(Transform level)
        {
            Transform root = Group(level, "Arena Rocks");
            foreach (Layout.ArenaRockSpot spot in Layout.ArenaRocks)
            {
                GameObject rock = Place("Quarry_ArenaRock", spot.Position, spot.Yaw, root);
                ClipScan.Note("prop", rock);
                DepotFold.Merge(rock, r =>
                {
                    for (int state = 0; state < 3; state++)
                        if (DepotFold.Under(r.transform, rock.transform, "State_" + state))
                            return "State_" + state;
                    return "Body";
                }, StorePiece, false);
                // the NavMesh runs through below them: a rock carves itself out while it stands (ArenaRock)
                foreach (Transform t in rock.GetComponentsInChildren<Transform>(true))
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                    if (t.TryGetComponent(out Collider _))
                        LeaveOut(t.gameObject);
                }
                rock.AddComponent<Enemies.ArenaRock>();
            }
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
            public void Lay(Transform root, string name, System.Action<GameObject> each = null)
            {
                foreach (var pair in this.OrderBy(p => p.Key.x).ThenBy(p => p.Key.z).ThenBy(p => p.Key.shadows))
                {
                    Mesh merged = SuburbsPalette.Flatten($"{name} {pair.Key.x} {pair.Key.z}" + (pair.Key.shadows ? "" : " flat"), pair.Value);
                    StorePiece(merged);
                    GameObject go = DepotFold.Show(root, merged, SuburbsPalette.Material, pair.Key.shadows ? ShadowCastingMode.On : ShadowCastingMode.Off);
                    each?.Invoke(go);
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

        // Low clutter becomes one mesh per chunk and shadow mode, tall pieces stay single and fade on their own, pines
        // stand in small groves that fade together.
        static void MergeDressing(Transform dressing, Transform level)
        {
            var low = new Chunks();
            var groves = new Chunks();
            foreach (Transform piece in dressing.Cast<Transform>().ToArray())
            {
                Settle(piece.gameObject, false);
                MeshRenderer[] renderers = piece.GetComponentsInChildren<MeshRenderer>(true).Where(r => DepotFold.Plain(r, piece)).ToArray();
                if (renderers.Length == 0)
                    continue;
                if (piece.name == "Quarry_Pine")
                    // the flag keeps the rim apart from the levels below it
                    Fold(piece, groves.At(piece.position, GroveSize, piece.position.y > 6f));
                else if (renderers.Max(r => r.bounds.max.y) - piece.position.y > TallPiece)
                {
                    DepotFold.Merge(piece.gameObject, r => DepotFold.Under(r.transform, piece, DepotFold.Roof) ? DepotFold.Roof : "Piece", StorePiece);
                    piece.gameObject.AddComponent<CameraRig.FadeGroup>();
                    continue;
                }
                else
                    foreach (bool shadows in new[] { true, false })
                        if (renderers.Any(r => r != null && (r.shadowCastingMode != ShadowCastingMode.Off) == shadows))
                            Fold(piece, low.At(piece.position, DressingChunk, shadows), shadows);
                DepotFold.Prune(piece);
            }
            low.Lay(Group(level, "Quarry Chunks"), "Chunk");
            groves.Lay(Group(level, "Quarry Groves"), "Grove", grove =>
            {
                grove.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                grove.AddComponent<CameraRig.FadeGroup>();
            });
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
                zone.transform.position = Layout.ExitPosition(e) + Vector3.up * height;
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
                Vector3 at = OnFloor(spot.Position);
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
