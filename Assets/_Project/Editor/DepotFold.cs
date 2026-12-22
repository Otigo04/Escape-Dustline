using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // Folds the many flat colors of a depot model into meshes with the one palette material (SuburbsPalette.Begin has to be
    // called before). What the game moves or switches keeps its own object: every Anim_ part becomes one mesh of its own,
    // Light_ and Glow_ meshes stay as they are, with the material that glows.
    public static class DepotFold
    {
        public const string Roof = "Deco_Roof", RoofGlow = "Deco_Roof_Glow";

        // Empty objects that tell the game a place.
        public static bool IsMark(string name) => new[] { "Light", "Point_", "Flap_", "Number", "Anim_", "Spray", "Chimney" }.Any(name.StartsWith);

        // The moving part a piece of the model belongs to, null: it stands still.
        public static Transform Mover(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
                if (t.name.StartsWith("Anim_"))
                    return t;
            return null;
        }

        public static bool Glows(Transform t, Transform root) => Under(t, root, "Light") || Under(t, root, "Glow_") || Under(t, root, RoofGlow);

        public static bool Under(Transform t, Transform root, string name)
        {
            for (; t != null && t != root; t = t.parent)
                if (t.name.StartsWith(name))
                    return true;
            return false;
        }

        // what may be merged with its neighbours
        public static bool Plain(MeshRenderer r, Transform root) =>
            r.enabled && !r.name.StartsWith("COL_") && Mover(r.transform, root) == null && !Glows(r.transform, root) && r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null;

        public static void Unpack(GameObject piece)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(piece))
                PrefabUtility.UnpackPrefabInstance(piece, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        }

        // One mesh per moving part, not static.
        public static void Movers(GameObject piece, System.Action<Mesh> store)
        {
            Unpack(piece);
            var parts = new Dictionary<Transform, Dictionary<Material, List<CombineInstance>>>();
            var names = new Dictionary<Transform, string>();
            foreach (MeshRenderer renderer in piece.GetComponentsInChildren<MeshRenderer>(true))
            {
                Transform mover = Mover(renderer.transform, piece.transform);
                if (mover == null || !renderer.enabled || renderer.name.StartsWith("COL_") || Glows(renderer.transform, piece.transform) || !renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                    continue;
                if (!parts.TryGetValue(mover, out var byMaterial))
                {
                    parts[mover] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                    // the hands of the station clock belong to its roof
                    names[mover] = Under(renderer.transform, piece.transform, Roof) ? Roof + " " + mover.name : "Moving";
                }
                Collect(byMaterial, renderer, filter.sharedMesh, mover.worldToLocalMatrix * renderer.localToWorldMatrix);
                Drop(renderer);
            }
            foreach (var part in parts)
                Add(part.Key, $"{piece.name} {part.Key.name}", names[part.Key], part.Value, store, false);
            foreach (Transform t in piece.GetComponentsInChildren<Transform>(true))
                if (Mover(t, piece.transform) != null)
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        }

        // Everything that stands still: one renderer per group.
        public static void Merge(GameObject piece, System.Func<Renderer, string> groupOf, System.Action<Mesh> store, bool still = true)
        {
            Unpack(piece);
            var groups = new SortedDictionary<string, Dictionary<Material, List<CombineInstance>>>(System.StringComparer.Ordinal);
            Matrix4x4 toPiece = piece.transform.worldToLocalMatrix;
            foreach (MeshRenderer renderer in piece.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!Plain(renderer, piece.transform))
                    continue;
                string group = groupOf(renderer);
                if (!groups.TryGetValue(group, out var byMaterial))
                    groups[group] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                Collect(byMaterial, renderer, renderer.GetComponent<MeshFilter>().sharedMesh, toPiece * renderer.localToWorldMatrix);
                Drop(renderer);
            }
            foreach (var group in groups)
                Add(piece.transform, $"{piece.name} {group.Key}", group.Key, group.Value, store, still);
            Prune(piece.transform);
        }

        public static void Drop(MeshRenderer renderer)
        {
            var filter = renderer.GetComponent<MeshFilter>();
            Object.DestroyImmediate(renderer);
            Object.DestroyImmediate(filter);
        }

        public static void Collect(Dictionary<Material, List<CombineInstance>> byMaterial, Renderer renderer, Mesh mesh, Matrix4x4 place)
        {
            Material[] own = renderer.sharedMaterials;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                Material source = own[Mathf.Min(sub, own.Length - 1)];
                if (source == null)
                    source = SuburbsPalette.Material;
                if (!byMaterial.TryGetValue(source, out var list))
                    byMaterial[source] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = place });
            }
        }

        public static GameObject Add(Transform parent, string meshName, string name, Dictionary<Material, List<CombineInstance>> parts, System.Action<Mesh> store, bool still)
        {
            Mesh mesh = SuburbsPalette.Flatten(meshName, parts);
            store(mesh);
            GameObject go = Show(parent, mesh, SuburbsPalette.Material, ShadowCastingMode.On, still);
            go.name = name;
            return go;
        }

        public static GameObject Show(Transform parent, Mesh mesh, Material material, ShadowCastingMode shadows, bool still = true)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows;
            if (still)
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        // Objects that are left with nothing on them.
        public static void Prune(Transform root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true).Reverse())
                if (t != root && t.childCount == 0 && t.GetComponents<Component>().Length == 1 && !IsMark(t.name))
                    Object.DestroyImmediate(t.gameObject);
        }
    }
}
