using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Turns the ground around a building into a raider fortress: a wall of palisades and scrap at some distance, ways in, and
    // the yard between wall and house with everything they live with. All in metres in the space of the building (its middle
    // is zero, x along its width). Without Unity objects: the caller says where the ground is free, so it holds for whatever
    // stands there and for houses that are built anew.
    // Nothing is ever sealed: every free stretch of the wall line keeps a gap, and a piece that would cut off ground that could
    // be walked to before is left out (Reaches). So there is always more than one way in.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class FortPlanner
    {
        public const string Wall = "Fort_Wall", Scrap = "Fort_WallScrap", Gate = "Fort_Gate", Sign = "Fort_Sign", Dummy = "Fort_Dummy", Weights = "Fort_Weights",
            Bedroll = "Fort_Bedroll", Radio = "Fort_Radio", Seat = "Fort_Seat", Cards = "Fort_Cards";

        // everything Plan may set up, apart from crates
        public static readonly string[] Models =
        {
            Wall, Scrap, Gate, Sign, Dummy, Weights, Bedroll, Radio, Seat, Cards, CampKits.Watchpost, CampKits.Siren, CampKits.Banner, CampKits.Campfire, "Camp_Table", "Tent_Small"
        };

        // from the house to the wall
        public const float WallAt = 5.2f;
        public const float WallWidth = 2.4f, GateWidth = 3.2f;
        // a gap in the wall that is no gate: wide enough for player and raider
        public const float GapWidth = 2.2f;
        // so many walls in a row at most, then comes a gap
        public const int WallsInARow = 4;
        // between two things the player can always pass
        public const float Pass = 1.05f;
        // how far the planner looks beyond the wall
        public const float Around = 3.5f;
        public const float Cell = 0.5f;

        public enum Task { Gate, Fire, Eat, Train, Sleep, Watch }

        public readonly struct Piece
        {
            public readonly string Model;
            public readonly Vector2 At;
            public readonly float Yaw;

            public Piece(string model, Vector2 at, float yaw)
            {
                Model = model;
                At = at;
                Yaw = yaw;
            }
        }

        public readonly struct Post
        {
            public readonly Task Task;
            public readonly Vector2 At;
            public readonly float Yaw;

            public Post(Task task, Vector2 at, float yaw)
            {
                Task = task;
                At = at;
                Yaw = yaw;
            }
        }

        public sealed class Yard
        {
            public readonly List<Piece> Pieces = new List<Piece>();
            public readonly List<Post> Posts = new List<Post>();
            // the ways in, the main gate first, and where they lead (out of the fortress)
            public readonly List<Vector2> Gates = new List<Vector2>(), Out = new List<Vector2>();
            // the round of the men on the wall, between house and wall
            public readonly List<Vector2> Round = new List<Vector2>();
            public readonly List<Piece> Crates = new List<Piece>();
            public Vector2? Fire, Music;
            public Piece? Siren;
            public int Walls;
            // how many openings the line of the wall has once everything stands, gates and whatever stayed open
            public int WaysIn;
        }

        // Width and depth of what blocks the way; zero: one walks over it.
        public static Vector2 Footprint(string model)
        {
            switch (model)
            {
                case Wall:
                case Scrap: return new Vector2(WallWidth, 0.5f);
                case Gate: return new Vector2(GateWidth, 0.4f);
                case Sign: return new Vector2(0.3f, 0.3f);
                case Dummy: return new Vector2(0.6f, 0.5f);
                case Weights: return new Vector2(1.3f, 1.3f);
                case Radio: return new Vector2(0.9f, 0.55f);
                case Cards: return new Vector2(0.6f, 0.6f);
                case Bedroll:
                case Seat: return Vector2.zero;
                default: return CampKits.Footprint(model);
            }
        }

        static Rect Area(string model, Vector2 at, float yaw)
        {
            Vector2 size = Footprint(model);
            if (Mathf.RoundToInt(yaw / 90f) % 2 != 0)
                size = new Vector2(size.y, size.x);
            return new Rect(at - size * 0.5f, size);
        }

        // free: can somebody stand there (the NavMesh, so half a metre away from everything solid)? doors: the ways into the
        // house, on its wall. men: how many posts are wanted; big: with everything, else the small one of Valeria.
        public static Yard Plan(Vector2 size, System.Func<Vector2, bool> free, IReadOnlyList<Vector2> doors, int men, bool big, System.Random random)
        {
            var plan = new Planner(size, free, random);
            plan.Keep(doors);
            plan.BuildWalls(big);
            plan.FillYard(men, big);
            plan.WalkRound();
            plan.CountWaysIn();
            return plan.Yard;
        }

        sealed class Planner
        {
            public readonly Yard Yard = new Yard();
            readonly Vector2 half;
            readonly System.Func<Vector2, bool> free;
            readonly System.Random random;
            readonly List<Rect> solid = new List<Rect>();
            // the ground as cells: walkable, and still reached from outside
            readonly int columns, rows;
            readonly Vector2 corner;
            readonly bool[] ground;
            readonly bool[] reached;
            readonly bool[] now;
            readonly Stack<int> todo = new Stack<int>();

            public Planner(Vector2 size, System.Func<Vector2, bool> isFree, System.Random seed)
            {
                half = size * 0.5f;
                random = seed;
                corner = -(half + Vector2.one * (WallAt + Around));
                columns = Mathf.CeilToInt(-corner.x * 2f / Cell);
                rows = Mathf.CeilToInt(-corner.y * 2f / Cell);
                ground = new bool[columns * rows];
                reached = new bool[ground.Length];
                now = new bool[ground.Length];
                for (int i = 0; i < ground.Length; i++)
                    ground[i] = isFree(At(i));
                free = isFree;
                Flood(reached);
            }

            Vector2 At(int cell) => corner + new Vector2(cell % columns + 0.5f, cell / columns + 0.5f) * Cell;

            // Everything one can walk to from the edge of the picture.
            void Flood(bool[] into)
            {
                System.Array.Clear(into, 0, into.Length);
                todo.Clear();
                for (int i = 0; i < into.Length; i++)
                {
                    int x = i % columns, y = i / columns;
                    if (x == 0 || y == 0 || x == columns - 1 || y == rows - 1)
                        Visit(into, i);
                }
                while (todo.Count > 0)
                {
                    int i = todo.Pop(), x = i % columns, y = i / columns;
                    if (x > 0) Visit(into, i - 1);
                    if (x < columns - 1) Visit(into, i + 1);
                    if (y > 0) Visit(into, i - columns);
                    if (y < rows - 1) Visit(into, i + columns);
                }
            }

            void Visit(bool[] into, int cell)
            {
                if (into[cell] || !ground[cell])
                    return;
                into[cell] = true;
                todo.Push(cell);
            }

            // Would everything that could be reached before still be reached with this in the way? Then it is taken.
            bool Take(params Rect[] rects)
            {
                var gone = new List<int>();
                for (int i = 0; i < ground.Length; i++)
                    if (ground[i])
                        foreach (Rect r in rects)
                            if (Away(r, At(i)) < 0.5f)
                            {
                                ground[i] = false;
                                gone.Add(i);
                                break;
                            }
                Flood(now);
                bool ok = true;
                for (int i = 0; i < ground.Length && ok; i++)
                    ok = !ground[i] || !reached[i] || now[i];
                if (ok)
                {
                    solid.AddRange(rects);
                    return true;
                }
                foreach (int i in gone)
                    ground[i] = true;
                return false;
            }

            float Next(float from, float to) => from + (float)random.NextDouble() * (to - from);

            // ----- the wall -----

            readonly struct Side
            {
                public readonly Vector2 Out, Along;
                public readonly float Length, Yaw;

                public Side(int side, Vector2 half)
                {
                    Out = side == 0 ? Vector2.up : side == 1 ? Vector2.right : side == 2 ? Vector2.down : Vector2.left;
                    Along = side % 2 == 0 ? Vector2.right : Vector2.up;
                    Length = (side % 2 == 0 ? half.x : half.y) + WallAt;
                    Yaw = side * 90f;
                }

                public Vector2 On(Vector2 half, float t) => Out * ((Out.x != 0f ? half.x : half.y) + WallAt) + Along * t;
            }

            readonly List<Vector2> doors = new List<Vector2>();

            // Nothing stands in the house or before its doors.
            public void Keep(IReadOnlyList<Vector2> ways)
            {
                solid.Add(new Rect(-half, half * 2f));
                doors.AddRange(ways);
            }

            public void BuildWalls(bool big)
            {
                // free stretches of the wall line, side by side
                var stretches = new List<(Side side, float from, float to)>();
                for (int s = 0; s < 4; s++)
                {
                    var side = new Side(s, half);
                    float from = float.NaN;
                    for (float t = -side.Length; t <= side.Length + 0.24f; t += 0.25f)
                    {
                        Vector2 at = side.On(half, t);
                        bool open = t <= side.Length + 0.01f && free(at) && free(at + side.Out * 0.5f) && free(at - side.Out * 0.5f);
                        if (open && float.IsNaN(from))
                            from = t;
                        if (open || float.IsNaN(from))
                            continue;
                        stretches.Add((side, from, t - 0.25f));
                        from = float.NaN;
                    }
                }

                // the main gate before the door: where the wall line passes closest to it
                int main = -1;
                float gateAt = 0f, nearest = float.MaxValue;
                for (int i = 0; i < stretches.Count; i++)
                {
                    (Side side, float from, float to) = stretches[i];
                    if (to - from < GateWidth + 0.6f)
                        continue;
                    float low = from + GateWidth * 0.5f, high = to - GateWidth * 0.5f;
                    if (doors.Count == 0 && to - from > -nearest)
                    {
                        nearest = -(to - from);
                        (main, gateAt) = (i, (low + high) * 0.5f);
                    }
                    for (int d = 0; d < doors.Count; d++)
                    {
                        float t = Mathf.Clamp(Vector2.Dot(doors[d], side.Along), low, high);
                        float away = Vector2.Distance(side.On(half, t), doors[d]);
                        if (away < nearest - 0.01f)
                            (nearest, main, gateAt) = (away, i, t);
                    }
                }

                for (int i = 0; i < stretches.Count; i++)
                {
                    (Side side, float from, float to) = stretches[i];
                    if (i == main)
                    {
                        Vector2 at = side.On(half, gateAt);
                        // the posts of the gate, the way between them stays open
                        Vector2 post = side.Along * (GateWidth * 0.5f - 0.2f);
                        var size = Vector2.one * 0.4f;
                        if (Take(new Rect(at + post - size * 0.5f, size), new Rect(at - post - size * 0.5f, size)))
                            Yard.Pieces.Add(new Piece(Gate, at, side.Yaw));
                        Yard.Gates.Insert(0, at);
                        Yard.Out.Insert(0, side.Out);
                        Fill(side, from, gateAt - GateWidth * 0.5f, false, true);
                        Fill(side, gateAt + GateWidth * 0.5f, to, true, false);
                    }
                    else
                        Fill(side, from, to, false, false);
                }
                // whoever comes from outside reads it before he is in
                for (int i = 0; i < Yard.Gates.Count && i < (big ? 3 : 2); i++)
                {
                    Vector2 along = new Vector2(Yard.Out[i].y, -Yard.Out[i].x);
                    foreach (float s in new[] { 2.4f, -2.4f })
                        if (Place(Sign, Yard.Gates[i] + Yard.Out[i] * 1.9f + along * s, YawOf(Yard.Out[i])))
                            break;
                }
            }

            // Walls from here to there. gateLeft, gateRight: a gate is at that end, so the wall may begin right there; else a
            // stretch that is closed at both ends would shut, so it keeps a gap.
            void Fill(in Side side, float from, float to, bool gateLeft, bool gateRight)
            {
                float length = to - from;
                bool needsGap = !gateLeft && !gateRight;
                if (length < WallWidth + (needsGap ? GapWidth : 0f))
                    return;
                int most = Mathf.FloorToInt((length - (needsGap ? GapWidth : 0f)) / WallWidth);
                // long ones get more ways in
                int gaps = needsGap ? 1 : 0;
                while (most > (gaps + (needsGap ? 0 : 1)) * WallsInARow * 1.5f)
                {
                    gaps++;
                    most = Mathf.FloorToInt((length - gaps * GapWidth) / WallWidth);
                }
                if (most <= 0)
                    return;

                // blocks of walls with the gaps between them; what is left over widens the gaps, or lies at the free end
                int blocks = gaps + 1;
                if (gaps == 1 && needsGap && most == 1)
                    blocks = 1;
                float spare = length - most * WallWidth;
                float gap = gaps > 0 ? spare / gaps : 0f;
                float at = gateLeft || gaps > 0 ? from : to - most * WallWidth;
                if (gaps == 0 && spare >= 1.2f)
                    WayIn(side, gateLeft ? to - spare * 0.5f : from + spare * 0.5f);
                int left = most;
                for (int b = 0; b < blocks && left > 0; b++)
                {
                    int here = Mathf.CeilToInt(left / (float)(blocks - b));
                    for (int i = 0; i < here; i++)
                    {
                        float middle = at + (i + 0.5f) * WallWidth;
                        string model = random.NextDouble() < 0.62 ? Wall : Scrap;
                        Vector2 spot = side.On(half, middle);
                        if (Take(Area(model, spot, side.Yaw)))
                        {
                            Yard.Pieces.Add(new Piece(model, spot, side.Yaw));
                            Yard.Walls++;
                        }
                    }
                    at += here * WallWidth;
                    left -= here;
                    if (b < gaps)
                        WayIn(side, at + gap * 0.5f);
                    at += gap;
                }
            }

            void WayIn(in Side side, float t)
            {
                Yard.Gates.Add(side.On(half, t));
                Yard.Out.Add(side.Out);
            }

            // ----- the yard -----

            static float YawOf(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;

            static float Away(Rect r, Vector2 p) =>
                new Vector2(Mathf.Max(0f, r.xMin - p.x, p.x - r.xMax), Mathf.Max(0f, r.yMin - p.y, p.y - r.yMax)).magnitude;

            static float Gap(Rect a, Rect b) =>
                new Vector2(Mathf.Max(0f, a.xMin - b.xMax, b.xMin - a.xMax), Mathf.Max(0f, a.yMin - b.yMax, b.yMin - a.yMax)).magnitude;

            // Room all round a thing of this size: free ground half a metre further than it reaches is a metre to the next wall.
            bool Room(Rect r, float more)
            {
                foreach (Rect other in solid)
                    if (Gap(r, other) < Pass)
                        return false;
                float reach = Pass - 0.45f + more;
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++)
                        if (!free(r.center + new Vector2(x * (r.width * 0.5f + reach), y * (r.height * 0.5f + reach))))
                            return false;
                foreach (Vector2 gate in Yard.Gates)
                    if (Away(r, gate) < 2f)
                        return false;
                foreach (Vector2 door in doors)
                    if (Away(r, door) < 2.4f)
                        return false;
                return true;
            }

            bool Place(string model, Vector2 at, float yaw)
            {
                Rect r = Area(model, at, yaw);
                foreach (Vector2 taken in standing)
                    if (Away(r, taken) < 0.75f)
                        return false;
                if (!Room(r, 0f) || Footprint(model) != Vector2.zero && !Take(r))
                    return false;
                Yard.Pieces.Add(new Piece(model, at, yaw));
                return true;
            }

            readonly List<Vector2> standing = new List<Vector2>();

            bool Inside(Vector2 p) => Mathf.Abs(p.x) < half.x + WallAt && Mathf.Abs(p.y) < half.y + WallAt;

            // Somewhere between house and wall, near a point or anywhere.
            bool Find(System.Func<Vector2, bool> fits, Vector2? near, float within, out Vector2 at)
            {
                for (int tries = 0; tries < 90; tries++)
                {
                    if (near.HasValue)
                    {
                        float angle = Next(0f, Mathf.PI * 2f), far = Next(0f, within);
                        at = near.Value + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * far;
                    }
                    else
                        at = new Vector2(Next(-half.x - WallAt, half.x + WallAt), Next(-half.y - WallAt, half.y + WallAt));
                    // on half metres, so things stand in line with house and wall
                    at = new Vector2(Mathf.Round(at.x * 4f) / 4f, Mathf.Round(at.y * 4f) / 4f);
                    if (Inside(at) && (Mathf.Abs(at.x) > half.x || Mathf.Abs(at.y) > half.y) && fits(at))
                        return true;
                }
                at = Vector2.zero;
                return false;
            }

            // The way from the house out to the nearest piece of wall.
            Vector2 Outward(Vector2 p)
            {
                float x = Mathf.Abs(p.x) - half.x, y = Mathf.Abs(p.y) - half.y;
                return x > y ? new Vector2(Mathf.Sign(p.x), 0f) : new Vector2(0f, Mathf.Sign(p.y));
            }

            bool Put(string model, Vector2? near, float within, System.Func<Vector2, float> yaw, out Vector2 at) =>
                Find(p => Place(model, p, yaw(p)), near, within, out at);

            bool Stand(Task task, Vector2 at, float yaw)
            {
                if (!free(at))
                    return false;
                foreach (Rect r in solid)
                    if (Away(r, at) < 0.5f)
                        return false;
                foreach (Vector2 other in standing)
                    if (Vector2.Distance(other, at) < 1.1f)
                        return false;
                standing.Add(at);
                Yard.Posts.Add(new Post(task, at, yaw));
                return true;
            }

            public void FillYard(int men, bool big)
            {
                // guards beside the ways in, looking out
                for (int i = 0; i < Yard.Gates.Count && i < 2; i++)
                {
                    Vector2 along = new Vector2(Yard.Out[i].y, -Yard.Out[i].x);
                    foreach (float s in new[] { 1.1f, -1.1f, 0.4f })
                        if (Stand(Task.Gate, Yard.Gates[i] - Yard.Out[i] * 1.3f + along * s, YawOf(Yard.Out[i])))
                            break;
                }

                Vector2? home = Yard.Gates.Count > 0 ? Yard.Gates[0] - Yard.Out[0] * 2.5f : (Vector2?)null;
                Vector2 at;
                // the lookout first, he needs the most room; then the alarm
                Put(CampKits.Watchpost, null, 0f, p => YawOf(Outward(p)), out _);
                if (Put(CampKits.Siren, home, 7f, p => YawOf(Outward(p)), out at) || Put(CampKits.Siren, null, 0f, p => YawOf(Outward(p)), out at))
                    Yard.Siren = Last();

                // by the fire, seats around it
                if (Find(p => Fire(p), home, 9f, out at) || Find(p => Fire(p), null, 0f, out at))
                {
                    Yard.Fire = at;
                    Yard.Pieces.Add(new Piece(CampKits.Campfire, at, 0f));
                    solid.Add(new Rect(at - Vector2.one * 0.35f, Vector2.one * 0.7f));
                    float first = Next(0f, 360f);
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 way = Turn(first + i * 120f);
                        if (Stand(Task.Fire, at + way * 1.45f, YawOf(-way)))
                            Yard.Pieces.Add(new Piece(Seat, at + way * 1.55f, YawOf(-way)));
                    }
                }

                // what is worth the fight
                for (int i = 0; i < (big ? 2 : 1); i++)
                    if (Put("Crate", null, 0f, p => YawOf(-Outward(p)), out at))
                    {
                        Yard.Crates.Add(Last());
                        Yard.Pieces.RemoveAt(Yard.Pieces.Count - 1);
                    }

                if (Put(Radio, Yard.Fire, 6f, p => YawOf((Yard.Fire ?? Vector2.zero) - p, 90f), out at) || Put(Radio, null, 0f, p => YawOf(Outward(p)), out at))
                    Yard.Music = at;
                if (Put("Camp_Table", Yard.Fire, 9f, p => YawOf(Outward(p)), out at) || Put("Camp_Table", null, 0f, p => YawOf(Outward(p)), out at))
                {
                    Vector2 way = Turn(Last().Yaw);
                    foreach (Vector2 side in new[] { way, -way })
                        if (Stand(Task.Eat, at + side * 0.95f, YawOf(-side)))
                            Yard.Pieces.Add(new Piece(Seat, at + side * 1f, YawOf(-side)));
                }

                if (Put(Dummy, null, 0f, p => YawOf(-Outward(p)), out at))
                    Stand(Task.Train, at + Turn(Last().Yaw) * 1.05f, Last().Yaw + 180f);
                if (Put("Tent_Small", null, 0f, p => YawOf(-Outward(p)), out at))
                    Sleeper(at + Turn(Last().Yaw) * 2.3f);
                Sleeper(null);
                if (big)
                {
                    if (Put(Weights, null, 0f, p => YawOf(-Outward(p)), out at))
                        Stand(Task.Train, at - Turn(Last().Yaw) * 1.3f, Last().Yaw);
                    Put(CampKits.Watchpost, null, 0f, p => YawOf(Outward(p)), out _);
                    Put("Tent_Small", null, 0f, p => YawOf(-Outward(p)), out _);
                }
                // flags beside the main gate
                if (Yard.Gates.Count > 0)
                {
                    Vector2 along = new Vector2(Yard.Out[0].y, -Yard.Out[0].x);
                    foreach (float s in new[] { 2.6f, -2.6f })
                        Place(CampKits.Banner, Yard.Gates[0] - Yard.Out[0] * 1.6f + along * s, YawOf(Yard.Out[0]));
                }
                Put(CampKits.Banner, null, 0f, p => YawOf(Outward(p)), out _);
                // whoever is left keeps watch
                for (int i = 0; i < men; i++)
                    if (Find(p => Quiet(p), null, 0f, out at))
                        Stand(Task.Watch, at, YawOf(Outward(at)));
            }

            static float YawOf(Vector2 way, float step) => Mathf.Round(YawOf(way) / step) * step;

            static Vector2 Turn(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));

            Piece Last() => Yard.Pieces[Yard.Pieces.Count - 1];

            bool Quiet(Vector2 p)
            {
                foreach (Rect r in solid)
                    if (Away(r, p) < 0.7f)
                        return false;
                return free(p);
            }

            bool Fire(Vector2 p) => Room(new Rect(p - Vector2.one * 0.5f, Vector2.one), 0.6f);

            void Sleeper(Vector2? near)
            {
                if (!Find(p => Room(new Rect(p - new Vector2(0.5f, 0.5f), Vector2.one), 0.2f), near, near.HasValue ? 0.8f : 0f, out Vector2 at))
                    return;
                // the head to the house
                float yaw = YawOf(Outward(at));
                if (Stand(Task.Sleep, at, yaw))
                    Yard.Pieces.Add(new Piece(Bedroll, at, yaw + 180f));
            }

            // Once around on the line of the wall: every stretch of more than a metre where one gets through.
            public void CountWaysIn()
            {
                bool open = false, first = false, any = false;
                float from = 0f, at = 0f;
                for (int s = 0; s < 4; s++)
                {
                    var side = new Side(s, half);
                    float way = s == 0 || s == 3 ? 1f : -1f;
                    for (float t = -side.Length; t < side.Length; t += 0.25f, at += 0.25f)
                    {
                        bool now = Clear(side.On(half, t * way));
                        if (!any)
                            (first, any) = (now, true);
                        if (now && !open)
                            from = at;
                        if (!now && open && at - from >= 1f)
                            Yard.WaysIn++;
                        open = now;
                    }
                }
                // the last one goes on where the first one began
                if (open && (!first || Yard.WaysIn == 0) && at - from >= 1f)
                    Yard.WaysIn++;
            }

            bool Clear(Vector2 p)
            {
                foreach (Rect r in solid)
                    if (Away(r, p) < 0.5f)
                        return false;
                return free(p);
            }

            // ----- the round -----

            public void WalkRound()
            {
                for (int s = 0; s < 4; s++)
                {
                    var side = new Side(s, half);
                    // clockwise: +z to the right, +x down, -z to the left, -x up
                    float way = s == 0 || s == 3 ? 1f : -1f;
                    foreach (float t in new[] { -0.75f, 0f, 0.75f })
                        foreach (float inward in new[] { 1.5f, 2.2f, 3f })
                        {
                            Vector2 at = side.On(half, t * way * (side.Length - WallAt * 0.5f)) - side.Out * inward;
                            if (!Quiet(at))
                                continue;
                            Yard.Round.Add(at);
                            break;
                        }
                }
            }
        }
    }
}
