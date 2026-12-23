using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Puts searchlight, guns, gate, mines, belt, raft, tank, balloon, bags and boat (CheckpointContent.Needed) into
    // Resources/Checkpoint/CheckpointContent.asset. Every model becomes a prefab of the same name with one mesh for its body, one
    // per moving part and one material. Safe to run again, also while models are missing: the game then shows plain shapes.
    public static class CheckpointContentBuilder
    {
        const string Target = "Assets/_Project/Resources/" + CheckpointContent.ResourcePath + ".asset";
        const string PrefabFolder = "Assets/_Project/Prefabs/Checkpoint";
        // not a file of CheckpointBuilder: every build of the map deletes those first
        const string Meshes = CheckpointKit.Folder + "/Generated/CheckpointMovers.asset";
        const string Palette = "Assets/_Project/Art/Materials/Checkpoint/CheckpointPieces";

        [MenuItem("Dustline/Build Checkpoint Content")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Target));
            Directory.CreateDirectory(PrefabFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(Palette));
            AssetDatabase.Refresh();
            var content = AssetDatabase.LoadAssetAtPath<CheckpointContent>(Target);
            if (content == null)
            {
                content = ScriptableObject.CreateInstance<CheckpointContent>();
                AssetDatabase.CreateAsset(content, Target);
            }

            SuburbsMeshStore store = SuburbsAssetStore.Create(Meshes);
            var prefabs = new List<GameObject>();
            SuburbsPalette.Begin(Palette + ".png", Palette + ".mat");
            try
            {
                foreach (string model in CheckpointContent.Needed)
                {
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(CheckpointKit.PathOf(model));
                    if (source != null)
                        prefabs.Add(Fold(source, model, store));
                }
            }
            finally
            {
                // also after an error: without the palette everything built so far has the wrong colors
                SuburbsPalette.End();
            }

            content.prefabs = prefabs.ToArray();
            EditorUtility.SetDirty(content);
            AssetDatabase.SaveAssets();
            List<string> missing = content.Missing();
            if (missing.Count == 0)
                Debug.Log($"Checkpoint content built, {prefabs.Count} models.");
            else
                Debug.LogWarning("Checkpoint content built, still missing: " + string.Join(", ", missing));
        }

        // The root of an imported model is turned (the axes of Blender), and so are the axes of its moving parts. The game gives
        // both a rotation of its own and would lose that turn: the prefab gets a root and moving parts that are not turned.
        static GameObject Upright(GameObject model)
        {
            DepotFold.Unpack(model);
            var root = new GameObject(model.name);
            foreach (Transform child in model.transform.Cast<Transform>().ToArray())
                child.SetParent(root.transform, true);
            // a model of a single mesh carries it on its root
            if (model.GetComponent<MeshFilter>() != null)
                model.transform.SetParent(root.transform, true);
            else
                Object.DestroyImmediate(model);
            foreach (Transform part in root.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Anim_")).ToArray())
            {
                var straight = new GameObject(part.name).transform;
                straight.SetParent(part.parent, false);
                straight.position = part.position;
                part.name = "Turned";
                part.SetParent(straight, true);
            }
            return root;
        }

        static GameObject Fold(GameObject source, string model, SuburbsMeshStore store)
        {
            GameObject piece = Upright((GameObject)PrefabUtility.InstantiatePrefab(source));
            try
            {
                piece.name = model;
                OldTownBuilder.NameLights(piece);
                foreach (Transform t in piece.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("COL_") && t.GetComponent<Collider>() == null)
                        t.gameObject.AddComponent<BoxCollider>();
                void Store(Mesh mesh) => SuburbsAssetStore.Add(store, mesh);
                DepotFold.Movers(piece, Store);
                // the game shows one look of a bag at a time
                CheckpointBuilder.Merge(piece, _ => "Body", Store, false);
                foreach (MeshRenderer r in piece.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.name.StartsWith("COL_"))
                        r.enabled = false;
                return PrefabUtility.SaveAsPrefabAsset(piece, $"{PrefabFolder}/{model}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(piece);
            }
        }
    }
}
