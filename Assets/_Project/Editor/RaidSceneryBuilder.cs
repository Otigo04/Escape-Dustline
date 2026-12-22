using System.Collections.Generic;
using Dustline.Raid;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.EditorTools
{
    // Puts the set pieces of tools/blender/make_raid_props.py into the Raid scene. The COL_ boxes in the model become
    // box colliders (they block walking and stop bullets) and lose their mesh. Safe to run again.
    public static class RaidSceneryBuilder
    {
        const string ModelPath = "Assets/_Project/Art/Models/Environment/Raid_Props.fbx";
        const string FlarePath = "Assets/_Project/Art/Models/Environment/ExtractFlare.fbx";
        const string RootName = "Raid Props";

        [MenuItem("Dustline/Build Raid Scenery")]
        public static void Build()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name != "Raid")
            {
                Debug.LogError("Open the Raid scene first.");
                return;
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null)
            {
                Debug.LogError("Missing " + ModelPath + " (run tools/blender/make_raid_props.py).");
                return;
            }

            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == RootName)
                    Object.DestroyImmediate(go);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
            instance.name = RootName;

            int colliders = 0;
            foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("COL_"))
                {
                    // added while the mesh is still there, so the box takes its size
                    t.gameObject.AddComponent<BoxCollider>();
                    var renderer = t.GetComponent<MeshRenderer>();
                    if (renderer != null)
                        renderer.enabled = false;
                    colliders++;
                }
                else
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
                }
            }

            MarkExits(scene);
            FenceTheMap(scene);
            PlantForest(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Raid scenery built, {colliders} colliders.");
        }

        const string ForestName = "Raid Forest";
        const string ForestMeshPath = "Assets/_Project/Art/Models/Environment/ForestChunks.asset";
        const string ForestFloorPath = "Assets/_Project/Art/Materials/ForestFloor.mat";
        const float ForestStart = 20.4f, ForestEnd = 40f, TreeSpacing = 1.55f, ChunkSize = 13f;

        [MenuItem("Dustline/Plant Forest Around Raid Map")]
        static void PlantForestOnly()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name != "Raid")
            {
                Debug.LogError("Open the Raid scene first.");
                return;
            }

            PlantForest(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // A dense wood all around the walls: only crowns to see, so the map ends in forest instead of bare ground.
        // The crowns are the pines of the scenery, merged into one mesh per patch of ground.
        static void PlantForest(Scene scene)
        {
            var crowns = new List<MeshFilter>();
            var keepFree = new List<Bounds>();
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == ForestName)
                    Object.DestroyImmediate(go);
                else if (go.name == "Raid Environment")
                {
                    foreach (MeshFilter filter in go.GetComponentsInChildren<MeshFilter>(true))
                        if (filter.name.StartsWith("Raid_Pine") && filter.name.EndsWith("_Crown") && crowns.Count < 6)
                            crowns.Add(filter);
                    // the containers standing outside keep their roofs clear
                    foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                        if (r.name.StartsWith("Raid_Container"))
                            keepFree.Add(r.bounds);
                }
                else if (go.name == RootName)
                {
                    foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                        if (r.enabled && r.bounds.size.y > 0.6f && r.bounds.size.x < 12f && r.bounds.size.z < 12f)
                            keepFree.Add(r.bounds);
                }
            }

            if (crowns.Count == 0)
            {
                Debug.LogError("Forest: no pine crowns in the raid scenery.");
                return;
            }

            Material needles = crowns[0].GetComponent<MeshRenderer>().sharedMaterial;
            var chunks = new Dictionary<Vector2Int, List<CombineInstance>>();
            var random = new System.Random(41);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);

            int trees = 0;
            int steps = Mathf.CeilToInt(2f * ForestEnd / TreeSpacing);
            for (int i = 0; i <= steps; i++)
            {
                for (int j = 0; j <= steps; j++)
                {
                    float x = -ForestEnd + i * TreeSpacing + Next(-0.55f, 0.55f);
                    float z = -ForestEnd + j * TreeSpacing + Next(-0.55f, 0.55f);
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < ForestStart)
                        continue;
                    if (keepFree.Exists(b => x > b.min.x - 0.8f && x < b.max.x + 0.8f && z > b.min.z - 0.8f && z < b.max.z + 0.8f))
                        continue;

                    // The camera looks from -x/-z: young trees next to the wall there, so they never cover the player.
                    float nearSide = Mathf.Max(-x, -z) - ForestStart;
                    float height = Next(3.2f, 5.2f);
                    if (nearSide > 0f && Mathf.Max(x, z) < ForestStart)
                        height = Mathf.Min(height, 1.5f + nearSide * 0.9f);

                    MeshFilter crown = crowns[random.Next(crowns.Count)];
                    float scale = height / 2.5f;
                    // sunk a little, so no trunk and no ground shows under the crown
                    Matrix4x4 place = Matrix4x4.TRS(new Vector3(x, -0.75f * scale, z), Quaternion.Euler(0f, Next(0f, 360f), 0f), Vector3.one * scale);
                    Matrix4x4 model = Matrix4x4.TRS(Vector3.zero, crown.transform.rotation, crown.transform.lossyScale);

                    var key = new Vector2Int(Mathf.FloorToInt(x / ChunkSize), Mathf.FloorToInt(z / ChunkSize));
                    if (!chunks.TryGetValue(key, out List<CombineInstance> list))
                        chunks[key] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = crown.sharedMesh, transform = place * model });
                    trees++;
                }
            }

            var root = new GameObject(ForestName);
            SceneManager.MoveGameObjectToScene(root, scene);

            AssetDatabase.DeleteAsset(ForestMeshPath);
            Mesh first = null;
            foreach (var pair in chunks)
            {
                var mesh = new Mesh { name = $"Forest {pair.Key.x} {pair.Key.y}", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(pair.Value.ToArray(), true, true);
                MeshShrinker.Pack(mesh);
                if (first == null)
                {
                    first = mesh;
                    AssetDatabase.CreateAsset(mesh, ForestMeshPath);
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(mesh, first);
                }

                var go = new GameObject(mesh.name);
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = needles;
                // hundreds of trees: they take light but cast no shadows (phones)
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            }

            // dark ground under the trees and out to the horizon
            var floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            floor.name = "Forest Floor";
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.transform.SetParent(root.transform, false);
            floor.transform.SetPositionAndRotation(new Vector3(0f, -0.35f, 0f), Quaternion.Euler(90f, 0f, 0f));
            floor.transform.localScale = new Vector3(120f, 120f, 1f);
            var ground = AssetDatabase.LoadAssetAtPath<Material>(ForestFloorPath);
            if (ground == null)
            {
                ground = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                ground.SetColor("_BaseColor", new Color(0.09f, 0.16f, 0.11f));
                ground.SetFloat("_Smoothness", 0f);
                AssetDatabase.CreateAsset(ground, ForestFloorPath);
            }

            var floorRenderer = floor.GetComponent<MeshRenderer>();
            floorRenderer.sharedMaterial = ground;
            floorRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            AssetDatabase.SaveAssets();
            Debug.Log($"Forest planted: {trees} crowns in {chunks.Count} patches.");
        }

        const string BoundsName = "Raid Bounds";
        const float HalfSize = 19.5f;   // the ground plane ends at 20 m, the painted terrain goes on to 27 m

        // Invisible walls around the playable square and a thick floor, so nobody walks or gets pushed off the map.
        static void FenceTheMap(Scene scene)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == BoundsName)
                    Object.DestroyImmediate(go);

            var root = new GameObject(BoundsName);
            SceneManager.MoveGameObjectToScene(root, scene);
            AddBox(root, "Floor", new Vector3(0f, -1.02f, 0f), new Vector3(44f, 2f, 44f));
            float middle = HalfSize + 0.5f;
            AddBox(root, "Wall North", new Vector3(0f, 2f, middle), new Vector3(42f, 4f, 1f));
            AddBox(root, "Wall South", new Vector3(0f, 2f, -middle), new Vector3(42f, 4f, 1f));
            AddBox(root, "Wall East", new Vector3(middle, 2f, 0f), new Vector3(1f, 4f, 42f));
            AddBox(root, "Wall West", new Vector3(-middle, 2f, 0f), new Vector3(1f, 4f, 42f));
        }

        static void AddBox(GameObject root, string name, Vector3 position, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = position;
            go.AddComponent<BoxCollider>().size = size;
        }

        // Every way out gets the green smoke flare instead of the flat disc.
        public static void MarkExits(Scene scene)
        {
            var flare = AssetDatabase.LoadAssetAtPath<GameObject>(FlarePath);
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                foreach (ExtractionZone zone in go.GetComponentsInChildren<ExtractionZone>(true))
                {
                    var marker = zone.GetComponent<ExtractionFlare>();
                    if (marker == null)
                        marker = zone.gameObject.AddComponent<ExtractionFlare>();
                    var so = new SerializedObject(marker);
                    so.FindProperty("flareModel").objectReferenceValue = flare;
                    so.ApplyModifiedPropertiesWithoutUndo();

                    Transform disc = zone.transform.Find("Visual");
                    if (disc != null)
                        disc.gameObject.SetActive(false);
                }
            }
        }
    }
}
