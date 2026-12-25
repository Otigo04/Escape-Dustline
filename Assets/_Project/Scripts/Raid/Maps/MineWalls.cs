using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The rock of Hollow Mine, as numbers: MinePlan.Depth on a grid, cut along its outline (marching squares). The outline is
    // rough, but only outward into the rock, so whatever MinePlan calls open is open. The mass has a top: low where it would
    // stand between the camera (south-west) and open ground, high everywhere else, so no wall hides anybody. Beyond the edge of
    // the map the rock goes on as far as the camera sees. MineBuilder makes meshes and colliders of it.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MineWalls
    {
        public const float Cell = 1.2f, Low = 1.2f, ColliderHeight = 4f, ColliderThick = 0.5f;
        // fine up to here (Cell * Cells / 2), coarse from there to End, where its height is Even
        const int Cells = 130;
        const float Fine = Cell * Cells * 0.5f, Coarse = 6f, Even = 4.2f;
        public const float End = 126f;
        // as far from the open as the camera could look over the rock onto it
        const float LowFor = 3.8f, RiseFor = 1.8f;

        // the colors of the faces: tops nearly black, their rim a little lighter, three greys for the faces and a dark foot
        public enum Tone { Top, Rim, FaceA, FaceB, FaceC, Foot }

        public readonly struct Face
        {
            public readonly Vector3 A, B, C;
            public readonly Tone Tone;

            public Face(Vector3 a, Vector3 b, Vector3 c, Tone tone)
            {
                A = a;
                B = b;
                C = c;
                Tone = tone;
            }
        }

        // a stretch of the outline: from, to on the floor with the rock on its left
        public readonly struct Edge
        {
            public readonly Vector2 From, To;

            public Edge(Vector2 from, Vector2 to)
            {
                From = from;
                To = to;
            }
        }

        static float Hash(int x, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + z * 668265263 + 1274126177);
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        // smooth noise 0..1, one bump per size meters
        public static float Noise(float x, float z, float size)
        {
            x = x / size + 1000f;
            z = z / size + 1000f;
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
            float fx = x - ix, fz = z - iz;
            fx = fx * fx * (3f - 2f * fx);
            fz = fz * fz * (3f - 2f * fz);
            return Mathf.Lerp(Mathf.Lerp(Hash(ix, iz), Hash(ix + 1, iz), fx), Mathf.Lerp(Hash(ix, iz + 1), Hash(ix + 1, iz + 1), fx), fz);
        }

        // above 0 where the floor is seen, 0 at the foot of the wall that is built
        public static float Open(float x, float z) => MinePlan.Depth(x, z) + 0.12f + 0.38f * Noise(x, z, 2.6f) + 0.22f * Noise(x + 40f, z, 1.3f);

        // How high the rock stands at a point of it.
        public static float TopAt(float x, float z)
        {
            float most = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            if (most >= Fine - 0.01f)
                return most > Fine + 0.01f ? 3.6f + 2f * Noise(x, z, 9f) : Even;
            float near = float.MaxValue;
            foreach (Vector2 way in looks)
                for (float d = 0.3f; d < LowFor + RiseFor && d < near; d += 0.5f)
                    if (MinePlan.Depth(x + way.x * d, z + way.y * d) > -0.4f)
                        near = d;
            float full = 3.5f + 1.5f * Noise(x, z, 5f) - 0.25f * Hash(Mathf.RoundToInt(x * 3f), Mathf.RoundToInt(z * 3f));
            full = Mathf.Lerp(full, Even, Mathf.InverseLerp(MinePlan.Half, Fine, most));
            float low = Low - 0.25f * Noise(x, z, 1.7f);
            return Mathf.Lerp(low, full, Mathf.Clamp01((near - LowFor) / RiseFor));
        }

        // away from the camera, and a third of a right angle to both sides
        static readonly Vector2[] looks = { new Vector2(0.7071f, 0.7071f), new Vector2(0.9659f, 0.2588f), new Vector2(0.2588f, 0.9659f) };

        static List<Face> faces;
        static List<Edge> edges;
        static List<(Vector2 a, Vector2 b, Vector2 c)> floor;

        public static List<Face> Faces()
        {
            Make();
            return faces;
        }

        // The floor inside of the outline, without the lake: what the NavMesh is baked on.
        public static List<(Vector2 a, Vector2 b, Vector2 c)> Floor()
        {
            Make();
            return floor;
        }

        static void Make()
        {
            if (faces != null)
                return;
            var made = new List<Face>();
            edges = new List<Edge>();
            floor = new List<(Vector2, Vector2, Vector2)>();
            int side = Cells + 1;
            var open = new float[side * side];
            var top = new float[side * side];
            for (int k = 0; k < side; k++)
                for (int i = 0; i < side; i++)
                {
                    float x = i * Cell - Fine, z = k * Cell - Fine;
                    float o = Open(x, z);
                    // never exactly on a corner, the outline would have a stretch without length
                    open[k * side + i] = Mathf.Abs(o) < 0.03f ? (o < 0f ? -0.03f : 0.03f) : o;
                    top[k * side + i] = o < 0.1f ? TopAt(x, z) : 0f;
                }

            var at = new int[4];
            var rock = new List<(Vector2 p, float y, bool cut)>();
            var free = new List<Vector2>();
            for (int k = 0; k < Cells; k++)
                for (int i = 0; i < Cells; i++)
                {
                    // around the cell against the clock, seen from above
                    at[0] = k * side + i;
                    at[1] = k * side + i + 1;
                    at[2] = (k + 1) * side + i + 1;
                    at[3] = (k + 1) * side + i;
                    rock.Clear();
                    free.Clear();
                    for (int c = 0; c < 4; c++)
                    {
                        int a = at[c], b = at[(c + 1) % 4];
                        Vector2 pa = Corner(a, side), pb = Corner(b, side);
                        if (open[a] <= 0f)
                            rock.Add((pa, top[a], false));
                        else
                            free.Add(pa);
                        if (open[a] <= 0f == open[b] <= 0f)
                            continue;
                        // the same from both cells that share this side
                        Vector2 cross = a < b ? Vector2.Lerp(pa, pb, open[a] / (open[a] - open[b])) : Vector2.Lerp(pb, pa, open[b] / (open[b] - open[a]));
                        rock.Add((cross, 0f, true));
                        free.Add(cross);
                    }

                    for (int t = 2; t < free.Count; t++)
                    {
                        Vector2 middle = (free[0] + free[t - 1] + free[t]) / 3f;
                        if (!MinePlan.InLake(middle.x, middle.y))
                            floor.Add((free[0], free[t - 1], free[t]));
                    }
                    if (rock.Count == 0)
                        continue;
                    bool rim = rock.Exists(r => r.cut);
                    Vector3 first = Upper(rock[0]);
                    for (int t = 2; t < rock.Count; t++)
                        made.Add(new Face(first, Upper(rock[t]), Upper(rock[t - 1]), rim ? Tone.Rim : Tone.Top));
                    for (int t = 0; t < rock.Count; t++)
                        if (rock[t].cut && rock[(t + 1) % rock.Count].cut)
                        {
                            Vector2 from = rock[t].p, to = rock[(t + 1) % rock.Count].p;
                            edges.Add(new Edge(from, to));
                            Wall(made, from, to);
                        }
                }

            // the rock beyond, in big pieces
            int far = Mathf.RoundToInt(End / Coarse);
            for (int k = -far; k < far; k++)
                for (int i = -far; i < far; i++)
                {
                    float x = i * Coarse, z = k * Coarse;
                    if (Mathf.Max(Mathf.Abs(x + Coarse * 0.5f), Mathf.Abs(z + Coarse * 0.5f)) < Fine)
                        continue;
                    Vector3 Point(float px, float pz) => new Vector3(px, TopAt(px, pz), pz);
                    Vector3 a = Point(x, z), b = Point(x + Coarse, z), c = Point(x + Coarse, z + Coarse), d = Point(x, z + Coarse);
                    made.Add(new Face(a, c, b, Tone.Top));
                    made.Add(new Face(a, d, c, Tone.Top));
                }
            // where the edge leans back over its neighbour a sliver would lie on its face
            for (int i = 0; i < made.Count; i++)
                if (made[i].Tone <= Tone.Rim && Vector3.Cross(made[i].B - made[i].A, made[i].C - made[i].A).y < 0f)
                    made[i] = new Face(made[i].A, made[i].C, made[i].B, made[i].Tone);
            faces = made;
        }

        static Vector2 Corner(int index, int side) => new Vector2(index % side * Cell - Fine, index / side * Cell - Fine);

        static Vector3 Upper((Vector2 p, float y, bool cut) v) => v.cut ? Ledge(v.p, 1f) : new Vector3(v.p.x, v.y, v.p.y);

        // A point of the face over a point of the outline: 0 its foot, 1 its top. It leans back into the rock, unevenly.
        static Vector3 Ledge(Vector2 p, float share)
        {
            if (share <= 0f)
                return new Vector3(p.x, -0.05f, p.y);
            int x = Mathf.RoundToInt(p.x * 50f), z = Mathf.RoundToInt(p.y * 50f);
            Vector2 back = -MineDressing.Inwards(p);
            float lean = share < 1f ? 0.05f + 0.2f * Hash(x, z) : 0.22f + 0.2f * Hash(z, x);
            Vector2 at = p + back * lean;
            float height = TopAt(p.x + back.x * 0.3f, p.y + back.y * 0.3f);
            return new Vector3(at.x, share < 1f ? height * (0.42f + 0.22f * Hash(x + 7, z)) : height, at.y);
        }

        static void Wall(List<Face> made, Vector2 from, Vector2 to)
        {
            Vector3 a0 = Ledge(from, 0f), b0 = Ledge(to, 0f), a1 = Ledge(from, 0.5f), b1 = Ledge(to, 0.5f), a2 = Ledge(from, 1f), b2 = Ledge(to, 1f);
            Tone Pick(int salt) => Tone.FaceA + Mathf.Min(2, (int)(Hash(Mathf.RoundToInt(from.x * 9f) + salt, Mathf.RoundToInt(from.y * 9f)) * 3f));
            // the open is on the right of the way from one to the other
            made.Add(new Face(a0, b1, b0, Tone.Foot));
            made.Add(new Face(a0, a1, b1, Pick(1)));
            made.Add(new Face(a1, b2, b1, Pick(2)));
            made.Add(new Face(a1, a2, b2, Pick(3)));
        }

        // ----- what blocks -----

        // The outline in as few straight stretches as follow it to a hand's width, each with the rock on its left.
        public static List<Edge> Blocks()
        {
            Make();
            var next = new Dictionary<(int, int), Edge>();
            (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.x * 500f), Mathf.RoundToInt(p.y * 500f));
            foreach (Edge e in edges)
                next[Key(e.From)] = e;
            var list = new List<Edge>();
            var loop = new List<Vector2>();
            while (next.Count > 0)
            {
                loop.Clear();
                Edge e = default;
                foreach (Edge any in next.Values)
                {
                    e = any;
                    break;
                }
                loop.Add(e.From);
                while (next.Remove(Key(e.From)))
                {
                    loop.Add(e.To);
                    if (!next.TryGetValue(Key(e.To), out e))
                        break;
                }
                if (loop.Count < 4)
                {
                    for (int i = 1; i < loop.Count; i++)
                        list.Add(new Edge(loop[i - 1], loop[i]));
                    continue;
                }
                // two halves, so a closed one has two ends that are apart
                int half = loop.Count / 2;
                Simplify(loop, 0, half, list);
                Simplify(loop, half, loop.Count - 1, list);
            }
            return list;
        }

        static void Simplify(List<Vector2> loop, int from, int to, List<Edge> into)
        {
            const float Off = 0.16f, Longest = 9f;
            int worst = -1;
            float most = (loop[to] - loop[from]).magnitude > Longest ? 0f : Off;
            for (int i = from + 1; i < to; i++)
            {
                float off = CheckpointLayout.SegmentDistance(loop[i], loop[from], loop[to]);
                if (off > most)
                {
                    most = off;
                    worst = i;
                }
            }
            if (worst < 0)
            {
                into.Add(new Edge(loop[from], loop[to]));
                return;
            }
            Simplify(loop, from, worst, into);
            Simplify(loop, worst, to, into);
        }
    }
}
