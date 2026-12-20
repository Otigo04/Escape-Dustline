using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Characters
{
    // A character is some fifty rigid parts (boots, belt, hands, eyes, hair...), each its own draw call. This bakes the
    // visible ones into one skinned mesh: every part becomes a bone of itself, so the animation, the blinking (scaled
    // eyes) and the swinging hair keep working untouched. The colors of the parts go into a tiny texture, one pixel
    // per color, so the whole character is one material: one draw call (and one for its shadow). A new look means a new
    // bake. The parts stay in place, just hidden.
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
                // a mesh imported without Read/Write cannot be read in a build: it stays a part of its own
                if (filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable)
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
                    Material source = materials[Mathf.Min(sub, materials.Length - 1)];
                    string key = Key(source);
                    int g = groups.FindIndex(x => x.key == key);
                    if (g < 0)
                    {
                        groups.Add((key, source, new List<int>()));
                        g = groups.Count - 1;
                    }

                    foreach (int index in mesh.GetTriangles(sub))
                        groups[g].triangles.Add(index + offset);
                }

                part.enabled = false;
            }

            // one pixel per color, every vertex looks at the pixel of its part's color
            int size = 2;
            while (size * size < groups.Count)
                size *= 2;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = root.name + " (baked colors)" };
            var pixels = new Color[size * size];
            var uv = new Vector2[vertices.Count];
            var triangles = new List<int>();
            for (int g = 0; g < groups.Count; g++)
            {
                Material m = groups[g].material;
                pixels[g] = m == null ? Color.magenta : m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                var cell = new Vector2((g % size + 0.5f) / size, (g / size + 0.5f) / size);
                foreach (int index in groups[g].triangles)
                    uv[index] = cell;
                triangles.AddRange(groups[g].triangles);
            }

            texture.SetPixels(pixels);
            texture.Apply(false, false);

            var baked = new Mesh { name = root.name + " (baked)", indexFormat = IndexFormat.UInt32 };
            baked.SetVertices(vertices);
            baked.SetNormals(normals);
            baked.uv = uv;
            baked.boneWeights = weights.ToArray();
            baked.bindposes = bindposes.ToArray();
            baked.SetTriangles(triangles, 0);
            baked.RecalculateBounds();

            Mesh old = target.sharedMesh;
            Material material = target.sharedMaterial;
            Texture oldTexture = material != null ? material.GetTexture("_BaseMap") : null;
            if (material == null && groups.Count > 0)
            {
                // a copy of the first part's material keeps its shader settings (matte, no highlights)
                material = groups[0].material != null ? new Material(groups[0].material) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.name = root.name + " (baked)";
            }

            if (material != null)
            {
                material.SetTexture("_BaseMap", texture);
                material.SetColor("_BaseColor", Color.white);
            }

            target.bones = bones.ToArray();
            target.rootBone = root;
            target.sharedMesh = baked;
            target.sharedMaterial = material;

            Discard(old);
            Discard(oldTexture);
            return target;
        }

        static void Discard(Object thing)
        {
            if (thing == null)
                return;
            if (Application.isPlaying)
                Object.Destroy(thing);
            else
                Object.DestroyImmediate(thing);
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
