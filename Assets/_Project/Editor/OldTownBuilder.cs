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
using Layout = Dustline.Raid.OldTownLayout;

namespace Dustline.EditorTools
{
    // Builds Old Tungelheim (Raid_OldTown.unity) from OldTownLayout: a fresh copy of Raid.unity every time, emptied of
    // Valeria, then the ground with its streets, the houses with their storeys, the bridges, the landmarks, the edge of the
    // town, the tunnel, dressing, containers, exits, the NavMesh and all squads. Jump marks, cables, awnings, tunnel stairs,
    // hour doors, shutters, trams and the parade float are not in the scene: the mechanics put them up. A model that is
    // missing stands in as a grey box of the size it should have and is named in LastReport. Safe to run again.
    // Ground, city wall and vaults: OldTownBuilder.Ground.cs. Houses and bridges: OldTownBuilder.Houses.cs.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class OldTownBuilder
    {
        const string SourceScene = "Assets/_Project/Scenes/Raid.unity";
        const string TutorialScene = "Assets/_Project/Scenes/Raid_Tutorial.unity";
        const string TargetScene = "Assets/_Project/Scenes/" + OldTownPlan.SceneName + ".unity";
        const string NavMeshAsset = "Assets/_Project/Scenes/" + OldTownPlan.SceneName + "_NavMesh.asset";
        // three files, so none gets too big for GitHub
        const string HouseMeshes = OldTownKit.Folder + "/Generated/OldTownHouses.asset";
        const string PieceMeshes = OldTownKit.Folder + "/Generated/OldTownPieces.asset";
        const string GroundMeshes = OldTownKit.Folder + "/Generated/OldTownGround.asset";
        const string MaterialFolder = "Assets/_Project/Art/Materials/OldTown";
        const string PaletteTexture = MaterialFolder + "/OldTownPalette.png";
        const string PaletteMaterial = MaterialFolder + "/OldTownPalette.mat";
        const string ContainerFolder = "Assets/_Project/Prefabs/Containers";
        const string EnemyFolder = "Assets/_Project/Prefabs/Enemies";
        public const string LevelRoot = "Old Town Level";
        const string StandInEnemy = "Enemy_Raider";
        const float EnemyHeight = 1.1f, CameraBack = 10f;

        static readonly string[] OldContent =
        {
            "Tutorial", "Raid Forest", "Raid Props", "Raid Environment", "Ground (Placeholder)", "Raid Bounds", "Containers", "Loot", "Valeria Level", LevelRoot
        };

        static readonly SortedSet<string> notes = new SortedSet<string>();
        static SuburbsMeshStore houses, pieces, ground;

        // What the last build found. Starts with "OK" or "PROBLEMS".
        public static string LastReport { get; private set; } = "not built yet";

        [MenuItem("Dustline/Build Old Tungelheim")]
        public static void Build()
        {
            notes.Clear();
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    LastReport = $"PROBLEMS\nSave or discard the changes in {SceneManager.GetSceneAt(i).name} first, then build Old Tungelheim again.";
                    Debug.LogError(LastReport);
                    return;
                }

            foreach (string problem in OldTownCheck.Problems())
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
            houses = SuburbsAssetStore.Create(HouseMeshes);
            pieces = SuburbsAssetStore.Create(PieceMeshes);
            ground = SuburbsAssetStore.Create(GroundMeshes);
            SuburbsPalette.Begin(PaletteTexture, PaletteMaterial);
            ClipScan.Begin("OldTown");
            try
            {
                Step("ground", () => BuildGround(level.transform));
                Step("ground textures", () => GroundLook.Apply(level.transform, StoreGround));
                Step("boundary", () => BuildBoundary(level.transform));
                Step("city wall", () => BuildCityWall(level.transform));
                Step("vaults", () => BuildVaults(level.transform));
                Step("houses", () => PlaceHouses(level.transform));
                Step("bridges", () => PlaceBridges(level.transform));
                Step("landmarks", () => PlaceLandmarks(level.transform));
                Step("arena", () => PlaceArena(level.transform));
                Step("facades", () => PlaceFacades(level.transform));
                Step("tunnel", () => PlaceTunnel(level.transform));
                Step("edge", () => MapBorderBuilder.Build(level.transform, Core.SceneNames.RaidOldTown));
                Step("dressing", () => PlaceDressing(level.transform));
                Step("containers", () => PlaceContainers(scene));
            }
            finally
            {
                // also after an error: the palette must be written, or everything built so far has the wrong colors
                SuburbsPalette.End();
                ClipScan.End();
            }

            // windows and lanterns come switched on, LightsOn decides which are lit
            foreach (MeshRenderer r in level.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name.StartsWith("Light_Window") || r.name.StartsWith("Light_") && OldTownModels.Under(r.transform, "Town_Lantern"))
                    r.enabled = false;
            level.AddComponent<OldTownAmbience>();
            // three storeys: sight, shots and blasts stay on theirs
            new GameObject("Floor Tracker").AddComponent<FloorTracker>().transform.SetParent(level.transform, false);
            KeepFree(level.transform);
            level.AddComponent<RaidVariants>().Setup(Layout.Variants);
            PlaceStart(scene);
            PlaceExits(scene);
            BakeNavMesh(level);
            // on the baked NavMesh, so nobody starts inside a stall
            PlaceEnemies(scene, look);
            if (keep != null)
                Object.DestroyImmediate(keep);
            AddToBuildSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Report(level);
            ClipScan.Scene("OldTown");
            MinimapBaker.BakeOne(Core.SceneNames.RaidOldTown);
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
            string nav = OldTownNavCheck.Run();
            foreach (string file in new[] { HouseMeshes, PieceMeshes, GroundMeshes })
                if (new FileInfo(file).Length > 60L * 1024 * 1024)
                    notes.Add($"over 60 MB: {file}");
            long triangles = 0;
            MeshRenderer[] renderers = level.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToArray();
            foreach (MeshRenderer r in renderers)
                if (r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null)
                    for (int sub = 0; sub < f.sharedMesh.subMeshCount; sub++)
                        triangles += f.sharedMesh.GetIndexCount(sub) / 3;
            bool failed = notes.Any(n => n.StartsWith("FAILED"));
            var text = new StringBuilder();
            text.AppendLine(nav.Length == 0 && !failed ? "OK, everything reachable" : "PROBLEMS\n" + nav);
            text.AppendLine($"{renderers.Length} renderers, {triangles / 1000} k triangles");
            foreach (string note in notes)
                text.AppendLine(note);
            LastReport = text.ToString();
            if (nav.Length == 0 && notes.Count == 0)
                Debug.Log("Old Tungelheim built. " + LastReport);
            else
                Debug.LogWarning("Old Tungelheim built. " + LastReport);
        }

