#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using Box = Dustline.Raid.DepotCheck.Box;

namespace Dustline.Raid
{
    // Looks at Blackpine Forest as numbers, without a scene: does anything stand in something else, on a way, on the sled run or
    // under the cable, does a crown or a drift reach into anything, are the traps where one can see and avoid them, does every post, crate, quest place, start and exit have
    // room, can all of them be walked to, and is nothing important hidden from the camera. One line per problem. Used by
    // ForestLayoutTests, tools/forest_plan.sh and by the builder before it builds.
    public static class ForestCheck
    {
        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        static IEnumerable<Box> Of(string piece, float x, float z, float yaw, string variant, float scale = 1f)
        {
            foreach (Rect r in ForestKit.Footprint(piece))
                yield return new Box($"{piece} at {x:0.#},{z:0.#}", new Vector2(x, z) + ForestLayout.Turn(r.center * scale, yaw), r.width * scale, r.height * scale, yaw, ForestKit.Info(piece).Size.y * scale, variant);
        }

        // The walls of a building one can enter, with its doors cut out, where nobody measured them.
        static IEnumerable<Box> Walls(ForestLayout.Structure s)
        {
            const float Thick = 0.4f;
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2;
                float sign = side % 2 == 0 ? 1f : -1f, length = alongX ? s.Walls.width : s.Walls.height, off = (alongX ? s.Walls.height : s.Walls.width) * 0.5f;
                var cuts = new List<Vector2>();
                foreach (ForestLayout.Opening o in s.Doors)
                    if (Mathf.Abs((alongX ? o.At.y - s.Walls.center.y : o.At.x - s.Walls.center.x) - sign * off) < 0.4f)
                    {
                        float at = alongX ? o.At.x - s.Walls.center.x : o.At.y - s.Walls.center.y;
                        cuts.Add(new Vector2(at - o.Width * 0.5f, at + o.Width * 0.5f));
                    }
                float from = -length * 0.5f;
                cuts.Add(new Vector2(length * 0.5f, 0f));
                foreach (Vector2 cut in cuts)
                {
                    float middle = (from + cut.x) * 0.5f, wide = cut.x - from;
                    var at = alongX ? new Vector2(middle, sign * (off - Thick * 0.5f)) : new Vector2(sign * (off - Thick * 0.5f), middle);
                    if (wide > 0.05f)
                        yield return new Box("wall of " + s.Id, Flat(s.Center) + ForestLayout.Turn(at + s.Walls.center, s.Yaw), alongX ? wide : Thick, alongX ? Thick : wide, s.Yaw, ForestKit.Info(s.Model).Size.y);
                    from = cut.y;
                }
            }
        }

        // Everything that stands for good, without the wood.
        public static List<Box> Solids()
        {
            var list = new List<Box>();
            foreach (ForestLayout.Structure s in ForestLayout.Structures)
                if (!s.Enterable || ForestMeasures.Models.ContainsKey(s.Model))
                    foreach (Rect r in ForestKit.Footprint(s.Model))
                        list.Add(new Box("wall of " + s.Id, Flat(s.Center) + ForestLayout.Turn(r.center, s.Yaw), r.width, r.height, s.Yaw, ForestKit.Info(s.Model).Size.y));
                else
                    list.AddRange(Walls(s));
            foreach (ValeriaLayout.Prop p in ForestLayout.Props)
                list.AddRange(Of(p.Piece, p.X, p.Z, p.Yaw, p.Variant));
            return list;
        }

        public static List<Box> Dressing()
        {
            var list = new List<Box>();
            foreach (PropSpot s in ForestDressing.Generate())
                list.AddRange(Of(s.Piece, s.Position.x, s.Position.z, s.Yaw, null, ForestDressing.Scale(s)));
            return list;
        }

        // ----- all of it -----

        public static List<string> Problems()
        {
            var problems = new List<string>();
            List<Box> solids = Solids(), dressing = Dressing();
            Standing(problems, solids, dressing);
            Reaching(problems, solids);
            var all = new List<Box>(solids);
            all.AddRange(dressing);
            Traps(problems, all);
            Free(problems, all);
            Seen(problems, solids);
            Reach(problems, new Grid(all));
            return problems;
        }

