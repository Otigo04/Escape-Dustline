using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // The kit is flat colors only, one material per color. On a phone every material in a merged mesh is another draw
    // call, so the merged meshes use one material instead: a small texture with one pixel per color, and every vertex
    // points at the pixel of its old material. The OcclusionFader keeps working, its ghost copies the base map.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SuburbsPalette
    {
        public const string TexturePath = "Assets/_Project/Art/Materials/Suburbs/SuburbsPalette.png";
        public const string MaterialPath = "Assets/_Project/Art/Materials/Suburbs/SuburbsPalette.mat";
        const int Size = 32;

        static readonly List<Color32> colors = new List<Color32>();
        static readonly Dictionary<Color32, int> index = new Dictionary<Color32, int>();
        static Material material;
        static string texturePath = TexturePath;

        // Valeria keeps a palette of its own (ValeriaBuilder): one map's build must not reorder the other's colors
        public static void Begin(string texture = TexturePath, string materialAt = MaterialPath)
        {
            colors.Clear();
            index.Clear();
            texturePath = texture;
            material = AssetDatabase.LoadAssetAtPath<Material>(materialAt);
            if (material == null)
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(materialAt));
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetFloat("_Smoothness", 0.08f);
                AssetDatabase.CreateAsset(material, materialAt);
            }
        }

        public static Material Material => material;

        // the uv of the pixel for this material's color
        public static Vector2 UV(Material source)
        {
            Color color = source == null ? Color.magenta
                : source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.color;
            Color32 key = color;
            key.a = 255;
            if (!index.TryGetValue(key, out int i))
            {
                i = colors.Count;
                if (i >= Size * Size)
                {
                    Debug.LogWarning("Suburbs palette is full, colors are reused.");
                    i = Size * Size - 1;
                }
                else
                {
                    colors.Add(key);
                    index[key] = i;
                }
            }

            return new Vector2((i % Size + 0.5f) / Size, (i / Size + 0.5f) / Size);
        }

        // One mesh with one submesh from meshes sorted by material: each material's vertices get its pixel.
        public static Mesh Flatten(string name, Dictionary<Material, List<CombineInstance>> byMaterial)
        {
            var parts = new List<CombineInstance>();
            foreach (var pair in byMaterial)
            {
                var part = new Mesh { indexFormat = IndexFormat.UInt32 };
                part.CombineMeshes(pair.Value.ToArray(), true, true);
                var uv = new Vector2[part.vertexCount];
                Vector2 cell = UV(pair.Key);
                for (int i = 0; i < uv.Length; i++)
                    uv[i] = cell;
                part.uv = uv;
                parts.Add(new CombineInstance { mesh = part, transform = Matrix4x4.identity });
            }

            var combined = new Mesh { indexFormat = IndexFormat.UInt32 };
            combined.CombineMeshes(parts.ToArray(), true, false);
            foreach (CombineInstance part in parts)
                Object.DestroyImmediate(part.mesh);

            // only what the flat-colored Lit material reads: no tangents (no normal maps), no second uv set
            // packed to 20 bytes a vertex instead of 32 (8 bit normals, half uv), 16 bit indices where they fit: the
            // forest alone has 2 million vertices, and GitHub takes no file over 100 MB
            Vector3[] vertices = combined.vertices, normals = combined.normals;
            Vector2[] uvs = combined.uv;
            var packed = new PackedVertex[vertices.Length];
            for (int i = 0; i < packed.Length; i++)
            {
                Vector3 n = normals[i].normalized;
                packed[i] = new PackedVertex
                {
                    Position = vertices[i],
                    NormalX = SNorm(n.x), NormalY = SNorm(n.y), NormalZ = SNorm(n.z),
                    U = Mathf.FloatToHalf(uvs[i].x), V = Mathf.FloatToHalf(uvs[i].y),
                };
            }

            var merged = new Mesh { name = name, indexFormat = packed.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            merged.SetVertexBufferParams(packed.Length,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2));
            merged.SetVertexBufferData(packed, 0, 0, packed.Length);
            merged.SetTriangles(combined.triangles, 0);
            merged.RecalculateBounds();
            Object.DestroyImmediate(combined);
            return merged;
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct PackedVertex
        {
            public Vector3 Position;
            public sbyte NormalX, NormalY, NormalZ, NormalW;
            public ushort U, V;
        }

        static sbyte SNorm(float v) => (sbyte)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 127f);

        public static void End()
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var pixels = new Color32[Size * Size];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = i < colors.Count ? colors[i] : new Color32(255, 0, 255, 255);
            texture.SetPixels32(pixels);
            System.IO.File.WriteAllBytes(texturePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.sRGBTexture = true;
            importer.SaveAndReimport();

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
        }
    }
}
