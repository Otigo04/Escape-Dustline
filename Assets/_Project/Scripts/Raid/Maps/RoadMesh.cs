using UnityEngine;

namespace Dustline.Raid
{
    // A flat band along a line of points, as plain mesh data (y = 0, facing up). Two vertices per point, mitered at the
    // corners so the band keeps its width on both legs; very sharp corners are capped at twice the width.
    public static class RoadMesh
    {
        public static void Strip(Vector2[] points, float width, out Vector3[] vertices, out int[] triangles)
        {
            int n = points.Length;
            vertices = new Vector3[n * 2];
            triangles = new int[(n - 1) * 6];
            float half = width * 0.5f;

            for (int i = 0; i < n; i++)
            {
                Vector2 into = i > 0 ? (points[i] - points[i - 1]).normalized : (points[1] - points[0]).normalized;
                Vector2 outOf = i < n - 1 ? (points[i + 1] - points[i]).normalized : into;
                Vector2 tangent = (into + outOf).normalized;
                if (tangent.sqrMagnitude < 1e-6f)
                    tangent = outOf;

                Vector2 side = new Vector2(-tangent.y, tangent.x);
                Vector2 legSide = new Vector2(-outOf.y, outOf.x);
                float reach = Mathf.Min(half / Mathf.Max(Vector2.Dot(side, legSide), 0.01f), width * 2f);

                Vector2 left = points[i] + side * reach, right = points[i] - side * reach;
                vertices[i * 2] = new Vector3(left.x, 0f, left.y);
                vertices[i * 2 + 1] = new Vector3(right.x, 0f, right.y);
            }

            for (int i = 0; i < n - 1; i++)
            {
                int l = i * 2, r = i * 2 + 1, nl = i * 2 + 2, nr = i * 2 + 3, k = i * 6;
                triangles[k] = l;
                triangles[k + 1] = nl;
                triangles[k + 2] = r;
                triangles[k + 3] = r;
                triangles[k + 4] = nl;
                triangles[k + 5] = nr;
            }
        }
    }
}
