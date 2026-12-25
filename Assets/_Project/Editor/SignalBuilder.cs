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
using Layout = Dustline.Raid.SignalLayout;

namespace Dustline.EditorTools
{
    // Builds Signal Mountain (Raid_Signal.unity) from SignalPlan, SignalGround, SignalLayout and SignalDressing: a fresh copy of
    // Raid.unity every time, emptied of Valeria, then the five levels with their faces and ramps, the buildings, everything
    // that stands around, the clouds and peaks, and the NavMesh. What it finds is in LastReport. Safe to run again.
    // Still without exits and containers. The ground: SignalBuilder.Ground.cs, houses with storeys and their guards: SignalBuilder.Storeys.cs.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class SignalBuilder
    {
        const string SourceScene = "Assets/_Project/Scenes/Raid.unity";
        const string TargetScene = "Assets/_Project/Scenes/" + SignalPlan.SceneName + ".unity";
        const string NavMeshAsset = "Assets/_Project/Scenes/" + SignalPlan.SceneName + "_NavMesh.asset";
        const string PieceMeshes = SignalKit.Folder + "/Generated/SignalPieces.asset";
        const string GroundMeshes = SignalKit.Folder + "/Generated/SignalGround.asset";
        const string MaterialFolder = "Assets/_Project/Art/Materials/Signal";
        const string PaletteTexture = MaterialFolder + "/SignalPalette.png";
        const string PaletteMaterial = MaterialFolder + "/SignalPalette.mat";
        public const string LevelRoot = "Signal Level";
        const float CameraBack = 10f, DressingChunk = 24f, WallChunk = 32f, GroveSize = 9f, TallPiece = 2.3f;

        static readonly string[] OldContent =
        {
            "Tutorial", "Raid Forest", "Raid Props", "Raid Environment", "Ground (Placeholder)", "Raid Bounds", "Containers", "Loot", "Valeria Level", "Enemies", LevelRoot
        };

        // pieces the fights, the events and the wind move or switch: they stay objects of their own
        static readonly HashSet<string> Live = new HashSet<string> { "Searchlight", "Loudspeaker", "LinePylon", "Transmitter", "LightningRod", "OnAirSign", "Anemometer", "WindTurbine", "ConcreteTall" };

        static readonly SortedSet<string> notes = new SortedSet<string>();
        static SuburbsMeshStore pieces, ground;

        // What the last build found. Starts with "OK" or "PROBLEMS".
        public static string LastReport { get; private set; } = "not built yet";

        [MenuItem("Dustline/Build Signal Mountain")]
        public static void Build()
        {
            notes.Clear();
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    LastReport = $"PROBLEMS\nSave or discard the changes in {SceneManager.GetSceneAt(i).name} first, then build Signal Mountain again.";
                    Debug.LogError(LastReport);
                    return;
                }

            foreach (string problem in SignalCheck.Problems())
                notes.Add("layout: " + problem);

            LastReport = "PROBLEMS\nthe build stopped with an error, see the console";
            // copied over the old file, so the scene keeps its GUID and nothing of an earlier build is left
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            File.Copy(SourceScene, TargetScene, true);
            AssetDatabase.ImportAsset(TargetScene, ImportAssetOptions.ForceUpdate);
            Scene scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);
            Clear(scene);

            var level = new GameObject(LevelRoot);
            SceneManager.MoveGameObjectToScene(level, scene);
            Directory.CreateDirectory(Path.GetDirectoryName(PieceMeshes));
            Directory.CreateDirectory(MaterialFolder);
            pieces = SuburbsAssetStore.Create(PieceMeshes);
            ground = SuburbsAssetStore.Create(GroundMeshes);
            SuburbsPalette.Begin(PaletteTexture, PaletteMaterial);
            ClipScan.Begin("Signal");
            try
            {
                BuildGround(level.transform);
                GroundLook.Apply(level.transform, StoreGround);
                BuildBoundary(level.transform);
                BuildWalls(level.transform);
                PlaceBuildings(level.transform);
                PlaceProps(level.transform);
            }
            finally
            {
                // also after an error: the palette must be written, or everything built so far has the wrong colors
                SuburbsPalette.End();
                ClipScan.End();
            }

            // five levels: sight, shots and blasts stay on theirs
            var tracker = new GameObject("Floor Tracker").AddComponent<FloorTracker>();
            tracker.transform.SetParent(level.transform, false);
            tracker.Setup(SignalPlan.Levels - 1);
            PlaceStart(scene);
            BakeNavMesh(level);
            PlaceSquads(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Report(level);
            ClipScan.Scene("Signal");
        }

        static void StoreGround(Mesh mesh) => SuburbsAssetStore.Add(ground, mesh);
        static void StorePiece(Mesh mesh) => SuburbsAssetStore.Add(pieces, mesh);

