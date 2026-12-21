using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // The sagging wires between the power poles of the dressing (Pole_Power, in the order they were placed): one thin
    // mesh for the whole map, no collider, no shadow.
    public static class PowerLines
    {
        const float LongestSpan = 32f, WireHeight = 6.15f, Arm = 0.7f, Sag = 0.7f, Thickness = 0.05f;
        const int Steps = 8;

        public static int Build(Transform level, List<PropSpot> spots, System.Action<Mesh> store)
        {
            PropSpot[] poles = spots.Where(s => s.Piece == "Pole_Power").ToArray();
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            int spans = 0;
            for (int i = 1; i < poles.Length; i++)
            {
                if (Vector3.Distance(poles[i - 1].Position, poles[i].Position) > LongestSpan)
                    continue;
                spans++;
                foreach (float side in new[] { -Arm, Arm })
                    Wire(End(poles[i - 1], side), End(poles[i], side), vertices, triangles);
            }

            if (spans == 0)
                return 0;
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(Enumerable.Repeat(Vector3.up, vertices.Count).ToList());
            mesh.SetTriangles(triangles, 0);
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", new Color(0.12f, 0.12f, 0.13f));
            Mesh merged = SuburbsPalette.Flatten("Chunk Power Lines", new Dictionary<Material, List<CombineInstance>>
            {
                [material] = new List<CombineInstance> { new CombineInstance { mesh = mesh, transform = Matrix4x4.identity } },
            });
            store(merged);
            Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(material);

            var go = new GameObject(merged.name);
            go.transform.SetParent(level, false);
            go.AddComponent<MeshFilter>().sharedMesh = merged;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = SuburbsPalette.Material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return spans;
        }

        static Vector3 End(PropSpot pole, float side) =>
            pole.Position + Quaternion.Euler(0f, pole.Yaw, 0f) * new Vector3(side, 0f, 0f) + Vector3.up * WireHeight;

        // a flat ribbon, visible from above
        static void Wire(Vector3 from, Vector3 to, List<Vector3> vertices, List<int> triangles)
        {
            Vector3 across = Vector3.Cross(Vector3.up, (to - from).normalized) * Thickness * 0.5f;
            for (int i = 0; i <= Steps; i++)
            {
                float t = i / (float)Steps;
                Vector3 p = Vector3.Lerp(from, to, t) + Vector3.down * (Sag * 4f * t * (1f - t));
                vertices.Add(p - across);
                vertices.Add(p + across);
                if (i == 0)
                    continue;
                int n = vertices.Count - 4;
                triangles.AddRange(new[] { n, n + 2, n + 3, n, n + 3, n + 1 });
            }
        }
    }
}
