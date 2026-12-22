using System.Collections.Generic;
using System.IO;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Puts the trains and what the events bring along into Resources/Depot/DepotContent.asset. Every model becomes a
    // prefab of the same name with one mesh for its body, one per moving part and one material, so a train of five
    // wagons is a handful of draw calls. Safe to run again, also while models are missing: the game then shows boxes.
    public static class DepotContentBuilder
    {
        const string Target = "Assets/_Project/Resources/" + DepotContent.ResourcePath + ".asset";
        const string PrefabFolder = "Assets/_Project/Prefabs/Depot";
        const string Meshes = DepotKit.Folder + "/Generated/DepotTrains.asset";
        const string Palette = "Assets/_Project/Art/Materials/Depot/DepotTrains";

        [MenuItem("Dustline/Build Depot Content")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Target));
            Directory.CreateDirectory(PrefabFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(Palette));
            AssetDatabase.Refresh();
            DepotContent content = AssetDatabase.LoadAssetAtPath<DepotContent>(Target);
            if (content == null)
            {
                content = ScriptableObject.CreateInstance<DepotContent>();
                AssetDatabase.CreateAsset(content, Target);
            }

            SuburbsMeshStore store = SuburbsAssetStore.Create(Meshes);
            var prefabs = new List<GameObject>();
            SuburbsPalette.Begin(Palette + ".png", Palette + ".mat");
            try
            {
                foreach (string model in DepotContent.Needed)
                {
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(DepotKit.PathOf(model));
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
                Debug.Log($"Depot content built, {prefabs.Count} models.");
            else
                Debug.LogWarning("Depot content built, still missing: " + string.Join(", ", missing));
        }

        static GameObject Fold(GameObject source, string model, SuburbsMeshStore store)
        {
            var piece = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                piece.name = model;
                void Store(Mesh mesh) => SuburbsAssetStore.Add(store, mesh);
                DepotFold.Movers(piece, Store);
                // the game takes the roof of a coach away while the player is in it
                DepotFold.Merge(piece, r => DepotFold.Under(r.transform, piece.transform, DepotFold.Roof) ? DepotFold.Roof : "Body", Store, false);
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
