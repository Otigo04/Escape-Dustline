using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Remembers the true outline of everything the builder puts down (the convex hull of its vertices seen from above, and
    // its height), so no thing is ever placed inside another one. The circles of IndustrialDresser keep the ways open, this
    // here keeps the pictures clean. Report lists what still cuts into something, IndustrialBuilder adds it to its notes.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class IndustrialSpace
    {
        // what stays flatter is a mark on the floor, not a thing
        const float Flat = 0.07f;
        // deeper than this is a cut somebody sees
        const float Seen = 0.03f;

        public sealed class Shape
        {
            public string Name;
            // parts of one thing (a story, a wall with its pipes) may touch each other
            public string Group;
            public bool Structure;
            public Vector2[] Hull;
            public Rect Box;
            public float Low, High;
        }

        // open below: only their collision boxes stand on the ground
        static readonly HashSet<string> Open = new HashSet<string> { "Pipe_Bridge_S", "Bus_Shelter", "Bike_Shed" };

        static readonly List<Shape> shapes = new List<Shape>();
        static readonly List<Shape> marks = new List<Shape>();
        static readonly List<Shape> patches = new List<Shape>();
        static readonly Dictionary<IndustrialKit.Model, Vector3[]> outlines = new Dictionary<IndustrialKit.Model, Vector3[]>();

        public static int Count => shapes.Count;

        public static void Begin()
        {
            shapes.Clear();
            marks.Clear();
            patches.Clear();
            outlines.Clear();
        }

        // ----- shapes -----

        public static Shape Of(string name, Rect area, float low, float high) => Make(name, new[]
        {
            new Vector2(area.xMin, area.yMin), new Vector2(area.xMax, area.yMin), new Vector2(area.xMax, area.yMax), new Vector2(area.xMin, area.yMax),
        }, low, high);

        public static Shape Of(string name, IEnumerable<Vector3> points)
        {
            Vector3[] all = points.ToArray();
            return all.Length == 0 ? null : Make(name, Hull(all.Select(p => new Vector2(p.x, p.z))), all.Min(p => p.y), all.Max(p => p.y));
        }

        // Everything a fitted model covers when it stands at a place.
        public static List<Shape> Of(string piece, IndustrialKit.Fit fit, Vector3 at, float yaw, bool flip)
        {
            Matrix4x4 place = Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
            var found = new List<Shape>();
            foreach (Matrix4x4 m in fit.Placements(flip))
                found.AddRange(Of(piece, fit.Model, place * m));
            return found;
        }

        public static List<Shape> Of(string piece, IndustrialKit.Model model, Matrix4x4 at)
        {
            if (Open.Contains(piece) && model.Boxes.Count > 0)
                return model.Boxes.Select(b => Box(piece, at * b)).ToList();
            if (!outlines.TryGetValue(model, out Vector3[] points))
                outlines[model] = points = Outline(model);
            return new List<Shape> { Of(piece, points.Select(p => at.MultiplyPoint3x4(p))) };
        }

        // the unit cube through a matrix
        public static Shape Box(string name, Matrix4x4 box) => Of(name, Corners.Select(c => box.MultiplyPoint3x4(c)));

        static readonly Vector3[] Corners = Enumerable.Range(0, 8).Select(i => new Vector3((i & 1) - 0.5f, (i >> 1 & 1) - 0.5f, (i >> 2 & 1) - 0.5f)).ToArray();

        // the hull points of a model at its lowest and its highest level, in its own space
        static Vector3[] Outline(IndustrialKit.Model model)
        {
            var all = new List<Vector3>();
            foreach (IndustrialKit.Part part in model.Parts)
            {
                Vector3[] vertices = part.Mesh.vertices;
                foreach (int index in part.Mesh.GetIndices(part.Sub).Distinct())
                    all.Add(part.Local.MultiplyPoint3x4(vertices[index]));
            }
            float low = all.Min(p => p.y), high = all.Max(p => p.y);
            Vector2[] hull = Hull(all.Select(p => new Vector2(p.x, p.z)));
            return hull.Select(h => new Vector3(h.x, low, h.y)).Concat(hull.Select(h => new Vector3(h.x, high, h.y))).ToArray();
        }

        // an object of the scene, all that is seen of it
        public static Shape OfObject(string name, GameObject go) => Of(name, go.GetComponentsInChildren<MeshFilter>()
            .Where(f => f.sharedMesh != null && f.GetComponent<MeshRenderer>() is { enabled: true })
            .SelectMany(f => f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v))));

        static Shape Make(string name, Vector2[] hull, float low, float high) => new Shape
        {
            Name = name, Hull = hull, Low = low, High = high,
            Box = Rect.MinMaxRect(hull.Min(p => p.x), hull.Min(p => p.y), hull.Max(p => p.x), hull.Max(p => p.y)),
        };

        // Andrew's monotone chain
        static Vector2[] Hull(IEnumerable<Vector2> points)
        {
            Vector2[] p = points.Distinct().OrderBy(q => q.x).ThenBy(q => q.y).ToArray();
            if (p.Length < 3)
                return p;
            var hull = new List<Vector2>();
            foreach (bool back in new[] { false, true })
            {
                int start = hull.Count;
                foreach (Vector2 q in back ? p.Reverse() : p)
                {
                    while (hull.Count >= start + 2 && Cross(hull[hull.Count - 1] - hull[hull.Count - 2], q - hull[hull.Count - 1]) <= 0f)
                        hull.RemoveAt(hull.Count - 1);
                    hull.Add(q);
                }
                hull.RemoveAt(hull.Count - 1);
            }
            return hull.ToArray();
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        // ----- the register -----

        public static void Add(Shape shape, string group = null, bool structure = false)
        {
            if (shape == null || shape.High - shape.Low < Flat)
                return;
            shape.Group = group;
            shape.Structure = structure;
            shapes.Add(shape);
        }

        public static void Add(IEnumerable<Shape> all, string group = null, bool structure = false)
        {
            foreach (Shape shape in all)
                Add(shape, group, structure);
        }

        // Does it stay `gap` away from everything that stands there already?
        public static bool Fits(IEnumerable<Shape> thing, float gap = 0.04f)
        {
            foreach (Shape a in thing)
                foreach (Shape b in shapes)
                    if (Meet(a, b, -gap))
                        return false;
            return true;
        }

        // The shortest way out for a thing that does not fit, up to `reach` metres. Zero when it fits, null without one.
        public static Vector2? WayOut(IReadOnlyList<Shape> thing, float reach, System.Func<Vector2, bool> allowed = null, float gap = 0.04f)
        {
            if (Fits(thing, gap))
                return Vector2.zero;
            for (float far = 0.1f; far <= reach; far += 0.1f)
                for (int i = 0; i < 16; i++)
                {
                    float angle = i * Mathf.PI / 8f;
                    Vector2 by = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * far;
                    if ((allowed == null || allowed(by)) && Fits(thing.Select(s => Moved(s, by)), gap))
                        return by;
                }
            return null;
        }

        static Shape Moved(Shape s, Vector2 by) => Make(s.Name, s.Hull.Select(p => p + by).ToArray(), s.Low, s.High);

        // Ground that keeps its own look: no stain on rails and drains.
        public static void KeepClean(Rect area) => marks.Add(Of("clean", area, 0f, 0f));

        // A stain lies free on the floor: not on another one (at the same height it would flicker), not half below a machine
        // or a wall, where it looks cut off. Kept when it fits.
        public static bool Mark(Shape mark)
        {
            foreach (Shape other in marks)
                if (Mathf.Abs(other.Low - mark.Low) < 1f && other.Box.Overlaps(mark.Box) && Depth(mark.Hull, other.Hull) > 0f)
                    return false;
            foreach (Shape thing in shapes)
                if (thing.Low < mark.High + 0.6f && thing.High > mark.Low && thing.Box.Overlaps(mark.Box) && Depth(mark.Hull, thing.Hull) > 0f)
                    return false;
            marks.Add(mark);
            return true;
        }

        static bool Meet(Shape a, Shape b, float deeper)
        {
            if (Mathf.Min(a.High, b.High) - Mathf.Max(a.Low, b.Low) < 0.03f)
                return false;
            if (a.Box.xMin - b.Box.xMax > -deeper || b.Box.xMin - a.Box.xMax > -deeper || a.Box.yMin - b.Box.yMax > -deeper || b.Box.yMin - a.Box.yMax > -deeper)
                return false;
            return Depth(a.Hull, b.Hull) > deeper;
        }

        // How deep two outlines cut into each other, negative: how far apart they are at least (separating axes).
        public static float Depth(Vector2[] a, Vector2[] b)
        {
            float least = float.MaxValue;
            foreach (Vector2[] of in new[] { a, b })
                for (int i = 0; i < of.Length; i++)
                {
                    Vector2 edge = of[(i + 1) % of.Length] - of[i];
                    if (edge.sqrMagnitude < 1e-8f)
                        continue;
                    var axis = new Vector2(edge.y, -edge.x).normalized;
                    float minA = float.MaxValue, maxA = float.MinValue, minB = float.MaxValue, maxB = float.MinValue;
                    foreach (Vector2 p in a)
                    {
                        float d = Vector2.Dot(p, axis);
                        minA = Mathf.Min(minA, d);
                        maxA = Mathf.Max(maxA, d);
                    }
                    foreach (Vector2 p in b)
                    {
                        float d = Vector2.Dot(p, axis);
                        minB = Mathf.Min(minB, d);
                        maxB = Mathf.Max(maxB, d);
                    }
                    least = Mathf.Min(least, Mathf.Min(maxA - minB, maxB - minA));
                }
            return least;
        }

        // Another covering of the ground: may run below things, but not over another patch.
        public static bool Patch(Shape patch)
        {
            foreach (Shape other in patches)
                if (other.Box.Overlaps(patch.Box) && Depth(patch.Hull, other.Hull) > 0f)
                    return false;
            patches.Add(patch);
            return true;
        }

        // Every pair that cuts into each other, the worst first. Parts of the building among themselves do not count.
        public static List<string> Report()
        {
            var found = new List<(float depth, string text)>();
            for (int i = 0; i < shapes.Count; i++)
                for (int k = i + 1; k < shapes.Count; k++)
                {
                    Shape a = shapes[i], b = shapes[k];
                    if (a.Structure && b.Structure || a.Group != null && a.Group == b.Group || !Meet(a, b, Seen))
                        continue;
                    Vector2 at = Rect.MinMaxRect(Mathf.Max(a.Box.xMin, b.Box.xMin), Mathf.Max(a.Box.yMin, b.Box.yMin), Mathf.Min(a.Box.xMax, b.Box.xMax), Mathf.Min(a.Box.yMax, b.Box.yMax)).center;
                    float depth = Depth(a.Hull, b.Hull);
                    found.Add((depth, $"{a.Name} in {b.Name} {depth:0.00} m at {at.x:0.0} {at.y:0.0} height {Mathf.Max(a.Low, b.Low):0.0}"));
                }
            return found.OrderByDescending(f => f.depth).Select(f => f.text).ToList();
        }
    }
}
