using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // Folds the marks of GroundDetail into one flat mesh per 32 m of ground, colored through the palette of the map being
    // built (call between SuburbsPalette.Begin and End). No collider, no shadow.
    public static class GroundDetailBuilder
    {
        const float ChunkSize = 32f;

        static Color ColorOf(GroundMark mark, bool valeria)
        {
            switch (mark)
            {
                case GroundMark.GrassLight: return valeria ? new Color(0.5f, 0.54f, 0.3f) : new Color(0.5f, 0.58f, 0.31f);
                case GroundMark.GrassDark: return valeria ? new Color(0.4f, 0.46f, 0.24f) : new Color(0.4f, 0.49f, 0.25f);
                case GroundMark.Dirt: return new Color(0.5f, 0.42f, 0.29f);
                case GroundMark.Mud: return new Color(0.4f, 0.32f, 0.22f);
                case GroundMark.Puddle: return new Color(0.27f, 0.33f, 0.36f);
                case GroundMark.Oil: return new Color(0.17f, 0.17f, 0.18f);
                case GroundMark.Crack: return new Color(0.2f, 0.2f, 0.21f);
                case GroundMark.Repair: return valeria ? new Color(0.31f, 0.3f, 0.28f) : new Color(0.28f, 0.29f, 0.32f);
                case GroundMark.Rut: return new Color(0.46f, 0.36f, 0.24f);
                case GroundMark.Tuft: return valeria ? new Color(0.47f, 0.53f, 0.27f) : new Color(0.46f, 0.56f, 0.28f);
                case GroundMark.TuftDry: return new Color(0.62f, 0.58f, 0.34f);
                case GroundMark.LaneMark: return new Color(0.68f, 0.67f, 0.61f);
                default: return new Color(0.66f, 0.42f, 0.17f);
            }
        }

        public static int Build(Transform level, List<GroundSpot> spots, bool valeria, System.Action<Mesh> store)
        {
            var root = new GameObject("Ground Detail").transform;
            root.SetParent(level, false);
            var materials = new Dictionary<GroundMark, Material>();
            var temporary = new List<Object>();
            var groups = spots.GroupBy(s => (x: Mathf.FloorToInt(s.Position.x / ChunkSize), z: Mathf.FloorToInt(s.Position.y / ChunkSize)))
                .OrderBy(g => g.Key.x).ThenBy(g => g.Key.z);
            int count = 0;
            foreach (var group in groups)
            {
                // grass and earth are cut out of the same texture as the ground around them
                foreach (var painted in group.GroupBy(s => GroundLook.MaterialOf(s.Mark, valeria)).Where(g => g.Key != null))
                {
                    Mesh surface = Fold($"Chunk {painted.Key.name} {group.Key.x} {group.Key.z}", painted);
                    GroundLook.LayOut(surface, Matrix4x4.identity);
                    store(surface);
                    Place(root, surface, painted.Key);
                }

                var byMaterial = new Dictionary<Material, List<CombineInstance>>();
                foreach (var marks in group.Where(s => GroundLook.MaterialOf(s.Mark, valeria) == null).GroupBy(s => s.Mark).OrderBy(g => g.Key))
                {
                    if (!materials.TryGetValue(marks.Key, out Material material))
                    {
                        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        material.SetColor("_BaseColor", ColorOf(marks.Key, valeria));
                        materials[marks.Key] = material;
                        temporary.Add(material);
                    }

                    Mesh mesh = Fold("Marks", marks);
                    temporary.Add(mesh);
                    byMaterial[material] = new List<CombineInstance> { new CombineInstance { mesh = mesh, transform = Matrix4x4.identity } };
                }

                if (byMaterial.Count == 0)
                    continue;

                // "Chunk ...": the OcclusionFader leaves it alone
                Mesh merged = SuburbsPalette.Flatten($"Chunk Ground {group.Key.x} {group.Key.z}", byMaterial);
                store(merged);
                Place(root, merged, SuburbsPalette.Material);
                count++;
            }

            foreach (Object o in temporary)
                Object.DestroyImmediate(o);
            return count;
        }

        static Mesh Fold(string name, IEnumerable<GroundSpot> spots)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (GroundSpot spot in spots)
                GroundDetail.Shape(spot, vertices, triangles);
            var mesh = new Mesh { name = name, indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(Enumerable.Repeat(Vector3.up, vertices.Count).ToList());
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Place(Transform root, Mesh mesh, Material material)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }
    }
}
