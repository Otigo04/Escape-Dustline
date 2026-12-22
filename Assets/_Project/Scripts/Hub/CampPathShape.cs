using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Hub
{
    // Turns the path cells into a flat, slightly ragged ground shape. Free of scene code, so it can be tested.
    //
    // Each branch is straightened (string pulling), rounded (Chaikin) and pressed into a height field sampled
    // SamplesPerMeter times per meter: the value is how far a point lies inside the nearest path (half width minus
    // distance), with a little noise so the edges wander. Doors get a small apron, the root a round plaza, and
    // everything under a footprint is cut out. Marching squares then cut the field at zero into triangles: one surface
    // without overlaps (nothing to z-fight), whole rows of inside cells merged into one quad, split into chunks.
    public static class CampPathShape
    {
        public class Settings
        {
            public int SamplesPerMeter = 3;
            public float HalfWidth = 0.62f;
            // The main ways between fire, quarters, home and gate.
            public float MainHalfWidth = 1.05f;
            public float DoorApron = 1.05f;
            public float PlazaRadius = 2.3f;
            public float Noise = 0.2f;
            public float NoiseScale = 0.7f;
            // Small bites on top of the wide wander, so the edge looks trodden and not drawn.
            public float FineNoise = 0.1f;
            public float FineNoiseScale = 2.6f;
            public float Height = 0.02f;
            public float ChunkSize = 16f;
            // Texture coordinates: one repeat of the ground texture covers this many meters (tools/textures/ground.py).
            public float UvTile = 12f;
        }

        public class Input
        {
            public int Width;
            public int Depth;
            public bool[] Blocked;
            public List<RectInt> Footprints = new List<RectInt>();
            public List<List<Vector2Int>> Branches = new List<List<Vector2Int>>();
            // the first so many branches are main ways
            public int MainBranches;
            public List<Vector2Int> Doors = new List<Vector2Int>();
            public Vector2? Plaza;
            // the routing behind the branches (CampPaths.Plan), for tests and the log
            public CampPaths.Result Network;
        }

        public class ChunkMesh
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();
        }

        // The sampled field: positive on the path.
        public class Field
        {
            public int Nx, Nz;
            public float Step;
            public float[] Values;

            public float At(int i, int k) => Values[i + k * Nx];

            // Bilinear value at a point in meters (what the mesh shows there).
            public float Sample(float x, float z)
            {
                float fx = Mathf.Clamp(x / Step, 0f, Nx - 1.001f);
                float fz = Mathf.Clamp(z / Step, 0f, Nz - 1.001f);
                int i = (int)fx, k = (int)fz;
                float tx = fx - i, tz = fz - k;
                float a = Mathf.Lerp(At(i, k), At(i + 1, k), tx);
                float b = Mathf.Lerp(At(i, k + 1), At(i + 1, k + 1), tx);
                return Mathf.Lerp(a, b, tz);
            }

            public bool OnPath(float x, float z) => Sample(x, z) > 0f;
        }

        // ----- Lines -----

        // Cell line → smooth line in meters (cell centers), ends kept.
        public static List<Vector2> Smooth(List<Vector2Int> cells, bool[] blocked, int width, int depth, int rounds = 2)
        {
            var points = new List<Vector2>();
            if (cells == null || cells.Count == 0)
                return points;

            // string pulling: from each kept point, run ahead as long as the straight line stays clear
            int at = 0;
            points.Add(Center(cells[0]));
            while (at < cells.Count - 1)
            {
                int next = at + 1;
                for (int j = at + 2; j < cells.Count && Clear(Center(cells[at]), Center(cells[j]), blocked, width, depth); j++)
                    next = j;
                points.Add(Center(cells[next]));
                at = next;
            }

            for (int r = 0; r < rounds && points.Count > 2; r++)
            {
                var round = new List<Vector2> { points[0] };
                for (int i = 0; i < points.Count - 1; i++)
                {
                    Vector2 a = points[i], b = points[i + 1];
                    round.Add(Vector2.Lerp(a, b, 0.25f));
                    round.Add(Vector2.Lerp(a, b, 0.75f));
                }
                round.Add(points[points.Count - 1]);
                points = round;
            }

            return points;
        }

        static Vector2 Center(Vector2Int c) => new Vector2(c.x + 0.5f, c.y + 0.5f);

        // A straight line keeps half a meter off everything built (checked every quarter meter).
        static bool Clear(Vector2 a, Vector2 b, bool[] blocked, int width, int depth)
        {
            float length = Vector2.Distance(a, b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / 0.25f));
            for (int s = 0; s <= steps; s++)
            {
                Vector2 p = Vector2.Lerp(a, b, s / (float)steps);
                for (int ox = -1; ox <= 1; ox++)
                    for (int oz = -1; oz <= 1; oz++)
                    {
                        int x = Mathf.FloorToInt(p.x + ox * 0.45f);
                        int z = Mathf.FloorToInt(p.y + oz * 0.45f);
                        if (x < 0 || z < 0 || x >= width || z >= depth || blocked[x + z * width])
                            return false;
                    }
            }
            return true;
        }

        // ----- Field -----

        public static Field BuildField(Input input, Settings settings = null)
        {
            settings ??= new Settings();
            float step = 1f / settings.SamplesPerMeter;
            var field = new Field
            {
                Step = step,
                Nx = input.Width * settings.SamplesPerMeter + 1,
                Nz = input.Depth * settings.SamplesPerMeter + 1
            };
            field.Values = new float[field.Nx * field.Nz];
            for (int i = 0; i < field.Values.Length; i++)
                field.Values[i] = -1f;

            for (int b = 0; b < input.Branches.Count; b++)
            {
                float half = b < input.MainBranches ? settings.MainHalfWidth : settings.HalfWidth;
                float reach = Mathf.Max(half, settings.DoorApron) + settings.Noise;
                List<Vector2> line = Smooth(input.Branches[b], input.Blocked, input.Width, input.Depth);
                if (line.Count == 1)
                    StampDisc(field, line[0], half);
                for (int s = 0; s < line.Count - 1; s++)
                    StampSegment(field, line[s], line[s + 1], half, reach);
            }

            foreach (Vector2Int door in input.Doors)
                StampDisc(field, Center(door), settings.DoorApron);
            if (input.Plaza.HasValue)
                StampDisc(field, input.Plaza.Value, settings.PlazaRadius);

            // ragged edges, and nothing under a footprint
            for (int k = 0; k < field.Nz; k++)
                for (int i = 0; i < field.Nx; i++)
                {
                    float x = i * step, z = k * step;
                    int idx = i + k * field.Nx;
                    float v = field.Values[idx];
                    if (v > -0.5f)
                        v += (Mathf.PerlinNoise(x * settings.NoiseScale + 17.3f, z * settings.NoiseScale + 4.1f) - 0.5f) * 2f * settings.Noise
                            + (Mathf.PerlinNoise(x * settings.FineNoiseScale + 3.7f, z * settings.FineNoiseScale + 41.9f) - 0.5f) * 2f * settings.FineNoise;
                    foreach (RectInt r in input.Footprints)
                        if (x > r.xMin + 0.01f && x < r.xMax - 0.01f && z > r.yMin + 0.01f && z < r.yMax - 0.01f)
                        {
                            v = -1f;
                            break;
                        }
                    // the outermost row stays bare, so the shape always closes inside the plot
                    if (i == 0 || k == 0 || i == field.Nx - 1 || k == field.Nz - 1)
                        v = Mathf.Min(v, -0.01f);
                    field.Values[idx] = v;
                }

            return field;
        }

        // The same shape, wider by some meters: the worn rim around a path.
        public static Field Widen(Field field, float by)
        {
            var wide = new Field { Nx = field.Nx, Nz = field.Nz, Step = field.Step, Values = new float[field.Values.Length] };
            for (int k = 0; k < field.Nz; k++)
                for (int i = 0; i < field.Nx; i++)
                {
                    int idx = i + k * field.Nx;
                    bool border = i == 0 || k == 0 || i == field.Nx - 1 || k == field.Nz - 1;
                    wide.Values[idx] = border ? field.Values[idx] : field.Values[idx] + by;
                }
            return wide;
        }

        static void StampSegment(Field field, Vector2 a, Vector2 b, float halfWidth, float reach)
        {
            int i0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - reach) / field.Step));
            int i1 = Mathf.Min(field.Nx - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + reach) / field.Step));
            int k0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - reach) / field.Step));
            int k1 = Mathf.Min(field.Nz - 1, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + reach) / field.Step));
            Vector2 ab = b - a;
            float len2 = Mathf.Max(1e-6f, ab.sqrMagnitude);
            for (int k = k0; k <= k1; k++)
                for (int i = i0; i <= i1; i++)
                {
                    var p = new Vector2(i * field.Step, k * field.Step);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                    float v = halfWidth - Vector2.Distance(p, a + ab * t);
                    int idx = i + k * field.Nx;
                    if (v > field.Values[idx])
                        field.Values[idx] = v;
                }
        }

        static void StampDisc(Field field, Vector2 c, float radius) => StampSegment(field, c, c, radius, radius + 0.2f);

        // ----- Mesh -----

        // Marching squares at zero, triangles sorted into chunks of ChunkSize meters.
        public static Dictionary<Vector2Int, ChunkMesh> Triangulate(Field field, Settings settings = null)
        {
            settings ??= new Settings();
            var chunks = new Dictionary<Vector2Int, ChunkMesh>();
            float s = field.Step;
            var poly = new List<Vector2>(8);

            for (int k = 0; k < field.Nz - 1; k++)
            {
                int runStart = -1;
                for (int i = 0; i <= field.Nx - 1; i++)
                {
                    bool full = i < field.Nx - 1 && field.At(i, k) > 0f && field.At(i + 1, k) > 0f && field.At(i, k + 1) > 0f && field.At(i + 1, k + 1) > 0f;
                    // a run of full cells ends at a chunk border too, so every quad lies in one chunk
                    bool border = runStart >= 0 && ChunkOf(i * s, settings) != ChunkOf(runStart * s, settings);
                    if (runStart >= 0 && (!full || border))
                    {
                        poly.Clear();
                        poly.Add(new Vector2(runStart * s, k * s));
                        poly.Add(new Vector2(runStart * s, (k + 1) * s));
                        poly.Add(new Vector2(i * s, (k + 1) * s));
                        poly.Add(new Vector2(i * s, k * s));
                        Emit(chunks, poly, settings);
                        runStart = -1;
                    }

                    if (full)
                    {
                        if (runStart < 0)
                            runStart = i;
                        continue;
                    }

                    if (i < field.Nx - 1)
                        Cell(field, i, k, poly, chunks, settings);
                }
            }

            return chunks;
        }

        static int ChunkOf(float x, Settings settings) => Mathf.FloorToInt(x / settings.ChunkSize);

        // One partly covered cell: the inside corners and the crossings in order around the square (always convex).
        static void Cell(Field field, int i, int k, List<Vector2> poly, Dictionary<Vector2Int, ChunkMesh> chunks, Settings settings)
        {
            float s = field.Step;
            float v0 = field.At(i, k), v1 = field.At(i + 1, k), v2 = field.At(i + 1, k + 1), v3 = field.At(i, k + 1);
            if (v0 <= 0f && v1 <= 0f && v2 <= 0f && v3 <= 0f)
                return;

            var p0 = new Vector2(i * s, k * s);
            var p1 = new Vector2((i + 1) * s, k * s);
            var p2 = new Vector2((i + 1) * s, (k + 1) * s);
            var p3 = new Vector2(i * s, (k + 1) * s);

            poly.Clear();
            Corner(poly, p0, v0, p1, v1);
            Corner(poly, p1, v1, p2, v2);
            Corner(poly, p2, v2, p3, v3);
            Corner(poly, p3, v3, p0, v0);
            // winding: the order above runs counter-clockwise seen from above; Emit wants clockwise
            poly.Reverse();
            Emit(chunks, poly, settings);
        }

        static void Corner(List<Vector2> poly, Vector2 a, float va, Vector2 b, float vb)
        {
            if (va > 0f)
                poly.Add(a);
            if ((va > 0f) != (vb > 0f))
                poly.Add(Vector2.Lerp(a, b, va / (va - vb)));
        }

        // A convex polygon (clockwise seen from above, so it faces up) as a triangle fan.
        static void Emit(Dictionary<Vector2Int, ChunkMesh> chunks, List<Vector2> poly, Settings settings)
        {
            if (poly.Count < 3)
                return;

            Vector2 mid = Vector2.zero;
            foreach (Vector2 p in poly)
                mid += p;
            mid /= poly.Count;
            var key = new Vector2Int(ChunkOf(mid.x, settings), ChunkOf(mid.y, settings));
            if (!chunks.TryGetValue(key, out ChunkMesh mesh))
                chunks[key] = mesh = new ChunkMesh();

            int first = mesh.Vertices.Count;
            foreach (Vector2 p in poly)
            {
                mesh.Vertices.Add(new Vector3(p.x, settings.Height, p.y));
                mesh.Uvs.Add(p / settings.UvTile);
            }

            for (int t = 1; t < poly.Count - 1; t++)
            {
                mesh.Triangles.Add(first);
                mesh.Triangles.Add(first + t);
                mesh.Triangles.Add(first + t + 1);
            }
        }

        // Area of the shape in square meters (for tests and the log).
        public static float Area(Dictionary<Vector2Int, ChunkMesh> chunks)
        {
            float area = 0f;
            foreach (ChunkMesh mesh in chunks.Values)
                for (int t = 0; t < mesh.Triangles.Count; t += 3)
                {
                    Vector3 a = mesh.Vertices[mesh.Triangles[t]], b = mesh.Vertices[mesh.Triangles[t + 1]], c = mesh.Vertices[mesh.Triangles[t + 2]];
                    area += Mathf.Abs((b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z)) * 0.5f;
                }
            return area;
        }
    }
}
