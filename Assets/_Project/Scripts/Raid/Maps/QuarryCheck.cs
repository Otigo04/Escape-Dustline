#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using Box = Dustline.Raid.DepotCheck.Box;

namespace Dustline.Raid
{
    // Looks at Kestrel Quarry as numbers, without a scene: does anything stand in something else, on a way, in the lane of the
    // runaway truck, below a loose rock or in the way of a bucket, does every post, crate, quest place, start and exit have room, is it
    // on the level it should be, can all of it be walked to by the haul road alone and with every way blasted free, and is nothing
    // important hidden from the camera. The ground is one height per point, so one flat plan holds all three levels. One line per
    // problem. Used by QuarryLayoutTests, tools/quarry_plan.sh and by the builder before it builds.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class QuarryCheck
    {
        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        public static IEnumerable<Box> Of(string piece, float x, float z, float yaw, string variant, float scale = 1f)
        {
            foreach (Rect r in QuarryKit.Footprint(piece))
                yield return new Box($"{piece} at {x:0.#},{z:0.#}", new Vector2(x, z) + QuarryLayout.Turn(r.center * scale, yaw), r.width * scale, r.height * scale, yaw, QuarryKit.Info(piece).Size.y * scale, variant);
        }

        // The walls of a building one can enter, with its doors cut out, where nobody measured them.
        static IEnumerable<Box> Walls(QuarryLayout.Structure s)
        {
            const float Thick = 0.4f;
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2;
                float sign = side % 2 == 0 ? 1f : -1f, length = alongX ? s.Walls.width : s.Walls.height, off = (alongX ? s.Walls.height : s.Walls.width) * 0.5f;
                var cuts = new List<Vector2>();
                foreach (QuarryLayout.Opening o in s.Doors)
                    if (Mathf.Abs((alongX ? o.At.y - s.Walls.center.y : o.At.x - s.Walls.center.x) - sign * off) < 0.4f)
                    {
                        float at = alongX ? o.At.x - s.Walls.center.x : o.At.y - s.Walls.center.y;
                        cuts.Add(new Vector2(at - o.Width * 0.5f, at + o.Width * 0.5f));
                    }
                cuts.Sort((a, b) => a.x.CompareTo(b.x));
                float from = -length * 0.5f;
                cuts.Add(new Vector2(length * 0.5f, 0f));
                foreach (Vector2 cut in cuts)
                {
                    float middle = (from + cut.x) * 0.5f, wide = cut.x - from;
                    var at = alongX ? new Vector2(middle, sign * (off - Thick * 0.5f)) : new Vector2(sign * (off - Thick * 0.5f), middle);
                    if (wide > 0.05f)
                        yield return new Box("wall of " + s.Id, Flat(s.Center) + at + s.Walls.center, alongX ? wide : Thick, alongX ? Thick : wide, 0f, QuarryKit.Info(s.Model).Size.y);
                    from = cut.y;
                }
            }
        }

        static bool IsRock(Box b) => b.Name == "cliff" || b.Name == "berm" || b.Name.StartsWith("side of ");

