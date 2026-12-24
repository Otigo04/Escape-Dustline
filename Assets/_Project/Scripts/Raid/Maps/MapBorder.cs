#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // What lies beyond the edge of a map, as far as the camera ever looks: ground that rises to a bank or falls into a ditch,
    // from meadow over undergrowth to the floor of a wood, and what grows and stands on it. The first row stands right at
    // the invisible wall, so that the player is always stopped by something he sees. A map says in MapBorders which
    // stretch of its edge is a wood, a bank, rocks, a fence, a wall or a hedge with a field behind it. Plain data, drawn by
    // MapBorderBuilder; nothing here collides.
    public static class MapBorder
    {
        // Own: the map has a fence or a wall of its own there, behind it begins the wood; Yard: the same, but with what lies
        // around at a works or a port
        public enum Style { None, Wood, Bank, Rocks, Fence, Wall, Hedge, Own, Yard }
        // Near: the ground of the map goes on; Edge: undergrowth; Floor: under the trees; Earth: a steep face; Field: plowed
        public enum Layer { Near, Edge, Floor, Earth, Field }
        // Street: closed by a road block; Path: by a gate; Free: rails and water, nothing stands there
        public enum WayKind { Street, Path, Free }

        // The camera sees no farther than this beyond the edge. The front of the first row stands this far before the wall:
        // the player's body stops at PlayerController.BodyRadius before it.
        public const float Reach = 25f, Front = 0.14f;
        // the camera looks to the north-east, 50 degrees down: a thing this much higher per meter hides who stands behind it
        const float LookDown = 1.19f;
        // on the camera side the first row stays below the player's chest
        public const float LowSide = 0.95f;
        const float Diagonal = 0.70710678f;
        // so far the edge of the raised ground dips into the ground of the map
        const float Under = 0.06f;
        // the sheets of the maps (paving, needles, verges) lie up to here; two surfaces in this range flicker
        const float Clear = 0.05f;
        public const float Sheets = 0.022f;

        public sealed class Way
        {
            public readonly Vector2[] Points;
            public readonly float HalfWidth;
            public readonly WayKind Kind;

            public Way(Vector2[] points, float halfWidth, WayKind kind)
            {
                Points = points;
                HalfWidth = halfWidth;
                Kind = kind;
            }

            public float DistanceTo(Vector2 p)
            {
                float best = float.MaxValue;
                for (int i = 1; i < Points.Length; i++)
                    best = Mathf.Min(best, Distance(p, Points[i - 1], Points[i]));
                return best;
            }
        }

        // from..to along the side (x on N and S, z on E and W)
        public readonly struct Stretch
        {
            public readonly char Side;
            public readonly float From, To;
            public readonly Style Style;

            public Stretch(char side, float from, float to, Style style)
            {
                Side = side;
                From = from;
                To = to;
                Style = style;
            }
        }

        public readonly struct Spot
        {
            public readonly string Piece;
            public readonly Vector3 At;
            public readonly float Yaw, Scale;
            // of the row that stops the player
            public readonly bool First;

            public Spot(string piece, Vector3 at, float yaw, float scale, bool first)
            {
                Piece = piece;
                At = at;
                Yaw = yaw;
                Scale = scale;
                First = first;
            }

            public MapBorderKit.Size Size => MapBorderKit.Sizes[Piece];
        }

        public sealed class Course
        {
            public string Scene, Name;
            public float HalfX, HalfZ;
            public int Seed;
            public Style Else = Style.Wood;
            public Stretch[] Stretches = Array.Empty<Stretch>();
            public Way[] Ways = Array.Empty<Way>();
            // tall trees and young ones, "Oak*3 Birch"
            public string Tall = "Oak*3 Beech*3 Birch*2 Spruce_A*2 Scots", Young = "Young_Leaf*2 Young_Spruce Sapling*2";
            public string Shrubs = "Hazel*3 Thorn*3 Bramble*3 Fern*3", Small = "Grass*6 Fern*3 Flowers";
            // 1: a tree every three meters
            public float Density = 1f;
            public string Yard = "Pallets*3 Scrap*3 Pipes*2", Boxes = "Container_A*3 Container_B*3 Container_C*2 Container_Stack*3";
            // above 0 where this course applies: meters to where something else begins (the sea, another course). There the
            // ground is level.
            public Func<Vector2, float> Own;
            // nothing grows or stands there
            public Func<Vector2, bool> Keep;
            // a part of the map that reaches out over the edge of this course: nothing may hide a player in there either
            public Rect? Annex;
            // the relief is this much of the usual one
            public float Relief = 1f;
            // above 0: the ground never falls below this, it lies over the ground the map has out there
            public float Lift;
            // behind a road block a fir lies across the road
            public bool Fallen = true;
            // The map has ground of its own out there, at 0: only what rises above it is drawn.
            public bool Over;
            // what the layers are painted with (a texture of Art/Textures/Ground and a tint), and the colors of the plants where
            // they differ from the kit: the role (leaf_l, rock ..) and the color
            public readonly Dictionary<Layer, (string texture, Color tint)> Grounds = new Dictionary<Layer, (string, Color)>
            {
                { Layer.Near, ("meadow", new Color(1f, 0.96f, 0.9f)) }, { Layer.Edge, ("undergrowth", new Color(0.95f, 0.95f, 0.9f)) }, { Layer.Floor, ("forest_floor", new Color(0.85f, 0.85f, 0.85f)) },
                { Layer.Earth, ("dirt", new Color(0.72f, 0.68f, 0.64f)) }, { Layer.Field, ("field", new Color(0.95f, 0.9f, 0.82f)) },
            };
            public readonly Dictionary<string, int> Tints = new Dictionary<string, int>();

            public bool Skip(Vector2 p) => Own != null && Own(p) <= 0f;

            // s: how far along the side, x on N and S, z on E and W
            public Style StyleAt(char side, float s)
            {
                foreach (Stretch stretch in Stretches)
                    if (stretch.Side == side && s >= stretch.From && s <= stretch.To)
                        return stretch.Style;
                return Else;
            }

            // the style of the nearest side
            public Style StyleAt(Vector2 p)
            {
                char side = SideOf(p);
                return StyleAt(side, side == 'N' || side == 'S' ? Mathf.Clamp(p.x, -HalfX, HalfX) : Mathf.Clamp(p.y, -HalfZ, HalfZ));
            }

            public char SideOf(Vector2 p)
            {
                float x = Mathf.Abs(p.x) - HalfX, z = Mathf.Abs(p.y) - HalfZ;
                return z >= x ? (p.y > 0f ? 'N' : 'S') : p.x > 0f ? 'E' : 'W';
            }

            public Vector2 EdgePoint(Vector2 p) => new Vector2(Mathf.Clamp(p.x, -HalfX, HalfX), Mathf.Clamp(p.y, -HalfZ, HalfZ));

            // meters beyond the edge, 0 inside
            public float Depth(Vector2 p) => (p - EdgePoint(p)).magnitude;

            // meters to the edge of the nearest way that leaves the map
            public float ToWay(Vector2 p, out Way nearest)
            {
                float best = float.MaxValue;
                nearest = null;
                foreach (Way way in Ways)
                {
                    float d = way.DistanceTo(p) - way.HalfWidth;
                    if (d < best)
                    {
                        best = d;
                        nearest = way;
                    }
                }
                return best;
            }

            public float ToWay(Vector2 p) => ToWay(p, out _);
        }

        // ----- ground -----

        // what the styles make of the ground: the height and where the wood begins
        static float Raise(Style style, float d, bool low)
        {
            switch (style)
            {
                case Style.Bank: return low ? -1.05f * Smooth(0.5f, 1.9f, d) + 0.75f * Smooth(3.2f, 6.5f, d) : 1.75f * Smooth(0.25f, 2.1f, d) + 0.05f * Mathf.Max(0f, d - 2f);
                case Style.Rocks: return low ? -0.7f * Smooth(0.8f, 3f, d) : 1.3f * Smooth(0.7f, 2.6f, d) + 0.06f * Mathf.Max(0f, d - 2.6f);
                case Style.Own: return 0.45f * Smooth(1f, 5f, d);
                case Style.Yard: return 0f;
                case Style.Wood: return low ? -0.35f * Smooth(1f, 4f, d) : 0.55f * Smooth(1f, 6f, d) + 0.03f * Mathf.Max(0f, d - 6f);
                default: return low ? -0.25f * Smooth(1.5f, 5f, d) : 0.35f * Smooth(4f, 12f, d);
            }
        }

        static float WoodFrom(Style style)
        {
            switch (style)
            {
                case Style.Bank: return 2.4f;
                case Style.Rocks: return 1.7f;
                case Style.Wood: return 1.1f;
                case Style.Hedge: return 16f;
                case Style.Own: return 3.2f;
                case Style.Yard: return 99f;
                default: return 6.5f;
            }
        }

        // The styles meet over a few meters, never in a step: the mean over five points of the edge. Beyond a corner of the map
        // the two sides turn into each other. of gets the style and whether it lies on the camera side (south and west).
        static float Blend(Course c, Vector2 p, Func<Style, bool, float> of)
        {
            float dx = Mathf.Abs(p.x) - c.HalfX, dz = Mathf.Abs(p.y) - c.HalfZ;
            char sideX = p.x > 0f ? 'E' : 'W', sideZ = p.y > 0f ? 'N' : 'S';
            if (dx > 0f && dz > 0f)
                return Mathf.Lerp(of(c.StyleAt(sideX, Mathf.Sign(p.y) * c.HalfZ), sideX == 'W'), of(c.StyleAt(sideZ, Mathf.Sign(p.x) * c.HalfX), sideZ == 'S'), Smooth(0f, 1f, dz / (dx + dz)));
            bool onZ = dz >= dx;
            char side = onZ ? sideZ : sideX;
            float s = onZ ? p.x : p.y, half = onZ ? c.HalfX : c.HalfZ, sum = 0f;
            for (int i = -2; i <= 2; i++)
                sum += of(c.StyleAt(side, Mathf.Clamp(s + i * 1.2f, -half, half)), side == 'W' || side == 'S');
            return sum / 5f;
        }

        public static float HeightAt(Course c, Vector2 p)
        {
            float d = c.Depth(p);
            if (d <= 0f)
                return 0f;
            float up = Blend(c, p, (style, low) => Raise(style, d, low)), rough = Blend(c, p, (style, _) => style == Style.Yard ? 0f : 1f);
            up += ((Noise(p, 5.5f, c.Seed) - 0.5f) * 0.55f * Smooth(1.2f, 4f, d) + (Noise(p, 1.9f, c.Seed + 3) - 0.5f) * 0.16f * Smooth(0.5f, 2f, d)) * rough;
            up *= c.Relief * Smooth(0.5f, 4.5f, c.ToWay(p));
            if (c.Own != null)
                up *= Smooth(0f, 4f, c.Own(p));
            return c.Lift > 0f ? Mathf.Max(up, 0f) + c.Lift * Smooth(0f, 0.6f, d) : up;
        }

        public static Vector3 NormalAt(Course c, Vector2 p)
        {
            const float Step = 0.4f;
            float x = HeightAt(c, p + new Vector2(Step, 0f)) - HeightAt(c, p - new Vector2(Step, 0f)), z = HeightAt(c, p + new Vector2(0f, Step)) - HeightAt(c, p - new Vector2(0f, Step));
            return new Vector3(-x, 2f * Step, -z).normalized;
        }

        // above 0: this point belongs to the layer; the layers are asked in this order, the rest is Near
        static readonly Layer[] layers = { Layer.Field, Layer.Earth, Layer.Floor, Layer.Edge };

        public static float Share(Course c, Vector2 p, Layer layer)
        {
            float d = c.Depth(p), way = c.ToWay(p), rough = (Noise(p, 3.4f, c.Seed + 11) - 0.5f) * 3f + (Noise(p, 1.1f, c.Seed + 12) - 0.5f) * 0.9f;
            float wood = Blend(c, p, (style, low) => WoodFrom(style));
            switch (layer)
            {
                case Layer.Field:
                {
                    if (c.StyleAt(p) != Style.Hedge)
                        return -1f;
                    // straight along the hedge, up to the wood
                    return Mathf.Min(Mathf.Min(d - 2.2f, wood - 3f - d), way - 2f);
                }
                case Layer.Earth:
                    return Mathf.Min(1.6f * (1f - NormalAt(c, p).y) - 0.24f + rough * 0.05f, way - 0.6f);
                case Layer.Floor:
                    return Mathf.Min(d - wood + rough * 0.8f, way - 1.4f + rough * 0.4f);
                default:
                    return Mathf.Min(d - Mathf.Max(0.35f, wood - 2.4f) + rough * 0.8f, way - 0.5f + rough * 0.3f);
            }
        }

        public readonly struct Corner
        {
            public readonly Vector2 At;
            readonly float[] shares;

            public Corner(Vector2 at, float[] shares)
            {
                At = at;
                this.shares = shares;
            }

            public float Share(int layer) => shares[layer];

            public static Corner Between(Corner a, Corner b, int layer)
            {
                float t = a.shares[layer] / (a.shares[layer] - b.shares[layer]);
                var mixed = new float[a.shares.Length];
                for (int i = 0; i < mixed.Length; i++)
                    mixed[i] = Mathf.Lerp(a.shares[i], b.shares[i], t);
                return new Corner(Vector2.Lerp(a.At, b.At, t), mixed);
            }
        }

        // The ground around the map, three corners a triangle, sorted by layer. One surface cut along the borders of the
        // layers: nothing lies on top of something else, so nothing flickers.
        public static Dictionary<Layer, List<Vector3>> Ground(Course c, float step = 1.2f)
        {
            float[] xs = Lines(c.HalfX, step), zs = Lines(c.HalfZ, step);
            var grid = new Corner[xs.Length, zs.Length];
            var known = new bool[xs.Length, zs.Length];
            var heights = new Dictionary<Vector2, float>();
            var result = new Dictionary<Layer, List<Vector3>>();
            Corner At(int i, int k)
            {
                if (known[i, k])
                    return grid[i, k];
                var p = new Vector2(xs[i], zs[k]);
                var shares = new float[layers.Length];
                for (int l = 0; l < layers.Length; l++)
                    shares[l] = Share(c, p, layers[l]);
                known[i, k] = true;
                heights[p] = c.Over ? HeightAt(c, p) - Under : OffTheSheets(HeightAt(c, p));
                return grid[i, k] = new Corner(p, shares);
            }

            float Rise(int i, int k) => heights[At(i, k).At] + (c.Over ? Under : 0f);

            void Put(Layer layer, List<Corner> shape, Vector2 a, Vector2 b, Vector2 d)
            {
                if (shape.Count < 3)
                    return;
                if (!result.TryGetValue(layer, out List<Vector3> list))
                    result[layer] = list = new List<Vector3>();
                // on the plane of the whole triangle: the cut pieces join without a gap
                float ha = heights[a], hb = heights[b], hd = heights[d], area = Cross(b - a, d - a);
                Vector3 Lift(Vector2 p) => new Vector3(p.x, ha + (hb - ha) * Cross(p - a, d - a) / area + (hd - ha) * Cross(b - a, p - a) / area, p.y);
                List<Vector3> points = shape.ConvertAll(s => Lift(s.At));
                if (c.Over)
                    points = Above(points, Sheets);
                Vector2 On(int i) => new Vector2(points[i].x - points[0].x, points[i].z - points[0].z);
                for (int i = 2; i < points.Count; i++)
                    if (Mathf.Abs(Cross(On(i - 1), On(i))) >= 1e-5f)
                        list.AddRange(new[] { points[0], points[i - 1], points[i] });
            }

            for (int i = 1; i < xs.Length; i++)
                for (int k = 1; k < zs.Length; k++)
                {
                    var middle = new Vector2((xs[i - 1] + xs[i]) * 0.5f, (zs[k - 1] + zs[k]) * 0.5f);
                    float d = c.Depth(middle);
                    if (d <= 0f || d > Reach + 4f || c.Skip(middle))
                        continue;
                    // where it does not rise above the ground of the map it would only flicker with it
                    if (c.Over && Mathf.Max(Rise(i - 1, k - 1), Rise(i - 1, k), Rise(i, k), Rise(i, k - 1)) < Under)
                        continue;
                    Corner a = At(i - 1, k - 1), b = At(i - 1, k), e = At(i, k), f = At(i, k - 1);
                    foreach (var (p, q, r) in (i + k) % 2 == 0 ? new[] { (a, b, e), (a, e, f) } : new[] { (a, b, f), (b, e, f) })
                    {
                        var rest = new List<Corner> { p, q, r };
                        for (int l = 0; l < layers.Length && rest.Count > 2; l++)
                        {
                            Split(rest, l, out List<Corner> inside, out rest);
                            Put(layers[l], inside, p.At, q.At, r.At);
                        }
                        Put(Layer.Near, rest, p.At, q.At, r.At);
                    }
                }
            return result;
        }

        // The part of a flat shape over a height: where the map has ground of its own, the border begins just above it. Going
        // through it the two would flicker along the whole line.
        static List<Vector3> Above(List<Vector3> shape, float height)
        {
            var kept = new List<Vector3>();
            for (int i = 0; i < shape.Count; i++)
            {
                Vector3 a = shape[i], b = shape[(i + 1) % shape.Count];
                if (a.y >= height)
                    kept.Add(a);
                if (a.y >= height != b.y >= height)
                    kept.Add(Vector3.Lerp(a, b, (height - a.y) / (b.y - a.y)));
            }
            return kept;
        }

        // No corner of the border lies in the thin range where the verges and needles of a map reach out over it, so it crosses
        // them on a short line and does not run along with them for a meter.
        public static float OffTheSheets(float height) => height >= Clear ? height : height >= Clear * 0.5f ? Clear : Mathf.Min(height, 0f);

        static void Split(List<Corner> shape, int layer, out List<Corner> inside, out List<Corner> outside)
        {
            inside = new List<Corner>();
            outside = new List<Corner>();
            for (int i = 0; i < shape.Count; i++)
            {
                Corner a = shape[i], b = shape[(i + 1) % shape.Count];
                bool aIn = a.Share(layer) > 0f, bIn = b.Share(layer) > 0f;
                (aIn ? inside : outside).Add(a);
                if (aIn == bIn)
                    continue;
                Corner cut = Corner.Between(a, b, layer);
                inside.Add(cut);
                outside.Add(cut);
            }
        }

        // from beyond the edge to beyond the edge, with a line exactly on both edges
        static float[] Lines(float half, float step)
        {
            var list = new List<float>();
            int outside = Mathf.CeilToInt((Reach + 4f) / step);
            for (int i = outside; i > 0; i--)
                list.Add(-half - i * step);
            int inside = Mathf.CeilToInt(2f * half / step);
            for (int i = 0; i <= inside; i++)
                list.Add(Mathf.Lerp(-half, half, i / (float)inside));
            for (int i = 1; i <= outside; i++)
                list.Add(half + i * step);
            return list.ToArray();
        }

        // ----- plants and what else stands there -----

        public const string Root = "Edge", FarRow = "Forest";

        // The far rows are merged without a fade: they stand outside and HighestAt keeps each of them below the look of the
        // camera at a player, so they never come between the two (MapBorderTests.Things_StayBelowTheLookOfTheCamera).
        public static bool IsFarRow(Renderer r) => r.name.StartsWith(FarRow + " ") && r.transform.parent != null && r.transform.parent.name == Root;

        // How high something may be at p without hiding a player who stands on the map: along the look of the camera, from p
        // to the first place he can stand on.
        public static float HighestAt(Course c, Vector2 p)
        {
            float map = HighestAt(Rect.MinMaxRect(-c.HalfX, -c.HalfZ, c.HalfX, c.HalfZ), p);
            return c.Annex.HasValue ? Mathf.Min(map, HighestAt(c.Annex.Value, p)) : map;
        }

        static float HighestAt(Rect area, Vector2 p)
        {
            float near = 0f, far = float.MaxValue;
            for (int axis = 0; axis < 2; axis++)
            {
                near = Mathf.Max(near, (area.min[axis] - p[axis]) / Diagonal);
                far = Mathf.Min(far, (area.max[axis] - p[axis]) / Diagonal);
            }
            return near >= far ? float.MaxValue : 0.8f + near * LookDown;
        }

        static readonly (char side, Vector2 along, Vector2 outward)[] sides =
        {
            ('N', Vector2.right, Vector2.up), ('S', Vector2.right, Vector2.down), ('E', Vector2.up, Vector2.right), ('W', Vector2.up, Vector2.left)
        };

        sealed class Planter
        {
            public readonly Course Course;
            public readonly List<Spot> Spots = new List<Spot>();
            readonly System.Random random;
            // what stands already: place and the room it takes
            readonly Dictionary<(int, int), List<(Vector2 at, float room)>> taken = new Dictionary<(int, int), List<(Vector2, float)>>();
            string last = "";

            public Planter(Course course)
            {
                Course = course;
                random = new System.Random(course.Seed);
            }

            public float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);

            public string Pick(string from)
            {
                string[] parts = from.Split(' ');
                int sum = 0;
                foreach (string part in parts)
                    sum += Weight(part);
                // never the same twice in a row where there is a choice
                for (int tries = 0; ; tries++)
                {
                    int roll = random.Next(sum);
                    foreach (string part in parts)
                    {
                        roll -= Weight(part);
                        if (roll >= 0)
                            continue;
                        string name = part.Split('*')[0];
                        if (name == last && tries < 3)
                            break;
                        return last = name;
                    }
                }
            }

            static int Weight(string part)
            {
                int star = part.IndexOf('*');
                return star < 0 ? 1 : int.Parse(part.Substring(star + 1));
            }

            static (int, int) Cell(Vector2 p) => (Mathf.FloorToInt(p.x / 4f), Mathf.FloorToInt(p.y / 4f));

            public bool Free(Vector2 p, float room)
            {
                (int x, int z) = Cell(p);
                for (int i = -1; i <= 1; i++)
                    for (int k = -1; k <= 1; k++)
                        if (taken.TryGetValue((x + i, z + k), out var list))
                            foreach (var (at, other) in list)
                                if ((at - p).sqrMagnitude < (room + other) * (room + other))
                                    return false;
                return true;
            }

            public void Take(Vector2 p, float room)
            {
                if (!taken.TryGetValue(Cell(p), out var list))
                    taken[Cell(p)] = list = new List<(Vector2, float)>();
                list.Add((p, room));
            }

            public void Put(string piece, Vector2 p, float yaw, float scale, bool first, float sink = 0.04f) =>
                Spots.Add(new Spot(piece, new Vector3(p.x, HeightAt(Course, p) - sink, p.y), yaw, scale, first));
        }

        // The first row of a style: what it is made of, on the far and on the camera side. Pieces with a run (fence, wall) stand
        // end to end, the others overlap a little and stand unevenly.
        static string FirstOf(Style style, bool low)
        {
            switch (style)
            {
                case Style.Bank: return low ? "Bramble*3 Fence_Broken Rock_A Thorn*2 Rock_B" : "Rock_A*2 Rock_B Roots Bramble*3 Thorn*2 Hazel Log Stump";
                case Style.Rocks: return low ? "Rock_A*3 Rock_B*3 Bramble*2 Thorn" : "Outcrop*4 Rock_A*2 Rock_B Thorn Bramble";
                case Style.Fence: return "Fence*4 Fence_Broken";
                case Style.Wall: return "Wall";
                case Style.Hedge: return "Thorn*4 Hazel*3";
                default: return low ? "Bramble*3 Thorn*3 Rock_A Log Hazel*2" : "Hazel*3 Thorn*2 Bramble*2 Young_Spruce Log Rock_A Sapling";
            }
        }

        static bool Runs(string piece) => piece.StartsWith("Fence") || piece == "Wall" || piece == "Gate" || piece == "Block";

        public static List<Spot> Plant(Course c)
        {
            var p = new Planter(c);
            foreach (var (side, along, outward) in sides)
                FirstRow(p, side, along, outward);
            Stack(p);
            // from the largest to the smallest: each takes the room the ones before left
            Scatter(p, 2.75f / Mathf.Sqrt(c.Density), 1.35f, Tall);
            Scatter(p, 1.7f, 0.75f, Young);
            Scatter(p, 1.25f, 0.62f, Shrub);
            Scatter(p, 0.85f, 0.34f, Small);
            return p.Spots;
        }

        static void FirstRow(Planter p, char side, Vector2 along, Vector2 outward)
        {
            Course c = p.Course;
            bool wide = along.x > 0.5f, low = outward.x + outward.y < 0f;
            float half = wide ? c.HalfX : c.HalfZ, edge = wide ? c.HalfZ : c.HalfX;
            // local -z looks to the map
            float yaw = Mathf.Atan2(outward.x, outward.y) * Mathf.Rad2Deg;
            float s = -half - 0.6f;
            string before = "";
            Vector2 On(float at, float depth) => outward * (edge + depth) + along * at;
            bool Closed(float at, out Way way) => c.ToWay(On(at, 0.4f), out way) < 0.15f;

            while (s < half + 0.6f)
            {
                Vector2 here = On(s, 0.4f);
                if (c.Skip(here))
                {
                    s += 0.4f;
                    continue;
                }
                if (Closed(s, out Way way))
                {
                    float end = s;
                    while (end < half + 0.6f && Closed(end, out Way other) && other == way)
                        end += 0.1f;
                    if (way.Kind != WayKind.Free)
                        CloseWay(p, way, s, end, On, yaw);
                    s = end + 0.05f;
                    continue;
                }
                Style style = c.StyleAt(side, Mathf.Clamp(s, -half, half));
                if (style == Style.None || style == Style.Own || style == Style.Yard)
                {
                    s += 0.4f;
                    continue;
                }
                float free = 0f;
                while (free < 3f && s + free < half + 0.6f && !Closed(s + free, out _) && c.StyleAt(side, Mathf.Clamp(s + free, -half, half)) == style)
                    free += 0.1f;

                string piece = p.Pick(FirstOf(style, low));
                // what stands behind it was picked in between
                for (int i = 0; i < 4 && piece == before; i++)
                    piece = p.Pick(FirstOf(style, low));
                before = piece;
                MapBorderKit.Size size = MapBorderKit.Sizes[piece];
                if (Runs(piece))
                {
                    // the last one before a gap is a little shorter, never a hole
                    float scale = Mathf.Clamp(free < size.Wide * 2f ? free / (size.Wide * 2f) : 1f, 0.55f, 1f);
                    if (low)
                        scale = Mathf.Min(scale, LowSide / size.High * 1.12f);
                    float half2 = (size.Wide - 0.06f) * scale;
                    p.Put(piece, On(s + half2, size.Front * scale - Front), yaw, scale, true);
                    p.Take(On(s + half2, 0.3f), 0.9f);
                    if (piece != "Wall" && p.Next(0f, 1f) < 0.55f)
                        p.Put(p.Next(0f, 1f) < 0.6f ? "Grass" : "Flowers", On(s + p.Next(0f, half2 * 2f), 0.45f), p.Next(0f, 360f), p.Next(0.8f, 1.1f), true);
                    s += half2 * 2f;
                    continue;
                }
                else
                {
                    float scale = p.Next(0.85f, 1.12f);
                    if (low)
                        scale = Mathf.Min(scale, LowSide / size.High * p.Next(0.86f, 1f));
                    float reach = size.Wide * scale, turn = yaw + (piece == "Log" || piece == "Outcrop" || piece == "Roots" ? p.Next(-5f, 5f) : p.Next(-14f, 14f));
                    float deep = Mathf.Max(size.Front, size.Wide * 0.35f) * scale + reach * 0.12f;
                    float at = s + reach * 0.8f;
                    // roots hang down the face of the bank
                    p.Put(piece, On(at, piece == "Roots" ? 1f : deep - Front), turn, scale, true, 0.05f);
                    p.Take(On(at, deep * 0.7f), Mathf.Min(0.95f, reach * 0.7f));
                    // a low thing before the bank or before the wood gets company behind it
                    if (size.High * scale < 0.8f || p.Next(0f, 1f) < 0.45f)
                    {
                        string second = p.Pick(low ? "Bramble*2 Thorn*2 Fern" : "Hazel*3 Thorn*2 Sapling Fern Young_Leaf");
                        MapBorderKit.Size other = MapBorderKit.Sizes[second];
                        float big = p.Next(0.85f, 1.15f), depth = deep * 2f + other.Front * 0.45f + p.Next(0f, 0.3f);
                        if (low)
                            big = Mathf.Min(big, (HighestAt(c, On(at, depth)) - 0.2f) / other.High);
                        if (big > 0.45f && !c.Skip(On(at, depth)) && c.ToWay(On(at, depth)) > other.Wide * big * 0.7f)
                        {
                            p.Put(second, On(at + p.Next(-0.4f, 0.4f), depth), p.Next(0f, 360f), big, false);
                            p.Take(On(at, depth), 0.6f);
                        }
                    }
                    s += reach * 1.56f;
                }
            }
        }

        // A road leaves the map: concrete blocks across it and, behind them, a barrier and a fallen tree. A path ends at a gate.
        static void CloseWay(Planter p, Way way, float from, float to, Func<float, float, Vector2> on, float yaw)
        {
            float width = to - from, middle = (from + to) * 0.5f;
            if (way.Kind == WayKind.Path)
            {
                MapBorderKit.Size gate = MapBorderKit.Sizes["Gate"];
                float scale = Mathf.Clamp(width / (gate.Wide * 2f), 0.6f, 1.15f), left = width - gate.Wide * 2f * scale;
                p.Put("Gate", on(middle, 0.12f), yaw, scale, true);
                // what the gate leaves open, stones close
                if (left > 0.15f)
                    foreach (float sign in new[] { -1f, 1f })
                        p.Put("Rock_A", on(middle + sign * (gate.Wide * scale + left * 0.25f), 0.45f), yaw + 90f + sign * 20f, Mathf.Clamp(left * 0.45f, 0.6f, 1f), true);
                return;
            }
            MapBorderKit.Size block = MapBorderKit.Sizes["Block"];
            int n = Mathf.Max(1, Mathf.CeilToInt(width / (block.Wide * 2f + 0.25f)));
            float room = width / n;
            for (int i = 0; i < n; i++)
                p.Put("Block", on(from + room * (i + 0.5f), 0.32f + (i % 2) * 0.1f), yaw + p.Next(-4f, 4f), Mathf.Min(1.1f, room / (block.Wide * 2f)), true);
            p.Put("Barrier", on(middle + p.Next(-0.5f, 0.5f), 1.5f), yaw + p.Next(-9f, 9f), 1f, false);
            p.Take(on(middle, 1.5f), 1.2f);
            if (p.Course.Fallen)
                p.Put("Tree_Down", on(middle + p.Next(-0.4f, 0.4f), 6f), yaw + p.Next(8f, 20f) * (p.Next(0f, 1f) < 0.5f ? -1f : 1f), Mathf.Clamp(width / 5.6f, 0.9f, 1.35f), false);
        }

        // Boxes in rows along the fence of a yard, with lanes between them, never higher than the player can be seen over.
        static void Stack(Planter p)
        {
            Course c = p.Course;
            foreach (var (side, along, outward) in sides)
            {
                bool wide = along.x > 0.5f;
                float half = wide ? c.HalfX : c.HalfZ, edge = wide ? c.HalfZ : c.HalfX, yaw = wide ? 0f : 90f;
                for (int row = 0; row < 6; row++)
                    for (float s = -half - (row > 0 ? Reach * 0.6f : 0f); s < half + Reach * 0.6f; s += 6.6f)
                    {
                        // two rows back to back, then a lane
                        float depth = 3.4f + row * 2.75f + row / 2 * 2.6f;
                        Vector2 at = outward * (edge + depth) + along * (s + 3.3f);
                        if (c.StyleAt(side, Mathf.Clamp(s + 3.3f, -half, half)) != Style.Yard || c.SideOf(at) != side || c.Skip(at) || c.Keep != null && c.Keep(at) || c.ToWay(at) < 4f)
                            continue;
                        // whole groups are missing, elsewhere something small lies
                        if (Noise(at, 11f, c.Seed + 31) < 0.42f || p.Next(0f, 1f) < 0.12f)
                            continue;
                        string piece = p.Pick(c.Boxes);
                        float allowed = Mathf.Min(HighestAt(c, at + along * 3f), HighestAt(c, at - along * 3f)) - 1f;
                        if (MapBorderKit.Sizes[piece].High > allowed)
                            piece = p.Pick("Container_A Container_B Container_C");
                        if (MapBorderKit.Sizes[piece].High > allowed || !p.Free(at, 1.3f))
                            continue;
                        p.Put(piece, at + outward * p.Next(-0.12f, 0.12f), yaw + p.Next(-1.6f, 1.6f) + (p.Next(0f, 1f) < 0.5f ? 180f : 0f), 1f, false, 0f);
                        foreach (float d in new[] { -2.2f, 0f, 2.2f })
                            p.Take(at + along * d, 1.35f);
                    }
            }
            Scatter(p, 3.4f, 1.2f, (planter, at, depth, wood, style, allowed) =>
            {
                if (style == Style.Yard && depth > 1.6f && planter.Next(0f, 1f) < 0.4f && c.ToWay(at) > 1.6f)
                    Grow(planter, planter.Pick(c.Yard), at, 0.85f, 1.15f, allowed, 1.3f, 0.6f);
            });
        }

        delegate void Sower(Planter p, Vector2 at, float depth, float wood, Style style, float allowed);

        static void Scatter(Planter p, float spacing, float jitter, Sower sow)
        {
            Course c = p.Course;
            int nx = Mathf.CeilToInt((c.HalfX + Reach) / spacing), nz = Mathf.CeilToInt((c.HalfZ + Reach) / spacing);
            for (int i = -nx; i <= nx; i++)
                for (int k = -nz; k <= nz; k++)
                {
                    // every second line half a step on: no rows to be seen
                    var at = new Vector2((i + (k & 1) * 0.5f) * spacing + p.Next(-jitter, jitter) * 0.8f, k * spacing + p.Next(-jitter, jitter) * 0.8f);
                    float depth = c.Depth(at);
                    // the camera looks to the north-east: there it sees less far, in the south and west the crowns stick up into the picture
                    if (depth < 0.7f || depth > (at.x > c.HalfX || at.y > c.HalfZ ? 18f : 21f) || c.Skip(at) || c.Keep != null && c.Keep(at))
                        continue;
                    Style style = c.StyleAt(at);
                    if (style == Style.None)
                        continue;
                    float wood = depth - Blend(c, at, (s, low) => WoodFrom(s)) + (Noise(at, 3.4f, c.Seed + 11) - 0.5f) * 2f;
                    sow(p, at, depth, wood, style, HighestAt(c, at) - HeightAt(c, at));
                }
        }

        // Trees of a kind stand together: the noise chooses, not only the die.
        static void Tall(Planter p, Vector2 at, float depth, float wood, Style style, float allowed)
        {
            Course c = p.Course;
            bool alone = wood < 0.6f && (style == Style.Wall || style == Style.Fence || style == Style.Yard) && depth > 2.5f && p.Next(0f, 1f) < (style == Style.Yard ? 0.05f : 0.1f);
            if (wood < 0.6f && !alone || c.ToWay(at) < 1.9f || p.Next(0f, 1f) < 0.08f)
                return;
            string[] kinds = c.Tall.Split(' ');
            string group = kinds[Mathf.Clamp((int)(Noise(at, 9f, c.Seed + 21) * kinds.Length), 0, kinds.Length - 1)].Split('*')[0];
            string piece = p.Next(0f, 1f) < 0.45f ? group : p.Pick(c.Tall);
            Grow(p, piece, at, 0.78f, 1.22f, allowed, 0.95f, 0.62f);
        }

        static void Young(Planter p, Vector2 at, float depth, float wood, Style style, float allowed)
        {
            if (wood < -1.2f || p.Next(0f, 1f) > (wood < 4f ? 0.5f : 0.2f) || p.Course.ToWay(at) < 0.9f)
                return;
            Grow(p, p.Pick(p.Course.Young), at, 0.75f, 1.35f, allowed, 0.62f, 0.55f);
        }

        static void Shrub(Planter p, Vector2 at, float depth, float wood, Style style, float allowed)
        {
            float chance = wood < -2f ? 0.05f : wood < 3f ? 0.55f : Hidden(p, at, depth) ? 0.06f : 0.22f;
            if (InField(style, depth, wood) || p.Next(0f, 1f) > chance || p.Course.ToWay(at) < 0.7f)
                return;
            float roll = p.Next(0f, 1f);
            string piece = roll < 0.05f ? "Stump" : roll < 0.12f ? "Rock_A" : roll < 0.16f ? "Rock_B" : roll < 0.19f ? "Log" : p.Pick(p.Course.Shrubs);
            Grow(p, piece, at, 0.7f, 1.15f, allowed, 0.6f, 0.45f);
        }

        static void Small(Planter p, Vector2 at, float depth, float wood, Style style, float allowed)
        {
            float chance = style == Style.Yard ? 0.09f : wood < -1f ? 0.3f : wood < 3f ? 0.34f : Hidden(p, at, depth) ? 0.05f : 0.15f;
            if (InField(style, depth, wood) || p.Next(0f, 1f) > chance || p.Course.ToWay(at) < 0.25f)
                return;
            // reeds stand in the ditch
            bool wet = style == Style.Bank && HeightAt(p.Course, at) < -0.7f;
            Grow(p, wet && p.Next(0f, 1f) < 0.7f ? "Reed" : p.Pick(p.Course.Small), at, 0.75f, 1.3f, allowed, 0.32f, 0.4f);
        }

        // under the crowns of the camera side nothing of the ground is seen
        static bool Hidden(Planter p, Vector2 at, float depth) => depth > 6.5f && at.x < p.Course.HalfX && at.y < p.Course.HalfZ;

        static bool InField(Style style, float depth, float wood) => style == Style.Hedge && depth > 2f && wood < -3f;

        static void Grow(Planter p, string piece, Vector2 at, float from, float to, float allowed, float room, float least)
        {
            MapBorderKit.Size size = MapBorderKit.Sizes[piece];
            // the crown to both sides of the look counts too, or it hides him beside the trunk
            var beside = new Vector2(Diagonal, -Diagonal) * size.Radius * 0.9f;
            Course c = p.Course;
            allowed = Mathf.Min(allowed, Mathf.Min(HighestAt(c, at + beside), HighestAt(c, at - beside)));
            float scale = Mathf.Min(p.Next(from, to), (allowed - size.Radius * 0.7f) / size.High);
            if (scale < least || !p.Free(at, room))
                return;
            p.Put(piece, at, p.Next(0f, 360f), scale, false, 0.08f);
            p.Take(at, room);
        }

        // ----- help -----

        static float Smooth(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        // 0 to 1, soft hills about size meters wide, the same on every machine
        public static float Noise(Vector2 p, float size, int seed)
        {
            float x = p.x / size, z = p.y / size;
            int i = Mathf.FloorToInt(x), k = Mathf.FloorToInt(z);
            float u = Smooth(0f, 1f, x - i), v = Smooth(0f, 1f, z - k);
            return Mathf.Lerp(Mathf.Lerp(Dice(i, k, seed), Dice(i + 1, k, seed), u), Mathf.Lerp(Dice(i, k + 1, seed), Dice(i + 1, k + 1, seed), u), v);
        }

        static float Dice(int x, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + z * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        public static float Distance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 way = b - a;
            float t = way.sqrMagnitude < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, way) / way.sqrMagnitude);
            return Vector2.Distance(p, a + way * t);
        }

        // A road that leaves the map goes on as far as the camera sees: its last leg runs straight on.
        public static Vector2[] Onward(Vector2[] points, float halfX, float halfZ)
        {
            var list = new List<Vector2>(points);
            bool Leaves(Vector2 p) => Mathf.Abs(p.x) > halfX - 0.5f || Mathf.Abs(p.y) > halfZ - 0.5f;
            Vector2 On(Vector2 last, Vector2 before)
            {
                Vector2 way = (last - before).normalized;
                Vector2 p = last;
                while (Mathf.Max(Mathf.Abs(p.x) - halfX, Mathf.Abs(p.y) - halfZ) < Reach + 4f)
                    p += way;
                return p;
            }
            int n = points.Length;
            void Run(Vector2 last, Vector2 before, int place)
            {
                Vector2 end = On(last, before);
                if (Leaves(last) && end != last)
                    list.Insert(place, end);
            }
            Run(points[n - 1], points[n - 2], n);
            Run(points[0], points[1], 0);
            return list.ToArray();
        }
    }
}
#endif
