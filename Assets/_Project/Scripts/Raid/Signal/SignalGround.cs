using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dustline.Raid
{
    // The ground of Signal Mountain worked out from SignalPlan: the flat levels with holes for ramps and lake, the bare faces
    // below their borders, and which rock stands in front of them. Plain data, so it can be checked and drawn without a scene.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SignalGround
    {
        // the models of the faces are this wide and stand this far out on the lower level
        public const float FaceWidth = 6f, FaceDepth = 2f;
        // nobody falls, jumps or is thrown off: a thin wall above the border (sight and shots end at a storey anyway)
        public const float GuardHeight = 3f, GuardDepth = 0.4f;
        const float CliffTop = World.Storeys.Height - 0.6f, RailStep = 2f;
        const float H = SignalPlan.Half, Up = World.Storeys.Height;

        public sealed class Surface
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<int> Triangles = new List<int>();

            // a convex piece, clockwise seen from where it is looked at
            public void Add(IReadOnlyList<Vector3> points)
            {
                int from = Vertices.Count;
                Vertices.AddRange(points);
                for (int i = 2; i < points.Count; i++)
                    Triangles.AddRange(new[] { from, from + i - 1, from + i });
            }
        }

        public readonly struct Placed
        {
            public readonly string Piece;
            public readonly Vector3 Position;
            public readonly float Yaw;
            public readonly Vector3 Scale;

            public Placed(string piece, Vector3 position, float yaw, Vector3 scale)
            {
                Piece = piece;
                Position = position;
                Yaw = yaw;
                Scale = scale;
            }
        }

        // A box that blocks, turned around y.
        public readonly struct Solid
        {
            public readonly string Name;
            public readonly Vector3 Center, Size;
            public readonly float Yaw;

            public Solid(string name, Vector3 center, Vector3 size, float yaw)
            {
                Name = name;
                Center = center;
                Size = size;
                Yaw = yaw;
            }
        }

        // The ground a ramp takes, x and z.
        public static Rect Below(SignalPlan.Ramp r) => r.AlongX
            ? new Rect(r.From, r.Across - r.Width * 0.5f, SignalPlan.Ramp.Length, r.Width)
            : new Rect(r.Across - r.Width * 0.5f, r.From, r.Width, SignalPlan.Ramp.Length);

        // The parts of a convex piece outside a rectangle.
        static IEnumerable<List<Vector2>> Without(List<Vector2> piece, Rect hole)
        {
            var rest = piece;
            foreach (var (normal, limit) in new[] { (Vector2.left, -hole.xMin), (Vector2.right, hole.xMax), (Vector2.down, -hole.yMin), (Vector2.up, hole.yMax) })
            {
                List<Vector2> outside = Cut(rest, -normal, -limit);
                if (Area(outside) > 0.001f)
                    yield return outside;
                rest = Cut(rest, normal, limit);
                if (Area(rest) <= 0.001f)
                    yield break;
            }
        }

        // the part where normal * p <= limit
        static List<Vector2> Cut(List<Vector2> piece, Vector2 normal, float limit)
        {
            var kept = new List<Vector2>();
            for (int i = 0; i < piece.Count; i++)
            {
                Vector2 a = piece[i], b = piece[(i + 1) % piece.Count];
                float da = Vector2.Dot(a, normal) - limit, db = Vector2.Dot(b, normal) - limit;
                if (da <= 0f)
                    kept.Add(a);
                if (da < 0f && db > 0f || da > 0f && db < 0f)
                    kept.Add(Vector2.Lerp(a, b, da / (da - db)));
            }
            return kept;
        }

        static float Area(List<Vector2> piece)
        {
            float sum = 0f;
            for (int i = 0; i < piece.Count; i++)
            {
                Vector2 a = piece[i], b = piece[(i + 1) % piece.Count];
                sum += a.x * b.y - b.x * a.y;
            }
            return Mathf.Abs(sum) * 0.5f;
        }

        // One flat surface per level, at its height.
        public static Surface Level(int level)
        {
            var surface = new Surface();
            float[] xs = SignalPlan.Edges.SelectMany(e => e.Select(p => p.x)).Append(-H).Append(H).Distinct().OrderBy(x => x).ToArray();
            var holes = SignalPlan.Ramps.Select(Below).ToList();
            holes.Add(SignalLayout.LakeBox);
            for (int i = 1; i < xs.Length; i++)
            {
                float a = xs[i - 1], b = xs[i];
                // just inside of the strip, an edge may begin or end at its side
                float Line(int edge, float x)
                {
                    float left = SignalPlan.EdgeAt(edge, a + 0.001f), right = SignalPlan.EdgeAt(edge, b - 0.001f);
                    return Mathf.Clamp(x == a ? left : right, -H, H);
                }
                float lowA = level == 0 ? -H : Line(level - 1, a), lowB = level == 0 ? -H : Line(level - 1, b);
                float highA = level == SignalPlan.Levels - 1 ? H : Line(level, a), highB = level == SignalPlan.Levels - 1 ? H : Line(level, b);
                var pieces = new List<List<Vector2>> { new List<Vector2> { new Vector2(a, lowA), new Vector2(a, highA), new Vector2(b, highB), new Vector2(b, lowB) } };
                if (Area(pieces[0]) < 0.001f)
                    continue;
                foreach (Rect hole in holes)
                    pieces = pieces.SelectMany(p => Without(p, hole)).ToList();
                foreach (List<Vector2> piece in pieces)
                    surface.Add(piece.Select(p => new Vector3(p.x, level * Up, p.y)).ToList());
            }
            return surface;
        }

        // The slopes, seen and walked on.
        public static Surface Slopes()
        {
            var surface = new Surface();
            foreach (SignalPlan.Ramp r in SignalPlan.Ramps)
            {
                Vector3 side = (r.AlongX ? Vector3.back : Vector3.right) * (r.Width * 0.5f), foot = r.At(0f), top = r.At(SignalPlan.Ramp.Length);
                surface.Add(new[] { foot - side, top - side, top + side, foot + side });
            }
            return surface;
        }

        // Bare rock below every border and beside the ramps, behind the models.
        public static Surface Faces()
        {
            var surface = new Surface();
            void Wall(Vector3 a, Vector3 b, float lowA, float lowB, float highA, float highB)
            {
                // both sides: nobody has to know which one is the open one
                var quad = new[] { new Vector3(a.x, lowA, a.z), new Vector3(a.x, highA, a.z), new Vector3(b.x, highB, b.z), new Vector3(b.x, lowB, b.z) };
                surface.Add(quad);
                surface.Add(quad.Reverse().ToArray());
            }

            foreach (bool east in new[] { true, false })
                foreach (var (at, level) in Steps(east).Skip(1))
                    Wall(east ? new Vector3(H, 0f, at) : new Vector3(at, 0f, H), east ? new Vector3(H + Beyond, 0f, at) : new Vector3(at, 0f, H + Beyond), (level - 1) * Up, (level - 1) * Up, level * Up, level * Up);
            foreach (var run in Runs(0f))
                Wall(run.a, run.b, run.a.y, run.a.y, run.a.y + Up, run.a.y + Up);
            foreach (SignalPlan.Ramp r in SignalPlan.Ramps)
                foreach (float sign in new[] { -1f, 1f })
                {
                    Vector3 side = (r.AlongX ? Vector3.forward : Vector3.right) * sign;
                    for (int i = 0; i < 16; i++)
                    {
                        Vector3 a = r.At(i) + side * (r.Width * 0.5f), b = r.At(i + 1) + side * (r.Width * 0.5f), middle = (a + b) * 0.5f + side * 0.1f;
                        float ground = SignalPlan.LevelAt(middle.x, middle.z) * Up;
                        Wall(a, b, Mathf.Min(a.y, ground), Mathf.Min(b.y, ground), Mathf.Max(a.y, ground), Mathf.Max(b.y, ground));
                    }
                }
            return surface;
        }

        // The straight stretches of the borders without the ramps; a and b lie on the lower level, from west to east.
        // room: how much more than the ramp itself is left out.
        static IEnumerable<(Vector3 a, Vector3 b, int edge)> Runs(float room)
        {
            for (int edge = 0; edge < SignalPlan.Edges.Length; edge++)
            {
                Vector2[] line = SignalPlan.Edges[edge];
                for (int i = 1; i < line.Length; i++)
                {
                    float length = Vector2.Distance(line[i - 1], line[i]);
                    int steps = Mathf.CeilToInt(length / 0.1f);
                    bool Open(int k)
                    {
                        Vector2 p = Vector2.Lerp(line[i - 1], line[i], (k + 0.5f) / steps);
                        return SignalPlan.Ramps.Any(r => r.Level == edge && Grown(Below(r), room).Contains(p)) || room > 0f && SignalLayout.OnPier(p, room);
                    }
                    int from = -1;
                    for (int k = 0; k <= steps; k++)
                    {
                        bool wall = k < steps && !Open(k);
                        if (wall && from < 0)
                            from = k;
                        if (wall || from < 0)
                            continue;
                        Vector2 a = Vector2.Lerp(line[i - 1], line[i], (float)from / steps), b = Vector2.Lerp(line[i - 1], line[i], (float)k / steps);
                        yield return (new Vector3(a.x, edge * Up, a.y), new Vector3(b.x, edge * Up, b.y), edge);
                        from = -1;
                    }
                }
            }
        }

        static Rect Grown(Rect r, float by) => new Rect(r.x - by, r.y - by, r.width + by * 2f, r.height + by * 2f);

        // towards the lower level
        static Vector3 Down(Vector3 a, Vector3 b)
        {
            Vector3 way = (b - a).normalized;
            return new Vector3(way.z, 0f, -way.x);
        }

        // a model whose front (-z) looks along down
        static float YawOf(Vector3 down) => Mathf.Atan2(-down.x, -down.z) * Mathf.Rad2Deg;

        // Every face, and a buttress where a wall bends.
        public static List<Placed> Cliffs()
        {
            var list = new List<Placed>();
            foreach (var (a, b, _) in Runs(0.5f))
            {
                float length = Vector3.Distance(a, b);
                if (length < 0.6f)
                    continue;
                int count = Mathf.Max(1, Mathf.RoundToInt(length / FaceWidth));
                Vector3 down = Down(a, b);
                for (int i = 0; i < count; i++)
                {
                    Vector3 at = Vector3.Lerp(a, b, (i + 0.5f) / count);
                    float roll = SignalDressing.Hash(at);
                    // every other one the other way round, so three models look like six
                    float width = length / count / FaceWidth;
                    list.Add(new Placed(roll < 0.4f ? "Cliff_A" : roll < 0.8f ? "Cliff_B" : "Cliff_C", at, YawOf(down), new Vector3(width, 1f, 1f)));
                }
            }
            for (int edge = 0; edge < SignalPlan.Edges.Length; edge++)
            {
                Vector2[] line = SignalPlan.Edges[edge];
                for (int i = 1; i < line.Length - 1; i++)
                {
                    Vector2 p = line[i], way = (line[i + 1] - line[i - 1]).normalized;
                    if (SignalPlan.Ramps.Any(r => Grown(Below(r), 2.2f).Contains(p)))
                        continue;
                    var down = new Vector3(way.y, 0f, -way.x);
                    list.Add(new Placed("CliffPost", new Vector3(p.x, edge * Up, p.y) + down * 0.45f, YawOf(down), Vector3.one));
                }
            }
            foreach (SignalPlan.Ramp r in SignalPlan.Ramps)
                Sides(r, list);
            return list;
        }

        // Rock against the bare sides of a ramp: outside where it stands over the ground, in the cut where the ground stands over it.
        static void Sides(SignalPlan.Ramp r, List<Placed> list)
        {
            const float Step = 2f, Least = 0.5f;
            foreach (float sign in new[] { -1f, 1f })
                for (float d = Step * 0.5f; d < SignalPlan.Ramp.Length; d += Step)
                {
                    Vector3 side = (r.AlongX ? Vector3.forward : Vector3.right) * sign, at = r.At(d) + side * (r.Width * 0.5f + 0.3f), beside = at + side * 0.3f;
                    float ground = SignalPlan.LevelAt(beside.x, beside.z) * Up, open = Mathf.Abs(at.y - ground);
                    if (open < Least)
                        continue;
                    bool over = at.y > ground;
                    list.Add(new Placed("RampSide", new Vector3(at.x, Mathf.Min(at.y, ground) - (over ? 0f : 0.2f), at.z), YawOf(over ? side : -side), new Vector3(1f, (open + (over ? 0.1f : 0.3f)) / Up, 1f)));
                }
        }

        public static List<Solid> Solids()
        {
            var list = new List<Solid>();
            foreach (var (a, b, _) in Runs(0f))
            {
                float length = Vector3.Distance(a, b);
                Vector3 middle = (a + b) * 0.5f, down = Down(a, b);
                float yaw = YawOf(down);
                // ends below the upper ground, or the NavMesh could not leave the bridge over it
                list.Add(new Solid("cliff", middle + down * (FaceDepth * 0.45f) + Vector3.up * (CliffTop * 0.5f), new Vector3(length, CliffTop, FaceDepth * 0.9f), yaw));
                // the gates of the bridge stay open
                foreach (var (from, to) in Guarded(a, b))
                    list.Add(new Solid("guard", (from + to) * 0.5f - down * (GuardDepth * 0.5f) + Vector3.up * (Up + GuardHeight * 0.5f), new Vector3(Vector3.Distance(from, to), GuardHeight, GuardDepth), yaw));
            }
            foreach (SignalPlan.Ramp r in SignalPlan.Ramps)
                Rails(r, list);
            // the deck of the bridge and its two ropes
            Vector2 span = SignalLayout.BridgeTo - SignalLayout.BridgeFrom, side = new Vector2(span.y, -span.x).normalized;
            Vector2 half = (SignalLayout.BridgeFrom + SignalLayout.BridgeTo) * 0.5f;
            float turn = Mathf.Atan2(span.x, span.y) * Mathf.Rad2Deg;
            list.Add(new Solid(BridgeDeck, new Vector3(half.x, BridgeHeight - 0.1f, half.y), new Vector3(SignalLayout.BridgeWidth, 0.2f, span.magnitude - SignalLayout.PierOut * 2f + 0.4f), turn));
            Vector2 step = span.normalized;
            foreach (var (at, way) in new[] { (SignalLayout.BridgeFrom, step), (SignalLayout.BridgeTo, -step) })
            {
                const float Length = SignalLayout.PierBack + SignalLayout.PierOut, Wall = SignalLayout.PierHalf - SignalLayout.PierOpen;
                Vector2 middle = at + way * ((SignalLayout.PierOut - SignalLayout.PierBack) * 0.5f), front = at + way * (SignalLayout.PierOut - 0.2f);
                // walked on, it ends level with the upper ground
                list.Add(new Solid(BridgeDeck, new Vector3(middle.x, BridgeHeight - Up * 0.5f, middle.y), new Vector3(SignalLayout.PierHalf * 2f, Up, Length), turn));
                foreach (float sign in new[] { -1f, 1f })
                {
                    Vector2 parapet = middle + side * (sign * (SignalLayout.PierOpen + Wall * 0.5f)), gap = front + side * (sign * (SignalLayout.PierOpen + SignalLayout.BridgeWidth * 0.5f) * 0.5f);
                    list.Add(new Solid("parapet", new Vector3(parapet.x, BridgeHeight + GuardHeight * 0.5f, parapet.y), new Vector3(Wall, GuardHeight, Length), turn));
                    list.Add(new Solid("gate", new Vector3(gap.x, BridgeHeight + GuardHeight * 0.5f, gap.y), new Vector3(SignalLayout.PierOpen - SignalLayout.BridgeWidth * 0.5f, GuardHeight, 0.4f), turn));
                }
            }
            foreach (float sign in new[] { -1f, 1f })
            {
                Vector2 rope = half + side * (sign * (SignalLayout.BridgeWidth * 0.5f + 0.1f));
                list.Add(new Solid("rope", new Vector3(rope.x, BridgeHeight + GuardHeight * 0.5f, rope.y), new Vector3(0.2f, GuardHeight, span.magnitude - SignalLayout.PierOut * 2f), turn));
            }
            return list;
        }

        public const string BridgeDeck = "deck";
        public const float BridgeHeight = 3f * World.Storeys.Height;

        // Beside a ramp it goes down to the lower ground or down into the ramp: a thin wall wherever that is more than a step.
        static void Rails(SignalPlan.Ramp r, List<Solid> list)
        {
            const float Thick = 0.7f;
            Vector3 across = r.AlongX ? Vector3.forward : Vector3.right;
            foreach (float sign in new[] { -1f, 1f })
                for (float d = 0f; d < SignalPlan.Ramp.Length - 0.01f; d += RailStep)
                {
                    Vector3 middle = r.At(d + RailStep * 0.5f) + across * (sign * (r.Width * 0.5f + Thick * 0.5f));
                    Vector3 beside = middle + across * (sign * 0.1f);
                    float ground = SignalPlan.LevelAt(beside.x, beside.z) * Up, from = r.At(d).y, to = r.At(d + RailStep).y;
                    if (Mathf.Max(Mathf.Abs(from - ground), Mathf.Abs(to - ground)) < 0.35f)
                        continue;
                    float low = Mathf.Min(from, ground), high = Mathf.Max(to, ground) + GuardHeight;
                    list.Add(new Solid("rail", new Vector3(middle.x, (low + high) * 0.5f, middle.z), r.AlongX ? new Vector3(RailStep, high - low, Thick) : new Vector3(Thick, high - low, RailStep), 0f));
                }
        }

        static IEnumerable<(Vector3, Vector3)> Guarded(Vector3 a, Vector3 b)
        {
            Vector2 from = new Vector2(a.x, a.z), to = new Vector2(b.x, b.z), p = SignalLayout.BridgeFrom, way = SignalLayout.BridgeTo - p, line = to - from;
            float cross = line.x * way.y - line.y * way.x;
            var cuts = new List<float>();
            if (Mathf.Abs(cross) > 0.01f && Mathf.RoundToInt(a.y / Up) == 2)
            {
                float t = ((p.x - from.x) * way.y - (p.y - from.y) * way.x) / cross, u = ((p.x - from.x) * line.y - (p.y - from.y) * line.x) / cross;
                if (t > 0f && t < 1f && u > -0.02f && u < 1.02f)
                    cuts.Add(t);
            }
            if (cuts.Count == 0)
            {
                yield return (a, b);
                yield break;
            }
            // the bridge crosses the border at an angle
            float room = SignalLayout.PierOpen / Mathf.Abs(cross / line.magnitude / way.magnitude) / line.magnitude;
            if (cuts[0] - room > 0.01f)
                yield return (a, Vector3.Lerp(a, b, cuts[0] - room));
            if (cuts[0] + room < 0.99f)
                yield return (Vector3.Lerp(a, b, cuts[0] + room), b);
        }

        // ----- around the map -----

        // where the pass road goes on into the clouds
        public static readonly Rect Shelf = new Rect(-154f, -113.5f, 34f, 17f);
        public const float CloudHeight = -7f, Beyond = 34f;

        // Where the levels begin along the eastern (z) and the northern border (x).
        static List<(float at, int level)> Steps(bool east)
        {
            var steps = new List<(float, int)>();
            int last = -1;
            for (float d = -H + 0.05f; d < H; d += 0.1f)
            {
                int level = east ? SignalPlan.LevelAt(H - 0.01f, d) : SignalPlan.LevelAt(d, H - 0.01f);
                if (level != last)
                    steps.Add((last < 0 ? -H : d, level));
                last = level;
            }
            return steps;
        }

        // The ground that goes on behind the northern and the eastern border, and below the pass road.
        public static Surface Outside()
        {
            var surface = new Surface();
            void Quad(float x0, float z0, float x1, float z1, float y) =>
                surface.Add(new[] { new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0) });
            Quad(Shelf.xMin, Shelf.yMin, Shelf.xMax, Shelf.yMax, 0f);
            foreach (bool east in new[] { true, false })
            {
                float from = -H, y = 0f;
                foreach (var (at, level) in Steps(east).Append((H, 0)))
                {
                    if (at > from && east)
                        Quad(H, from, H + Beyond, at, y);
                    else if (at > from)
                        Quad(from, H, at, H + Beyond, y);
                    from = at;
                    y = level * Up;
                }
            }
            Quad(H, H, H + Beyond, H + Beyond, (SignalPlan.Levels - 1) * Up);
            return surface;
        }

        // The mountain falls into the clouds in the west and the south and rises behind the map. Nobody gets there.
        public static List<Placed> Around()
        {
            var list = new List<Placed>();
            void Face(Vector2 at, Vector3 down, float top, int rows)
            {
                for (int row = 0; row < rows; row++)
                {
                    var place = new Vector3(at.x, top - (row + 1) * Up, at.y);
                    place += down * (row * 1.3f);
                    float roll = SignalDressing.Hash(place + Vector3.right * row * 7f);
                    list.Add(new Placed(roll < 0.5f ? "Cliff_A" : "Cliff_B", place, YawOf(down), new Vector3(1.04f, 1f, 1f)));
                }
            }

            for (float d = -H + 3f; d < H; d += FaceWidth)
            {
                float west = SignalPlan.LevelAt(-H + 0.1f, d) * Up, south = SignalPlan.LevelAt(d, -H + 0.1f) * Up;
                if (d < Shelf.yMin - 2f || d > Shelf.yMax + 2f)
                    Face(new Vector2(-H, d), Vector3.left, west, Mathf.RoundToInt(west / Up) + 2);
                Face(new Vector2(d, -H), Vector3.back, south, Mathf.RoundToInt(south / Up) + 2);
            }
            for (float x = Shelf.xMin + 3f; x < Shelf.xMax; x += FaceWidth)
                Face(new Vector2(x, Shelf.yMin), Vector3.back, 0f, 2);

            // the borders of the levels go on behind the map
            foreach (bool east in new[] { true, false })
                foreach (var (at, level) in Steps(east).Skip(1))
                    for (float far = 3f; far < Beyond; far += FaceWidth)
                    {
                        Vector2 middle = east ? new Vector2(H + far, at) : new Vector2(at, H + far);
                        list.Add(new Placed(SignalDressing.Hash(new Vector3(middle.x, 0f, middle.y)) < 0.5f ? "Cliff_A" : "Cliff_B", new Vector3(middle.x, (level - 1) * Up, middle.y), YawOf(east ? Vector3.back : Vector3.left), Vector3.one));
                    }

            var random = new System.Random(SignalDressing.Seed + 5);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (float d = -H; d < H + Beyond; d += 11f)
                foreach (float far in new[] { 10f, 23f })
                {
                    float grow = far / 23f * 0.5f + Next(0.6f, 0.95f);
                    var east = new Vector2(H + far + Next(-1f, 2f), d + Next(-3f, 3f));
                    var north = new Vector2(d + Next(-3f, 3f), H + far + Next(-1f, 2f));
                    foreach (Vector2 at in new[] { east, north })
                    {
                        float ground = SignalPlan.LevelAt(Mathf.Min(at.x, H - 0.1f), Mathf.Min(at.y, H - 0.1f)) * Up;
                        list.Add(new Placed(Next(0f, 1f) < 0.5f ? "Peak_A" : "Peak_B", new Vector3(at.x, ground - 0.3f, at.y), Next(-25f, 25f), Vector3.one * grow));
                    }
                }
            for (int i = 0; i < 130; i++)
            {
                float along = Next(-H - 90f, H + 40f), out_ = H + 14f + Mathf.Pow(Next(0f, 1f), 1.4f) * 90f;
                bool south = i % 2 == 0;
                var at = south ? new Vector2(along, -out_) : new Vector2(-out_, along);
                float size = Next(0.7f, 1.7f);
                // the road stays to be seen until its end
                if (at.x > Shelf.xMin + 6f && at.x < -H && at.y > Shelf.yMin - 14f && at.y < Shelf.yMax + 10f)
                    continue;
                list.Add(new Placed("Cloud", new Vector3(at.x, CloudHeight - Next(0f, 1.6f), at.y), Next(-20f, 20f), new Vector3(size, size * Next(0.7f, 1.2f), size)));
            }
            return list;
        }

        // metres from the nearest border: positive on its upper side, negative on the lower one; edge -1: any
        public static float ToBorder(Vector2 p)
        {
            float best = float.MaxValue;
            foreach (Vector2[] line in SignalPlan.Edges)
                for (int i = 1; i < line.Length; i++)
                {
                    Vector2 way = line[i] - line[i - 1];
                    Vector2 near = line[i - 1] + way * Mathf.Clamp01(Vector2.Dot(p - line[i - 1], way) / way.sqrMagnitude);
                    float far = Vector2.Distance(p, near);
                    if (far < Mathf.Abs(best))
                        best = Vector2.Dot(p - near, new Vector2(-way.y, way.x)) >= 0f ? far : -far;
                }
            return best;
        }
    }
}
