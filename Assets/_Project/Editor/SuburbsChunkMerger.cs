using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // Hundreds of fences, cars and trees would be hundreds of draw calls on a phone. This folds the low clutter of the
    // dressing into one mesh per 16 m chunk (two when part of it casts no shadow), colored through the palette material.
    // Tall pieces (trees, lamps, sheds) can stand between camera and player, so they stay single, each folded into one
    // renderer, and the OcclusionFader fades them one by one. Colliders and marks (Light, Anim_*) stay.
    public static class SuburbsChunkMerger
    {
        public const string ChunksRoot = "Suburbs Chunks";
        public const float ChunkSize = 16f;
        const float TallPiece = 2.3f;
        const float ShadowFrom = 1.4f;
        const string MeshAsset = "Assets/_Project/Art/Models/Suburbs/Generated/SuburbsChunks.asset";

        public static int Merge(Transform dressing, Transform level)
        {
            foreach (Transform child in dressing.Cast<Transform>().ToArray())
                if (PrefabUtility.IsPartOfPrefabInstance(child.gameObject))
                    PrefabUtility.UnpackPrefabInstance(child.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            var chunks = new Dictionary<(int x, int z, bool shadows), Dictionary<Material, List<CombineInstance>>>();
            foreach (MeshRenderer renderer in dressing.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.enabled || renderer.name.StartsWith("COL_") || IsAnimated(renderer.transform))
                    continue;
                float top = TopOfPiece(renderer.transform, dressing);
                if (top > TallPiece)
                    continue;
                // low clutter (fences, bins, beds, gnomes) casts no shadow: many shadow draw calls for little to see
                bool shadows = top >= ShadowFrom;
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                    continue;

                Vector3 center = renderer.bounds.center;
                var key = (Mathf.FloorToInt(center.x / ChunkSize), Mathf.FloorToInt(center.z / ChunkSize), shadows);
                if (!chunks.TryGetValue(key, out var byMaterial))
                    chunks[key] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                Mesh mesh = filter.sharedMesh;
                Material[] materials = renderer.sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    Material source = materials[Mathf.Min(sub, materials.Length - 1)];
                    if (!byMaterial.TryGetValue(source, out var list))
                        byMaterial[source] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = renderer.localToWorldMatrix });
                }

                Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(filter);
            }

            Prune(dressing);

            // what stayed single (the tall pieces) becomes one renderer per piece
            foreach (Transform piece in dressing.Cast<Transform>().ToArray())
                if (piece.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled && !r.name.StartsWith("COL_")))
                {
                    SuburbsMeshMerge.Merge(piece.gameObject, r => "Piece");
                    // each tall piece fades on its own, not the whole dressing
                    piece.gameObject.AddComponent<CameraRig.FadeGroup>();
                }

            var root = new GameObject(ChunksRoot).transform;
            root.SetParent(level, false);
            AssetDatabase.DeleteAsset(MeshAsset);
            Mesh first = null;
            foreach (var pair in chunks.OrderBy(p => p.Key.Item1).ThenBy(p => p.Key.Item2).ThenBy(p => p.Key.shadows))
            {
                string name = $"Chunk {pair.Key.Item1} {pair.Key.Item2}" + (pair.Key.shadows ? "" : " flat");
                Mesh mesh = SuburbsPalette.Flatten(name, pair.Value);
                if (first == null)
                {
                    first = mesh;
                    AssetDatabase.CreateAsset(mesh, MeshAsset);
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(mesh, first);
                }

                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var chunkRenderer = go.AddComponent<MeshRenderer>();
                chunkRenderer.sharedMaterial = SuburbsPalette.Material;
                chunkRenderer.shadowCastingMode = pair.Key.shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            }

            AssetDatabase.SaveAssets();
            return chunks.Count;
        }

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
    }
}