        // the two halves of a variant group never stand there together
        static bool Together(string a, string b)
        {
            if (a == null || b == null || a == b)
                return true;
            string Group(string id) => System.Array.Find(ForestLayout.Variants, v => v.Id == id)?.Group;
            return Group(a) == null || Group(a) != Group(b);
        }

        // nothing in anything else, on a way, on the run, under the cable or over the edge
        static void Standing(List<string> problems, List<Box> solids, List<Box> dressing)
        {
            for (int i = 0; i < solids.Count; i++)
                for (int k = i + 1; k < solids.Count; k++)
                    if (solids[i].Name != solids[k].Name && Together(solids[i].Variant, solids[k].Variant) && Box.Overlap(solids[i], solids[k]) > 0.05f)
                        problems.Add($"{solids[i].Name} stands in {solids[k].Name}");
            foreach (Box d in dressing)
                foreach (Box s in solids)
                    if ((d.Center - s.Center).magnitude < d.Reach + s.Reach && Box.Overlap(d, s) > 0.05f)
                        problems.Add($"dressing {d.Name} stands in {s.Name}");

            var way = new Box("", ForestLayout.GondolaWay.center, ForestLayout.GondolaWay.width, ForestLayout.GondolaWay.height, 0f, 1f);
            var loose = new List<Box>(solids);
            loose.AddRange(dressing);
            foreach (Box b in loose)
            {
                bool wood = !b.Name.StartsWith("wall of");
                foreach (Vector2 c in b.Corners())
                    if (Mathf.Max(Mathf.Abs(c.x), Mathf.Abs(c.y)) > ForestLayout.Half + 0.2f)
                    {
                        problems.Add($"{b.Name} reaches over the edge");
                        break;
                    }
                if (Nearest(b, ForestLayout.SledLine) < ForestLayout.SledLine.HalfWidth + 0.15f)
                    problems.Add($"{b.Name} stands on the sled run");
                if (Box.Overlap(b, way) > 0f && wood)
                    problems.Add($"{b.Name} stands in the way of the gondola");
                // a block of trees across the road is meant to be one, the bridge carries its way between its rails
                if (b.Variant == null && wood && !b.Name.StartsWith("Forest_Bridge"))
                    foreach (SuburbsLayout.Road road in ForestLayout.Roads)
                        if (Nearest(b, road) < road.HalfWidth - 0.1f)
                            problems.Add($"{b.Name} stands on {road.Id}");
            }
        }

        // The boxes above only know what stands on the ground. Here all of a piece counts: crowns in roofs and signs, over the run,
        // in the way of the cabin, drifts in each other and on the ways, and crates in the furniture.
        static void Reaching(List<string> problems, List<Box> solids)
        {
            List<PropSpot> spots = ForestDressing.Generate();
            ForestDressing.Body[] bodies = spots.ConvertAll(s => new ForestDressing.Body(s)).ToArray();
            for (int i = 0; i < bodies.Length; i++)
            {
                if (ForestDressing.Overhangs(spots[i]))
                    problems.Add($"{bodies[i].Name} reaches over a way or the sled run");
                foreach (ForestDressing.Body other in ForestDressing.Standing())
                    if (ForestDressing.Body.Cuts(bodies[i], other))
                        problems.Add($"{bodies[i].Name} reaches into {other.Name}");
                // the pieces of a fence touch
                for (int k = i + 1; k < bodies.Length; k++)
                    if ((spots[i].Piece != "Forest_Fence" || spots[k].Piece != "Forest_Fence") && ForestDressing.Body.Cuts(bodies[i], bodies[k]))
                        problems.Add($"{bodies[i].Name} reaches into {bodies[k].Name}");
            }
            foreach (ForestLayout.ContainerSpot c in ForestLayout.Containers)
            {
                Vector2 size = ForestDressing.Crate(c.Model);
                var crate = new Box("", c.At, size.x, size.y, c.Yaw, 0.8f, c.Variant);
                if (c.Lift <= 0f)
                    foreach (Box b in solids)
                        if (Together(b.Variant, c.Variant) && Box.Overlap(crate, b) > 0.03f)
                            problems.Add($"container {c.Model} at {c.X:0.#},{c.Z:0.#} stands in {b.Name}");
            }
        }

