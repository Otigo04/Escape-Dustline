using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Characters
{
    // A character is some fifty rigid parts (boots, belt, hands, eyes, hair...), each its own draw call. This bakes the
    // visible ones into one skinned mesh: every part becomes a bone of itself, so the animation, the blinking (scaled
    // eyes) and the swinging hair keep working untouched. One submesh per color (material name and tint), so the
    // character's colors and the hit flash still work through the materials. The parts stay in place, just hidden.
    public static class CharacterBake
    {
        public static SkinnedMeshRenderer Bake(Transform root, List<Renderer> parts, SkinnedMeshRenderer previous)
        {
            SkinnedMeshRenderer target = previous;
            if (target == null)
            {
                var go = new GameObject("Baked");
                go.transform.SetParent(root, false);
                target = go.AddComponent<SkinnedMeshRenderer>();
                target.updateWhenOffscreen = true;
            }

            Matrix4x4 toTarget = target.transform.worldToLocalMatrix;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var weights = new List<BoneWeight>();
            var bones = new List<Transform>();
            var bindposes = new List<Matrix4x4>();
            var groups = new List<(string key, Material material, List<int> triangles)>();

            foreach (Renderer part in parts)
            {
                if (part == null || part is SkinnedMeshRenderer || !part.gameObject.activeInHierarchy)
                    continue;
                var filter = part.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                    continue;

                Mesh mesh = filter.sharedMesh;
                Transform bone = part.transform;
                int boneIndex = bones.Count;
                bones.Add(bone);
                bindposes.Add(bone.worldToLocalMatrix * target.transform.localToWorldMatrix);

                Matrix4x4 toMesh = toTarget * bone.localToWorldMatrix;
                int offset = vertices.Count;
                Vector3[] v = mesh.vertices;
                Vector3[] n = mesh.normals;
                for (int i = 0; i < v.Length; i++)
                {
                    vertices.Add(toMesh.MultiplyPoint3x4(v[i]));
                    normals.Add(i < n.Length ? toMesh.MultiplyVector(n[i]).normalized : Vector3.up);
                    weights.Add(new BoneWeight { boneIndex0 = boneIndex, weight0 = 1f });
                }

                Material[] materials = part.sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    Material material = materials[Mathf.Min(sub, materials.Length - 1)];
                    string key = Key(material);
                    int g = groups.FindIndex(x => x.key == key);
                    if (g < 0)
                    {
                        groups.Add((key, material, new List<int>()));
                        g = groups.Count - 1;
                    }

                    foreach (int index in mesh.GetTriangles(sub))
                        groups[g].triangles.Add(index + offset);
                }

                part.enabled = false;
            }

            var baked = new Mesh { name = root.name + " (baked)", indexFormat = IndexFormat.UInt32 };
            baked.SetVertices(vertices);
            baked.SetNormals(normals);
            baked.boneWeights = weights.ToArray();
            baked.bindposes = bindposes.ToArray();
            baked.subMeshCount = groups.Count;
            for (int i = 0; i < groups.Count; i++)
                baked.SetTriangles(groups[i].triangles, i);
            baked.RecalculateBounds();

            Mesh old = target.sharedMesh;
            target.bones = bones.ToArray();
            target.rootBone = root;
            target.sharedMesh = baked;
            var used = new Material[groups.Count];
            for (int i = 0; i < used.Length; i++)
                used[i] = groups[i].material;
            target.sharedMaterials = used;

            if (old != null)
            {
                if (Application.isPlaying)
                    Object.Destroy(old);
                else
                    Object.DestroyImmediate(old);
            }

            return target;
        }

        static string Key(Material material)
        {
            if (material == null)
                return "none";
            Color c = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.color;
            return material.name + "|" + ColorUtility.ToHtmlStringRGBA(c);
        }
    }
}
