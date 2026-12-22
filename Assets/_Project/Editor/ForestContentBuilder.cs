using System.Collections.Generic;
using System.IO;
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
        const string Meshes = ForestKit.Folder + "/Generated/ForestPieces.asset";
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

        static GameObject Fold(GameObject source, string model, SuburbsMeshStore store)
        {
            var piece = (GameObject)PrefabUtility.InstantiatePrefab(source);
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