        // Everything that stands for good, without the dressing: rock, buildings, props, what the mechanics put up.
        public static List<Box> Solids()
        {
            var list = new List<Box>();
            foreach (QuarryWalls.Solid w in QuarryWalls.Solids())
                list.Add(new Box(w.Name, Flat(w.Center), w.Size.x, w.Size.z, 0f, w.Name == "berm" ? 0.7f : w.Size.y));
            foreach (QuarryPlan.Ramp r in QuarryPlan.Ramps)
                foreach (float side in new[] { -1f, 1f })
                {
                    bool alongX = Mathf.Abs(r.To.x - r.From.x) > 1f;
                    Vector2 at = Flat((r.From + r.To) * 0.5f) + (alongX ? new Vector2(0f, side) : new Vector2(side, 0f)) * (r.Width * 0.5f - QuarryWalls.FlankWidth * 0.5f);
                    list.Add(new Box("side of " + r.Id, at, alongX ? 16f : QuarryWalls.FlankWidth, alongX ? QuarryWalls.FlankWidth : 16f, 0f, 2f));
                }
            foreach (QuarryLayout.Structure s in QuarryLayout.Structures)
                if (!s.Enterable || QuarryMeasures.Models.ContainsKey(s.Model))
                    foreach (Rect r in QuarryKit.Footprint(s.Model))
                        list.Add(new Box("wall of " + s.Id, Flat(s.Center) + r.center, r.width, r.height, 0f, QuarryKit.Info(s.Model).Size.y));
                else
                    list.AddRange(Walls(s));
            foreach (ValeriaLayout.Prop p in QuarryLayout.Props)
                list.AddRange(Of(p.Piece, p.X, p.Z, p.Yaw, p.Variant));
            foreach (QuarryLayout.Heap h in QuarryLayout.Heaps)
                foreach (float yaw in new[] { 0f, 45f })
                    list.Add(new Box($"heap at {h.Position.x:0.#},{h.Position.z:0.#}", Flat(h.Position), h.Radius * 1.5f, h.Radius * 1.5f, yaw, h.Height));
            foreach (QuarryLayout.ArenaRockSpot a in QuarryLayout.ArenaRocks)
                list.AddRange(Of("Quarry_ArenaRock", a.Position.x, a.Position.z, a.Yaw, null));
            foreach (Vector3 s in QuarryLayout.Sirens)
                list.AddRange(Of("Quarry_Siren", s.x, s.z, 0f, null));
            foreach (Vector3 m in QuarryLayout.CableMasts)
                list.AddRange(Of("Quarry_CableMast", m.x, m.z, QuarryLayout.CableMastYaw, null));
            foreach (QuarryLayout.LooseRockSpot r in QuarryLayout.LooseRocks)
                list.AddRange(Of("Quarry_LooseRock", r.Position.x, r.Position.z, 0f, null));
            foreach (QuarryLayout.BlastBoxSpot b in QuarryLayout.BlastBoxes)
                list.AddRange(Of("Quarry_BlastBox", b.Position.x, b.Position.z, b.Yaw, null));
            return list;
        }

        static List<Box> lanes;

        // Where something comes along: below the loose rocks and on the belt.
        public static List<Box> Lanes()
        {
            if (lanes != null)
                return lanes;
            lanes = new List<Box>();
            foreach (QuarryLayout.LooseRockSpot r in QuarryLayout.LooseRocks)
            {
                Vector2 foot = Flat(r.Position) + Flat(r.Down) * 3.1f, end = Flat(r.Landing) + Flat(r.Down) * 1f, middle = (foot + end) * 0.5f;
                bool alongX = Mathf.Abs(r.Down.x) > 0.5f;
                float length = (end - foot).magnitude;
                lanes.Add(new Box($"the way of the loose rock at {r.Position.x:0.#},{r.Position.z:0.#}", middle, alongX ? length : 2.2f, alongX ? 2.2f : length, 0f, 1f));
            }
            Vector2 from = Flat(QuarryPlan.BeltFrom), to = Flat(QuarryPlan.BeltTo);
            lanes.Add(new Box("the belt", (from + to) * 0.5f - new Vector2(0.75f, 0f), (to - from).magnitude + 1.5f, QuarryPlan.BeltWidth + 0.6f, 0f, 1f));
            return lanes;
        }

        // the rubble of the ways that are still closed
        public static List<Box> Rubble()
        {
            var list = new List<Box>();
            foreach (QuarryLayout.BlastSite s in QuarryLayout.BlastSites)
                list.Add(new Box("rubble of " + s.Id, Flat(s.RubbleAt), s.Size.x, s.Size.z, s.Yaw, 4f));
            return list;
        }

        public static List<Box> Dressing()
        {
            var list = new List<Box>();
            foreach (PropSpot s in QuarryDressing.Generate())
                list.AddRange(Of(s.Piece, s.Position.x, s.Position.z, s.Yaw, null, QuarryDressing.Scale(s)));
            return list;
        }

        // ----- all of it -----

        public static List<string> Problems()
        {
            var problems = new List<string>();
            List<Box> solids = Solids(), dressing = Dressing();
            Standing(problems, solids, dressing);
            Ropeway(problems, solids);
            Levels(problems);
            Crates(problems, solids);
            var all = new List<Box>(solids);
            all.AddRange(dressing);
            Free(problems, all);
            Seen(problems, solids);
            Reach(problems, new Grid(all), "with every way open", true);
            var closed = new List<Box>(all);
            closed.AddRange(Rubble());
            Reach(problems, new Grid(closed), "by the haul road alone", false);
            return problems;
        }

