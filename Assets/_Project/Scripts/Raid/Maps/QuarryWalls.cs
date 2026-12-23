#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The faces of the terraces, worked out from the borders of the levels (QuarryPlan): which rock model stands where, the
    // berms on top and the boxes that hold everybody up there. A face stands on the lower side of its border and is
    // FaceDepth deep, its berm lies on the upper side. Used by QuarryBuilder and QuarryCheck.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class QuarryWalls
    {
        public const float FaceDepth = 1.6f, Corner = 2f, FaceWidth = 8f, BermWidth = 4f, BermDepth = 1f;
        // the box above a berm: nobody jumps, rolls or is thrown over it
        public const float GuardHeight = 3f, GuardDepth = 0.7f;
        // the curb on either side of a ramp, inside of its width
        public const float FlankWidth = 0.62f;

        public readonly struct Placed
        {
            public readonly string Model;
            public readonly Vector3 Position;
            public readonly float Yaw;
            public readonly Vector3 Scale;

            public Placed(string model, Vector3 position, float yaw, Vector3 scale)
            {
                Model = model;
                Position = position;
                Yaw = yaw;
                Scale = scale;
            }
        }

        // A straight border between two levels. Down points to the lower one. Base: the height its faces stand on, Rows of them
        // above each other.
        sealed class Edge
        {
            public Vector2 From, To, Down;
            public int Base, Rows = 1;
            // how much a corner takes from either end of the faces, and how much longer the berm is there
            public float CutFrom, CutTo, LongFrom, LongTo;

            public Vector2 Way => (To - From).normalized;
            public float Length => (To - From).magnitude;
            public int Top => Base + Rows;
        }

        const float H = QuarryPlan.Half, TN = QuarryPlan.TerraceNorth, TE = QuarryPlan.TerraceEast, RN = QuarryPlan.RimNorth, RE = QuarryPlan.RimEast, SE = QuarryPlan.SouthEnd;
        static readonly Rect Vein = QuarryPlan.Vein;

        static Vector2 V(float x, float z) => new Vector2(x, z);

        static readonly Edge[] Edges =
        {
            // the terrace over the pit
            new Edge { From = V(-H, TN), To = V(TE, TN), Down = Vector2.down, CutTo = Corner, LongTo = BermDepth },
            new Edge { From = V(TE, SE), To = V(TE, TN), Down = Vector2.left, CutTo = Corner },
            new Edge { From = V(TE, SE), To = V(RE, SE), Down = Vector2.down, LongFrom = -BermDepth, LongTo = -FaceDepth },
            // the end of the rim falls straight down to the crusher
            new Edge { From = V(RE, SE), To = V(H, SE), Down = Vector2.down, Rows = 2, LongFrom = -BermDepth },
            // the rim over the terrace
            new Edge { From = V(RE, SE), To = V(RE, RN), Down = Vector2.left, Base = 1, CutTo = Corner },
            new Edge { From = V(-H, RN), To = V(Vein.xMin, RN), Down = Vector2.down, Base = 1 },
            new Edge { From = V(Vein.xMax, RN), To = V(RE, RN), Down = Vector2.down, Base = 1, CutTo = Corner, LongTo = BermDepth },
            // around the gorge
            new Edge { From = V(Vein.xMin, Vein.yMin), To = V(Vein.xMin, Vein.yMax), Down = Vector2.right, Base = 1, CutTo = Corner, LongFrom = -BermDepth },
            new Edge { From = V(Vein.xMin, Vein.yMax), To = V(Vein.xMax, Vein.yMax), Down = Vector2.down, Base = 1, CutFrom = Corner, CutTo = Corner, LongFrom = BermDepth, LongTo = BermDepth },
            new Edge { From = V(Vein.xMax, Vein.yMin), To = V(Vein.xMax, Vein.yMax), Down = Vector2.left, Base = 1, CutTo = Corner, LongFrom = -BermDepth },
            // the western end of both, towards the plain
            new Edge { From = V(-H, TN), To = V(-H, RN), Down = Vector2.left, LongFrom = -BermDepth, LongTo = -FaceDepth },
            new Edge { From = V(-H, RN), To = V(-H, TrailFrom), Down = Vector2.left, Rows = 2, LongFrom = -BermDepth },
        };

        // a corner: where two borders meet, the height it stands on, its turn (0: its faces look to -z and -x)
        static readonly (Vector2 at, int from, float yaw, bool inner)[] Corners =
        {
            (V(TE, TN), 0, 0f, true), (V(RE, RN), 1, 0f, true), (V(Vein.xMax, Vein.yMax), 1, 0f, true), (V(Vein.xMin, Vein.yMax), 1, 270f, true),
            (V(TE, SE), 0, 0f, false), (V(RE, SE), 1, 0f, false), (V(-H, TN), 0, 0f, false), (V(-H, RN), 1, 0f, false), (V(Vein.xMin, RN), 1, 270f, false), (V(Vein.xMax, RN), 1, 0f, false),
        };

        static float YawOf(Vector2 down) => Mathf.Abs(down.x) > 0.5f ? (down.x < 0f ? 90f : 270f) : 0f;

        // the stretches of a border left when the gaps are cut out
        static List<Vector2> Runs(float from, float to, IEnumerable<Vector2> gaps)
        {
            var cuts = new List<Vector2>(gaps);
            cuts.Sort((a, b) => a.x.CompareTo(b.x));
            var runs = new List<Vector2>();
            foreach (Vector2 cut in cuts)
            {
                if (cut.y <= from || cut.x >= to)
                    continue;
                if (cut.x > from + 0.05f)
                    runs.Add(new Vector2(from, cut.x));
                from = Mathf.Max(from, cut.y);
            }
            if (to > from + 0.05f)
                runs.Add(new Vector2(from, to));
            return runs;
        }

        // where a ramp comes up
        static IEnumerable<Vector2> RampGaps(Edge e)
        {
            foreach (QuarryPlan.Ramp r in QuarryPlan.Ramps)
            {
                var top = new Vector2(r.To.x, r.To.z);
                if (Mathf.Abs(Vector2.Dot(top - e.From, e.Down)) > 0.1f || Mathf.RoundToInt(r.To.y / World.Storeys.Height) != e.Top)
                    continue;
                float at = Vector2.Dot(top - e.From, e.Way);
                if (at > 0f && at < e.Length)
                    yield return new Vector2(at - r.Width * 0.5f, at + r.Width * 0.5f);
            }
        }

        // where a loose rock lies instead of the berm
        static IEnumerable<Vector2> RockGaps(Edge e)
        {
            foreach (QuarryLayout.LooseRockSpot r in QuarryLayout.LooseRocks)
            {
                Vector2 at = QuarryLayout.Flat(r.Position) - e.From;
                if (Mathf.Abs(Vector2.Dot(at, e.Down)) < 2.5f && Vector2.Dot(QuarryLayout.Flat(r.Down), e.Down) > 0.9f && World.Storeys.FloorOf(r.Position.y) == e.Top)
                    yield return new Vector2(Vector2.Dot(at, e.Way) - 1.1f, Vector2.Dot(at, e.Way) + 1.1f);
            }
        }

        static float Hash(Vector3 p)
        {
            unchecked
            {
                uint h = (uint)(Mathf.RoundToInt(p.x * 4f) * 374761393 + Mathf.RoundToInt(p.z * 4f) * 668265263 + Mathf.RoundToInt(p.y) * 97);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        static Vector3 At(Vector2 p, float y) => new Vector3(p.x, y, p.y);

        // Every face, corner and berm.
        public static List<Placed> Pieces()
        {
            var list = new List<Placed>();
            foreach (Edge e in Edges)
            {
                foreach (Vector2 run in Runs(e.CutFrom, e.Length - e.CutTo, RampGaps(e)))
                    for (int row = 0; row < e.Rows; row++)
                    {
                        float length = run.y - run.x;
                        int count = Mathf.Max(1, Mathf.RoundToInt(length / FaceWidth));
                        for (int i = 0; i < count; i++)
                        {
                            Vector3 at = At(e.From + e.Way * (run.x + (i + 0.5f) * length / count) + e.Down * (FaceDepth * 0.5f), (e.Base + row) * World.Storeys.Height);
                            float roll = Hash(at);
                            list.Add(new Placed(roll < 0.44f ? "Quarry_Cliff_A" : roll < 0.84f ? "Quarry_Cliff_B" : "Quarry_Cliff_C", at, YawOf(e.Down), new Vector3(length / count / FaceWidth, 1f, 1f)));
                        }
                    }
                var gaps = new List<Vector2>(RampGaps(e));
                gaps.AddRange(RockGaps(e));
                foreach (Vector2 run in Runs(-e.LongFrom, e.Length + e.LongTo, gaps))
                {
                    float length = run.y - run.x;
                    int count = Mathf.Max(1, Mathf.RoundToInt(length / BermWidth));
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 at = At(e.From + e.Way * (run.x + (i + 0.5f) * length / count) - e.Down * (BermDepth * 0.5f), e.Top * World.Storeys.Height);
                        list.Add(new Placed(Hash(at) < 0.5f ? "Quarry_Berm_A" : "Quarry_Berm_B", at, YawOf(e.Down), new Vector3(length / count / BermWidth, 1f, 1f)));
                    }
                }
            }
            foreach (var (at, from, yaw, inner) in Corners)
            {
                Vector2 off = QuarryLayout.Turn(new Vector2(-1f, -1f), yaw) * (Corner * 0.5f);
                list.Add(new Placed(inner ? "Quarry_Cliff_Corner_In" : "Quarry_Cliff_Corner_Out", At(at + off, from * World.Storeys.Height), yaw, Vector3.one));
                // the outer corner of the rim in the west stands on a second one
                if (!inner && from == 1 && at.x < -H + 1f)
                    list.Add(new Placed("Quarry_Cliff_End", At(at + off, 0f), yaw, Vector3.one));
            }
            return list;
        }

        // What blocks: center, size, and the level it stands on. Along x or z, never turned.
        public readonly struct Solid
        {
            public readonly string Name;
            public readonly Vector3 Center, Size;
            public readonly int Level;

            public Solid(string name, Vector3 center, Vector3 size, int level)
            {
                Name = name;
                Center = center;
                Size = size;
                Level = level;
            }
        }

        public static List<Solid> Solids()
        {
            var list = new List<Solid>();
            void Along(string name, Edge e, Vector2 run, float off, float depth, float low, float high, int level)
            {
                Vector2 middle = e.From + e.Way * ((run.x + run.y) * 0.5f) + e.Down * off;
                bool alongX = Mathf.Abs(e.Way.x) > 0.5f;
                float length = run.y - run.x;
                list.Add(new Solid(name, At(middle, (low + high) * 0.5f), new Vector3(alongX ? length : depth, high - low, alongX ? depth : length), level));
            }

            foreach (Edge e in Edges)
            {
                float low = e.Base * World.Storeys.Height, top = e.Top * World.Storeys.Height;
                foreach (Vector2 run in Runs(0f, e.Length, RampGaps(e)))
                    Along("cliff", e, run, FaceDepth * 0.5f, FaceDepth, low, top, e.Base);
                foreach (Vector2 run in Runs(-e.LongFrom, e.Length + e.LongTo, RampGaps(e)))
                    Along("berm", e, run, -GuardDepth * 0.5f, GuardDepth, top, top + GuardHeight, e.Top);
            }
            foreach (var (at, from, yaw, inner) in Corners)
                if (!inner)
                {
                    Vector2 off = QuarryLayout.Turn(new Vector2(-1f, -1f), yaw) * (FaceDepth * 0.5f);
                    list.Add(new Solid("cliff", At(at + off, (from + 0.5f) * World.Storeys.Height), new Vector3(FaceDepth, World.Storeys.Height, FaceDepth), from));
                }
            return list;
        }

        // The high rock behind the northern and the eastern edge, outside the map. The stone truck comes in south of it.
        public const float HighDepth = 3f, HighEnd = -66f, HighHeight = 9f, End = 124f;
        // west of the rim the ground goes on at its height from here: the trail leaves there
        public const float TrailFrom = 72f;

        public static List<Placed> Behind()
        {
            var list = new List<Placed>();
            void Row(Vector2 from, Vector2 to, Vector2 down, float y)
            {
                float length = (to - from).magnitude;
                int count = Mathf.Max(1, Mathf.RoundToInt(length / FaceWidth));
                for (int i = 0; i < count; i++)
                {
                    Vector2 at = Vector2.Lerp(from, to, (i + 0.5f) / count);
                    // a little under the ground behind it, or its flat tops show through the grass
                    Vector3 place = At(at - down * (HighDepth * 0.5f), y - 0.04f);
                    list.Add(new Placed(Hash(place) < 0.5f ? "Quarry_CliffHigh_A" : "Quarry_CliffHigh_B", place, YawOf(down), new Vector3(length / count / FaceWidth, 1f, 1f)));
                }
            }

            // the magazine is built into it
            QuarryLayout.Structure bunker = System.Array.Find(QuarryLayout.Structures, s => s.Id == "magazine");
            float left = bunker.Center.x - bunker.Size.x * 0.5f, right = bunker.Center.x + bunker.Size.x * 0.5f, rim = 2f * World.Storeys.Height;
            Row(V(-End, H), V(left, H), Vector2.down, rim);
            // The faces lean back, so two of them leave a hole where they meet: one always runs on behind the other.
            Row(V(right, H), V(H + HighDepth, H), Vector2.down, rim);
            float back = bunker.Center.z + bunker.Size.y * 0.5f;
            Row(V(right, H), V(right, back + HighDepth), Vector2.left, rim);
            Row(V(left - HighDepth, back), V(right + HighDepth, back), Vector2.down, rim);
            Row(V(H, SE), V(H, H + HighDepth), Vector2.left, rim);
            Row(V(H, HighEnd), V(H, SE), Vector2.left, 0f);
            // the steps between the heights outside, all of them look to the camera
            Row(V(H, HighEnd), V(End, HighEnd), Vector2.down, 0f);
            Row(V(H, SE), V(End, SE), Vector2.down, rim);
            Row(V(-End, TrailFrom), V(-H + FaceDepth, TrailFrom), Vector2.down, rim - HighHeight);
            return list;
        }
    }
}
#endif
