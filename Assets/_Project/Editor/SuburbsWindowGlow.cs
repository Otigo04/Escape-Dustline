using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // Warm light behind the windows at night, without real lights: a copy of the window panes of a building, a little
    // larger, in an unlit warm color, as one renderer "Glow_Windows" that starts switched off. SuburbsLife switches it
    // on for some of the buildings once it is dark. Unlit instead of emission, so no shader variant can go missing
    // in the phone build.
    public static class SuburbsWindowGlow
    {
        public const string ChildName = "Glow_Windows";
        const string MaterialPath = "Assets/_Project/Art/Materials/Suburbs/WindowGlow.mat";

        // Call before SuburbsMeshMerge.Merge, which folds the panes away.
        public static List<CombineInstance> Collect(GameObject building)
        {
            var panes = new List<CombineInstance>();
            Matrix4x4 toBuilding = building.transform.worldToLocalMatrix;
            foreach (MeshRenderer r in building.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.name.StartsWith("Deco_Window") || r.name.StartsWith("Deco_WindowFrame"))
                    continue;
                var filter = r.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                    continue;
                panes.Add(new CombineInstance
                {
                    mesh = filter.sharedMesh,
                    transform = toBuilding * r.localToWorldMatrix * Matrix4x4.Scale(Vector3.one * 1.08f)
                });
            }

            return panes;
        }

        public static void Attach(GameObject building, List<CombineInstance> panes)
        {
            if (panes.Count == 0)
                return;

            var mesh = new Mesh { name = building.name + " Glow", indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(panes.ToArray(), true, true);
            SuburbsMeshMerge.Store(mesh);

            var go = new GameObject(ChildName);
            go.transform.SetParent(building.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = GlowMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
        }

        public const string NightChildName = "Glow_Night";

        // The bulbs, embers and lanterns of the life props (materials Glow_*): an unlit copy, each part a little larger
        // around its own middle, as one renderer "Glow_Night" that SuburbsLife switches on at night. Call before merging.
        public static void AttachNightGlow(GameObject piece)
        {
            var parts = new List<CombineInstance>();
            Matrix4x4 toPiece = piece.transform.worldToLocalMatrix;
            foreach (MeshRenderer r in piece.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = r.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null || r.name.StartsWith("COL_"))
                    continue;
                Mesh mesh = filter.sharedMesh;
                Material[] materials = r.sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    Material m = materials[Mathf.Min(sub, materials.Length - 1)];
                    if (m == null || !m.name.Contains("Glow_"))
                        continue;
                    Vector3 c = mesh.GetSubMesh(sub).bounds.center;
                    Matrix4x4 grow = Matrix4x4.Translate(c) * Matrix4x4.Scale(Vector3.one * 1.12f) * Matrix4x4.Translate(-c);
                    parts.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = toPiece * r.localToWorldMatrix * grow });
                }
            }

            if (parts.Count == 0)
                return;
            var merged = new Mesh { name = piece.name + " Night Glow", indexFormat = IndexFormat.UInt32 };
            merged.CombineMeshes(parts.ToArray(), true, true);
            SuburbsMeshMerge.Store(merged);

            var go = new GameObject(NightChildName);
            go.transform.SetParent(piece.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = merged;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = GlowMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
        }

        public static Material GlowMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null)
                return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "WindowGlow" };
            material.SetColor("_BaseColor", new Color(1f, 0.74f, 0.38f));
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }
    }
}