        // the two halves of a variant group never stand there together
        static bool Together(string a, string b)
        {
            if (a == null || b == null || a == b)
                return true;
            string Group(string id) => System.Array.Find(QuarryLayout.Variants, v => v.Id == id)?.Group;
            return Group(a) == null || Group(a) != Group(b);
        }

        // nothing in anything else, over an edge, on a way or in a lane
        static void Standing(List<string> problems, List<Box> solids, List<Box> dressing)
        {
            for (int i = 0; i < solids.Count; i++)
                for (int k = i + 1; k < solids.Count; k++)
                    if (solids[i].Name != solids[k].Name && !(IsRock(solids[i]) && IsRock(solids[k])) && !OnTrack(solids[i], solids[k]) && !OnBerm(solids[i], solids[k]) && Together(solids[i].Variant, solids[k].Variant) && Box.Overlap(solids[i], solids[k]) > 0.05f)
                        problems.Add($"{solids[i].Name} stands in {solids[k].Name}");
            foreach (Box d in dressing)
                foreach (Box s in solids)
                    if ((d.Center - s.Center).magnitude < d.Reach + s.Reach && Box.Overlap(d, s) > 0.05f)
                        problems.Add($"dressing {d.Name} stands in {s.Name}");

            var loose = new List<Box>(solids);
            loose.AddRange(dressing);
            foreach (Box b in loose)
            {
                if (IsRock(b))
                    continue;
                if (b.Name != "wall of magazine")
                    foreach (Vector2 c in b.Corners())
                        if (Mathf.Max(Mathf.Abs(c.x), Mathf.Abs(c.y)) > QuarryLayout.Half + 0.05f)
                        {
                            problems.Add($"{b.Name} reaches over the edge of the map");
                            break;
                        }
                float ground = QuarryPlan.GroundAt(b.Center.x, b.Center.y);
                foreach (Vector2 c in b.Corners())
                    if (Mathf.Abs(QuarryPlan.GroundAt(Mathf.Clamp(c.x, -87.9f, 87.9f), Mathf.Clamp(c.y, -87.9f, 87.9f)) - ground) > 0.01f)
                    {
                        problems.Add($"{b.Name} stands on two levels");
                        break;
                    }
                foreach (Box lane in Lanes())
                    if (Box.Overlap(b, lane) > 0.02f && b.Name != "wall of crusher")
                        problems.Add($"{b.Name} stands in {lane.Name}");
                for (float d = 0f; d <= 1f; d += 0.02f)
                    if (NearLane(b, d))
                    {
                        problems.Add($"{b.Name} stands in the lane of the runaway truck");
                        break;
                    }
                // a wreck across the road is meant to be one, and trucks drive over the scale
                if (b.Variant == null && !b.Name.StartsWith("Quarry_LooseRock") && !b.Name.StartsWith("Quarry_Scale"))
                    foreach (SuburbsLayout.Road road in QuarryLayout.Roads)
                        if (Nearest(b, road) < road.HalfWidth - 0.1f)
                            problems.Add($"{b.Name} stands on {road.Id}");
            }
        }

        // the berm is open where a loose rock lies, only its box is not
        static bool OnBerm(Box a, Box b) => a.Name == "berm" && b.Name.StartsWith("Quarry_LooseRock") || b.Name == "berm" && a.Name.StartsWith("Quarry_LooseRock");

        static bool OnTrack(Box a, Box b) => a.Name.StartsWith("Quarry_CartTrack") || b.Name.StartsWith("Quarry_CartTrack");

        // share 0..1 of the haul road, in steps of half a meter along each stretch
        static List<Vector2> lane;

        static bool NearLane(Box b, float part)
        {
            if (lane == null)
            {
                lane = new List<Vector2>();
                for (int i = 1; i < QuarryLayout.HaulRoad.Length; i++)
                {
                    Vector2 from = Flat(QuarryLayout.HaulRoad[i - 1]), to = Flat(QuarryLayout.HaulRoad[i]);
                    for (float d = 0f; d < (to - from).magnitude; d += 0.5f)
                        lane.Add(Vector2.MoveTowards(from, to, d));
                }
            }
            int first = Mathf.FloorToInt(part * lane.Count), last = Mathf.Min(lane.Count, Mathf.FloorToInt((part + 0.02f) * lane.Count) + 1);
            for (int i = first; i < last; i++)
                if (b.Distance(lane[i]) < QuarryLayout.HaulLane * 0.5f)
                    return true;
            return false;
        }

