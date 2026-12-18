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

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Raid scenery built, {colliders} colliders.");
        }
    }
}