        static void Clear(Scene scene)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                if (OldContent.Contains(go.name) || go.name.StartsWith("Extraction Zone"))
                    Object.DestroyImmediate(go);
            foreach (NavMeshSurface surface in Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include))
                if (surface.gameObject.scene == scene)
                    Object.DestroyImmediate(surface);
        }

        static Transform Group(Transform parent, string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            return root;
        }

        // ----- pieces -----

        // A piece of the kit, its COL_ boxes made to block. Null without its model.
        static GameObject Place(string piece, Vector3 position, float yaw, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SignalKit.PathOf(piece));
            if (prefab == null)
            {
                notes.Add("no model for " + piece);
                return null;
            }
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
                if (t.TryGetComponent(out MeshRenderer renderer))
                    renderer.enabled = false;
                SuburbsGeometry.NotWalkable(t.gameObject);
            }
            SwingDoorBuilder.Solid(instance, piece, yaw);
            return instance;
        }

        // The models of rocks and trees bring no box: width and height as shares of the model, 0: one walks through.
        static (float wide, float high) Body(string piece)
        {
            switch (piece)
            {
                case "Pine":
                case "PineDead": return (0.2f, 0.6f);
                case "Rock_A": return (0.7f, 0.9f);
                case "Rock_B":
                case "Rock_C": return (0.76f, 0.9f);
                case "Needle": return (0.7f, 0.95f);
                case "Cairn": return (0.7f, 0.9f);
                case "CliffPost": return (0.8f, 0.85f);
                default: return (0f, 0f);
            }
        }

        static void AddBody(GameObject placed, string piece, float scale)
        {
            var (wide, high) = Body(piece);
            if (wide == 0f)
                return;
            // on an object of its own, straight up whatever way the model was imported
            Transform box = Group(placed.transform.parent, "COL_" + piece);
            Vector3 size = SignalKit.Sizes[piece] * scale;
            box.SetPositionAndRotation(placed.transform.position + Vector3.up * (size.y * high * 0.5f), Quaternion.Euler(0f, placed.transform.eulerAngles.y, 0f));
            box.gameObject.AddComponent<BoxCollider>().size = new Vector3(size.x * wide, size.y * high, size.z * wide);
            SuburbsGeometry.NotWalkable(box.gameObject);
            // merged pieces vanish, their boxes stay
            box.SetParent(bodies, true);
        }

        static Transform bodies;

        // ----- buildings -----

        static void PlaceBuildings(Transform level)
        {
            Transform root = Group(level, "Buildings");
            foreach (Layout.Building b in Layout.Buildings)
            {
                GameObject placed = Place(b.Model, b.Position, 0f, root);
                if (placed == null)
                    continue;
                placed.name = b.Id;
                ClipScan.Note("building", placed);
                if (b.Storeys > 1)
                {
                    MakeStoreys(placed, b, root);
                    continue;
                }
                DepotFold.Movers(placed, StorePiece);
                if (b.Enterable)
                {
                    MergeHall(placed, b);
                    AddCutaway(placed, b);
                }
                else
                    DepotFold.Merge(placed, r => DepotFold.Under(r.transform, placed.transform, DepotFold.Roof) ? DepotFold.Roof : "Piece", StorePiece);
                placed.AddComponent<CameraRig.FadeGroup>();
            }
        }

        static Vector3 RoomCenter(Layout.Building b) => new Vector3(b.Walls.center.x, b.Position.y, b.Walls.center.y);

        // front is +z here as in all cutaways, although the doors of this kit look to -z
        static void AddCutaway(GameObject building, Layout.Building b)
        {
            Renderer Part(string name)
            {
                Transform t = building.transform.Find(name);
                return t != null ? t.GetComponent<Renderer>() : null;
            }

            Renderer roof = Part(DepotFold.Roof);
            building.AddComponent<BuildingCutaway>().Setup(RoomCenter(b), 0f, b.Walls.size, roof,
                Part("Wall_Front"), Part("Wall_Back"), Part("Wall_Left"), Part("Wall_Right"), Part("Inside"));
            Renderer[] with = building.GetComponentsInChildren<Renderer>(true).Where(r => r != roof && r.name.StartsWith(DepotFold.Roof)).ToArray();
            if (roof != null && with.Length > 0)
                building.AddComponent<RoofParts>().Setup(roof, with);
        }

        // One body with a roof becomes roof, four walls and the inside, triangle by triangle.
        static void MergeHall(GameObject hall, Layout.Building b)
        {
            const float Wall = 0.7f;
            Vector3 room = RoomCenter(b);
            float hx = b.Walls.width * 0.5f, hz = b.Walls.height * 0.5f;
            var temporary = new List<Mesh>();
            var groups = new SortedDictionary<string, Dictionary<Material, List<CombineInstance>>>(System.StringComparer.Ordinal);
            Matrix4x4 toHall = hall.transform.worldToLocalMatrix;

            void Add(string group, Material material, CombineInstance part)
            {
                if (!groups.TryGetValue(group, out var byMaterial))
                    groups[group] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                if (!byMaterial.TryGetValue(material, out var list))
                    byMaterial[material] = list = new List<CombineInstance>();
                list.Add(part);
            }

            string Side(Vector3 local)
            {
                float front = hz - local.z, back = hz + local.z, right = hx - local.x, left = hx + local.x;
                float near = Mathf.Min(Mathf.Min(front, back), Mathf.Min(right, left));
                return near > Wall ? "Inside" : near == front ? "Wall_Front" : near == back ? "Wall_Back" : near == right ? "Wall_Right" : "Wall_Left";
            }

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

                    var parts = new SortedDictionary<string, (List<Vector3> v, List<Vector3> n)>(System.StringComparer.Ordinal);
                    int[] triangles = mesh.GetTriangles(sub);
                    for (int i = 0; i < triangles.Length; i += 3)
                    {
                        Vector3 middle = (vertices[triangles[i]] + vertices[triangles[i + 1]] + vertices[triangles[i + 2]]) / 3f;
                        string part = Side(world.MultiplyPoint3x4(middle) - room);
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

            foreach (var group in groups)
                DepotFold.Add(hall.transform, $"{hall.name} {group.Key}", group.Key, group.Value, StorePiece, true);
            foreach (Mesh mesh in temporary)
                Object.DestroyImmediate(mesh);
            DepotFold.Prune(hall.transform);
        }

        // ----- everything that stands around -----

        static void PlaceProps(Transform level)
        {
            Transform root = Group(level, "Signal Dressing"), live = Group(level, "Signal Machines");
            bodies = Group(level, "Signal Bodies");
            foreach (Layout.Spot s in Layout.Props)
            {
                bool own = Live.Contains(s.Piece);
                GameObject placed = Place(s.Piece, s.Position, s.Yaw, own ? live : root);
                if (placed == null)
                    continue;
                placed.transform.localScale *= s.Scale;
                AddBody(placed, s.Piece, s.Scale);
                ClipScan.Note("prop", placed);
                if (!own)
                    continue;
                DepotFold.Movers(placed, StorePiece);
                DepotFold.Merge(placed, _ => "Piece", StorePiece);
                placed.AddComponent<CameraRig.FadeGroup>();
            }
            foreach (PropSpot s in SignalDressing.Generate())
            {
                GameObject placed = Place(s.Piece, s.Position, s.Yaw, root);
                if (placed == null)
                    continue;
                float scale = SignalDressing.Scale(s);
                placed.transform.localScale *= scale;
                AddBody(placed, s.Piece, scale);
            }
            // small things cast no shadow (phones)
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                if (r.bounds.size.y < 1.4f)
                    r.shadowCastingMode = ShadowCastingMode.Off;
            // the jetty is walked on
            foreach (Layout.Spot s in Layout.Props.Where(p => p.Piece == "Jetty"))
            {
                Vector3 size = SignalKit.Sizes[s.Piece] * s.Scale;
                Transform deck = Group(bodies, "COL_Deck");
                deck.SetPositionAndRotation(s.Position + Vector3.up * 0.1f, Quaternion.Euler(0f, s.Yaw, 0f));
                deck.gameObject.AddComponent<BoxCollider>().size = new Vector3(size.x * 0.9f, 0.2f, size.z);
            }
            MergeDressing(root, level);
        }

        sealed class Chunks : Dictionary<(int x, int z, int y, bool shadows), Dictionary<Material, List<CombineInstance>>>
        {
            // things of two levels never share a mesh: a storey is shown or hidden as a whole
            public Dictionary<Material, List<CombineInstance>> At(Vector3 at, float size, bool shadows)
            {
                var key = (Mathf.FloorToInt(at.x / size), Mathf.FloorToInt(at.z / size), Mathf.RoundToInt(at.y / Storeys.Height), shadows);
                if (!TryGetValue(key, out var byMaterial))
                    this[key] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                return byMaterial;
            }

            // one renderer each; the OcclusionFader leaves alone what is called Chunk
            public void Lay(Transform root, string name, System.Action<GameObject> each = null)
            {
                foreach (var pair in this.OrderBy(p => p.Key.x).ThenBy(p => p.Key.z).ThenBy(p => p.Key.y).ThenBy(p => p.Key.shadows))
                {
                    Mesh merged = SuburbsPalette.Flatten($"{name} {pair.Key.x} {pair.Key.z} {pair.Key.y}" + (pair.Key.shadows ? "" : " flat"), pair.Value);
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

        // Low clutter becomes one mesh per chunk and shadow mode, tall pieces stay single and fade on their own, pines stand in
        // small groves that fade together.
        static void MergeDressing(Transform dressing, Transform level)
        {
            var low = new Chunks();
            var groves = new Chunks();
            foreach (Transform piece in dressing.Cast<Transform>().ToArray())
            {
                DepotFold.Movers(piece.gameObject, StorePiece);
                MeshRenderer[] renderers = piece.GetComponentsInChildren<MeshRenderer>(true).Where(r => DepotFold.Plain(r, piece)).ToArray();
                if (renderers.Length == 0)
                    continue;
                if (piece.name.StartsWith("Pine"))
                    Fold(piece, groves.At(piece.position, GroveSize, true));
                // nobody hides behind the bridge and its gates, and a pier that fades leaves its planks in the air
                else if (!piece.name.StartsWith("Bridge") && renderers.Max(r => r.bounds.max.y) - piece.position.y > TallPiece)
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
                if (piece.childCount == 0)
                    Object.DestroyImmediate(piece.gameObject);
            }
            low.Lay(Group(level, "Signal Chunks"), "Chunk");
            groves.Lay(Group(level, "Signal Groves"), "Grove", grove => grove.AddComponent<CameraRig.FadeGroup>());
        }

        // ----- start, NavMesh, report -----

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

        // Is there a whole way from the start to every place, along every road, into every room and over the bridge?
        static string Unreachable()
        {
            if (!NavMesh.SamplePosition(Layout.PlayerStart, out NavMeshHit start, 2f, NavMesh.AllAreas))
                return "the start is not on the NavMesh\n";
            var goals = new List<(string name, Vector3 at, float within)>();
            foreach (SignalPlan.Place p in SignalPlan.Places)
                goals.Add(("place " + p.Zone, p.Ground, 8f));
            foreach (SuburbsLayout.Road r in Layout.Roads)
                for (float d = 0f; d <= r.Length; d += 8f)
                {
                    r.Sample(d, out Vector2 at, out _);
                    if (Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.y)) < SignalPlan.Half - 1f)
                        goals.Add(($"way {r.Id} at {at}", Layout.On(at.x, at.y), 1.5f));
                }
            foreach (Layout.Building b in Layout.Buildings.Where(b => b.Enterable))
                for (int i = 0; i < b.Storeys; i++)
                    goals.Add(($"storey {i} of {b.Id}", RoomCenter(b) + Vector3.up * (i * Storeys.Height), 3f));
            foreach (Layout.LockRoom r in Layout.LockRooms)
                goals.Add(($"{r.Id} in {r.House}", r.At(r.Area.center), 2f));
            Vector2 bridge = (Layout.BridgeFrom + Layout.BridgeTo) * 0.5f;
            goals.Add(("the bridge", new Vector3(bridge.x, SignalGround.BridgeHeight, bridge.y), 0.8f));

            var text = new StringBuilder();
            var path = new NavMeshPath();
            foreach (var (name, at, within) in goals)
                if (!NavMesh.SamplePosition(at, out NavMeshHit near, within, NavMesh.AllAreas) || Mathf.Abs(near.position.y - at.y) > 1f)
                    text.AppendLine(name + ": not on the NavMesh");
                else if (!Reaches(start.position, near.position, path))
                    text.AppendLine(name + ": no whole path from the start");
            return text.ToString();
        }

        // Unity gives up on very long searches, so a long way is tried again from the end of the first piece.
        static bool Reaches(Vector3 from, Vector3 to, NavMeshPath path)
        {
            for (int i = 0; i < 12; i++)
            {
                if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) || path.corners.Length == 0)
                    return false;
                if (path.status == NavMeshPathStatus.PathComplete)
                    return true;
                Vector3 end = path.corners[path.corners.Length - 1];
                if ((end - from).sqrMagnitude < 1f)
                    return false;
                from = end;
            }
            return false;
        }

        static void Report(GameObject level)
        {
            string nav = Unreachable();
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
            text.AppendLine(nav.Length == 0 && notes.Count == 0 ? "OK, everything reachable" : "PROBLEMS\n" + nav);
            text.AppendLine($"{renderers.Length} renderers, {triangles / 1000} k triangles");
            foreach (string note in notes)
                text.AppendLine(note);
            LastReport = text.ToString();
            if (nav.Length == 0 && notes.Count == 0)
                Debug.Log("Signal Mountain built. " + LastReport);
            else
                Debug.LogWarning("Signal Mountain built. " + LastReport);
        }

        static Material Mat(string name, Color color, float smoothness = 0.05f)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