        // A bucket with somebody in it passes: nothing up to its height within its width. Masts and stations carry it.
        static void Ropeway(List<string> problems, List<Box> solids)
        {
            var hit = new HashSet<string>();
            for (int i = 1; i < QuarryPlan.Ropeway.Length; i++)
                for (float t = 0f; t <= 1f; t += 0.02f)
                {
                    Vector3 at = Vector3.Lerp(QuarryPlan.Ropeway[i - 1], QuarryPlan.Ropeway[i], t);
                    float ground = QuarryPlan.GroundAt(at.x, at.z);
                    if (at.y < ground - 0.01f)
                        problems.Add($"the ropeway runs into the ground at {at.x:0.#},{at.z:0.#}");
                    foreach (Box b in solids)
                        if (b.Distance(Flat(at)) < 1.2f && QuarryPlan.GroundAt(b.Center.x, b.Center.y) + b.Height > at.y - 0.2f && b.Name != "cliff" && !b.Name.Contains("able") && hit.Add(b.Name))
                            problems.Add($"a bucket of the ropeway hits {b.Name} at {at.x:0.#},{at.z:0.#}");
                }
        }

        // everything on the level the contract gives it
        static void Levels(List<string> problems)
        {
            foreach (QuarryLayout.QuestSpot q in QuarryLayout.QuestPlaces)
                if (QuarryPlan.LevelAt(q.At.x, q.At.y) != q.Floor)
                    problems.Add($"quest place {q.Id} is not on floor {q.Floor}");
            foreach (Vector2 start in QuarryLayout.PlayerStarts)
                if (QuarryPlan.LevelAt(start.x, start.y) != 0)
                    problems.Add($"start {start} is not on the pit floor");
            foreach (QuarryLayout.Squad s in QuarryLayout.Squads)
                foreach (Vector3 w in s.Waypoints)
                    if (Mathf.Abs(w.y - s.Position.y) > 0.01f)
                        problems.Add($"squad {s.Id} walks from one level to another");
            foreach (QuarryLayout.BlastBoxSpot b in QuarryLayout.BlastBoxes)
            {
                QuarryLayout.BlastSite site = System.Array.Find(QuarryLayout.BlastSites, s => s.Id == b.Site);
                float far = (Flat(site.Center) - Flat(b.Position)).magnitude;
                if (far < QuarryLayout.BlastRadius + 0.4f || far > 17f)
                    problems.Add($"the box of {b.Site} is {far:0.#} m from its charge");
            }
            foreach (QuarryLayout.LooseRockSpot r in QuarryLayout.LooseRocks)
                if (QuarryLayout.LevelOf(r.Position) != QuarryPlan.LevelAt(r.Impact.x, r.Impact.z) + 1 || Mathf.Abs(r.Impact.y - r.Landing.y) > 0.01f)
                    problems.Add($"the loose rock at {r.Position.x:0.#},{r.Position.z:0.#} does not roll onto the next level");
        }