        // from the middle of a way to the edge of a box
        static float Nearest(Box b, SuburbsLayout.Road road)
        {
            if (road.DistanceTo(b.Center) > b.Reach + road.HalfWidth + 0.5f)
                return float.MaxValue;
            float best = float.MaxValue;
            for (float d = 0f; d <= road.Length; d += 0.25f)
            {
                road.Sample(d, out Vector2 at, out _);
                best = Mathf.Min(best, b.Distance(at));
            }
            return best;
        }

        // seen, beside every way, nothing in them, and never one that drives into the next
        static void Traps(List<string> problems, List<Box> all)
        {
            for (int i = 0; i < ForestLayout.Traps.Length; i++)
            {
                ForestLayout.Trap t = ForestLayout.Traps[i];
                string name = $"trap {t.Kind} at {t.At.x:0.#},{t.At.y:0.#}";
                if (ForestLayout.ToWay(t.At) < t.Radius + 0.5f)
                    problems.Add($"{name} lies on a way");
                if (ForestPlan.LakeShare(t.At.x, t.At.y) < 1.06f)
                    problems.Add($"{name} lies on the lake");
                if ((t.At - Flat(ForestPlan.BossHome)).magnitude < ForestPlan.ArenaRadius + 2f)
                    problems.Add($"{name} lies in the clearing of the Poacher");
                for (int k = i + 1; k < ForestLayout.Traps.Length; k++)
                    if ((t.At - ForestLayout.Traps[k].At).magnitude < 8f)
                        problems.Add($"{name} is too close to the next one");
                foreach (Box b in all)
                    if (b.Distance(t.At) < t.Radius + 0.1f)
                        problems.Add($"{name}: {b.Name} stands in it");
                foreach (ForestLayout.ContainerSpot c in ForestLayout.Containers)
                    if ((c.At - t.At).magnitude < t.Radius + 2f)
                        problems.Add($"{name} lies under container {c.Model}");
                foreach (ForestLayout.Squad s in ForestLayout.Squads)
                    if ((Flat(s.Position) - t.At).magnitude < t.Radius + 3f)
                        problems.Add($"{name} lies in the post of {s.Id}");
                foreach (Vector2 start in ForestLayout.PlayerStarts)
                    if ((start - t.At).magnitude < 8f)
                        problems.Add($"{name} lies next to start {start}");
                foreach (HarvestLayout.Place place in ForestLayout.QuestPlaces)
                    if ((place.At - t.At).magnitude < place.Radius + t.Radius)
                        problems.Add($"{name} lies in {place.Id}");
                foreach (Vector2 stag in ForestLayout.StagPlaces)
                    if ((stag - t.At).magnitude < t.Radius + 3f)
                        problems.Add($"{name} lies under the stag");
            }
        }

