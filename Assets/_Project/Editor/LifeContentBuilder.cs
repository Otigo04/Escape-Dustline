using System.Collections.Generic;
using System.IO;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Puts the things to use on every map, the bird and the animals into Resources/Life/LifeContent.asset (MapLife). Every
    // model becomes a prefab of the same name with one mesh for its body, one per moving part and one material. Models:
    // tools/blender/make_map_life.py. Safe to run again; no map has to be built anew afterwards.
    public static class LifeContentBuilder
    {
        public const string Models = "Assets/_Project/Art/Models/Life";
        const string Target = "Assets/_Project/Resources/" + LifeContent.ResourcePath + ".asset";
        const string PrefabFolder = "Assets/_Project/Prefabs/Life";
        const string Meshes = Models + "/Generated/LifeMovers.asset";
        const string Palette = "Assets/_Project/Art/Materials/Life/LifePieces";

        [MenuItem("Dustline/Build Life Content")]
        public static void Build()
        {
            foreach (string file in new[] { Target, Meshes, Palette })
                Directory.CreateDirectory(Path.GetDirectoryName(file));
            Directory.CreateDirectory(PrefabFolder);
            AssetDatabase.Refresh();
            LifeContent content = AssetDatabase.LoadAssetAtPath<LifeContent>(Target);
            if (content == null)
            {
                content = ScriptableObject.CreateInstance<LifeContent>();
                AssetDatabase.CreateAsset(content, Target);
            }

            SuburbsMeshStore store = SuburbsAssetStore.Create(Meshes);
            var prefabs = new List<GameObject>();
            SuburbsPalette.Begin(Palette + ".png", Palette + ".mat");
            try
            {
                foreach (string model in LifeContent.Needed)
                {
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{model}.fbx");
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
            content.cat = Animal("Cat");
            content.dog = Animal("Dog");
            content.crow = Animal("Crow");
            content.hen = Animal("Hen");
            EditorUtility.SetDirty(content);
            AssetDatabase.SaveAssets();
            List<string> missing = content.Missing();
            if (missing.Count == 0)
                Debug.Log($"Life content built, {prefabs.Count} models.");
            else
                Debug.LogWarning("Life content built, still missing: " + string.Join(", ", missing));
        }

        static GameObject Animal(string model) => AssetDatabase.LoadAssetAtPath<GameObject>(SuburbsKit.PathOf(model));

        static GameObject Fold(GameObject source, string model, SuburbsMeshStore store)
        {
            GameObject piece = QuarryContentBuilder.Upright((GameObject)PrefabUtility.InstantiatePrefab(source));
            try
            {
                piece.name = model;
                void Store(Mesh mesh) => SuburbsAssetStore.Add(store, mesh);
                DepotFold.Movers(piece, Store);
                DepotFold.Merge(piece, _ => "Body", Store, false);
                return PrefabUtility.SaveAsPrefabAsset(piece, $"{PrefabFolder}/{model}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(piece);
            }
        }
    }
}