        static void Crates(List<string> problems, List<Box> solids)
        {
            foreach (QuarryLayout.ContainerSpot c in QuarryLayout.Containers)
            {
                Vector2 size = ForestDressing.Crate(c.Model);
                var crate = new Box("", c.At, size.x, size.y, c.Yaw, 0.8f, c.Variant);
                foreach (Box b in solids)
                    if (Together(b.Variant, c.Variant) && Box.Overlap(crate, b) > 0.03f)
                        problems.Add($"container {c.Model} at {c.X:0.#},{c.Z:0.#} stands in {b.Name}");
                foreach (Box l in Lanes())
                    if (Box.Overlap(crate, l) > 0f)
                        problems.Add($"container {c.Model} at {c.X:0.#},{c.Z:0.#} stands in {l.Name}");
                if (c.Variant == null)
                    foreach (SuburbsLayout.Road road in QuarryLayout.Roads)
                        if (Nearest(crate, road) < road.HalfWidth)
                            problems.Add($"container {c.Model} at {c.X:0.#},{c.Z:0.#} stands on {road.Id}");
                foreach (Box r in Rubble())
                    if (Box.Overlap(crate, r) > 0f)
                        problems.Add($"container {c.Model} at {c.X:0.#},{c.Z:0.#} lies under {r.Name}");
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

        // posts, crates, starts, exits and everything the mechanics put down have room
        static void Free(List<string> problems, List<Box> all)
        {
            void Room(string what, Vector2 p, float radius, string variant = null, string but = null)
            {
                foreach (Box b in all)
                    if (Together(b.Variant, variant) && b.Distance(p) < radius && (but == null || !b.Name.StartsWith(but)))
                        problems.Add($"{what} at {p.x:0.#},{p.y:0.#}: no room, {b.Name} is {b.Distance(p):0.##} away");
            }

            foreach (QuarryLayout.Squad s in QuarryLayout.Squads)
            {
                Room("squad " + s.Id, Flat(s.Position), 0.7f, s.Variant);
                for (int i = 0; i < s.Waypoints.Length; i++)
                    Room($"squad {s.Id} waypoint {i}", Flat(s.Waypoints[i]), 0.6f, s.Variant);
            }
            foreach (QuarryLayout.ContainerSpot c in QuarryLayout.Containers)
                Room("container " + c.Model, c.At, 0.4f, c.Variant);
            foreach (ValeriaLayout.Exit e in QuarryLayout.Exits)
                Room("exit " + e.Id, Flat(e.Position), 2f);
            foreach (Vector2 start in QuarryLayout.PlayerStarts)
                Room("start", start, 1.5f);
            foreach (Vector2 spot in QuarryLayout.ReinforcementSpots)
                Room("reinforcements", spot, 1f);
            foreach (Vector3 c in QuarryLayout.FalconCaches)
                Room("falcon cache", Flat(c), 0.8f);
            foreach (Vector3 c in QuarryLayout.FalconCamps)
                Room("falcon camp", Flat(c), 3f);
            foreach (Vector3 c in QuarryLayout.ChargeChain)
                Room("charge", Flat(c), 0.6f);
            Room("seam", Flat(QuarryLayout.ChainSeam), 0.6f, null, "cliff");
            foreach (Vector3 c in QuarryLayout.LunchSeats)
                Room("lunch seat", Flat(c), 0.45f);
            Room("crusher lever", Flat(QuarryLayout.CrusherLever) + QuarryLayout.Turn(new Vector2(0f, 1f), QuarryLayout.CrusherLeverYaw), 0.45f);
            Room("thrown out of the crusher", Flat(QuarryLayout.CrusherThrow), 0.9f);
            Room("end of the ropeway", Flat(QuarryPlan.Ropeway[QuarryPlan.Ropeway.Length - 1]), 1f);
            Room("start of the ropeway", Flat(QuarryPlan.Ropeway[0]), 1.6f);
            foreach (Vector3 p in QuarryLayout.StoneTruckWay)
                if (Mathf.Abs(p.x) < QuarryLayout.Half)
                    Room("stone truck", Flat(p), 3f);

            // the arena belongs to the two of them and six rocks
            foreach (Box b in all)
                if (!b.Name.StartsWith("Quarry_ArenaRock") && b.Distance(Flat(QuarryPlan.BossHome)) < QuarryPlan.ArenaRadius - 0.1f)
                    problems.Add($"{b.Name} stands in the arena");

            for (int i = 0; i < QuarryLayout.Containers.Length; i++)
                for (int k = i + 1; k < QuarryLayout.Containers.Length; k++)
                    if ((QuarryLayout.Containers[i].At - QuarryLayout.Containers[k].At).magnitude < 1.6f)
                        problems.Add($"containers {QuarryLayout.Containers[i].Model} and {QuarryLayout.Containers[k].Model} at {QuarryLayout.Containers[i].At} are too close");

            for (int i = 0; i < QuarryLayout.PlayerStarts.Length; i++)
            {
                Vector2 start = QuarryLayout.PlayerStarts[i];
                if (Mathf.Max(Mathf.Abs(start.x), Mathf.Abs(start.y)) > QuarryLayout.Half - 1.6f)
                    problems.Add($"start {start} is too close to the edge");
                for (int k = i + 1; k < QuarryLayout.PlayerStarts.Length; k++)
                    if ((start - QuarryLayout.PlayerStarts[k]).magnitude < 20f)
                        problems.Add($"starts {start} and {QuarryLayout.PlayerStarts[k]} are too close");
                // from the pit nobody sees up to the terraces, but RaidSpawns measures flat
                foreach (QuarryLayout.Squad s in QuarryLayout.Squads)
                {
                    float need = s.Boss ? 40f : 18f;
                    if ((Flat(s.Position) - start).magnitude < need)
                        problems.Add($"start {start} is only {(Flat(s.Position) - start).magnitude:0.#} m from squad {s.Id}");
                    foreach (Vector3 w in s.Waypoints)
                        if ((Flat(w) - start).magnitude < 15f)
                            problems.Add($"squad {s.Id} walks past start {start}");
                }
                foreach (QuarryLayout.ContainerSpot c in QuarryLayout.Containers)
                    if ((c.At - start).magnitude < 3f)
                        problems.Add($"start {start} is on container {c.Model}");
                bool far = false;
                foreach (ValeriaLayout.Exit e in QuarryLayout.Exits)
                    far |= e.Id != QuarryLayout.RimExit && (Flat(e.Position) - start).magnitude >= RaidSpawns.NearExit;
                if (!far)
                    problems.Add($"start {start} has no exit further than {RaidSpawns.NearExit} m");
            }
        }

        // The camera stands in the south-west: what is high there hides the crate or the door behind it. A face never does, the ground
        // only rises away from the camera. Inside a building the walls give way (BuildingCutaway).
        static void Seen(List<string> problems, List<Box> solids)
        {
            var toCamera = new Vector2(-0.7071f, -0.7071f);
            void Look(string what, Vector2 p, string variant)
            {
                if (System.Array.Exists(QuarryLayout.Structures, s => s.InRoom(p)))
                    return;
                foreach (Box b in solids)
                    if (!IsRock(b) && Together(b.Variant, variant) && (b.Center - p).magnitude < b.Reach + 8f)
                        for (float t = 0f; t < (b.Height - 0.7f) * QuarryDressing.Hides; t += 0.2f)
                            if (b.Distance(p + toCamera * t) <= 0f && Mathf.Abs(QuarryPlan.GroundAt(b.Center.x, b.Center.y) - QuarryPlan.GroundAt(p.x, p.y)) < 1f)
                            {
                                problems.Add($"{what} at {p.x:0.#},{p.y:0.#} is hidden behind {b.Name}");
                                break;
                            }
            }

            foreach (QuarryLayout.ContainerSpot c in QuarryLayout.Containers)
                Look("container " + c.Model, c.At, c.Variant);
            foreach (QuarryLayout.BlastBoxSpot b in QuarryLayout.BlastBoxes)
                Look("the box of " + b.Site, Flat(b.Position) + toCamera * 0.7f, null);
            foreach (Vector3 c in QuarryLayout.FalconCaches)
                Look("falcon cache", Flat(c), null);
            Look("crusher lever", Flat(QuarryLayout.CrusherLever) - new Vector2(0f, 0.6f), null);
            foreach (QuarryLayout.Structure s in QuarryLayout.Structures)
                for (int i = 0; i < s.Doors.Length; i++)
                    foreach (Box b in solids)
                        if (b.Name != "wall of " + s.Id && b.Distance(Flat(s.Door(i) + s.Front(i) * 1.6f)) < 1.2f)
                            problems.Add($"{b.Name} stands before door {i} of {s.Id}");
        }

        // ----- walking -----

        // The ground as cells with their height: where a body fits, and never up or down more than a slope.
        public sealed class Grid
        {
            public const float Cell = 0.25f, Body = 0.45f, Step = 0.2f;
            public readonly int Size = Mathf.RoundToInt(QuarryLayout.Half * 2f / Cell);
            readonly bool[] blocked;
            readonly float[] height;

            public Grid(List<Box> solids)
            {
                blocked = new bool[Size * Size];
                height = new float[Size * Size];
                for (int i = 0; i < height.Length; i++)
                {
                    Vector2 p = At(i);
                    height[i] = QuarryPlan.GroundAt(p.x, p.y);
                    // the deep water
                    blocked[i] = QuarryPlan.LakeShare(p.x, p.y) < QuarryPlan.LakeDeep;
                }
                foreach (Box b in solids)
                    Block(b);
            }

            public Vector2 At(int i) => new Vector2((i % Size + 0.5f) * Cell - QuarryLayout.Half, (i / Size + 0.5f) * Cell - QuarryLayout.Half);

            int Column(float v) => Mathf.Clamp(Mathf.FloorToInt((v + QuarryLayout.Half) / Cell), 0, Size - 1);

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
                float ground = QuarryPlan.GroundAt(p.x, p.y);
                for (int y = Column(p.y - within); y <= Column(p.y + within); y++)
                    for (int x = Column(p.x - within); x <= Column(p.x + within); x++)
                        if (reached[y * Size + x] && Mathf.Abs(height[y * Size + x] - ground) < 1f && (At(y * Size + x) - p).magnitude <= within)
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

        // From the first start to everything. Closed: the gorge and what lies in it must be out of reach, all the rest in it.
        static void Reach(List<string> problems, Grid grid, string how, bool open)
        {
            bool[] reached = grid.Reach(QuarryLayout.PlayerStarts[0]);
            void Need(string what, Vector2 p, float within)
            {
                bool gorge = QuarryPlan.Vein.Contains(p);
                bool near = grid.Near(reached, p, within);
                if (gorge && !open && near)
                    problems.Add($"{what} at {p.x:0.#},{p.y:0.#} can be reached before the blast");
                else if (!near && (open || !gorge))
                    problems.Add($"{what} at {p.x:0.#},{p.y:0.#} cannot be reached {how}");
            }

            foreach (Vector2 start in QuarryLayout.PlayerStarts)
                Need("start", start, 0.5f);
            foreach (ValeriaLayout.Exit e in QuarryLayout.Exits)
                Need("exit " + e.Id, Flat(e.Position), 0.5f);
            foreach (QuarryLayout.QuestSpot q in QuarryLayout.QuestPlaces)
                Need("quest place " + q.Id, q.At, q.Id == "k_crusher" ? q.Radius : q.Radius * 0.8f);
            foreach (QuarryLayout.Squad s in QuarryLayout.Squads)
            {
                Need("squad " + s.Id, Flat(s.Position), 0.5f);
                for (int i = 0; i < s.Waypoints.Length; i++)
                    Need($"squad {s.Id} waypoint {i}", Flat(s.Waypoints[i]), 0.5f);
            }
            foreach (QuarryLayout.ContainerSpot c in QuarryLayout.Containers)
                Need("container " + c.Model, c.At, 1f);
            foreach (Vector2 spot in QuarryLayout.ReinforcementSpots)
                Need("reinforcements", spot, 1f);
            foreach (QuarryLayout.BlastBoxSpot b in QuarryLayout.BlastBoxes)
                Need("the box of " + b.Site, Flat(b.Position), 1.2f);
            foreach (Vector3 c in QuarryLayout.FalconCaches)
                Need("falcon cache", Flat(c), 0.8f);
            foreach (Vector3 c in QuarryLayout.FalconCamps)
                Need("falcon camp", Flat(c), 0.5f);
            Need("crusher lever", Flat(QuarryLayout.CrusherLever) - new Vector2(0f, 1f), 0.4f);
            Need("the ropeway", Flat(QuarryPlan.Ropeway[0]), 0.8f);
            Need("the end of the ropeway", Flat(QuarryPlan.Ropeway[QuarryPlan.Ropeway.Length - 1]), 0.8f);
            foreach (Vector3 p in QuarryLayout.HaulRoad)
                Need("the haul road", Flat(p), 0.5f);
            foreach (QuarryLayout.Structure s in QuarryLayout.Structures)
                for (int i = 0; i < s.Doors.Length; i++)
                {
                    Need($"before door {i} of {s.Id}", Flat(s.Door(i) + s.Front(i)), 0.5f);
                    Need($"behind door {i} of {s.Id}", Flat(s.Door(i) - s.Front(i) * 1.2f), 0.6f);
                }
            if (open && grid.Share(reached) < 0.95f)
                problems.Add($"only {grid.Share(reached) * 100f:0} % of the free ground can be reached");
        }
    }
}
#endif
