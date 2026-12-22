using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // Makes the generated map meshes small: equal vertices become one, positions are rounded to a millimeter (the zeros
    // behind it compress well in the APK) and only what the flat-colored Lit material reads is kept. The map builders use
    // Pack for everything they merge; the menu does the same to the mesh assets that exist already.
    public static class MeshShrinker
    {
        const float Grid = 1024f;

        static readonly string[] Folders = { "Assets/_Project/Art/Models" };

        [MenuItem("Dustline/Shrink Map Meshes")]
        public static void ShrinkAll()
        {
            long before = 0, after = 0;
            foreach (string path in AssetDatabase.FindAssets("t:Mesh", Folders).Select(AssetDatabase.GUIDToAssetPath).Distinct())
            {
                if (!path.EndsWith(".asset"))
                    continue;

                foreach (Mesh mesh in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>())
                {
                    before += mesh.vertexCount;
                    Pack(mesh);
                    after += mesh.vertexCount;
                    EditorUtility.SetDirty(mesh);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[MeshShrinker] {before} vertices, now {after}");
        }

        // Rewrites the mesh in place. Submeshes and what they look like stay.
        public static void Pack(Mesh mesh)
        {
            Vector3[] positions = mesh.vertices, normals = mesh.normals;
            Vector2[] uvs = mesh.uv;
            Color32[] colors = mesh.colors32;
            // more than the flat maps use: leave it alone
            if (positions.Length == 0 || normals.Length != positions.Length || colors.Length > 0 || mesh.boneWeights.Length > 0 || mesh.blendShapeCount > 0)
                return;

            bool hasUv = uvs.Length == positions.Length;
            var index = new Dictionary<Vertex, int>(positions.Length);
            var packed = new List<Vertex>(positions.Length);
            var triangles = new List<int>[mesh.subMeshCount];
            for (int s = 0; s < triangles.Length; s++)
            {
                if (mesh.GetTopology(s) != MeshTopology.Triangles)
                    return;

                int[] old = mesh.GetTriangles(s);
                var kept = triangles[s] = new List<int>(old.Length);
                for (int i = 0; i + 2 < old.Length; i += 3)
                {
                    int a = Add(old[i]), b = Add(old[i + 1]), c = Add(old[i + 2]);
                    // rounded to a line or a point
                    if (a == b || b == c || a == c)
                        continue;
                    kept.Add(a);
                    kept.Add(b);
                    kept.Add(c);
                }
            }

            int Add(int i)
            {
                Vector3 n = normals[i].normalized;
                var v = new Vertex
                {
                    Position = new Vector3(Round(positions[i].x), Round(positions[i].y), Round(positions[i].z)),
                    Look = new Look
                    {
                        NormalX = SNorm(n.x), NormalY = SNorm(n.y), NormalZ = SNorm(n.z),
                        U = hasUv ? Mathf.FloatToHalf(uvs[i].x) : (ushort)0, V = hasUv ? Mathf.FloatToHalf(uvs[i].y) : (ushort)0,
                    },
                };
                if (!index.TryGetValue(v, out int at))
                {
                    index[v] = at = packed.Count;
                    packed.Add(v);
                }

                return at;
            }

            mesh.Clear();
            mesh.indexFormat = packed.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertexBufferParams(packed.Count,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4, 1),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2, 1));
            // positions apart from the rest: like next to like compresses better
            mesh.SetVertexBufferData(packed.ConvertAll(v => v.Position), 0, 0, packed.Count, 0);
            mesh.SetVertexBufferData(packed.ConvertAll(v => v.Look), 0, 0, packed.Count, 1);
            mesh.subMeshCount = triangles.Length;
            for (int s = 0; s < triangles.Length; s++)
                mesh.SetTriangles(triangles[s], s);
            mesh.Optimize();
            mesh.RecalculateBounds();
        }

        static float Round(float v) => Mathf.Round(v * Grid) / Grid + 0f;

        static sbyte SNorm(float v) => (sbyte)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 127f);

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct Look
        {
            public sbyte NormalX, NormalY, NormalZ, NormalW;
            public ushort U, V;
        }

        struct Vertex : System.IEquatable<Vertex>
        {
            public Vector3 Position;
            public Look Look;

            public bool Equals(Vertex o) => Position.Equals(o.Position) && Look.NormalX == o.Look.NormalX && Look.NormalY == o.Look.NormalY &&
                                            Look.NormalZ == o.Look.NormalZ && Look.U == o.Look.U && Look.V == o.Look.V;
            public override bool Equals(object o) => o is Vertex v && Equals(v);
            public override int GetHashCode() => System.HashCode.Combine(Position, Look.NormalX, Look.NormalY, Look.NormalZ, Look.U, Look.V);
        }
    }
}
