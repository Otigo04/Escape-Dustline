using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.CameraRig;
using Dustline.Raid;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Dustline.EditorTools
{
    // The prefabs of the raider camps: one per size from CampKits, its crate and the alarm, the single pieces of the strongholds
    // (FortPlanner.Models), and the list of them in
    // Resources/Camps/RaiderCampContent.asset. A camp is two meshes with one material (the watchpost apart, so it alone fades in
    // front of the player), boxes that stop bullets and carve the NavMesh, and keeps the scattered barrels away. The maps and
    // their scenes are not touched: RaiderCamps puts the camps there when a raid starts. Models: the props of the Suburbs and
    // tools/blender/make_raider_camps.py. Safe to run again.
    // Command line: -executeMethod Dustline.EditorTools.RaiderCampBuilder.Build
    public static class RaiderCampBuilder
    {
        const string PrefabFolder = "Assets/_Project/Prefabs/Camps";
        const string Art = "Assets/_Project/Art/Camps";
        const string ContentPath = "Assets/_Project/Resources/Camps/RaiderCampContent.asset";
        const string ContainerFolder = "Assets/_Project/Prefabs/Containers";

        [MenuItem("Dustline/Build Raider Camps")]
        public static void Build()
        {
            foreach (string folder in new[] { PrefabFolder, Art, Path.GetDirectoryName(ContentPath) })
                Directory.CreateDirectory(folder);
            SuburbsPalette.Begin($"{Art}/RaiderCamps.png", $"{Art}/RaiderCamps.mat");
            var store = SuburbsAssetStore.Create($"{Art}/RaiderCamps_Meshes.asset");
            Scene stage = EditorSceneManager.NewPreviewScene();
            try
            {
                var camps = new List<GameObject>();
                var crates = new List<GameObject>();
                foreach (CampKits.Kit kit in CampKits.All)
                {
                    camps.Add(Camp(kit, stage, m => SuburbsAssetStore.Add(store, m)));
                    crates.Add(Crate(kit, stage, m => SuburbsAssetStore.Add(store, m)));
                }
                GameObject siren = Siren(stage, m => SuburbsAssetStore.Add(store, m));
                GameObject[] pieces = FortPlanner.Models.Select(m => FortPiece(m, stage, mesh => SuburbsAssetStore.Add(store, mesh))).ToArray();
                SuburbsPalette.End();

                var content = AssetDatabase.LoadAssetAtPath<RaiderCampContent>(ContentPath);
                if (content == null)
                    AssetDatabase.CreateAsset(content = ScriptableObject.CreateInstance<RaiderCampContent>(), ContentPath);
                content.camps = camps.ToArray();
                content.crates = crates.ToArray();
                content.siren = siren;
                content.pieces = pieces;
                EditorUtility.SetDirty(content);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(stage);
            }
            Debug.Log("Raider camps built: " + string.Join(", ", CampKits.All.Select(k => k.Size)));
        }

        static GameObject Camp(CampKits.Kit kit, Scene stage, Action<Mesh> store)
        {
            GameObject root = Root("RaiderCamp_" + kit.Size, stage);
            var low = new GameObject("Things");
            low.transform.SetParent(root.transform, false);
            low.AddComponent<StaysSolid>();
            foreach (CampKits.Piece piece in kit.Pieces)
            {
                Transform parent = low.transform;
                if (piece.Model == CampKits.Watchpost)
                {
                    parent = new GameObject("Watchpost").transform;
                    parent.SetParent(root.transform, false);
                    parent.gameObject.AddComponent<FadeGroup>();
                }
                Place(piece.Model, new Vector3(piece.At.x, 0f, piece.At.y), piece.Yaw, parent);
            }
            foreach (Transform part in root.transform.Cast<Transform>().ToArray())
                Fold(part, store);

            // the crate brings its own collider, here is only the hole in the NavMesh
            Rect crate = CampKits.Area(kit.Crate);
            Hole(new GameObject("Crate Hole"), root.transform, new Bounds(new Vector3(crate.center.x, 0.5f, crate.center.y), new Vector3(crate.width, 1f, crate.height)));

            var blocker = new SerializedObject(root.AddComponent<ScatterBlocker>());
            blocker.FindProperty("radius").floatValue = kit.Ground;
            blocker.ApplyModifiedPropertiesWithoutUndo();
            return Save(root);
        }

        static GameObject Siren(Scene stage, Action<Mesh> store)
        {
            GameObject root = Root("RaiderCamp_Siren", stage);
            Place(CampKits.Siren, Vector3.zero, 0f, root.transform);
            Fold(root.transform, store);
            // one box on the root itself: whoever hits it finds the Health there
            Transform block = root.transform.Find("Block");
            var from = block.GetComponent<BoxCollider>();
            var box = root.AddComponent<BoxCollider>();
            box.center = from.center;
            box.size = from.size;
            Hole(root, null, new Bounds(box.center, box.size));
            Object.DestroyImmediate(block.gameObject);
            return Save(root);
        }

        // One thing of a stronghold for itself: RaiderCamps sets them up around a house when the raid starts and draws them as
        // one, so the mesh stays readable and all of them share the palette.
        static GameObject FortPiece(string model, Scene stage, Action<Mesh> store)
        {
            GameObject root = Root(RaiderCampContent.PiecePrefix + model, stage);
            Place(model, Vector3.zero, 0f, root.transform);
            Fold(root.transform, store);
            return Save(root);
        }

        static GameObject Crate(CampKits.Kit kit, Scene stage, Action<Mesh> store)
        {
            var crate = (GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>($"{ContainerFolder}/{kit.Container}.prefab"), stage);
            crate.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            ContainerMerge.Fold(crate, store);
            crate.name = "RaiderCamp_Crate_" + kit.Size;
            return Save(crate);
        }

        // ----- parts -----

        static GameObject Root(string name, Scene stage)
        {
            var root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, stage);
            return root;
        }

        static GameObject Save(GameObject root)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{root.name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void Place(string model, Vector3 at, float yaw, Transform parent)
        {
            if (SuburbsKit.IsLifeProp(model))
            {
                if (SuburbsKitPlacer.TryPlace(model, at, yaw, parent) == null)
                    throw new InvalidOperationException("Missing model: " + model);
                return;
            }
            var source = Asset<GameObject>($"{RaiderSpecialistsBuilder.CampModels}/{model}.fbx");
            GameObject instance = Object.Instantiate(source, parent);
            instance.name = model;
            instance.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f) * source.transform.rotation);
        }

        // Everything under root becomes one mesh with the palette material; the COL_ boxes of the models become colliders that
        // also carve the NavMesh.
        static void Fold(Transform root, Action<Mesh> store)
        {
            var byMaterial = new Dictionary<Material, List<CombineInstance>>();
            var boxes = new List<Bounds>();
            Matrix4x4 toRoot = root.worldToLocalMatrix;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null)
                    continue;
                Matrix4x4 place = toRoot * filter.transform.localToWorldMatrix;
                if (filter.name.StartsWith("COL_"))
                {
                    boxes.Add(Box(mesh.bounds, place));
                    continue;
                }
                Material[] own = filter.GetComponent<MeshRenderer>().sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    Material material = own[Mathf.Min(sub, own.Length - 1)];
                    if (!byMaterial.TryGetValue(material, out List<CombineInstance> list))
                        byMaterial[material] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = place });
                }
            }
            Mesh merged = SuburbsPalette.Flatten($"{root.root.name} {root.name}", byMaterial);
            store(merged);
            foreach (Transform child in root.Cast<Transform>().ToArray())
                Object.DestroyImmediate(child.gameObject);

            var look = new GameObject("Mesh");
            look.transform.SetParent(root, false);
            look.AddComponent<MeshFilter>().sharedMesh = merged;
            var renderer = look.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = SuburbsPalette.Material;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

            foreach (Bounds bounds in boxes)
            {
                var block = new GameObject("Block");
                var box = block.AddComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = bounds.size;
                Hole(block, root, bounds);
            }
        }

        static Bounds Box(Bounds of, Matrix4x4 place)
        {
            var box = new Bounds(place.MultiplyPoint3x4(of.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
                box.Encapsulate(place.MultiplyPoint3x4(of.center + Vector3.Scale(of.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, ((i & 4) >> 1) - 1))));
            return box;
        }

        static void Hole(GameObject go, Transform parent, Bounds bounds)
        {
            if (parent != null)
                go.transform.SetParent(parent, false);
            var hole = go.AddComponent<NavMeshObstacle>();
            hole.shape = NavMeshObstacleShape.Box;
            hole.center = bounds.center;
            hole.size = bounds.size;
            hole.carving = true;
            hole.carveOnlyStationary = true;
        }

        static T Asset<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
                throw new InvalidOperationException("Missing asset: " + path);
            return asset;
        }
    }
}
