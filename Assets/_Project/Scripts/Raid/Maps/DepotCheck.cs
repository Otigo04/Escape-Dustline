#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Looks at Tungelheim Depot as numbers, without a scene: does anything stand in something else, on the rails or half on
    // a platform, is every post, container, quest place, start and exit free, and can all of them be walked to, also after
    // the shunter has moved the wagons. One line per problem. Used by DepotLayoutTests and by the builder before it builds.
    public static class DepotCheck
    {
        // whoever stands closer to the middle of a through track is hit by the train (half a train and a bit)
        const float TrainRoom = 1.9f;

        public readonly struct Box
        {
            public readonly string Name, Variant;
            public readonly Vector2 Center, Half;
            public readonly float Yaw, Height;

            public Box(string name, Vector2 center, float width, float depth, float yaw, float height, string variant = null)
            {
                Name = name;
                Center = center;
                Half = new Vector2(width, depth) * 0.5f;
                Yaw = yaw;
                Height = height;
                Variant = variant;
            }

            public float Reach => Half.magnitude;

            // from its edge, 0 inside
            public float Distance(Vector2 p)
            {
                Vector2 local = DepotLayout.Turn(p - Center, -Yaw);
                float x = Mathf.Max(0f, Mathf.Abs(local.x) - Half.x), y = Mathf.Max(0f, Mathf.Abs(local.y) - Half.y);
                return Mathf.Sqrt(x * x + y * y);
            }

            public IEnumerable<Vector2> Corners()
            {
                foreach (int sx in new[] { -1, 1 })
                    foreach (int sy in new[] { -1, 1 })
                        yield return Center + DepotLayout.Turn(new Vector2(Half.x * sx, Half.y * sy), Yaw);
            }

            // how deep the two are in each other, 0 = apart
            public static float Overlap(Box a, Box b)
            {
                float least = float.MaxValue;
                foreach (Box box in new[] { a, b })
                    foreach (Vector2 unit in new[] { Vector2.right, Vector2.up })
                    {
                        Vector2 axis = DepotLayout.Turn(unit, box.Yaw);
                        float gap = Mathf.Abs(Vector2.Dot(b.Center - a.Center, axis)) - a.Along(axis) - b.Along(axis);
                        if (gap >= 0f)
                            return 0f;
                        least = Mathf.Min(least, -gap);
                    }
                return least;
            }

            // how far apart two boxes stand, 0 if they touch
            public static float Gap(Box a, Box b)
            {
                if (Overlap(a, b) > 0f)
                    return 0f;
                float least = float.MaxValue;
                foreach (Vector2 c in a.Corners())
                    least = Mathf.Min(least, b.Distance(c));
                foreach (Vector2 c in b.Corners())
                    least = Mathf.Min(least, a.Distance(c));
                return least;
            }

            // A slit between two things looks like a way, but nobody fits through it: they should touch, nearly touch or leave
            // room to walk.
            public static bool Slit(Box a, Box b)
            {
                if ((a.Center - b.Center).magnitude > a.Reach + b.Reach + SlitTo)
                    return false;
                float gap = Gap(a, b);
                return gap > SlitFrom && gap < SlitTo;
            }

            const float SlitFrom = 0.35f, SlitTo = 1f;

            float Along(Vector2 axis) => Half.x * Mathf.Abs(Vector2.Dot(DepotLayout.Turn(Vector2.right, Yaw), axis)) + Half.y * Mathf.Abs(Vector2.Dot(DepotLayout.Turn(Vector2.up, Yaw), axis));
        }

        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        public static IEnumerable<Box> Of(string piece, float x, float z, float yaw, string variant)
        {
            foreach (Rect r in DepotKit.Footprint(piece))
                yield return new Box($"{piece} at {x:0.#},{z:0.#}", new Vector2(x, z) + DepotLayout.Turn(r.center, yaw), r.width, r.height, yaw, DepotKit.Info(piece).Size.y, variant);
        }

        // The walls of a building one can enter, with its doors cut out, where nobody measured them.
        static IEnumerable<Box> Walls(DepotLayout.Structure s)
        {
            const float Thick = 0.4f;
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2;
                float sign = side % 2 == 0 ? 1f : -1f, length = alongX ? s.Size.x : s.Size.y, off = (alongX ? s.Size.y : s.Size.x) * 0.5f;
                var cuts = new List<Vector2>();
                foreach (DepotLayout.Opening o in s.Doors)
                    if (Mathf.Abs((alongX ? o.At.y : o.At.x) - sign * off) < 0.01f)
                    {
                        float at = alongX ? o.At.x : o.At.y;
                        cuts.Add(new Vector2(at - o.Width * 0.5f, at + o.Width * 0.5f));
                    }
                float from = -length * 0.5f;
                cuts.Add(new Vector2(length * 0.5f, 0f));
                foreach (Vector2 cut in cuts)
                {
                    float middle = (from + cut.x) * 0.5f, wide = cut.x - from;
                    var at = alongX ? new Vector2(middle, sign * (off - Thick * 0.5f)) : new Vector2(sign * (off - Thick * 0.5f), middle);
                    if (wide > 0.05f)
                        yield return new Box("wall of " + s.Id, Flat(s.Center) + DepotLayout.Turn(at, s.Yaw), alongX ? wide : Thick, alongX ? Thick : wide, s.Yaw, s.Height);
                    from = cut.y;
                }
            }
        }

        // Everything that stands for good; wagons and dressing apart.
        public static List<Box> Solids()
        {
            var list = new List<Box>();
            foreach (DepotLayout.Structure s in DepotLayout.Structures)
                if (DepotMeasures.Models.ContainsKey(s.Model))
                    foreach (Rect r in DepotKit.Footprint(s.Model))
                        list.Add(new Box((s.Enterable ? "wall of " : "") + s.Id, Flat(s.Center) + DepotLayout.Turn(r.center, s.Yaw), r.width, r.height, s.Yaw, s.Height));
                else if (s.Enterable)
                    list.AddRange(Walls(s));
                else
                    list.Add(new Box(s.Id, Flat(s.Center), s.Size.x, s.Size.y, s.Yaw, s.Height));
            // a stall as slices, it gets wider towards the back
            for (int i = 0; i < DepotPlan.Stalls; i++)
                for (int k = 0; k < 5; k++)
                {
                    float deep = (k + 0.5f) * DepotPlan.StallDepth / 5f;
                    Vector2 at = Flat(DepotPlan.Turntable) + DepotLayout.StallWay(i) * (DepotPlan.ArenaRadius + deep);
                    list.Add(new Box("stall " + i, at, DepotKit.StallHalfWidth(deep) * 2f - 0.7f, DepotPlan.StallDepth / 5f, DepotPlan.StallAngle(i), 7f));
                }
            foreach (ValeriaLayout.Prop p in DepotLayout.Props)
                if (DepotKit.Info(p.Piece).Solid)
                    list.AddRange(Of(p.Piece, p.X, p.Z, p.Yaw, p.Variant));
            foreach (ValeriaLayout.Prop p in DepotLayout.LineProps)
                if (DepotKit.Info(p.Piece).Solid)
                    list.AddRange(Of(p.Piece, p.X, p.Z, p.Yaw, p.Variant));
            foreach (var (at, yaw) in DepotLayout.Buffers)
                list.AddRange(Of("Depot_Buffer", at.x, at.y, yaw, null));
            // cab and winch on the bridge of the turntable
            foreach (Rect r in DepotKit.Footprint("Depot_Turntable"))
                list.Add(new Box("turntable", Flat(DepotPlan.Turntable) + DepotLayout.Turn(r.center, DepotPlan.StallAngle(DepotLayout.BridgeStall)), r.width, r.height, DepotPlan.StallAngle(DepotLayout.BridgeStall), 2f));
            return list;
        }

        public static List<Box> Dressing()
        {
            var list = new List<Box>();
            foreach (PropSpot s in DepotDressing.Generate())
                if (DepotKit.Info(s.Piece).Solid)
                    list.AddRange(Of(s.Piece, s.Position.x, s.Position.z, s.Yaw, null));
            return list;
        }

        public static Box BoxOf(string model, int siding, float x) => new Box(model, new Vector2(x, DepotPlan.SidingZ[siding]), DepotLayout.WagonWidth, DepotLayout.WagonLength, 90f, 3.8f);

        public static List<Box> Wagons()
        {
            var list = new List<Box>();
            foreach (DepotLayout.Wagon w in DepotLayout.Wagons)
                list.Add(BoxOf(w.Model, w.Siding, w.X));
            return list;
        }

        // width and depth of the container models
        public static Vector2 SizeOf(string container)
        {
            switch (container)
            {
                case "SupplyCrate": return new Vector2(1.4f, 1f);
                case "WeaponCase": return new Vector2(1.7f, 0.72f);
                case "DuffelBag": return new Vector2(1.38f, 0.77f);
                case "Suitcase": return new Vector2(1.18f, 0.86f);
                case "ScrapPile": return new Vector2(1.22f, 1.05f);
                case "Toolbox": return new Vector2(1.02f, 0.55f);
                case "Footlocker": return new Vector2(0.97f, 0.6f);
                case "MedicalBox": return new Vector2(0.85f, 0.7f);
                default: return new Vector2(0.64f, 0.36f);
            }
        }

        // ----- all of it -----

        public static List<string> Problems()
        {
            var problems = new List<string>();
            List<Box> solids = Solids(), wagons = Wagons(), dressing = Dressing();
            Standing(problems, solids, wagons, dressing);
            var all = new List<Box>(solids);
            all.AddRange(dressing);
            Free(problems, all, wagons);
            Ground(problems);
            Ways(problems, all, wagons);
            Shunting(problems, all);
            return problems;
        }

        // nothing in anything else, on the rails, over the edge or half on a platform
        static void Standing(List<string> problems, List<Box> solids, List<Box> wagons, List<Box> dressing)
        {
            var all = new List<Box>(solids);
            all.AddRange(wagons);
            for (int i = 0; i < all.Count; i++)
                for (int k = i + 1; k < all.Count; k++)
                    if (!SameThing(all[i].Name, all[k].Name) && Box.Overlap(all[i], all[k]) > 0.05f)
                        problems.Add($"{all[i].Name} stands in {all[k].Name}");
            // things of the line (fences, poles) may touch each other
            foreach (Box d in dressing)
                foreach (Box s in all)
                    if (Box.Overlap(d, s) > 0.05f)
                        problems.Add($"dressing {d.Name} stands in {s.Name}");

            foreach (PropSpot s in DepotDressing.Generate())
                if (DepotLayout.HeightAt(s.Position.x, s.Position.z) > 0f)
                    problems.Add($"dressing {s.Piece} at {s.Position} is stuck in a platform");

            var loose = new List<Box>(solids);
            // the crown of a tree may hang over the edge and beside a train
            loose.AddRange(dressing.FindAll(b => !b.Name.StartsWith("Tree_")));
            foreach (Box b in loose)
            {
                foreach (Vector2 c in b.Corners())
                    if (Mathf.Max(Mathf.Abs(c.x), Mathf.Abs(c.y)) > DepotLayout.Half + 0.3f)
                    {
                        problems.Add($"{b.Name} reaches over the edge");
                        break;
                    }
                foreach (float z in new[] { DepotPlan.FreightZ, DepotPlan.MainZ, DepotPlan.PlatformZ })
                    if (TouchesBand(b, z, TrainRoom - 0.1f, -DepotLayout.Half, DepotLayout.Half))
                        problems.Add($"{b.Name} stands in the way of the trains at z {z}");
                foreach (float z in DepotPlan.SidingZ)
                    if (TouchesBand(b, z, DepotLayout.WagonWidth * 0.5f + 0.2f, DepotPlan.SidingFrom, DepotPlan.SidingTo))
                        problems.Add($"{b.Name} stands in the way of the shunter at z {z}");
                if (b.Name.StartsWith("wall of") || b.Name.StartsWith("Depot_TrainShed"))
                    continue;
                float low = float.MaxValue, high = 0f;
                foreach (Vector2 c in b.Corners())
                {
                    float h = DepotLayout.HeightAt(c.x, c.y);
                    low = Mathf.Min(low, h);
                    high = Mathf.Max(high, h);
                }
                if (high - low > 0.05f)
                    problems.Add($"{b.Name} stands half on a platform");
            }
            // the way of the shunter from the east, the fan in the west, the place where a train may tip over, and the
            // ways of the wagons the Switchman sends across his circle
            foreach (DepotLayout.Track t in DepotLayout.Tracks)
                if (t.Id.StartsWith("lead_") || t.Id.StartsWith("siding_"))
                    for (float d = 0f; d < t.Line.Length; d += 0.5f)
                    {
                        t.Line.Sample(d, out Vector2 at, out _);
                        if (at.x > DepotPlan.SidingFrom + 2f && at.x < DepotPlan.SidingTo || Mathf.Abs(at.x) > DepotLayout.Half)
                            continue;
                        foreach (Box b in loose)
                            if (b.Distance(at) < 1.6f && !b.Name.StartsWith("Depot_Buffer"))
                                problems.Add($"{b.Name} stands on the rails of {t.Id} at {at}");
                    }
            var wreck = new Box("", DepotWreck.Area.center, DepotWreck.Area.width, DepotWreck.Area.height, 0f, 1f);
            foreach (Box b in loose)
                if (Box.Overlap(b, wreck) > 0f)
                    problems.Add($"{b.Name} stands where the derailed wagons will lie");
            for (int i = 0; i < DepotPlan.Stalls; i++)
                for (float d = 9.5f; d < DepotPlan.ArenaRadius + 1f; d += 0.5f)
                {
                    Vector2 at = Flat(DepotPlan.Turntable) - DepotLayout.StallWay(i) * d;
                    foreach (Box b in loose)
                        if (b.Distance(at) < 1.5f && !b.Name.StartsWith("stall"))
                            problems.Add($"{b.Name} stands in the way of the wagons from stall {i}");
                    foreach (DepotLayout.ContainerSpot c in DepotLayout.Containers)
                        if ((new Vector2(c.X, c.Z) - at).magnitude < 1.8f)
                            problems.Add($"container {c.Model} at {c.X},{c.Z} lies in the way of the wagons from stall {i}");
                }
            foreach (Box w in wagons)
                if (w.Center.x - w.Half.y < DepotPlan.SidingFrom || w.Center.x + w.Half.y > DepotPlan.SidingTo)
                    problems.Add($"{w.Name} at {w.Center} is outside its siding");
        }

        // no two yards in one plane, and whole pieces in every wall
        static void Ground(List<string> problems)
        {
            SuburbsLayout.Patch[] patches = DepotLayout.Patches;
            for (int i = 0; i < patches.Length; i++)
                for (int k = i + 1; k < patches.Length; k++)
                {
                    Rect a = patches[i].Area, b = patches[k].Area;
                    float wide = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), deep = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
                    if (wide > 0.01f && deep > 0.01f && DepotLayout.LowPatch(patches[i]) == DepotLayout.LowPatch(patches[k]))
                        problems.Add($"the ground of {patches[i].Id} and {patches[k].Id} flickers on {wide * deep:0} m2");
                }
            foreach (ValeriaLayout.WallLine wall in DepotLayout.Walls)
            {
                float piece = DepotKit.Info(wall.Piece).Size.x, pieces = Vector2.Distance(wall.From, wall.To) / piece;
                if (Mathf.Abs(piece - Vector2.Distance(wall.From, wall.To) / Mathf.Max(1, Mathf.RoundToInt(pieces))) > 0.12f)
                    problems.Add($"{wall.Piece} from {wall.From} is {pieces:0.0} pieces long");
            }
        }

        // parts of one thing, or of two that share a wall
        static bool SameThing(string a, string b) => a == b || a.StartsWith("stall") && b.StartsWith("stall");

        static bool TouchesBand(Box b, float z, float half, float xMin, float xMax)
        {
            var band = new Box("", new Vector2((xMin + xMax) * 0.5f, z), xMax - xMin, half * 2f, 0f, 1f);
            return Box.Overlap(b, band) > 0f;
        }

        // posts, containers, starts and exits have room
        static void Free(List<string> problems, List<Box> solids, List<Box> wagons)
        {
            var all = new List<Box>(solids);
            all.AddRange(wagons);
            void Room(string what, Vector2 p, float radius)
            {
                foreach (Box b in all)
                    if (b.Distance(p) < radius)
                        problems.Add($"{what} at {p.x:0.#},{p.y:0.#}: no room, {b.Name} is {b.Distance(p):0.##} away");
            }

            foreach (DepotLayout.Squad s in DepotLayout.Squads)
            {
                Room("squad " + s.Id, Flat(s.Position), 0.7f);
                for (int i = 0; i < s.Waypoints.Length; i++)
                    Room($"squad {s.Id} waypoint {i}", Flat(s.Waypoints[i]), 0.6f);
            }
            foreach (DepotLayout.ContainerSpot c in DepotLayout.Containers)
            {
                Room("container " + c.Model, new Vector2(c.X, c.Z), 0.45f);
                Vector2 size = SizeOf(c.Model);
                var box = new Box("", new Vector2(c.X, c.Z), size.x, size.y, c.Yaw, 1f);
                foreach (Box b in all)
                    if (Box.Overlap(box, b) > 0.05f)
                        problems.Add($"container {c.Model} at {c.X:0.##},{c.Z:0.##} stands {Box.Overlap(box, b):0.##} m in {b.Name}");
            }
            foreach (ValeriaLayout.Exit e in DepotLayout.Exits)
                Room("exit " + e.Id, Flat(e.Position), 1.5f);
            foreach (Vector2 start in DepotLayout.PlayerStarts)
                Room("start", start, 1.5f);
            foreach (Vector2 spot in DepotLayout.ReinforcementSpots)
                Room("reinforcements", spot, 1f);

            for (int i = 0; i < DepotLayout.Containers.Length; i++)
            {
                DepotLayout.ContainerSpot a = DepotLayout.Containers[i];
                var p = new Vector2(a.X, a.Z);
                foreach (float z in new[] { DepotPlan.FreightZ, DepotPlan.MainZ, DepotPlan.PlatformZ })
                    if (Mathf.Abs(a.Z - z) < TrainRoom + 0.4f)
                        problems.Add($"container {a.Model} at {p} lies on the rails");
                for (int k = i + 1; k < DepotLayout.Containers.Length; k++)
                    if ((p - new Vector2(DepotLayout.Containers[k].X, DepotLayout.Containers[k].Z)).magnitude < 1.6f)
                        problems.Add($"containers {a.Model} and {DepotLayout.Containers[k].Model} at {p} are too close");
            }

            for (int i = 0; i < DepotLayout.PlayerStarts.Length; i++)
            {
                Vector2 start = DepotLayout.PlayerStarts[i];
                if (Mathf.Max(Mathf.Abs(start.x), Mathf.Abs(start.y)) > DepotLayout.Half - 1.6f)
                    problems.Add($"start {start} is too close to the edge");
                for (int k = i + 1; k < DepotLayout.PlayerStarts.Length; k++)
                    if ((start - DepotLayout.PlayerStarts[k]).magnitude < 20f)
                        problems.Add($"starts {start} and {DepotLayout.PlayerStarts[k]} are too close");
                foreach (DepotLayout.Squad s in DepotLayout.Squads)
                {
                    float need = s.Boss ? 40f : 18f;
                    if ((Flat(s.Position) - start).magnitude < need)
                        problems.Add($"start {start} is only {(Flat(s.Position) - start).magnitude:0.#} m from squad {s.Id}");
                    foreach (Vector3 w in s.Waypoints)
                        if ((Flat(w) - start).magnitude < 14f)
                            problems.Add($"squad {s.Id} walks past start {start}");
                }
                foreach (DepotLayout.ContainerSpot c in DepotLayout.Containers)
                    if ((new Vector2(c.X, c.Z) - start).magnitude < 3f)
                        problems.Add($"start {start} is on container {c.Model}");
                bool far = false;
                foreach (ValeriaLayout.Exit e in DepotLayout.Exits)
                    far |= e.Id != DepotLayout.TrainExit && (Flat(e.Position) - start).magnitude >= 50f;
                if (!far)
                    problems.Add($"start {start} has no exit further than 50 m");
            }
        }

        // ----- walking -----

        // The ground as cells: where a body fits and how high it stands. A deck is reached over its ramps only.
        public sealed class Grid
        {
            public const float Cell = 0.25f, Body = 0.45f, Step = 0.35f;
            public readonly int Size = Mathf.RoundToInt(DepotLayout.Half * 2f / Cell);
            readonly bool[] blocked;
            readonly float[] height;

            public Grid(List<Box> solids)
            {
                blocked = new bool[Size * Size];
                height = new float[Size * Size];
                foreach (DepotLayout.Floor f in DepotLayout.Floors)
                    Heights(f.Area);
                foreach (DepotLayout.Structure s in DepotLayout.Structures)
                    if (s.Floor > 0f)
                        Heights(new Rect(s.Center.x - 8f, s.Center.z - 8f, 16f, 16f));
                foreach (Box b in solids)
                    Block(b);
            }

            Grid(Grid other)
            {
                blocked = (bool[])other.blocked.Clone();
                height = other.height;
            }

            // the same ground with more on it
            public Grid With(List<Box> more)
            {
                var grid = new Grid(this);
                foreach (Box b in more)
                    grid.Block(b);
                return grid;
            }

            public Vector2 At(int i) => new Vector2((i % Size + 0.5f) * Cell - DepotLayout.Half, (i / Size + 0.5f) * Cell - DepotLayout.Half);

            int Column(float v) => Mathf.Clamp(Mathf.FloorToInt((v + DepotLayout.Half) / Cell), 0, Size - 1);

            public int Index(Vector2 p) => Column(p.y) * Size + Column(p.x);

            void Heights(Rect area)
            {
                for (int y = Column(area.yMin); y <= Column(area.yMax); y++)
                    for (int x = Column(area.xMin); x <= Column(area.xMax); x++)
                    {
                        Vector2 p = At(y * Size + x);
                        height[y * Size + x] = DepotLayout.HeightAt(p.x, p.y);
                    }
            }

            void Block(Box b)
            {
                float reach = b.Reach + Body;
                for (int y = Column(b.Center.y - reach); y <= Column(b.Center.y + reach); y++)
                    for (int x = Column(b.Center.x - reach); x <= Column(b.Center.x + reach); x++)
                        if (b.Distance(At(y * Size + x)) < Body)
                            blocked[y * Size + x] = true;
            }

            // which cells can be reached from here
            public bool[] Reach(Vector2 from)
            {
                var seen = new bool[Size * Size];
                var open = new Queue<int>();
                int start = Index(from);
                seen[start] = true;
                open.Enqueue(start);
                while (open.Count > 0)
                {
                    int i = open.Dequeue(), x = i % Size, y = i / Size;
                    if (x > 0) Visit(i, i - 1);
                    if (x < Size - 1) Visit(i, i + 1);
                    if (y > 0) Visit(i, i - Size);
                    if (y < Size - 1) Visit(i, i + Size);
                }
                return seen;

                void Visit(int a, int b)
                {
                    if (seen[b] || blocked[b] || Mathf.Abs(height[a] - height[b]) > Step)
                        return;
                    seen[b] = true;
                    open.Enqueue(b);
                }
            }

            public bool Near(bool[] reached, Vector2 p, float within)
            {
                for (int y = Column(p.y - within); y <= Column(p.y + within); y++)
                    for (int x = Column(p.x - within); x <= Column(p.x + within); x++)
                        if (reached[y * Size + x] && (At(y * Size + x) - p).magnitude <= within)
                            return true;
                return false;
            }
        }

        static void Ways(List<string> problems, List<Box> solids, List<Box> wagons) => Reach(problems, "", new Grid(solids).With(wagons));

        // From the first start to everything. A container is opened from beside it, a quest place counts anywhere close to
        // its middle. The hall and the carriages have to be entered, not only looked at.
        static void Reach(List<string> problems, string when, Grid grid)
        {
            bool[] reached = grid.Reach(DepotLayout.PlayerStarts[0]);
            void Need(string what, Vector2 p, float within)
            {
                if (!grid.Near(reached, p, within))
                    problems.Add($"{when}{what} at {p.x:0.#},{p.y:0.#} cannot be reached");
            }

            foreach (Vector2 start in DepotLayout.PlayerStarts)
                Need("start", start, 0.5f);
            foreach (ValeriaLayout.Exit e in DepotLayout.Exits)
                Need("exit " + e.Id, Flat(e.Position), 0.5f);
            foreach (HarvestLayout.Place place in DepotLayout.QuestPlaces)
                Need("quest place " + place.Id, place.At, Mathf.Min(2.5f, place.Radius * 0.5f));
            foreach (DepotLayout.Squad s in DepotLayout.Squads)
            {
                Need("squad " + s.Id, Flat(s.Position), 0.5f);
                for (int i = 0; i < s.Waypoints.Length; i++)
                    Need($"squad {s.Id} waypoint {i}", Flat(s.Waypoints[i]), 0.5f);
            }
            foreach (DepotLayout.ContainerSpot c in DepotLayout.Containers)
                Need("container " + c.Model, new Vector2(c.X, c.Z), 1f);
            foreach (Vector2 spot in DepotLayout.ReinforcementSpots)
                Need("reinforcements", spot, 1f);
        }

        // Lets the shunter work for a while and walks the map after each of his moves.
        static void Shunting(List<string> problems, List<Box> solids)
        {
            var ground = new Grid(solids);
            for (int seed = 0; seed < 4; seed++)
            {
                var yard = new ShuntYard(DepotPlan.SidingZ.Length, DepotPlan.SidingTo - DepotPlan.SidingFrom);
                foreach (DepotLayout.Wagon w in DepotLayout.Wagons)
                    yard.Add(w.Siding, DepotPlan.SidingTo - w.X, DepotLayout.WagonLength * 0.5f);
                for (int s = 0; s < yard.Sidings; s++)
                    if (!yard.Open(s))
                        problems.Add($"siding {s} has no gap to walk through");

                var random = new System.Random(seed);
                int last = -1;
                for (int round = 0; round < 6; round++)
                {
                    if (!yard.Find(random, last, out ShuntYard.Move move))
                    {
                        problems.Add($"the shunter finds nothing to do (seed {seed}, move {round})");
                        break;
                    }
                    yard.Finish(move);
                    last = move.Siding;
                    var wagons = new List<Box>();
                    for (int s = 0; s < yard.Sidings; s++)
                        for (int i = 0; i < yard.Count(s); i++)
                            wagons.Add(BoxOf("wagon", s, DepotPlan.SidingTo - yard.Middle(s, i)));
                    int before = problems.Count;
                    Reach(problems, $"shunted (seed {seed}, move {round}): ", ground.With(wagons));
                    if (problems.Count > before)
                        return;
                }
            }
        }
    }
}
#endif