        // posts, crates, starts and exits have room
        static void Free(List<string> problems, List<Box> all)
        {
            void Room(string what, Vector2 p, float radius, string variant = null)
            {
                foreach (Box b in all)
                    if (Together(b.Variant, variant) && b.Distance(p) < radius)
                        problems.Add($"{what} at {p.x:0.#},{p.y:0.#}: no room, {b.Name} is {b.Distance(p):0.##} away");
            }

            foreach (ForestLayout.Squad s in ForestLayout.Squads)
            {
                Room("squad " + s.Id, Flat(s.Position), 0.7f, s.Variant);
                for (int i = 0; i < s.Waypoints.Length; i++)
                    Room($"squad {s.Id} waypoint {i}", Flat(s.Waypoints[i]), 0.6f, s.Variant);
            }
            foreach (ForestLayout.ContainerSpot c in ForestLayout.Containers)
                if (c.Lift <= 0f)
                    Room("container " + c.Model, c.At, 0.45f, c.Variant);
            foreach (ValeriaLayout.Exit e in ForestLayout.Exits)
                Room("exit " + e.Id, Flat(e.Position), 1.5f);
            foreach (Vector2 start in ForestLayout.PlayerStarts)
                Room("start", start, 1.5f);
            foreach (Vector2 spot in ForestLayout.ReinforcementSpots)
                Room("reinforcements", spot, 1f);
            foreach (Vector2 stag in ForestLayout.StagPlaces)
                Room("stag", stag, 1.5f);
            foreach (Vector2 gift in ForestLayout.MarketGifts)
                Room("gift", gift, 0.6f);
            foreach (Vector2 firm in ForestLayout.FirmIce)
                Room("firm ice", firm, 0.6f);
            foreach (Vector2[] path in ForestLayout.WolfPaths)
                foreach (Vector2 p in path)
                {
                    Room("wolf path", p, 0.6f);
                    foreach (Vector3 fire in ForestLayout.Fires)
                        if ((Flat(fire) - p).magnitude < 6f)
                            problems.Add($"wolf path at {p} leads to a fire");
                    foreach (Vector2 start in ForestLayout.PlayerStarts)
                        if ((start - p).magnitude < 12f)
                            problems.Add($"wolf path at {p} leads past start {start}");
                }

            for (int i = 0; i < ForestLayout.Containers.Length; i++)
                for (int k = i + 1; k < ForestLayout.Containers.Length; k++)
                    if ((ForestLayout.Containers[i].At - ForestLayout.Containers[k].At).magnitude < 1.6f)
                        problems.Add($"containers {ForestLayout.Containers[i].Model} and {ForestLayout.Containers[k].Model} at {ForestLayout.Containers[i].At} are too close");
            foreach (ForestLayout.ContainerSpot c in ForestLayout.Containers)
                if (ForestLayout.SledLine.DistanceTo(c.At) < ForestLayout.SledLine.HalfWidth + 0.8f)
                    problems.Add($"container {c.Model} at {c.At} lies on the sled run");

            for (int i = 0; i < ForestLayout.PlayerStarts.Length; i++)
            {
                Vector2 start = ForestLayout.PlayerStarts[i];
                if (Mathf.Max(Mathf.Abs(start.x), Mathf.Abs(start.y)) > ForestLayout.Half - 1.6f)
                    problems.Add($"start {start} is too close to the edge");
                for (int k = i + 1; k < ForestLayout.PlayerStarts.Length; k++)
                    if ((start - ForestLayout.PlayerStarts[k]).magnitude < 20f)
                        problems.Add($"starts {start} and {ForestLayout.PlayerStarts[k]} are too close");
                foreach (ForestLayout.Squad s in ForestLayout.Squads)
                {
                    float need = s.Boss ? 40f : 18f;
                    if ((Flat(s.Position) - start).magnitude < need)
                        problems.Add($"start {start} is only {(Flat(s.Position) - start).magnitude:0.#} m from squad {s.Id}");
                    foreach (Vector3 w in s.Waypoints)
                        if ((Flat(w) - start).magnitude < 15f)
                            problems.Add($"squad {s.Id} walks past start {start}");
                }
                foreach (ForestLayout.ContainerSpot c in ForestLayout.Containers)
                    if ((c.At - start).magnitude < 3f)
                        problems.Add($"start {start} is on container {c.Model}");
                bool far = false;
                foreach (ValeriaLayout.Exit e in ForestLayout.Exits)
                    far |= e.Id != ForestLayout.GondolaExit && (Flat(e.Position) - start).magnitude >= 50f;
                if (!far)
                    problems.Add($"start {start} has no exit further than 50 m");
            }
        }

        // The camera stands in the south-west: what is high there hides the crate or the door behind it. Inside a building the walls
        // give way (BuildingCutaway), trees are checked where they are planted (ForestDressing).
        static void Seen(List<string> problems, List<Box> solids)
        {
            var toCamera = new Vector2(-0.7071f, -0.7071f);
            foreach (ForestLayout.ContainerSpot c in ForestLayout.Containers)
            {
                // up in the open hold of the plane it is seen as well
                if (c.Lift > 0f || System.Array.Exists(ForestLayout.Structures, s => s.Enterable && s.Inside(c.Position, 0f)))
                    continue;
                foreach (Box b in solids)
                    if (Together(b.Variant, c.Variant) && (b.Center - c.At).magnitude < b.Reach + 8f)
                        for (float t = 0f; t < b.Height * ForestDressing.Hides - 0.6f; t += 0.2f)
                            if (b.Distance(c.At + toCamera * t) <= 0f && t < (b.Height - 0.7f) * ForestDressing.Hides)
                            {
                                problems.Add($"container {c.Model} at {c.X:0.#},{c.Z:0.#} is hidden behind {b.Name}");
                                break;
                            }
            }
            foreach (ForestLayout.Structure s in ForestLayout.Structures)
                for (int i = 0; i < s.Doors.Length; i++)
                    foreach (Box b in solids)
                        if (b.Name != "wall of " + s.Id && b.Distance(Flat(s.Door(i) + s.Front(i) * 1.6f)) < 1.2f)
                            problems.Add($"{b.Name} stands before door {i} of {s.Id}");
        }

