using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // A flat band along a line of points, as plain mesh data (y = 0, facing up). Two vertices per point, mitered at the
    // corners so the band keeps its width on both legs; very sharp corners are capped at twice the width.
    // Also round band ends, discs (turning circles) and the raised sidewalk beside a street.
    public static class RoadMesh
    {
        const int CapSegments = 8;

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

        // The band with a half disc on the chosen ends, so it never ends as a blunt rectangle (where a path meets a
        // square, a yard or another road).
        public static void Strip(Vector2[] points, float width, bool roundStart, bool roundEnd, out Vector3[] vertices, out int[] triangles)
        {
            Strip(points, width, out vertices, out triangles);
            var v = new List<Vector3>(vertices);
            var t = new List<int>(triangles);
            int n = points.Length;
            if (roundStart)
                HalfDisc(v, t, points[0], (points[0] - points[1]).normalized, width * 0.5f);
            if (roundEnd)
                HalfDisc(v, t, points[n - 1], (points[n - 1] - points[n - 2]).normalized, width * 0.5f);
            vertices = v.ToArray();
            triangles = t.ToArray();
        }

        // a fan of triangles from the centre, bulging towards outward
        static void HalfDisc(List<Vector3> v, List<int> t, Vector2 center, Vector2 outward, float radius)
        {
            int c = v.Count;
            v.Add(new Vector3(center.x, 0f, center.y));
            Vector2 side = new Vector2(-outward.y, outward.x);
            for (int i = 0; i <= CapSegments; i++)
            {
                float a = Mathf.PI * i / CapSegments;
                Vector2 p = center + (side * Mathf.Cos(a) + outward * Mathf.Sin(a)) * radius;
                v.Add(new Vector3(p.x, 0f, p.y));
            }

            for (int i = 0; i < CapSegments; i++)
                AddUp(v, t, c, c + 1 + i, c + 2 + i);
        }

        // a full disc (the asphalt of a turning circle), facing up
        public static void Disc(Vector2 center, float radius, int segments, out Vector3[] vertices, out int[] triangles)
        {
            var v = new List<Vector3> { new Vector3(center.x, 0f, center.y) };
            var t = new List<int>();
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.PI * 2f * i / segments;
                v.Add(new Vector3(center.x + Mathf.Cos(a) * radius, 0f, center.y + Mathf.Sin(a) * radius));
            }

            for (int i = 0; i < segments; i++)
                AddUp(v, t, 0, 1 + i, 1 + (i + 1) % segments);
            vertices = v.ToArray();
            triangles = t.ToArray();
        }

        // a ring between two radii (the curb around a turning circle), facing up
        public static void Ring(Vector2 center, float inner, float outer, int segments, out Vector3[] vertices, out int[] triangles)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.PI * 2f * i / segments;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v.Add(new Vector3(center.x, 0f, center.y) + dir * inner);
                v.Add(new Vector3(center.x, 0f, center.y) + dir * outer);
            }

            for (int i = 0; i < segments; i++)
            {
                int a0 = i * 2, a1 = i * 2 + 1, b0 = (i + 1) % segments * 2, b1 = b0 + 1;
                AddUp(v, t, a0, a1, b1);
                AddUp(v, t, a0, b1, b0);
            }

            vertices = v.ToArray();
            triangles = t.ToArray();
        }

        // adds the triangle so it faces up (clockwise seen from above, Unity's front face)
        static void AddUp(List<Vector3> v, List<int> t, int a, int b, int c)
        {
            Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            t.Add(a);
            if (n.y >= 0f)
            {
                t.Add(b);
                t.Add(c);
            }
            else
            {
                t.Add(c);
                t.Add(b);
            }
        }

        // The raised sidewalk on both sides of a road with a sidewalk: the paved top at Road.SidewalkTop from the
        // carriageway edge out to OuterHalfWidth, the curb face down to the carriageway and the outer face down to the
        // ground. Cut into pieces of about step meters; a piece is left out where it would lie on another road's
        // carriageway, in a turning circle or on a patch (square, yard). Empty for a road without a raised sidewalk.
        public static void Sidewalk(SuburbsLayout.Road road, IList<SuburbsLayout.Road> all, IList<Rect> skip, float step,
            out Vector3[] vertices, out int[] triangles)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            if (road.HasRaisedSidewalk)
            {
                List<(Vector2 point, Vector2 side)> line = Resample(road.Points, step);
                float h = SuburbsLayout.Road.SidewalkTop, inner = road.HalfWidth, outer = road.OuterHalfWidth;
                foreach (float sign in new[] { 1f, -1f })
                {
                    for (int i = 0; i < line.Count - 1; i++)
                    {
                        var (a, sa) = line[i];
                        var (b, sb) = line[i + 1];
                        Vector2 ai = a + sa * sign * inner, ao = a + sa * sign * outer, bi = b + sb * sign * inner, bo = b + sb * sign * outer;
                        if (Skipped(road, all, skip, ai, ao, bi, bo))
                            continue;
                        Quad(v, t, Lift(ai, h), Lift(ao, h), Lift(bo, h), Lift(bi, h), Vector3.up);
                        // the curb face looks to the carriageway, the outer face away from it
                        Vector3 toRoad = new Vector3(-sa.x * sign, 0f, -sa.y * sign);
                        Quad(v, t, Lift(ai, 0f), Lift(ai, h), Lift(bi, h), Lift(bi, 0f), toRoad);
                        Quad(v, t, Lift(ao, 0f), Lift(ao, h), Lift(bo, h), Lift(bo, 0f), -toRoad);
                    }
                }
            }

            vertices = v.ToArray();
            triangles = t.ToArray();
        }

        static Vector3 Lift(Vector2 p, float y) => new Vector3(p.x, y, p.y);

        static bool Skipped(SuburbsLayout.Road road, IList<SuburbsLayout.Road> all, IList<Rect> skip, params Vector2[] corners)
        {
            foreach (Vector2 c in corners)
            {
                foreach (SuburbsLayout.Road other in all)
                    if (other != road && other.DistanceTo(c) < other.HalfWidth + 0.05f)
                        return true;
                if (RoadEnds.InTurningCircle(all, c))
                    return true;
                if (skip != null)
                    foreach (Rect r in skip)
                        if (r.Contains(c))
                            return true;
            }

            return false;
        }

        // four corners in order around the quad, two triangles facing `facing`
        static void Quad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
        {
            int k = v.Count;
            v.Add(a);
            v.Add(b);
            v.Add(c);
            v.Add(d);
            bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), facing) < 0f;
            if (flip)
                t.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
            else
                t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        }

        // points about step apart along the line (every corner kept), each with its mitered side direction (left)
        static List<(Vector2, Vector2)> Resample(Vector2[] points, float step)
        {
            var list = new List<(Vector2, Vector2)>();
            int n = points.Length;
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 a = points[i], b = points[i + 1];
                Vector2 dir = (b - a).normalized;
                Vector2 legSide = new Vector2(-dir.y, dir.x);
                int pieces = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / step));
                for (int k = 0; k < pieces; k++)
                    list.Add((Vector2.Lerp(a, b, (float)k / pieces), k == 0 ? Miter(points, i) : legSide));
            }

            list.Add((points[n - 1], Miter(points, n - 1)));
            return list;
        }

        // the side direction at a corner, scaled so the band keeps its width on both legs (as in Strip)
        static Vector2 Miter(Vector2[] points, int i)
        {
            int n = points.Length;
            Vector2 into = i > 0 ? (points[i] - points[i - 1]).normalized : (points[1] - points[0]).normalized;
            Vector2 outOf = i < n - 1 ? (points[i + 1] - points[i]).normalized : into;
            Vector2 tangent = (into + outOf).normalized;
            if (tangent.sqrMagnitude < 1e-6f)
                tangent = outOf;
            Vector2 side = new Vector2(-tangent.y, tangent.x);
            Vector2 legSide = new Vector2(-outOf.y, outOf.x);
            return side * Mathf.Min(1f / Mathf.Max(Vector2.Dot(side, legSide), 0.01f), 2f);
        }
    }
}
