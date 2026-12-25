using System.Collections.Generic;
using UnityEngine;
using Box = Dustline.Raid.DepotCheck.Box;

namespace Dustline.Raid
{
    // Looks at Hollow Mine as numbers, without a scene: is everything on open ground, does anything stand in something else, is
    // the arena free, has every post, crate, start and exit room, can all of it be walked to, is nothing hidden from the camera.
    // One line per problem. Used by MineLayoutTests and by the builder before it builds.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MineCheck
    {
        // meant to stand in the rock or to lead into it
        static readonly string[] InRock = { "Mine_AditGate", "Mine_DrainGate", "Mine_Fossil" };

        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        static IEnumerable<Box> Of(string piece, Vector2 at, float yaw, Vector3 scale)
        {
            foreach (Rect r in MineKit.Footprint(piece))
                yield return new Box($"{piece} at {at.x:0.#},{at.y:0.#}", at + MineLayout.Turn(new Vector2(r.center.x * scale.x, r.center.y * scale.z), yaw), r.width * scale.x, r.height * scale.z, yaw, MineKit.Info(piece).Size.y * scale.y);
        }

        public static List<Box> Solids()
        {
            var list = new List<Box>();
            foreach (ValeriaLayout.Prop p in MineLayout.Props)
                list.AddRange(Of(p.Piece, new Vector2(p.X, p.Z), p.Yaw, Vector3.one));
            for (int i = 0; i < MinePlan.ArenaRocks.Length; i++)
                list.AddRange(Of("Mine_ArenaRock", Flat(MinePlan.ArenaRocks[i]), 0f, Vector3.one));
            return list;
        }

        public static List<Box> Dressing()
        {
            var list = new List<Box>();
            foreach (MineSpot s in MineDressing.Generate())
                list.AddRange(Of(s.Piece, Flat(s.Position), s.Yaw, s.Scale));
            return list;
        }

        public static List<string> Problems()
        {
            var problems = new List<string>();
            List<Box> solids = Solids(), dressing = Dressing();
            Standing(problems, solids, dressing);
            Crates(problems, solids);
            var all = new List<Box>(solids);
            all.AddRange(dressing);
            Room(problems, all);
            Arena(problems, all);
            Starts(problems);
            Seen(problems, solids);
            Reach(problems, all);
            Lamps(problems);
            return problems;
        }

        static void Standing(List<string> problems, List<Box> solids, List<Box> dressing)
        {
            for (int i = 0; i < solids.Count; i++)
                for (int k = i + 1; k < solids.Count; k++)
                    if (solids[i].Name != solids[k].Name && Box.Overlap(solids[i], solids[k]) > 0.05f)
                        problems.Add($"{solids[i].Name} stands in {solids[k].Name}");
            foreach (Box d in dressing)
                foreach (Box s in solids)
                    if ((d.Center - s.Center).magnitude < d.Reach + s.Reach && Box.Overlap(d, s) > 0.05f)
                        problems.Add($"dressing {d.Name} stands in {s.Name}");
            foreach (Box s in solids)
            {
                if (System.Array.Exists(InRock, s.Name.StartsWith))
                    continue;
                foreach (Vector2 c in s.Corners())
                    if (MinePlan.Depth(c.x, c.y) < -0.05f || MinePlan.InLake(c.x, c.y))
                    {
                        problems.Add($"{s.Name} stands in the rock or in the lake");
                        break;
                    }
                if (!s.Name.StartsWith("Mine_RailEnd"))
                    foreach (Vector2 c in s.Corners())
                        if (MineDressing.ToRails(c) < 1.1f)
                        {
                            problems.Add($"{s.Name} stands on the rails");
                            break;
                        }
            }
            foreach (Box d in dressing)
            {
                if (MinePlan.InLake(d.Center.x, d.Center.y))
                    problems.Add($"dressing {d.Name} stands in the lake");
                if (!MinePlan.IsOpen(d.Center.x, d.Center.y, -0.3f))
                    problems.Add($"dressing {d.Name} is inside of the rock");
            }
        }

        static void Crates(List<string> problems, List<Box> solids)
        {
            for (int i = 0; i < MineLayout.Containers.Length; i++)
            {
                MineLayout.ContainerSpot c = MineLayout.Containers[i];
                string name = $"container {c.Model} at {c.X:0.#},{c.Z:0.#}";
                Vector2 size = ForestDressing.Crate(c.Model);
                var crate = new Box(name, c.At, size.x, size.y, c.Yaw, 0.8f);
                foreach (Box b in solids)
                    if (Box.Overlap(crate, b) > 0.02f)
                        problems.Add($"{name} stands in {b.Name}");
                foreach (Vector2 p in crate.Corners())
                    if (!MinePlan.IsOpen(p.x, p.y))
                    {
                        problems.Add($"{name} is not on open ground");
                        break;
                    }
                if (MineDressing.ToRails(c.At) < 1.8f)
                    problems.Add($"{name} lies on the rails");
                for (int k = i + 1; k < MineLayout.Containers.Length; k++)
                    if ((c.At - MineLayout.Containers[k].At).magnitude < 1.6f)
                        problems.Add($"{name} is too close to the next");
            }
        }

        static void Room(List<string> problems, List<Box> all)
        {
            void Free(string what, Vector2 p, float radius)
            {
                if (!MinePlan.IsOpen(p.x, p.y, radius))
                    problems.Add($"{what} at {p.x:0.#},{p.y:0.#}: only {MinePlan.Depth(p.x, p.y):0.0} m to the rock, or in the lake");
                foreach (Box b in all)
                    if (b.Distance(p) < radius)
                        problems.Add($"{what} at {p.x:0.#},{p.y:0.#}: no room, {b.Name} is {b.Distance(p):0.##} away");
            }

            foreach (MineLayout.Squad s in MineLayout.Squads)
            {
                Free("squad " + s.Id, Flat(s.Position), 0.7f);
                for (int i = 0; i < s.Waypoints.Length; i++)
                    Free($"squad {s.Id} waypoint {i}", Flat(s.Waypoints[i]), 0.6f);
            }
            foreach (ValeriaLayout.Exit e in MineLayout.Exits)
                Free("exit " + e.Id, Flat(e.Position), 2f);
            foreach (Vector2 start in MineLayout.PlayerStarts)
                Free("start", start, 1.5f);
            Free("powder door", Flat(MineLayout.PowderDoor), 1.6f);
            foreach (Vector2 hut in MineLayout.Huts)
                Free("office", hut, 3.8f);
            foreach (Vector3 place in MineLayout.Rare)
                Free("rare crystal", Flat(place), 1.6f);
            foreach (CaveSpots.Spot spot in CaveSpots.All)
            {
                Free("crate of a cave-in", Flat(spot.Crate), 0.9f);
                foreach (Vector3 circle in spot.Circles)
                    foreach (Box b in all)
                        if (b.Height > 1f && b.Distance(Flat(circle)) < 0.7f)
                            problems.Add($"{b.Name} stands where the roof comes down");
            }
            Free("crate of the train", Flat(GhostCourse.Drop()), 1f);
        }

        // Nothing but the four rocks inside of it, and nothing tall near them or near a stone of Eternal Death.
        static void Arena(List<string> problems, List<Box> all)
        {
            Vector2 middle = MinePlan.Of(MineZone.GreatDark).Center;
            foreach (Box b in all)
            {
                if (b.Name.StartsWith("Mine_ArenaRock"))
                    continue;
                if (b.Distance(middle) < MinePlan.ArenaRadius)
                    problems.Add($"{b.Name} stands in the arena");
                foreach (Vector3 r in MinePlan.ArenaRocks)
                    if (b.Distance(Flat(r)) < 2.5f)
                        problems.Add($"{b.Name} stands beside an arena rock");
                foreach (Vector3 r in MinePlan.EternalStones)
                    if (b.Distance(Flat(r)) < 2.5f)
                        problems.Add($"{b.Name} stands beside an eternal stone");
            }
            foreach (MineLayout.ContainerSpot c in MineLayout.Containers)
                if (Vector2.Distance(c.At, middle) < MinePlan.ArenaRadius + 1f)
                    problems.Add($"container {c.Model} stands in the arena");
        }

        static void Starts(List<string> problems)
        {
            for (int i = 0; i < MineLayout.PlayerStarts.Length; i++)
            {
                Vector2 start = MineLayout.PlayerStarts[i];
                for (int k = i + 1; k < MineLayout.PlayerStarts.Length; k++)
                    if ((start - MineLayout.PlayerStarts[k]).magnitude < 20f)
                        problems.Add($"starts {start} and {MineLayout.PlayerStarts[k]} are too close");
                foreach (MineLayout.Squad s in MineLayout.Squads)
                {
                    float far = (Flat(s.Position) - start).magnitude;
                    if (far < (s.Boss ? 40f : 15.5f))
                        problems.Add($"start {start} is only {far:0.#} m from squad {s.Id}");
                    foreach (Vector3 w in s.Waypoints)
                        if ((Flat(w) - start).magnitude < 14f)
                            problems.Add($"squad {s.Id} walks past start {start}");
                }
                foreach (MineLayout.ContainerSpot c in MineLayout.Containers)
                    if ((c.At - start).magnitude < 3f)
                        problems.Add($"start {start} is on container {c.Model}");
                // one that is open at once, and far
                if (!System.Array.Exists(MineLayout.Exits, e => e.Rule != ExitRule.OpensAfter && (Flat(e.Position) - start).magnitude >= RaidSpawns.NearExit))
                    problems.Add($"start {start} has no open exit further than {RaidSpawns.NearExit} m");
            }
        }

        // What is high in the south-west of a crate hides it.
        static void Seen(List<string> problems, List<Box> solids)
        {
            var toCamera = new Vector2(-0.7071f, -0.7071f);
            foreach (MineLayout.ContainerSpot c in MineLayout.Containers)
                foreach (Box b in solids)
                    if ((b.Center - c.At).magnitude < b.Reach + 6f)
                        for (float t = 0f; t < (b.Height - 0.7f) * 0.84f; t += 0.2f)
                            if (b.Distance(c.At + toCamera * t) <= 0f)
                            {
                                problems.Add($"container {c.Model} at {c.X:0.#},{c.Z:0.#} is hidden behind {b.Name}");
                                break;
                            }
        }

        // no tunnel without light: from every point of one a lamp is near
        static void Lamps(List<string> problems)
        {
            foreach (var (at, _, tunnel) in MineDressing.Along(4f))
                if (!MineDressing.Lights().Exists(l => Vector2.Distance(Flat(l.At), at) < 13f))
                    problems.Add($"{tunnel.Id} is black at {at.x:0.#},{at.y:0.#}");
        }

        // ----- walking -----

        const float Step = 0.25f, Body = 0.45f;

        // Which quarter meters a body reaches from the first start.
        static void Reach(List<string> problems, List<Box> all)
        {
            int size = Mathf.RoundToInt(MinePlan.Half * 2f / Step);
            var blocked = new bool[size * size];
            Vector2 At(int i) => new Vector2((i % size + 0.5f) * Step - MinePlan.Half, (i / size + 0.5f) * Step - MinePlan.Half);
            int Column(float v) => Mathf.Clamp(Mathf.FloorToInt((v + MinePlan.Half) / Step), 0, size - 1);
            for (int i = 0; i < blocked.Length; i++)
            {
                Vector2 p = At(i);
                blocked[i] = !MinePlan.IsOpen(p.x, p.y, Body);
            }
            foreach (Box b in all)
            {
                float reach = b.Reach + Body;
                for (int y = Column(b.Center.y - reach); y <= Column(b.Center.y + reach); y++)
                    for (int x = Column(b.Center.x - reach); x <= Column(b.Center.x + reach); x++)
                        if (b.Distance(At(y * size + x)) < Body)
                            blocked[y * size + x] = true;
            }

            var seen = new bool[size * size];
            var open = new Queue<int>();
            void Visit(int i)
            {
                if (seen[i] || blocked[i])
                    return;
                seen[i] = true;
                open.Enqueue(i);
            }
            Visit(Column(MineLayout.PlayerStarts[0].y) * size + Column(MineLayout.PlayerStarts[0].x));
            while (open.Count > 0)
            {
                int i = open.Dequeue();
                Visit(i - 1);
                Visit(i + 1);
                Visit(i - size);
                Visit(i + size);
            }

            void Near(string what, Vector2 p, float within)
            {
                for (int y = Column(p.y - within); y <= Column(p.y + within); y++)
                    for (int x = Column(p.x - within); x <= Column(p.x + within); x++)
                        if (seen[y * size + x] && (At(y * size + x) - p).magnitude <= within)
                            return;
                problems.Add($"{what} at {p.x:0.#},{p.y:0.#} cannot be reached");
            }

            foreach (Vector2 start in MineLayout.PlayerStarts)
                Near("start", start, 0.5f);
            foreach (ValeriaLayout.Exit e in MineLayout.Exits)
                Near("exit " + e.Id, Flat(e.Position), 0.5f);
            foreach (MineLayout.Squad s in MineLayout.Squads)
                Near("squad " + s.Id, Flat(s.Position), 0.5f);
            foreach (MineLayout.ContainerSpot c in MineLayout.Containers)
                Near("container " + c.Model, c.At, 1.5f);
            foreach (Vector3 s in MinePlan.EternalStones)
                Near("eternal stone", Flat(s), 0.5f);
        }
    }
}
