using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Puts tram, parade float, hour door, zip post, jump mark, awning and station stair into
    // Resources/OldTown/OldTownContent.asset. Every model becomes a prefab of the same name with one mesh for its body, one
    // per moving part and one material. Safe to run again, also while models are missing: the game then shows plain shapes.
    public static class OldTownContentBuilder
    {
        const string Target = "Assets/_Project/Resources/" + OldTownContent.ResourcePath + ".asset";
        const string PrefabFolder = "Assets/_Project/Prefabs/OldTown";
        // not a file of OldTownBuilder: every build of the map deletes those first
        const string Meshes = OldTownKit.Folder + "/Generated/OldTownMovers.asset";
        const string Palette = "Assets/_Project/Art/Materials/OldTown/OldTownPieces";

        [MenuItem("Dustline/Build Old Town Content")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Target));
            Directory.CreateDirectory(PrefabFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(Palette));
            AssetDatabase.Refresh();
            var content = AssetDatabase.LoadAssetAtPath<OldTownContent>(Target);
            if (content == null)
            {
                content = ScriptableObject.CreateInstance<OldTownContent>();
                AssetDatabase.CreateAsset(content, Target);
            }

            SuburbsMeshStore store = SuburbsAssetStore.Create(Meshes);
            var prefabs = new List<GameObject>();
            SuburbsPalette.Begin(Palette + ".png", Palette + ".mat");
            try
            {
                foreach (string model in OldTownContent.Needed)
                {
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(OldTownKit.PathOf(model));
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
                Debug.Log($"Old town content built, {prefabs.Count} models.");
            else
                Debug.LogWarning("Old town content built, still missing: " + string.Join(", ", missing));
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
                // the lit panes of a roof go with it and keep the material that glows, so they are not folded
                MeshRenderer[] panes = piece.GetComponentsInChildren<MeshRenderer>(true).Where(r => DepotFold.Under(r.transform, piece.transform, "Roof_Glow")).ToArray();
                foreach (MeshRenderer r in panes)
                    r.transform.SetParent(null, true);
                // the game looks for the floor and the roof of the tram by name
                DepotFold.Merge(piece, r => new[] { "Floor", "Roof" }.FirstOrDefault(part => DepotFold.Under(r.transform, piece.transform, part)) ?? "Body", Store, false);
                foreach (MeshRenderer r in panes)
                {
                    r.transform.SetParent(piece.transform, true);
                    r.name = "Roof_Glow";
                }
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
