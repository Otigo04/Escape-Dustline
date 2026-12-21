using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // A container prefab is 5 to 20 small parts, each its own draw call; the denser maps have 60 to 80 of them. Folds a
    // placed container into two renderers through the active palette (SuburbsPalette): the body, which casts the
    // shadow, and the lid, which stays under its hinge ("Lid") so it still opens. The collider and LootContainer stay.
    public static class ContainerMerge
    {
        public static void Fold(GameObject container, System.Action<Mesh> store)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(container))
                PrefabUtility.UnpackPrefabInstance(container, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            Transform lid = container.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Lid");
            Collect(container.transform, lid, false, "Body", true, store);
            if (lid != null)
                Collect(lid, null, true, "LidMesh", false, store);

            foreach (Transform t in container.GetComponentsInChildren<Transform>(true).Reverse())
                if (t != container.transform && t != lid && t.childCount == 0 && t.GetComponents<Component>().Length == 1)
                    Object.DestroyImmediate(t.gameObject);
        }

        // folds the renderers under root (leaving out what is under skip) into one child named name
        static void Collect(Transform root, Transform skip, bool moves, string name, bool shadows, System.Action<Mesh> store)
        {
            var byMaterial = new Dictionary<Material, List<CombineInstance>>();
            Matrix4x4 toRoot = root.worldToLocalMatrix;
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (skip != null && r.transform.IsChildOf(skip))
                    continue;
                var filter = r.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                    continue;
                Mesh mesh = filter.sharedMesh;
                Material[] own = r.sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    Material m = own[Mathf.Min(sub, own.Length - 1)];
                    if (!byMaterial.TryGetValue(m, out var list))
                        byMaterial[m] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = toRoot * r.localToWorldMatrix });
                }

                Object.DestroyImmediate(r);
                Object.DestroyImmediate(filter);
            }

            if (byMaterial.Count == 0)
                return;
            Mesh merged = SuburbsPalette.Flatten($"{root.name} {name}", byMaterial);
            store(merged);
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = merged;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = SuburbsPalette.Material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            // the lid turns: never static-batched
            if (!moves)
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }
    }
}
