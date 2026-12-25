using System.Collections.Generic;
using System.IO;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Puts the ghost train, falling rocks, ore and the rare crystal (MineContent.Needed) into
    // Resources/Mine/MineContent.asset. Every model becomes a prefab of the same name with one mesh and one material; what
    // glows keeps a mesh and a glowing material of its own. Safe to run again, also while models are missing: the game then
    // shows plain shapes.
    public static class MineContentBuilder
    {
        const string Target = "Assets/_Project/Resources/" + MineContent.ResourcePath + ".asset";
        const string Models = "Assets/_Project/Art/Models/Mine";
        const string PrefabFolder = "Assets/_Project/Prefabs/Mine/Content";
        const string Materials = "Assets/_Project/Art/Materials/Mine";
        // not a file of MineBuilder: every build of a map deletes those first
        const string Meshes = Models + "/Generated/MineMovers.asset";
        const string Palette = Materials + "/MinePieces";

        // how the names of the kit's shining materials begin, and how strongly they shine
        static readonly string[] Glowing = { "crystal", "fungus", "flame", "lamp", "glow" };
        const float GlowStrength = 2f;

        [MenuItem("Dustline/Build Mine Content")]
        public static void Build()
        {
            foreach (string file in new[] { Target, Meshes, Palette })
                Directory.CreateDirectory(Path.GetDirectoryName(file));
            Directory.CreateDirectory(PrefabFolder);
            AssetDatabase.Refresh();
            var content = AssetDatabase.LoadAssetAtPath<MineContent>(Target);
            if (content == null)
            {
                content = ScriptableObject.CreateInstance<MineContent>();
                AssetDatabase.CreateAsset(content, Target);
            }

            SuburbsMeshStore store = SuburbsAssetStore.Create(Meshes);
            var prefabs = new List<GameObject>();
            SuburbsPalette.Begin(Palette + ".png", Palette + ".mat");
            try
            {
                foreach (string model in MineContent.Needed)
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
            EditorUtility.SetDirty(content);
            AssetDatabase.SaveAssets();
            List<string> missing = content.Missing();
            if (missing.Count == 0)
                Debug.Log($"Mine content built, {prefabs.Count} models.");
            else
                Debug.LogWarning("Mine content built, still missing: " + string.Join(", ", missing));
        }

        static GameObject Fold(GameObject source, string model, SuburbsMeshStore store)
        {
            GameObject piece = QuarryContentBuilder.Upright((GameObject)PrefabUtility.InstantiatePrefab(source));
            try
            {
                piece.name = model;
                void Store(Mesh mesh) => SuburbsAssetStore.Add(store, mesh);
                foreach (MeshRenderer r in piece.GetComponentsInChildren<MeshRenderer>(true))
                    if (!r.name.StartsWith("COL_"))
                        SplitGlow(r, model, Store);
                DepotFold.Movers(piece, Store);
                DepotFold.Merge(piece, _ => "Body", Store, false);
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

        // The palette has no glow: each material of a mesh with a shining one gets a mesh of its own, and DepotFold leaves
        // those called Glow_ alone.
        static void SplitGlow(MeshRenderer renderer, string model, System.Action<Mesh> store)
        {
            Material[] worn = renderer.sharedMaterials;
            if (!System.Array.Exists(worn, Shines) || !renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                return;
            Mesh whole = filter.sharedMesh;
            for (int i = 0; i < whole.subMeshCount; i++)
            {
                Material material = worn[Mathf.Min(i, worn.Length - 1)];
                bool shines = Shines(material);
                var part = new Mesh { name = $"{model} {renderer.name} {i}" };
                part.CombineMeshes(new[] { new CombineInstance { mesh = whole, subMeshIndex = i, transform = Matrix4x4.identity } }, true, true);
                store(part);
                var go = new GameObject((shines ? "Glow_" : "Part_") + i);
                go.transform.SetParent(renderer.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = part;
                go.AddComponent<MeshRenderer>().sharedMaterial = shines ? GlowOf(material) : material;
            }
            DepotFold.Drop(renderer);
        }

        static bool Shines(Material material) =>
            material != null && System.Array.Exists(Glowing, word => material.name.StartsWith(word, System.StringComparison.OrdinalIgnoreCase));

        // A material of the same name that glows in its color. CrystalSong looks for the word "crystal" in it.
        static Material GlowOf(Material source)
        {
            string path = $"{Materials}/MineGlow_{source.name}.mat";
            var glow = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (glow == null)
            {
                glow = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(glow, path);
            }
            Color color = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.color;
            glow.SetColor("_BaseColor", color);
            glow.EnableKeyword("_EMISSION");
            glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission; // with None URP takes _EMISSION off again
            glow.SetColor("_EmissionColor", color * GlowStrength);
            EditorUtility.SetDirty(glow);
            return glow;
        }
    }
}
