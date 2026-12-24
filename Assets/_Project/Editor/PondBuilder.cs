using System;
using System.Collections.Generic;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // Lays a pond (Pond) into the ground: a muddy bank, the water and its darker middle, and the boxes that keep people out,
    // along the same shore. All sheets are named "Ground ...", so the OcclusionFader leaves them alone.
    public static class PondBuilder
    {
        const int Corners = 72;

        public static void Build(Transform level, Pond pond, float height, Material bank, Material water, Material deep, Action<Mesh> store)
        {
            foreach (Rect r in pond.Strips(0.5f))
            {
                GameObject box = SuburbsGeometry.Slab(level, "pond", r.center.x, r.center.y, r.width, r.height, 0.8f, water);
                UnityEngine.Object.DestroyImmediate(box.GetComponent<MeshRenderer>());
                UnityEngine.Object.DestroyImmediate(box.GetComponent<MeshFilter>());
            }
            Sheet("Ground Pond Bank", a => pond.Shore(a, pond.BankAt(a)), height - 0.003f, bank);
            Sheet("Ground Water", a => pond.Shore(a, 0f), height, water);
            Sheet("Ground Water Deep", a => pond.Shore(a, -Pond.Shallow - 0.3f * Mathf.Sin(a * 3f + 2f)), height + 0.003f, deep);

            void Sheet(string name, Func<float, Vector2> edge, float y, Material material)
            {
                var v = new Vector3[Corners + 1];
                var n = new Vector3[Corners + 1];
                var t = new List<int>();
                v[0] = new Vector3(pond.Area.center.x, 0f, pond.Area.center.y);
                n[0] = Vector3.up;
                for (int i = 0; i < Corners; i++)
                {
                    Vector2 p = edge(i * Mathf.PI * 2f / Corners);
                    v[i + 1] = new Vector3(p.x, 0f, p.y);
                    n[i + 1] = Vector3.up;
                    t.AddRange(new[] { 0, 1 + (i + 1) % Corners, 1 + i });
                }
                var mesh = new Mesh { name = name, vertices = v, triangles = t.ToArray(), normals = n };
                mesh.RecalculateBounds();
                store(mesh);
                var go = new GameObject(name);
                go.transform.SetParent(level, false);
                go.transform.localPosition = new Vector3(0f, y, 0f);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var shown = go.AddComponent<MeshRenderer>();
                shown.sharedMaterial = material;
                shown.shadowCastingMode = ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            }
        }

        // An uneven bank along a straight edge of land, from a to b, laid flat a little above the water. first: how far from
        // the edge the water would begin; out_: to the water.
        public static void Bank(Vector2 a, Vector2 b, Vector2 out_, float first, List<Vector3> vertices, List<int> triangles)
        {
            float length = (b - a).magnitude;
            Vector2 way = (b - a) / length;
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / 1.2f));
            int v = vertices.Count;
            for (int i = 0; i <= steps; i++)
            {
                float s = length * i / steps;
                Vector2 p = a + way * s;
                // the same wave wherever two pieces meet
                float reach = Pond.Tongue(p.x * way.x + p.y * way.y);
                Vector2 near = p + out_ * (first - 0.4f), far = p + out_ * (first + reach);
                vertices.Add(new Vector3(near.x, 0f, near.y));
                vertices.Add(new Vector3(far.x, 0f, far.y));
            }
            bool up = Vector3.Cross(new Vector3(way.x, 0f, way.y), new Vector3(out_.x, 0f, out_.y)).y > 0f;
            for (int i = 0; i < steps; i++)
            {
                int k = v + i * 2;
                triangles.AddRange(up ? new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 } : new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 });
            }
        }
    }
}
