using Dustline.Fx;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Enemies
{
    // A flat ring on the ground with an inner and an outer edge and, if wanted, a gap: the carousel and the sound of the
    // bell. It ends at the walls of the hall. One mesh, made anew while it grows.
    public sealed class BullnussBand
    {
        const int Steps = 72;
        const float Lift = 0.07f, Overlap = 0.4f;

        readonly GameObject root;
        readonly Mesh mesh;
        readonly Vector3[] points = new Vector3[Steps * 4];

        public BullnussBand(string name, Color color, float strength, float lift = 0f)
        {
            root = new GameObject(name);
            color.a = strength;
            var uv = new Vector2[points.Length];
            var normals = new Vector3[points.Length];
            var colors = new Color[points.Length];
            var triangles = new int[Steps * 6];
            for (int i = 0; i < points.Length; i++)
            {
                uv[i] = new Vector2(0.5f, 0.5f);
                normals[i] = Vector3.up;
                colors[i] = Color.white;
            }
            for (int i = 0; i < Steps; i++)
            {
                int v = i * 4, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            mesh = new Mesh { name = name, vertices = points, uv = uv, normals = normals, colors = colors, triangles = triangles };
            mesh.MarkDynamic();
            height = Lift + lift;
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = AbilityFx.Clear(color);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            root.SetActive(false);
        }

        readonly float height;

        // gapHalf 0: a whole ring. field: where the floor ends.
        public void Show(Vector3 centre, float inner, float outer, Rect field, float gap = 0f, float gapHalf = 0f)
        {
            if (root == null)
                return;
            const float Step = 360f / Steps;
            for (int i = 0; i < Steps; i++)
            {
                float from = i * Step, middle = from + Step * 0.5f;
                Vector3 a = PowdermanMath.Turned(Vector3.forward, from), b = PowdermanMath.Turned(Vector3.forward, from + Step);
                bool open = gapHalf > 0f && Mathf.Abs(Mathf.DeltaAngle(middle, gap)) <= gapHalf;
                float edge = BullnussMath.ToEdge(field, centre, PowdermanMath.Turned(Vector3.forward, middle), -Overlap);
                float near = open ? 0f : Mathf.Min(inner, edge), far = open ? 0f : Mathf.Min(outer, edge);
                int v = i * 4;
                points[v] = a * near;
                points[v + 1] = a * far;
                points[v + 2] = b * far;
                points[v + 3] = b * near;
            }
            mesh.vertices = points;
            mesh.RecalculateBounds();
            root.transform.position = centre + Vector3.up * height;
            if (!root.activeSelf)
                root.SetActive(true);
        }

        public void Hide()
        {
            if (root != null && root.activeSelf)
                root.SetActive(false);
        }

        public void Destroy()
        {
            if (root != null)
                Object.Destroy(root);
            if (mesh != null)
                Object.Destroy(mesh);
        }
    }
}
