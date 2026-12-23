using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The geometry of a dirt track as plain numbers: a line of points becomes a curve, the curve a band without gaps that
    // may be cut away where paved ground begins. y is always 0, all triangles face up. Used by CheckpointTracks.
    public static class TrackMesh
    {
        public const float Step = 1f;
        // a corner of the plan is rounded from this far before it to this far behind it
        const float Round = 3f;

        // Three corners per triangle, clockwise seen from above.
        public sealed class Surface
        {
            public readonly List<Vector2> Corners = new List<Vector2>();
            public int Triangles => Corners.Count / 3;

            public void Add(Vector2 a, Vector2 b, Vector2 c)
            {
                float turn = Cross(b - a, c - a);
                if (Mathf.Abs(turn) < 1e-5f)
                    return;
                Corners.Add(a);
                Corners.Add(turn < 0f ? b : c);
                Corners.Add(turn < 0f ? c : b);
            }

            public void Fan(IList<Vector2> polygon)
            {
                for (int i = 2; i < polygon.Count; i++)
                    Add(polygon[0], polygon[i - 1], polygon[i]);
            }

            public void Disc(Vector2 at, float radius, int corners)
            {
                var ring = new Vector2[corners];
                for (int i = 0; i < corners; i++)
                    ring[i] = at + new Vector2(Mathf.Cos(i * Mathf.PI * 2f / corners), Mathf.Sin(i * Mathf.PI * 2f / corners)) * radius;
                Fan(ring);
            }
        }

        public static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        // the same number between 0 and 1 for the same place, on every machine
        public static float Chance(int seed, int i)
        {
            unchecked
            {
                uint h = (uint)seed * 374761393u + (uint)i * 668265263u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        // The corners become curves, then points a Step apart. First and last point stay.
        public static Vector2[] Curve(IList<Vector2> points)
        {
            var fine = new List<Vector2> { points[0] };
            for (int i = 1; i < points.Count - 1; i++)
            {
                Vector2 before = points[i - 1] - points[i], after = points[i + 1] - points[i];
                Vector2 from = points[i] + before.normalized * Mathf.Min(Round, before.magnitude * 0.48f), to = points[i] + after.normalized * Mathf.Min(Round, after.magnitude * 0.48f);
                for (int k = 0; k <= 10; k++)
                {
                    float t = k / 10f;
                    fine.Add(Vector2.Lerp(Vector2.Lerp(from, points[i], t), Vector2.Lerp(points[i], to, t), t));
                }
            }
            fine.Add(points[points.Count - 1]);

            float length = Length(fine);
            int steps = Mathf.Max(2, Mathf.RoundToInt(length / Step)), at = 1;
            var line = new Vector2[steps + 1];
            float passed = 0f;
            line[0] = fine[0];
            for (int i = 1; i < steps; i++)
            {
                float want = length * i / steps;
                while (at < fine.Count - 1 && passed + (fine[at] - fine[at - 1]).magnitude < want)
                {
                    passed += (fine[at] - fine[at - 1]).magnitude;
                    at++;
                }
                line[i] = Vector2.MoveTowards(fine[at - 1], fine[at], want - passed);
            }
            line[steps] = fine[fine.Count - 1];
            return line;
        }

        public static float Length(IList<Vector2> line)
        {
            float length = 0f;
            for (int i = 1; i < line.Count; i++)
                length += (line[i] - line[i - 1]).magnitude;
            return length;
        }

        public static Vector2 Along(Vector2[] line, int i) => (line[Mathf.Min(i + 1, line.Length - 1)] - line[Mathf.Max(i - 1, 0)]).normalized;

        // The point off meters to the left of the line. On the inside of a tight bend it comes closer, so nothing folds over.
        public static Vector2 Beside(Vector2[] line, int i, float off)
        {
            Vector2 way = Along(line, i);
            // the neighbours count too: what comes closer there must not cross over here
            for (int k = Mathf.Max(1, i - 1); k <= Mathf.Min(line.Length - 2, i + 1); k++)
            {
                Vector2 a = line[k] - line[k - 1], b = line[k + 1] - line[k];
                float bend = 2f * Cross(a, b) / Mathf.Max(1e-5f, a.magnitude * b.magnitude * (a + b).magnitude);
                if (bend * off > 0.6f)
                    off = 0.6f / bend;
            }
            return line[i] + new Vector2(-way.y, way.x) * off;
        }

        // The nearest point on the line.
        public static Vector2 Nearest(IList<Vector2> line, Vector2 p)
        {
            Vector2 best = line[0];
            for (int i = 1; i < line.Count; i++)
            {
                Vector2 a = line[i - 1], d = line[i] - a;
                Vector2 q = a + d * (d.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude));
                if ((q - p).sqrMagnitude < (best - p).sqrMagnitude)
                    best = q;
            }
            return best;
        }

        // A band between left[i] and right[i] (meters beside the line, left is positive), without what lies in one of the holes
        // (convex, any direction).
        public static void Band(Surface into, Vector2[] line, float[] left, float[] right, IList<Vector2[]> holes)
        {
            for (int i = 1; i < line.Length; i++)
            {
                if (left[i - 1] - right[i - 1] < 0.02f && left[i] - right[i] < 0.02f)
                    continue;
                Vector2 a = Beside(line, i - 1, left[i - 1]), b = Beside(line, i, left[i]), c = Beside(line, i, right[i]), d = Beside(line, i - 1, right[i - 1]);
                Cut(into, new[] { a, b, c }, holes, 0);
                Cut(into, new[] { a, c, d }, holes, 0);
            }
        }

        // what is left of a convex shape outside of the holes
        public static void Cut(Surface into, IList<Vector2> shape, IList<Vector2[]> holes, int from)
        {
            for (int h = from; holes != null && h < holes.Count; h++)
            {
                Vector2[] hole = holes[h];
                if (Apart(shape, hole))
                    continue;
                float turn = Mathf.Sign(Cross(hole[1] - hole[0], hole[2] - hole[1]));
                IList<Vector2> rest = shape;
                for (int k = 0; k < hole.Length && rest.Count > 2; k++)
                {
                    Vector2 a = hole[k], side = (hole[(k + 1) % hole.Length] - a) * turn;
                    // left of the side is inside of the hole
                    List<Vector2> outside = Half(rest, a, -side);
                    if (outside.Count > 2)
                        Cut(into, outside, holes, h + 1);
                    rest = Half(rest, a, side);
                }
                return;
            }
            into.Fan(shape);
        }

        static bool Apart(IList<Vector2> a, IList<Vector2> b)
        {
            Rect p = Bounds(a), q = Bounds(b);
            return p.xMax <= q.xMin || q.xMax <= p.xMin || p.yMax <= q.yMin || q.yMax <= p.yMin;
        }

        static Rect Bounds(IList<Vector2> points)
        {
            Vector2 low = points[0], high = points[0];
            foreach (Vector2 p in points)
            {
                low = Vector2.Min(low, p);
                high = Vector2.Max(high, p);
            }
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        // the part of a convex shape left of the line through a
        static List<Vector2> Half(IList<Vector2> shape, Vector2 a, Vector2 way)
        {
            var kept = new List<Vector2>();
            for (int i = 0; i < shape.Count; i++)
            {
                Vector2 p = shape[i], q = shape[(i + 1) % shape.Count];
                float sp = Cross(way, p - a), sq = Cross(way, q - a);
                if (sp >= 0f)
                    kept.Add(p);
                if (sp > 0f && sq < 0f || sp < 0f && sq > 0f)
                    kept.Add(Vector2.Lerp(p, q, sp / (sp - sq)));
            }
            return kept;
        }
    }
}
