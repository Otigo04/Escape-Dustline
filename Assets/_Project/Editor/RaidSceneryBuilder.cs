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

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Raid scenery built, {colliders} colliders.");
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
