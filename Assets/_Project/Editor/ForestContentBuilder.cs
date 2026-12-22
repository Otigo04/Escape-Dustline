using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Puts floes, sled, traps, cabin and presents into Resources/Forest/ForestContent.asset. Every model becomes a prefab
    // of the same name with one mesh for its body, one per moving part and one material. The states of a floe stay
    // apart, and their meshes readable: LakeIce joins them while the game runs. Safe to run again, also while models are
    // missing: the game then shows plain shapes.
    public static class ForestContentBuilder
    {
        const string Target = "Assets/_Project/Resources/" + ForestContent.ResourcePath + ".asset";
        const string PrefabFolder = "Assets/_Project/Prefabs/Forest";
        // not the file of ForestBuilder: every build of the map deletes that one first
        const string Meshes = ForestKit.Folder + "/Generated/ForestMovers.asset";
        const string Palette = "Assets/_Project/Art/Materials/Forest/ForestPieces";

        [MenuItem("Dustline/Build Forest Content")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Target));
            Directory.CreateDirectory(PrefabFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(Palette));
            AssetDatabase.Refresh();
            ForestContent content = AssetDatabase.LoadAssetAtPath<ForestContent>(Target);
            if (content == null)
            {
                content = ScriptableObject.CreateInstance<ForestContent>();
                AssetDatabase.CreateAsset(content, Target);
            }

            SuburbsMeshStore store = SuburbsAssetStore.Create(Meshes);
            var prefabs = new List<GameObject>();
            SuburbsPalette.Begin(Palette + ".png", Palette + ".mat");
            try
            {
                foreach (string model in ForestContent.Needed)
                {
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(ForestKit.PathOf(model));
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
                Debug.Log($"Forest content built, {prefabs.Count} models.");
            else
                Debug.LogWarning("Forest content built, still missing: " + string.Join(", ", missing));
        }

        static string GroupOf(Transform part, Transform piece)
        {
            for (int state = 0; state < 4; state++)
                if (DepotFold.Under(part, piece, "State_" + state))
                    return "State_" + state;
            return DepotFold.Under(part, piece, DepotFold.Roof) ? DepotFold.Roof : "Body";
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
                void Store(Mesh mesh) => SuburbsAssetStore.Add(store, mesh);
                DepotFold.Movers(piece, Store);
                // the game shows one state of a floe at a time, and takes the roof of the cabin away
                DepotFold.Merge(piece, r => GroupOf(r.transform, piece.transform), Store, false);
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