        // ----- walking -----

        // The ground as cells: where a body fits.
        public sealed class Grid
        {
            public const float Cell = 0.25f, Body = 0.45f;
            public readonly int Size = Mathf.RoundToInt(ForestLayout.Half * 2f / Cell);
            readonly bool[] blocked;

            public Grid(List<Box> solids)
            {
                blocked = new bool[Size * Size];
                foreach (Box b in solids)
                    Block(b);
            }

            public Vector2 At(int i) => new Vector2((i % Size + 0.5f) * Cell - ForestLayout.Half, (i / Size + 0.5f) * Cell - ForestLayout.Half);

            int Column(float v) => Mathf.Clamp(Mathf.FloorToInt((v + ForestLayout.Half) / Cell), 0, Size - 1);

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
                int start = Column(from.y) * Size + Column(from.x);
                seen[start] = true;
                open.Enqueue(start);
                while (open.Count > 0)
                {
                    int i = open.Dequeue(), x = i % Size, y = i / Size;
                    if (x > 0) Visit(i - 1);
                    if (x < Size - 1) Visit(i + 1);
                    if (y > 0) Visit(i - Size);
                    if (y < Size - 1) Visit(i + Size);
                }
                return seen;

                void Visit(int b)
                {
                    if (seen[b] || blocked[b])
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

            // the share of the free ground that can be reached
            public float Share(bool[] reached)
            {
                int free = 0, got = 0;
                for (int i = 0; i < blocked.Length; i++)
                {
                    free += blocked[i] ? 0 : 1;
                    got += reached[i] ? 1 : 0;
                }
                return got / (float)free;
            }
        }

        // From the first start to everything. A crate is opened from beside it, a quest place counts anywhere close to its middle.
        static void Reach(List<string> problems, Grid grid)
        {
            bool[] reached = grid.Reach(ForestLayout.PlayerStarts[0]);
            void Need(string what, Vector2 p, float within)
            {
                if (!grid.Near(reached, p, within))
                    problems.Add($"{what} at {p.x:0.#},{p.y:0.#} cannot be reached");
            }

            foreach (Vector2 start in ForestLayout.PlayerStarts)
                Need("start", start, 0.5f);
            foreach (ValeriaLayout.Exit e in ForestLayout.Exits)
                Need("exit " + e.Id, Flat(e.Position), 0.5f);
            foreach (HarvestLayout.Place place in ForestLayout.QuestPlaces)
                Need("quest place " + place.Id, place.At, place.Radius * 0.8f);
            foreach (ForestLayout.Squad s in ForestLayout.Squads)
            {
                Need("squad " + s.Id, Flat(s.Position), 0.5f);
                for (int i = 0; i < s.Waypoints.Length; i++)
                    Need($"squad {s.Id} waypoint {i}", Flat(s.Waypoints[i]), 0.5f);
            }
            foreach (ForestLayout.ContainerSpot c in ForestLayout.Containers)
                Need("container " + c.Model, c.At, 1f);
            foreach (Vector2 spot in ForestLayout.ReinforcementSpots)
                Need("reinforcements", spot, 1f);
            foreach (Vector2 stag in ForestLayout.StagPlaces)
                Need("stag", stag, 0.5f);
            foreach (Vector2[] path in ForestLayout.WolfPaths)
                foreach (Vector2 p in path)
                    Need("wolf path", p, 0.5f);
            foreach (Vector2 p in ForestLayout.WolfMoonWay)
                Need("wolf moon", p, 1f);
            foreach (Vector2 p in ForestLayout.FirmIce)
                Need("firm ice", p, 0.5f);
            foreach (ForestLayout.Structure s in ForestLayout.Structures)
                for (int i = 0; i < s.Doors.Length; i++)
                {
                    Need($"before door {i} of {s.Id}", Flat(s.Door(i) + s.Front(i)), 0.5f);
                    Need($"behind door {i} of {s.Id}", Flat(s.Door(i) - s.Front(i) * 1.2f), 0.6f);
                }
            // a wood one can walk through, not a wall
            if (grid.Share(reached) < 0.97f)
                problems.Add($"only {grid.Share(reached) * 100f:0} % of the free ground can be reached");
        }
    }
}
#endif
