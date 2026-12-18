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

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Raid scenery built, {colliders} colliders.");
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
        static void MarkExits(Scene scene)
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
