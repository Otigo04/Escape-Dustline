using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // Hundreds of fences, cars and trees would be hundreds of draw calls on a phone. This folds every visible mesh of the
    // dressing into one mesh per 16 m chunk and material. Materials are matched by name (every FBX brings its own copy)
    // and replaced by one shared asset each. The original objects keep their colliders and marks (Light, Anim_*), only
    // renderer and mesh go. Moving parts (Anim_*) and tall pieces are left alone.
    public static class SuburbsChunkMerger
    {
        public const string ChunksRoot = "Suburbs Chunks";
        public const float ChunkSize = 16f;
        const string MeshAsset = "Assets/_Project/Art/Models/Suburbs/Generated/SuburbsChunks.asset";

        public static int Merge(Transform dressing, Transform level)
        {
            foreach (Transform child in dressing.Cast<Transform>().ToArray())
                if (PrefabUtility.IsPartOfPrefabInstance(child.gameObject))
                    PrefabUtility.UnpackPrefabInstance(child.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            var groups = new Dictionary<(int x, int z, string material), List<CombineInstance>>();
            var shared = new Dictionary<string, Material>();
            foreach (MeshRenderer renderer in dressing.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.enabled || renderer.name.StartsWith("COL_") || IsAnimated(renderer.transform))
                    continue;
                // tall pieces (trees, lamps, sheds) can stand between camera and player: they stay single so the
                // OcclusionFader can fade each one by itself
                if (TopOfPiece(renderer.transform, dressing) > TallPiece)
                    continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                    continue;

                Vector3 center = renderer.bounds.center;
                int cx = Mathf.FloorToInt(center.x / ChunkSize), cz = Mathf.FloorToInt(center.z / ChunkSize);
                Mesh mesh = filter.sharedMesh;
                Material[] materials = renderer.sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    Material source = materials[Mathf.Min(sub, materials.Length - 1)];
                    string name = source != null ? source.name : "None";
                    if (!shared.ContainsKey(name))
                        shared[name] = Shared(source, name);
                    var key = (cx, cz, name);
                    if (!groups.TryGetValue(key, out List<CombineInstance> list))
                        groups[key] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = renderer.localToWorldMatrix });
                }

                Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(filter);
            }

            Prune(dressing);

            var root = new GameObject(ChunksRoot).transform;
            root.SetParent(level, false);
            AssetDatabase.DeleteAsset(MeshAsset);
            Mesh first = null;
            foreach (var pair in groups.OrderBy(p => p.Key.x).ThenBy(p => p.Key.z).ThenBy(p => p.Key.material))
            {
                var mesh = new Mesh { name = $"Chunk {pair.Key.x} {pair.Key.z} {pair.Key.material}", indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(pair.Value.ToArray(), true, true);
                string name = mesh.name;
                if (first == null)
                {
                    first = mesh;
                    AssetDatabase.CreateAsset(mesh, MeshAsset);
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(mesh, first);
                }

                // CreateAsset renames the first mesh after the asset, so the object takes the name from before
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = shared[pair.Key.material];
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            }

            AssetDatabase.SaveAssets();
            return groups.Count;
        }

        const float TallPiece = 2.3f;

        static float TopOfPiece(Transform t, Transform dressing)
        {
            while (t.parent != null && t.parent != dressing)
                t = t.parent;
            float top = 0f;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
                if (!r.name.StartsWith("COL_"))
                    top = Mathf.Max(top, r.bounds.max.y);
            return top;
        }

        static bool IsAnimated(Transform t)
        {
            for (; t != null; t = t.parent)
                if (t.name.StartsWith("Anim_"))
                    return true;
            return false;
        }

        // drops leaves that hold nothing any more (no collider, no mark), so the scene stays small
        static void Prune(Transform dressing)
        {
            foreach (Transform t in dressing.GetComponentsInChildren<Transform>(true).Reverse())
            {
                if (t == dressing || t.parent == dressing || t.childCount > 0)
                    continue;
                if (t.GetComponents<Component>().Length == 1 && !t.name.StartsWith("Light") && !t.name.StartsWith("Anim_"))
                    Object.DestroyImmediate(t.gameObject);
            }
        }

        static Material Shared(Material source, string name)
        {
            string path = $"{SuburbsGeometry.MaterialFolder}/Kit_{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            material = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