        static void StoreGround(Mesh mesh) => SuburbsAssetStore.Add(ground, mesh);
        static void StorePiece(Mesh mesh) => SuburbsAssetStore.Add(pieces, mesh);
        static void StoreHouse(Mesh mesh) => SuburbsAssetStore.Add(houses, mesh);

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

        static Material Grey() => Mat("OldTown_StandIn", new Color(0.55f, 0.55f, 0.56f));

        // ----- pieces -----

        // walked on, not into. OldTownMeasures leaves the same ones out (tools/oldtown_measures.py).
        static readonly string[] Walked = { "COL_Ramp", "COL_Deck", "COL_Floor", "COL_Platform", "COL_Stair", "COL_Step", "COL_Slab", "COL_Roof" };
        // the closed space below a stair is not walked on although it begins like one
        static readonly string[] Solid = { "COL_Stair_Below", "COL_Stair_Front" };

        // COL_ boxes become colliders nobody walks on, except the Walked ones. Null without its model.
        static GameObject PlaceOwn(string piece, Vector3 position, float yaw, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(OldTownKit.PathOf(piece));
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
            NameLights(instance);
            return instance;
        }

        // The export names the mesh of the group "Light_Lamp" "Glow_Light_Lamp_Mesh"; the game looks for renderers that are
        // called like the group.
        public static void NameLights(GameObject piece)
        {
            foreach (MeshRenderer r in piece.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name.StartsWith("Glow_Light_"))
                    r.name = r.transform.parent != null && r.transform.parent.name.StartsWith("Light_") ? r.transform.parent.name : r.name.Substring(5);
        }

