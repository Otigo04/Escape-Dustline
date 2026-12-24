using System;
using System.Collections.Generic;
using Dustline.Raid;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // Draws the plants, rocks and road blocks along the edge of a map (MapEdge) in the palette of the map: one mesh for a
    // stretch, without shadows and without colliders. Call it between SuburbsPalette.Begin and End.
    public static class MapEdgeBuilder
    {
        const float Stretch = 30f;

        // dark, middle, light
        public readonly struct Colors
        {
            public readonly Color[] Plant, Rock, Block;

            public Colors(int plantDark, int plant, int plantLight, int rockDark, int rock, int rockLight)
            {
                Plant = new[] { Hex(plantDark), Hex(plant), Hex(plantLight) };
                Rock = new[] { Hex(rockDark), Hex(rock), Hex(rockLight) };
                Block = new[] { Hex(0x7F7B73), Hex(0x9E9A90), Hex(0xC9A63C) };
            }

            static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

            public Color[] Of(MapEdge.Kind kind) => kind == MapEdge.Kind.Bush ? Plant : kind == MapEdge.Kind.Rock ? Rock : Block;
        }

        public static Transform Plant(Transform level, MapEdges.Course course, Colors colors, Action<Mesh> store)
        {
            var root = new GameObject("Edge").transform;
            root.SetParent(level, false);
            var stretches = new Dictionary<(int, int), Dictionary<MapEdge.Kind, List<Vector3>[]>>();
            foreach (MapEdge.Piece piece in MapEdge.Row(course.HalfX, course.HalfZ, course.KindAt, course.Seed))
            {
                var key = (Mathf.FloorToInt(piece.At.x / Stretch), Mathf.FloorToInt(piece.At.y / Stretch));
                if (!stretches.TryGetValue(key, out var kinds))
                    stretches[key] = kinds = new Dictionary<MapEdge.Kind, List<Vector3>[]>();
                if (!kinds.TryGetValue(piece.Kind, out List<Vector3>[] corners))
                    kinds[piece.Kind] = corners = new[] { new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };
                MapEdge.Shape(piece, corners);
            }

            var made = new List<UnityEngine.Object>();
            var paints = new Dictionary<Color, Material>();
            Material Paint(Color color)
            {
                if (!paints.TryGetValue(color, out Material material))
                {
                    paints[color] = material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    material.SetColor("_BaseColor", color);
                    made.Add(material);
                }
                return material;
            }

            foreach (var stretch in stretches)
            {
                var byMaterial = new Dictionary<Material, List<CombineInstance>>();
                foreach (var kind in stretch.Value)
                    for (int i = 0; i < 3; i++)
                    {
                        if (kind.Value[i].Count == 0)
                            continue;
                        var part = new Mesh { indexFormat = IndexFormat.UInt32 };
                        var triangles = new int[kind.Value[i].Count];
                        for (int k = 0; k < triangles.Length; k++)
                            triangles[k] = k;
                        part.SetVertices(kind.Value[i]);
                        part.SetTriangles(triangles, 0);
                        part.RecalculateNormals();
                        made.Add(part);
                        Material paint = Paint(colors.Of(kind.Key)[i]);
                        if (!byMaterial.TryGetValue(paint, out List<CombineInstance> list))
                            byMaterial[paint] = list = new List<CombineInstance>();
                        list.Add(new CombineInstance { mesh = part, transform = Matrix4x4.identity });
                    }
                Mesh mesh = SuburbsPalette.Flatten($"Chunk Edge {stretch.Key.Item1} {stretch.Key.Item2}", byMaterial);
                store(mesh);
                // "Chunk": the camera never hides it (OcclusionFader)
                var go = new GameObject(mesh.name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var shown = go.AddComponent<MeshRenderer>();
                shown.sharedMaterial = SuburbsPalette.Material;
                shown.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (UnityEngine.Object thing in made)
                UnityEngine.Object.DestroyImmediate(thing);
            return root;
        }
    }
}
