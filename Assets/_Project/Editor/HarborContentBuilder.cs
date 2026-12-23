using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Puts boat, guns, nets, whale, liner, blossoms, fruit and animals (HarborContent.Needed) into
    // Resources/Harbor/HarborContent.asset. Every model becomes a prefab of the same name with one mesh for its body, one
    // per moving part and one material. Safe to run again, also while models are missing: the game then shows plain shapes.
    public static class HarborContentBuilder
    {
        const string Target = "Assets/_Project/Resources/" + HarborContent.ResourcePath + ".asset";
        const string PrefabFolder = "Assets/_Project/Prefabs/Harbor";
        // not a file of HarborBuilder: every build of the map deletes those first
        const string Meshes = HarborKit.Folder + "/Generated/HarborMovers.asset";
        const string Palette = "Assets/_Project/Art/Materials/Harbor/HarborPieces";

        static readonly string[] Marks = { "Muzzle", "Seat" };

        [MenuItem("Dustline/Build Harbor Content")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Target));
            Directory.CreateDirectory(PrefabFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(Palette));
            AssetDatabase.Refresh();
            var content = AssetDatabase.LoadAssetAtPath<HarborContent>(Target);
            if (content == null)
            {
                content = ScriptableObject.CreateInstance<HarborContent>();
                AssetDatabase.CreateAsset(content, Target);
            }

            SuburbsMeshStore store = SuburbsAssetStore.Create(Meshes);
            var prefabs = new List<GameObject>();
            SuburbsPalette.Begin(Palette + ".png", Palette + ".mat");
            try
            {
                foreach (string model in HarborContent.Needed)
                {
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(HarborKit.PathOf(model));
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
                Debug.Log($"Harbor content built, {prefabs.Count} models.");
            else
                Debug.LogWarning("Harbor content built, still missing: " + string.Join(", ", missing));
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
                // a barrel sits in its mount: below the mount that is not turned
                Transform holder = part.parent;
                while (holder != root.transform && !holder.name.StartsWith("Anim_"))
                    holder = holder.parent;
                var straight = new GameObject(part.name).transform;
                straight.SetParent(holder, false);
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
                // places the game asks for, empty objects that merging would throw away
                foreach (Transform t in piece.GetComponentsInChildren<Transform>(true).Where(t => Marks.Any(t.name.StartsWith) && t.childCount == 0 && t.GetComponents<Component>().Length == 1).ToArray())
                    t.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
                void Store(Mesh mesh) => SuburbsAssetStore.Add(store, mesh);
                DepotFold.Movers(piece, Store);
                // the game shows one look at a time
                CheckpointBuilder.Merge(piece, t => DepotFold.Under(t, piece.transform, "Rope") ? "Rope" : "Body", Store, false);
                foreach (UnityEngine.Rendering.SortingGroup mark in piece.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>(true))
                    Object.DestroyImmediate(mark);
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