        // A piece of the kit, or a grey box of its size.
        static GameObject Place(string piece, Vector3 position, float yaw, Transform parent)
        {
            GameObject placed = PlaceOwn(piece, position, yaw, parent);
            if (placed != null)
                return placed;

            notes.Add("no model for " + piece);
            SuburbsKit.Piece info = OldTownKit.Info(piece);
            GameObject box = SuburbsGeometry.Slab(parent, piece, position.x, position.z, info.Size.x, info.Size.z, info.Size.y, Grey());
            box.transform.SetPositionAndRotation(position + Vector3.up * (info.Size.y * 0.5f), Quaternion.Euler(0f, yaw, 0f));
            // what one walks through or below
            if (!info.Solid || OldTownKit.Footprint(piece).Length != 1)
                Object.DestroyImmediate(box.GetComponent<Collider>());
            return box;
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

        // ----- landmarks -----

        static void PlaceLandmarks(Transform level)
        {
            Transform root = Group(level, "Landmarks");
            foreach (Layout.Landmark m in Layout.Landmarks)
            {
                GameObject placed = Place(m.Model, m.Center, m.Yaw, root);
                ClipScan.Note("building", placed);
                Settle(placed, m.Id == "tower" || m.Id == "theatre");
                // what is wide has its high walls towards the camera in Deco_Roof: only those fade
                bool wide = Mathf.Max(m.Size.x, m.Size.y) > 14.5f;
                DepotFold.Merge(placed, r => DepotFold.Under(r.transform, placed.transform, DepotFold.Roof) ? DepotFold.Roof : wide ? "Chunk " + m.Id : "Piece", StorePiece);
                // the tower fades as a whole
                if (!wide)
                {
                    placed.AddComponent<CameraRig.FadeGroup>();
                    continue;
                }
                Transform[] roofs = placed.transform.Cast<Transform>().Where(t => t.name.StartsWith(DepotFold.Roof) && t.GetComponent<Renderer>() != null).ToArray();
                foreach (Transform roof in roofs)
                    roof.gameObject.AddComponent<CameraRig.FadeGroup>();
                // a roof one can stand under goes away altogether, a ghost of that size lies over the whole picture like a veil
                if (m.Id == "theatre" && roofs.Length > 0)
                {
                    float Bulk(Renderer r) => r.bounds.size.x * r.bounds.size.z;
                    Renderer[] over = roofs.Select(t => t.GetComponent<Renderer>()).OrderByDescending(Bulk).ToArray();
                    Renderer room = placed.GetComponentsInChildren<Renderer>().Except(over).OrderByDescending(Bulk).First();
                    placed.AddComponent<BuildingCutaway>().Setup(m.Center, 0f, new Vector2(OldTownPlan.Theatre.width, OldTownPlan.Theatre.height),
                        over[0], null, null, null, null, room, over.Skip(1).ToArray());
                }
            }
        }

        // The Bullnuss breaks the columns and rings the bell, so nothing of them is static.
        static void PlaceArena(Transform level)
        {
            Transform root = Group(level, "Arena");
            foreach (Vector3 at in OldTownPlan.Columns)
            {
                GameObject column = Place("Town_HallColumn", at, 0f, root);
                ClipScan.Note("prop", column);
                Settle(column, false);
                DepotFold.Merge(column, r =>
                {
                    for (int state = 0; state < 3; state++)
                        if (DepotFold.Under(r.transform, column.transform, "State_" + state))
                            return "State_" + state;
                    return "Base";
                }, StorePiece, false);
                // the NavMesh runs through below them: a column carves itself out while it stands (HallColumn)
                Loose(column, true);
                column.AddComponent<Enemies.HallColumn>();
                column.AddComponent<CameraRig.FadeGroup>();
            }

            GameObject bell = Place("Town_FallenBell", OldTownPlan.FallenBell, 0f, root);
            ClipScan.Note("prop", bell);
            Settle(bell, true);
            DepotFold.Merge(bell, _ => "Piece", StorePiece, false);
            Loose(bell, false);
            bell.AddComponent<Enemies.HallBell>();
            bell.AddComponent<CameraRig.FadeGroup>();
        }

        static void Loose(GameObject piece, bool leaveOut)
        {
            foreach (Transform t in piece.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                if (leaveOut && t.TryGetComponent(out Collider _))
                    LeaveOut(t.gameObject);
            }
        }

        // The rows that close the town, stretched to their width, and the roofs behind them. The camera is never on their side.
        static void PlaceFacades(Transform level)
        {
            Transform root = Group(level, "Facades");
            var chunks = new Chunks();
            foreach (Layout.FacadeRow row in Layout.FacadeRows.Concat(Layout.Skyline))
            {
                // the scale runs along the row, whatever way the model was imported
                Transform holder = Group(root, row.Model);
                GameObject piece = Place(row.Model, Vector3.zero, 0f, holder);
                foreach (Collider c in piece.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                holder.localScale = new Vector3(row.Width / Layout.RowModel, 1f, 1f);
                holder.SetPositionAndRotation(row.Center, Quaternion.Euler(0f, row.Yaw, 0f));
                ClipScan.Note("wall", piece);
                Glows(holder, root);
                Settle(piece, false);
                Fold(holder, chunks.At(row.Center, 32f, true));
                Object.DestroyImmediate(holder.gameObject);
            }
            chunks.Lay(root, "Chunk Facades");
            foreach (Layout.FacadeRow row in Layout.FacadeRows)
                Block(root, "Block facade", new Vector3(row.Area.center.x, 5f, row.Area.center.y), new Vector3(row.Area.width, 10f, row.Area.height));
        }

        // Lit windows and lamps keep the material that glows; they stay behind as objects of their own.
        static void Glows(Transform piece, Transform to)
        {
            foreach (MeshRenderer r in piece.GetComponentsInChildren<MeshRenderer>(true))
                if (r.enabled && DepotFold.Glows(r.transform, piece))
                    r.transform.SetParent(to, true);
        }

        // ----- dressing -----

        const float DressingChunk = 24f, TallPiece = 2.6f;

        // Belongs to a house: what stands in it or on it, and what hangs on its walls.
        static bool OnWall(string piece) => piece.StartsWith("Town_Ivy") || piece.StartsWith("Town_Balcony") || piece.StartsWith("Town_Dormer");

        static OldTownPlan.House? HouseOf(Layout.Prop p)
        {
            if (OldTownPlan.InTunnel(p.Position))
                return null;
            OldTownPlan.House? inside = OldTownPlan.HouseAt(p.X, p.Z);
            if (inside != null || !OnWall(p.Piece))
                return inside;
            foreach (OldTownPlan.House h in OldTownPlan.Houses)
                if (StoreyMath.Contains(h.Area, 1.5f, p.Position))
                    return h;
            return null;
        }

        static void PlaceDressing(Transform level)
        {
            Transform root = Group(level, "Town Dressing");
            foreach (Layout.Prop p in Layout.Barricades.Concat(Layout.TunnelColumns).Concat(Layout.Props))
                if (p.Variant == null && HouseOf(p) == null)
                    Place(p.Piece, p.Position, p.Yaw, root);
            // both tracks through the whole tram street and on outside
            for (float x = -108f; x <= 108f; x += 8f)
                foreach (float z in new[] { Layout.TramNorthZ, Layout.TramSouthZ })
                    Place("Town_Track_8", Layout.At(x, z), 0f, root);
            // small things cast no shadow (phones)
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                if (r.bounds.size.y < 1.4f)
                    r.shadowCastingMode = ShadowCastingMode.Off;
            DressingGuard.Clear(root);
            ClipScan.NoteChildren("prop", root);
            MergeDressing(root, level);

            // The props of each variant under one RaidVariantMark; RaidVariants removes the whole object in raids without it.
            // The NavMesh is baked with every variant in place.
            Transform variants = Group(level, "Town Variants");
            foreach (var group in Layout.Props.Where(p => p.Variant != null && HouseOf(p) == null).GroupBy(p => p.Variant))
            {
                var holder = new GameObject("Variant " + group.Key);
                holder.transform.SetParent(variants, false);
                holder.AddComponent<RaidVariantMark>().Variant = group.Key;
                foreach (Layout.Prop p in group)
                    Settle(Place(p.Piece, p.Position, p.Yaw, holder.transform), false);
                DressingGuard.Clear(holder.transform);
                ClipScan.NoteChildren("prop", holder.transform, group.Key);
                DepotFold.Merge(holder, _ => "Chunk Variant " + group.Key, StorePiece);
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
                foreach (var pair in this.Where(p => p.Value.Count > 0).OrderBy(p => p.Key.x).ThenBy(p => p.Key.z).ThenBy(p => p.Key.shadows))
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

        // Low clutter becomes one mesh per chunk and shadow mode, tall pieces stay single and fade on their own. A lantern is
        // too thin to hide anybody.
        static void MergeDressing(Transform dressing, Transform level)
        {
            var low = new Chunks();
            foreach (Transform piece in dressing.Cast<Transform>().ToArray())
            {
                Settle(piece.gameObject, false);
                MeshRenderer[] renderers = piece.GetComponentsInChildren<MeshRenderer>(true).Where(r => DepotFold.Plain(r, piece)).ToArray();
                if (piece.GetComponentsInChildren<MeshRenderer>(true).Any(r => DepotFold.Glows(r.transform, piece)))
                    piece.gameObject.AddComponent<CameraRig.FadeGroup>();
                if (renderers.Length == 0)
                    continue;
                // the crown of a linden hides whoever stands behind it and fades alone, its trunk does not
                if (piece.name == "Town_Linden" && renderers.Any(r => DepotFold.Under(r.transform, piece, "Crown")))
                {
                    MeshRenderer[] trunk = renderers.Where(r => !DepotFold.Under(r.transform, piece, "Crown")).ToArray();
                    foreach (MeshRenderer r in trunk)
                    {
                        DepotFold.Collect(low.At(piece.position, DressingChunk, true), r, r.GetComponent<MeshFilter>().sharedMesh, r.localToWorldMatrix);
                        DepotFold.Drop(r);
                    }
                    DepotFold.Merge(piece.gameObject, _ => "Crown", StorePiece);
                    piece.gameObject.AddComponent<CameraRig.FadeGroup>();
                    continue;
                }
                if (piece.name != "Town_Lantern" && renderers.Max(r => r.bounds.max.y) - piece.position.y > TallPiece)
                {
                    DepotFold.Merge(piece.gameObject, r => DepotFold.Under(r.transform, piece, DepotFold.Roof) ? DepotFold.Roof : "Piece", StorePiece);
                    if (!piece.TryGetComponent(out CameraRig.FadeGroup _))
                        piece.gameObject.AddComponent<CameraRig.FadeGroup>();
                    continue;
                }
                foreach (bool shadows in new[] { true, false })
                    if (renderers.Any(r => r != null && (r.shadowCastingMode != ShadowCastingMode.Off) == shadows))
                        Fold(piece, low.At(piece.position, DressingChunk, shadows), shadows);
                DepotFold.Prune(piece);
            }
            low.Lay(Group(level, "Town Chunks"), "Chunk");
        }

        // on the floor of a house, or on its storey
        static Vector3 OnFloor(Vector3 p) => new Vector3(p.x, Layout.StandHeight(p), p.z);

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
