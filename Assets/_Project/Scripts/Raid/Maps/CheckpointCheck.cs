#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using Box = Dustline.Raid.DepotCheck.Box;
using Grid = Dustline.Raid.OldTownCheck.Grid;
using Kind = Dustline.Raid.CheckpointPlan.SectionKind;
using Layout = Dustline.Raid.CheckpointLayout;

namespace Dustline.Raid
{
    // Looks at Checkpoint Zero as numbers, without a scene: does anything stand in something else, in the lane of the tank, on
    // a safe path or on the plaza of the boss, are starts, exits, posts, crates and passages free, does every place lie on the
    // storey it should, does every passage by itself lead through the wall (so also when the gate is shut), hang the upper
    // floors and the wall walk together, does every road lead somewhere. One line per problem. Walked cell by cell; the stairs
    // only the NavMesh knows (CheckpointNavCheck). Used by CheckpointLayoutTests and by the builder before it builds.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CheckpointCheck
    {
        // walls that nobody measured yet
        const float WallThick = 0.4f, StairWide = 2f;

        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        static Box Of(string name, Rect area, float height) => new Box(name, area.center, area.width, area.height, 0f, height);

        public static IEnumerable<Box> Of(string name, string piece, float x, float z, float yaw, string variant = null, float feet = 0f)
        {
            foreach (Rect r in CheckpointKit.Footprint(piece, feet))
                yield return new Box(name, new Vector2(x, z) + Layout.Turn(r.center, yaw), r.width, r.height, yaw, CheckpointKit.Info(piece).Size.y, variant);
        }

        static IEnumerable<Box> Of(Layout.Prop p) => Of($"{p.Piece} at {p.X:0.#},{p.Z:0.#}", p.Piece, p.X, p.Z, p.Yaw, p.Variant);

        public static bool Measured(string model) => CheckpointMeasures.Models.ContainsKey(model);

        // the solid stretches of a side that has openings: position and width along it
        static IEnumerable<(float from, float to)> Between(float from, float to, params (float at, float width)[] openings)
        {
            foreach ((float at, float width) in openings)
            {
                if (at - width * 0.5f > from)
                    yield return (from, at - width * 0.5f);
                from = Mathf.Max(from, at + width * 0.5f);
            }
            if (to > from)
                yield return (from, to);
        }

        // What a section of the wall has in the way on one of its storeys.
        public static IEnumerable<Box> Section(CheckpointPlan.Section s, int level)
        {
            string name = "wall " + s.Id, model = Layout.WallModels[s.Kind];
            Vector2 c = s.Area.center;
            if (Measured(model))
            {
                foreach (Box b in Of(name, model, c.x, c.y, 0f, null, level * World.Storeys.Height + 0.05f))
                    yield return b;
                yield break;
            }
            var ways = System.Array.FindAll(CheckpointPlan.Passages, p => p.Z > s.South && p.Z < s.North);
            var openings = System.Array.ConvertAll(ways, p => (p.Z, p.Width));
            if (level == 0 && s.Kind != Kind.Breach || level == 1 && s.Kind != Kind.Breach || level == 2)
                foreach (float x in new[] { s.Area.xMin + WallThick * 0.5f, s.Area.xMax - WallThick * 0.5f })
                    foreach ((float from, float to) in Between(s.South, s.North, level == 0 ? openings : new (float, float)[0]))
                        yield return new Box(name, new Vector2(x, (from + to) * 0.5f), WallThick, to - from, 0f, 4f);
            if (level == 0 && s.Kind == Kind.Breach)
                // rubble on both sides, free before the doors of the neighbours
                foreach ((float from, float to) in Between(s.South, s.North, openings))
                    foreach ((float left, float right) in Between(s.Area.xMin, s.Area.xMax, (c.x, 3.4f)))
                        yield return new Box(name, new Vector2((left + right) * 0.5f, (from + to) * 0.5f), right - left, to - from, 0f, 4f);
            // the walls between the sections have a door in the middle
            if (level < 2 && s.Kind != Kind.Breach)
                foreach (float z in new[] { s.South + WallThick * 0.5f, s.North - WallThick * 0.5f })
                    foreach ((float from, float to) in Between(s.Area.xMin, s.Area.xMax, (c.x, StairWide)))
                        yield return new Box(name, new Vector2((from + to) * 0.5f, z), to - from, WallThick, 0f, 4f);
        }

        static IEnumerable<Box> Mark(Layout.Landmark m, int level)
        {
            if (Measured(m.Model) || !m.Open)
            {
                foreach (Box b in Of(m.Id, m.Model, m.Center.x, m.Center.z, m.Yaw, null, level * World.Storeys.Height + (level > 0 ? 0.05f : 0f)))
                    yield return b;
                yield break;
            }
            if (level > 0 || !Layout.IsHouse(m) && m.Id != "eye")
                yield break;
            // four walls, open to the south and west
            Rect a = m.Area;
            yield return new Box(m.Id, new Vector2(a.center.x, a.yMax - 0.2f), a.width, WallThick, 0f, 4f);
            foreach ((float from, float to) in Between(a.yMin, a.yMax, m.Id == "hall" ? new[] { (Layout.BeltCourse[0].z, 3.4f) } : new (float, float)[0]))
                yield return new Box(m.Id, new Vector2(a.xMax - 0.2f, (from + to) * 0.5f), WallThick, to - from, 0f, 4f);
            foreach ((float from, float to) in Between(a.xMin, a.xMax, (a.center.x, 2.4f)))
                yield return new Box(m.Id, new Vector2((from + to) * 0.5f, a.yMin + 0.2f), to - from, WallThick, 0f, 4f);
            foreach ((float from, float to) in Between(a.yMin, a.yMax, (a.center.y, 2.4f)))
                yield return new Box(m.Id, new Vector2(a.xMin + 0.2f, (from + to) * 0.5f), WallThick, to - from, 0f, 4f);
        }

        static IEnumerable<Box> Vault(OldTownLayout.Vault v)
        {
            float half = v.Width * 0.5f + Layout.VaultWall * 0.5f;
            foreach (float side in new[] { -half, half })
                yield return new Box("vault", Flat(v.Inside(side, v.Depth * 0.5f)), Layout.VaultWall, v.Depth, v.Yaw, Layout.VaultHeight);
            yield return new Box("vault", Flat(v.Inside(0f, v.Depth + Layout.VaultWall * 0.5f)), v.Width + Layout.VaultWall * 2f, Layout.VaultWall, v.Yaw, Layout.VaultHeight);
        }

        // The river beside the bridge.
        public static IEnumerable<Rect> Water()
        {
            yield return Rect.MinMaxRect(CheckpointPlan.RiverWest, -CheckpointPlan.HalfZ, CheckpointPlan.RiverEast, CheckpointPlan.Bridge.yMin);
            yield return Rect.MinMaxRect(CheckpointPlan.RiverWest, CheckpointPlan.Bridge.yMax, CheckpointPlan.RiverEast, CheckpointPlan.HalfZ);
        }

        // Everything that stands for good on a storey, by the layout. The crushable cars are not in it: they come and go.
        public static List<Box> Solids(int level)
        {
            var list = new List<Box>();
            foreach (CheckpointPlan.Section s in CheckpointPlan.Sections)
                list.AddRange(Section(s, level));
            foreach (Layout.Landmark m in Layout.Landmarks)
                list.AddRange(Mark(m, level));
            foreach (Layout.Prop p in Layout.Props)
                if (p.Level == level)
                    list.AddRange(Of(p));
            if (level > 0)
                return list;
            foreach (Rect wire in Layout.Aprons())
                list.Add(Of("wire", wire, 1.6f));
            foreach (Rect water in Water())
                list.Add(Of("river", water, 0.7f));
            foreach (Layout.FenceLine f in Layout.Fences)
                list.Add(new Box("fence", (f.From + f.To) * 0.5f, f.Length, Layout.FenceThick, f.Yaw, 2f));
            foreach (Layout.Prop p in Layout.Barricades)
                list.AddRange(Of(p));
            foreach (Layout.Prop p in Layout.LineMasts())
                list.AddRange(Of(p));
            list.AddRange(Of(Layout.RaftRope));
            list.AddRange(Vault(Layout.VaultSpot));
            return list;
        }

        // ----- all of it -----

        public static List<string> Problems()
        {
            var problems = new List<string>();
            Names(problems);
            Storeys(problems);
            Plan(problems);
            for (int level = 0; level < 3; level++)
            {
                List<Box> solids = Solids(level);
                Standing(problems, solids, level);
                Crates(problems, solids, level);
                Free(problems, solids, level);
                if (level == 0)
                {
                    Lanes(problems, solids);
                    EscapeRide(problems, solids);
                    Starts(problems);
                    Reach(problems, solids);
                    PassagesLead(problems, solids);
                }
                else
                    Above(problems, solids, level);
            }
            Roads(problems);
            return problems;
        }

        // two halves of a variant group never stand there together
        static bool Together(string a, string b)
        {
            if (a == null || b == null || a == b)
                return true;
            string Group(string id) => System.Array.Find(Layout.Variants, v => v.Id == id)?.Group;
            return Group(a) == null || Group(a) != Group(b);
        }

        static void Names(List<string> problems)
        {
            var told = new HashSet<string>();
            void Known(string what, string piece)
            {
                if (!CheckpointKit.Has(piece) && told.Add(piece))
                    problems.Add($"{what} {piece} is no piece of CheckpointKit");
            }
            foreach (Layout.Prop p in Layout.Props)
                Known("prop", p.Piece);
            foreach (Layout.Prop p in Layout.Backdrop)
                Known("backdrop", p.Piece);
            foreach (Layout.Prop p in Layout.Barricades)
                Known("barricade", p.Piece);
            foreach (Layout.Prop p in Layout.Piers)
                Known("pier", p.Piece);
            foreach (Layout.Landmark m in Layout.Landmarks)
                Known("landmark", m.Model);
            foreach (Layout.CrushableCar c in Layout.CrushableCars)
                Known("crushable car", c.Model);
            foreach (Layout.FenceLine f in Layout.Fences)
                Known("fence", f.Piece);
        }

        // Is this a place for feet?
        static bool Holds(Vector2 p, int level)
        {
            CheckpointPlan.Section? s = CheckpointPlan.SectionAt(p.x, p.y);
            if (level == 2)
                return s != null;
            if (level == 1)
                return s != null && s.Value.Kind != Kind.Breach || Layout.InTower(p.x, p.y);
            foreach (Rect water in Water())
                if (water.Contains(p))
                    return false;
            return CheckpointPlan.InMap(p.x, p.y);
        }

        static void Storeys(List<string> problems)
        {
            void On(string what, Vector3 p)
            {
                int level = Layout.LevelOf(p);
                if (!Holds(Flat(p), level))
                    problems.Add($"{what} at {p.x:0.#},{p.z:0.#} is in the air or in the water on level {level}");
            }

            foreach (Layout.Prop p in Layout.Props)
                On(p.Piece, p.Position);
            foreach (Layout.ContainerSpot c in Layout.Containers)
            {
                On("container " + c.Model, c.Position);
                if (Layout.ZoneAt(c.Position) != c.Zone)
                    problems.Add($"container {c.Model} at {c.X:0.#},{c.Z:0.#} level {c.Level} says {c.Zone}, it stands in {Layout.ZoneAt(c.Position)}");
            }
            foreach (Layout.Squad s in Layout.Squads)
            {
                On("squad " + s.Id, s.Position);
                foreach (Vector3 w in s.Waypoints)
                    On($"waypoint of {s.Id}", w);
            }
            foreach (Layout.QuestSpot q in Layout.QuestPlaces)
                On("quest place " + q.Id, q.Position);
            foreach (ValeriaLayout.Exit e in Layout.Exits)
                On("exit " + e.Id, e.Position);
            foreach (Layout.Locker l in Layout.Lockers)
            {
                On("locker " + l.Id, l.Position);
                if (CheckpointPlan.SectionAt(l.Position.x, l.Position.z)?.Id != l.Id)
                    problems.Add($"the locker {l.Id} stands in another section");
            }
            foreach (Layout.Sniper s in Layout.Snipers)
                if (CheckpointPlan.SectionAt(s.Position.x, s.Position.z)?.Id != s.Section)
                    problems.Add($"the marksman of {s.Section} stands on another section");
        }

        // The numbers of the layout against those of CheckpointPlan.
        static void Plan(List<string> problems)
        {
            for (int i = 0; i < CheckpointPlan.Sections.Length; i++)
            {
                CheckpointPlan.Section s = CheckpointPlan.Sections[i];
                float from = i == 0 ? -CheckpointPlan.HalfZ : CheckpointPlan.Sections[i - 1].North;
                if (Mathf.Abs(s.South - from) > 0.01f)
                    problems.Add($"there is a gap in the wall south of {s.Id}");
                float deep = CheckpointKit.Info(Layout.WallModels[s.Kind]).Size.z;
                if (Mathf.Abs(deep - (s.North - s.South)) > 1f)
                    problems.Add($"{Layout.WallModels[s.Kind]} is {deep:0.#} m long, its place {s.North - s.South:0.#}");
            }
            foreach (Rect field in CheckpointPlan.MineFields)
            {
                var ends = new HashSet<string>();
                foreach (Layout.SafePath path in Layout.SafePaths)
                {
                    bool inside = false;
                    for (int i = 1; i < path.Points.Length; i++)
                        for (float t = 0f; t <= 1f; t += 0.05f)
                            inside |= field.Contains(Vector2.Lerp(path.Points[i - 1], path.Points[i], t));
                    if (inside && !field.Contains(path.Points[0]) && !field.Contains(path.Points[path.Points.Length - 1]))
                        ends.Add(path.Id);
                }
                if (ends.Count == 0)
                    problems.Add($"no safe path leads through the mine field at {field.center.x:0.#},{field.center.y:0.#}");
            }
            foreach (Layout.Landmark m in Layout.Landmarks)
                if (m.Id != "plaza" && Near(m.Area, Flat(CheckpointPlan.BossHome)) < CheckpointPlan.ArenaRadius)
                    problems.Add($"{m.Id} reaches into the plaza of the boss");
        }

        static float Near(Rect r, Vector2 p) => new Vector2(Mathf.Max(0f, Mathf.Max(r.xMin - p.x, p.x - r.xMax)), Mathf.Max(0f, Mathf.Max(r.yMin - p.y, p.y - r.yMax))).magnitude;

        static bool IsMark(string name) => System.Array.Exists(Layout.Landmarks, m => m.Id == name);

        static bool IsShell(Box b) => b.Name.StartsWith("wall ") || b.Name == "wire" || b.Name == "river" || b.Name == "fence" || b.Name == "vault" || IsMark(b.Name);

        static void Standing(List<string> problems, List<Box> solids, int level)
        {
            var told = new HashSet<string>();
            for (int i = 0; i < solids.Count; i++)
                for (int k = i + 1; k < solids.Count; k++)
                {
                    Box a = solids[i], b = solids[k];
                    if (a.Name == b.Name || (a.Center - b.Center).magnitude > a.Reach + b.Reach || !Together(a.Variant, b.Variant))
                        continue;
                    // walls lean on each other, the bridge reaches over the water, wire runs along the foot of the wall
                    if (IsShell(a) && IsShell(b) && !(IsMark(a.Name) && IsMark(b.Name)) && a.Name != "vault" && b.Name != "vault")
                        continue;
                    if (Box.Overlap(a, b) > 0.08f && told.Add(a.Name + b.Name))
                        problems.Add($"level {level}: {a.Name} stands in {b.Name}");
                }
            if (level > 0)
                return;
            foreach (Layout.CrushableCar c in Layout.CrushableCars)
                foreach (Box car in Of("crushable " + c.Model, c.Model, c.Position.x, c.Position.z, c.Yaw))
                    foreach (Box b in solids)
                        if (Box.Overlap(car, b) > 0.05f)
                            problems.Add($"{car.Name} at {c.Position.x:0.#},{c.Position.z:0.#} stands in {b.Name}");
        }

        static void Crates(List<string> problems, List<Box> solids, int level)
        {
            Layout.ContainerSpot[] all = Layout.Containers;
            for (int i = 0; i < all.Length; i++)
            {
                Layout.ContainerSpot c = all[i];
                if (c.Level != level)
                    continue;
                Vector2 size = ForestDressing.Crate(c.Model), at = new Vector2(c.X, c.Z);
                var crate = new Box("", at, size.x, size.y, c.Yaw, 0.8f, c.Variant);
                foreach (Box b in solids)
                    if (Together(b.Variant, c.Variant) && Box.Overlap(crate, b) > 0.05f)
                        problems.Add($"level {level}: container {c.Model} at {c.X:0.#},{c.Z:0.#} stands in {b.Name}");
                for (int k = i + 1; k < all.Length; k++)
                    if (all[k].Level == level && Together(all[k].Variant, c.Variant) && (new Vector2(all[k].X, all[k].Z) - at).magnitude < 1.3f)
                        problems.Add($"level {level}: containers {c.Model} and {all[k].Model} at {c.X:0.#},{c.Z:0.#} are too close");
            }
        }

        // room for whoever has to stand there
        static void Free(List<string> problems, List<Box> solids, int level)
        {
            void Room(string what, Vector3 at, float radius, string variant = null)
            {
                if (Layout.LevelOf(at) != level)
                    return;
                foreach (Box b in solids)
                    if (Together(b.Variant, variant) && b.Distance(Flat(at)) < radius)
                        problems.Add($"level {level}: {what} at {at.x:0.#},{at.z:0.#}: no room, {b.Name} is {b.Distance(Flat(at)):0.##} away");
            }

            foreach (Layout.Squad s in Layout.Squads)
            {
                Room("squad " + s.Id, s.Position, 0.6f, s.Variant);
                for (int i = 0; i < s.Waypoints.Length; i++)
                    Room($"squad {s.Id} waypoint {i}", s.Waypoints[i], 0.5f, s.Variant);
            }
            foreach (ValeriaLayout.Exit e in Layout.Exits)
                Room("exit " + e.Id, e.Position, 1.6f);
            foreach (Layout.Sniper s in Layout.Snipers)
                Room("marksman on " + s.Section, s.Position, 0.5f);
            foreach ((Vector3 at, float yaw) in CheckpointPlan.MannedGuns)
                Room("gun", at, 0.7f);
            foreach (Vector3 at in CheckpointPlan.WallTurrets)
                Room("turret", at, 0.5f);
            foreach (Vector3 desk in CheckpointPlan.VisaDesks)
                Room("visa desk", desk, 0.9f);
            foreach (Layout.Locker l in Layout.Lockers)
            {
                Vector2 way = Layout.Turn(new Vector2(0f, -1f), l.Yaw);
                Room("before the locker " + l.Id, l.Position + new Vector3(way.x, 0f, way.y), 0.45f);
            }
            // the cable leaves over the breastwork
            Room("the start of the cable", CheckpointPlan.EscapeLineFrom, 0.2f);
            Room("the end of the cable", CheckpointPlan.EscapeLineTo, 1.4f);
            Room("the raft in the west", CheckpointPlan.RaftWest, 1f);
            Room("the raft in the east", CheckpointPlan.RaftEast, 1f);
            Room("where the balloon lands", Layout.BalloonCourse[Layout.BalloonCourse.Length - 1], 4f);
            if (level != 0)
                return;

            foreach (Vector2 start in Layout.PlayerStarts)
                Room("start", Layout.At(start.x, start.y), 1.6f);
            Room("before the vault", Layout.VaultSpot.Inside(0f, -1.2f), 0.8f);
            Room("in the vault", Layout.VaultSpot.Inside(0f, 1f), 0.6f);
            Rect lane = CheckpointPlan.GetawayLane;
            var getaway = new Box("", lane.center, lane.width, lane.height, 0f, 3f);
            foreach (Box b in solids)
                if (b.Name != "plaza" && Box.Overlap(b, getaway) > 0.01f)
                    problems.Add($"{b.Name} stands in the lane of the getaway car");
            foreach (Vector3 hydrant in CheckpointPlan.Hydrants)
                Room("hydrant", hydrant, 1f);
            foreach (Box b in solids)
                if (b.Name != "plaza" && b.Distance(Flat(CheckpointPlan.BossHome)) < CheckpointPlan.ArenaRadius)
                    problems.Add($"{b.Name} stands on the plaza of the boss");
        }

        static void Lanes(List<string> problems, List<Box> solids)
        {
            void Lane(string what, Vector2[] way, float half, System.Predicate<Box> but = null)
            {
                var hit = new HashSet<string>();
                for (int i = 1; i < way.Length; i++)
                    for (float d = 0f; d <= (way[i] - way[i - 1]).magnitude; d += 0.5f)
                    {
                        Vector2 at = Vector2.MoveTowards(way[i - 1], way[i], d);
                        foreach (Box b in solids)
                            if ((but == null || !but(b)) && b.Distance(at) < half && hit.Add(b.Name))
                                problems.Add($"{b.Name} stands in the way of {what} at {at.x:0.#},{at.y:0.#}");
                    }
            }

            // it stands with its middle on the first point
            Vector2[] tank = System.Array.ConvertAll(Layout.TankCourse, Flat);
            Vector2 back = (tank[0] - tank[1]).normalized;
            foreach (Layout.CrushableCar c in Layout.CrushableCars)
                if ((Flat(c.Position) - tank[0]).magnitude < 7f)
                    problems.Add($"{c.Model} stands where the tank waits");
            tank[0] += back * 4f;
            Lane("the tank", tank, Layout.TankLane * 0.5f, b => b.Name.StartsWith("Post_Barrier "));
            Lane("the luggage belt", System.Array.ConvertAll(Layout.BeltCourse, Flat), 1.2f);
            foreach (Layout.SafePath path in Layout.SafePaths)
                Lane("the safe path " + path.Id, path.Points, 0.8f);
            foreach (CheckpointPlan.Passage p in CheckpointPlan.Passages)
            {
                // in the breach one walks past the truck that made it
                float z = p.Kind == CheckpointPlan.PassageKind.Breach ? p.Z - 1.4f : p.Z;
                Lane("the passage " + p.Id, new[] { new Vector2(CheckpointPlan.WallWest - 1.5f, z), new Vector2(CheckpointPlan.ApronEast + 1f, z) }, 0.7f);
            }
        }

        // Whoever hangs on the escape line, from his feet to the cable, with room to both sides. The lowest meters before the
        // ground count like a way.
        static void EscapeRide(List<string> problems, List<Box> solids)
        {
            const float Room = 1.1f, Below = 0.5f;
            LineRun run = Layout.EscapeRun;
            var hit = new HashSet<string>();
            for (float t = LineRun.HopSeconds; t < run.Seconds; t += 0.05f)
            {
                Vector3 feet = run.Feet(t);
                foreach (Box b in solids)
                    // it starts over the breastwork of the wall and crosses the river; its own mast stands right beside it
                    if (b.Name != "river" && !b.Name.StartsWith("wall ") && !b.Name.StartsWith("Place_CableMast") && b.Height > Mathf.Max(0.3f, feet.y - Below) && b.Distance(Flat(feet)) < Room && hit.Add(b.Name))
                        problems.Add($"{b.Name} is in the way of the escape line at {feet.x:0.#},{feet.z:0.#}, {feet.y:0.#} m up");
            }
            foreach (Layout.Prop mast in Layout.LineMasts())
            {
                var at = new Vector2(mast.X, mast.Z);
                foreach (Rect field in CheckpointPlan.MineFields)
                    if (Near(field, at) < 1f)
                        problems.Add($"the mast of the escape line at {at.x:0.#},{at.y:0.#} stands in a mine field");
                if (Layout.OnSafePath(at, 1f))
                    problems.Add($"the mast of the escape line at {at.x:0.#},{at.y:0.#} stands on a safe path");
            }
        }

        static void Starts(List<string> problems)
        {
            for (int i = 0; i < Layout.PlayerStarts.Length; i++)
            {
                Vector2 start = Layout.PlayerStarts[i];
                if (start.x > -84f)
                    problems.Add($"start {start} is not in the west");
                for (int k = i + 1; k < Layout.PlayerStarts.Length; k++)
                    if ((start - Layout.PlayerStarts[k]).magnitude < 20f)
                        problems.Add($"starts {start} and {Layout.PlayerStarts[k]} are too close");
                foreach (Layout.Squad s in Layout.Squads)
                {
                    float far = (Flat(s.Position) - start).magnitude;
                    if (far < (s.Boss ? 40f : Layout.StartClear))
                        problems.Add($"start {start} is only {far:0.#} m from squad {s.Id}");
                    foreach (Vector3 w in s.Waypoints)
                        if ((Flat(w) - start).magnitude < Layout.StartClear)
                            problems.Add($"squad {s.Id} walks past start {start}");
                }
                foreach (Layout.ContainerSpot c in Layout.Containers)
                    if (c.Level == 0 && (new Vector2(c.X, c.Z) - start).magnitude < 3f)
                        problems.Add($"start {start} is on container {c.Model}");
            }
        }

        // ----- walking -----

        static Rect Map => Rect.MinMaxRect(-CheckpointPlan.HalfX, -CheckpointPlan.HalfZ, CheckpointPlan.HalfX, CheckpointPlan.HalfZ);

        static IEnumerable<(string what, Vector3 at, float within)> Places()
        {
            foreach (Vector2 start in Layout.PlayerStarts)
                yield return ("start", Layout.At(start.x, start.y), 0.5f);
            foreach (ValeriaLayout.Exit e in Layout.Exits)
                yield return ("exit " + e.Id, e.Position, 0.5f);
            foreach (Layout.QuestSpot q in Layout.QuestPlaces)
                yield return ("quest place " + q.Id, q.Position, q.Radius - 0.5f);
            foreach (Layout.Squad s in Layout.Squads)
            {
                yield return ("squad " + s.Id, s.Position, 0.5f);
                foreach (Vector3 w in s.Waypoints)
                    yield return ($"waypoint of {s.Id}", w, 0.5f);
            }
            foreach (Layout.ContainerSpot c in Layout.Containers)
                yield return ("container " + c.Model, c.Position, 1.2f);
            foreach (Layout.Sniper s in Layout.Snipers)
                yield return ("marksman on " + s.Section, s.Position, 0.5f);
            foreach (Layout.Locker l in Layout.Lockers)
                yield return ("locker " + l.Id, l.Position, 1.3f);
            foreach ((Vector3 at, float yaw) in CheckpointPlan.MannedGuns)
                yield return ("gun", at, 1f);
            foreach (Vector3 desk in CheckpointPlan.VisaDesks)
                yield return ("visa desk", desk, 1.5f);
            yield return ("the start of the cable", CheckpointPlan.EscapeLineFrom, 0.7f);
            yield return ("the end of the cable", CheckpointPlan.EscapeLineTo, 0.7f);
            yield return ("the raft in the west", CheckpointPlan.RaftWest, 0.7f);
            yield return ("the raft in the east", CheckpointPlan.RaftEast, 0.7f);
            yield return ("the vault", Layout.VaultSpot.Inside(0f, 1f), 0.5f);
            yield return ("the plaza", CheckpointPlan.BossHome, 0.5f);
            foreach (Layout.Landmark m in Layout.Landmarks)
                if (Layout.IsHouse(m))
                    yield return ("the room of " + m.Id, m.Center, 3f);
            foreach (Layout.Door d in Layout.Doors)
            {
                Vector2 behind = d.At - d.Out * 1.2f;
                yield return ("the step before " + d.House, Layout.At(d.Step.x, d.Step.y), 0.4f);
                yield return ("behind the door of " + d.House, Layout.At(behind.x, behind.y), 0.5f);
            }
        }

        // What a scene of small things puts in the way (BoxColliders of CheckpointDressing.Raise).
        public static IEnumerable<Box> Blocks()
        {
            foreach (CheckpointDressing.Scene s in CheckpointDressing.Scenes)
                foreach (var (area, yaw, height) in s.Blocks)
                    yield return new Box("scene " + s.Id, area.center, area.width, area.height, yaw, height);
        }

        public static IEnumerable<Box> CratesOn(int level)
        {
            foreach (Layout.ContainerSpot c in Layout.Containers)
                if (c.Level == level)
                {
                    Vector2 size = ForestDressing.Crate(c.Model);
                    yield return new Box("crate " + c.Model, new Vector2(c.X, c.Z), size.x, size.y, c.Yaw, 0.8f);
                }
        }

        // From the first start to everything on the ground, around the scenes and the crates.
        static void Reach(List<string> problems, List<Box> solids)
        {
            var all = new List<Box>(solids);
            all.AddRange(Blocks());
            all.AddRange(CratesOn(0));
            var grid = new Grid(Map, all);
            bool[] reached = grid.Reach(Layout.PlayerStarts[0]);
            foreach ((string what, Vector3 at, float within) in Places())
                if (Layout.LevelOf(at) == 0 && !grid.Near(reached, Flat(at), within))
                    problems.Add($"{what} at {at.x:0.#},{at.z:0.#} cannot be reached from the start");
        }

        // Every passage with the four others shut: whoever finds the gate down has four more ways.
        static void PassagesLead(List<string> problems, List<Box> solids)
        {
            foreach (CheckpointPlan.Passage p in CheckpointPlan.Passages)
            {
                var shut = new List<Box>(solids);
                foreach (CheckpointPlan.Passage other in CheckpointPlan.Passages)
                    if (other.Id != p.Id)
                        shut.Add(new Box("shut", new Vector2(CheckpointPlan.ApronEast - 1f, other.Z), 1.5f, other.Width + 1f, 0f, 4f));
                Rect around = Rect.MinMaxRect(CheckpointPlan.WallWest - 6f, -CheckpointPlan.HalfZ, CheckpointPlan.ApronEast + 6f, CheckpointPlan.HalfZ);
                var grid = new Grid(around, shut.FindAll(b => b.Center.x + b.Reach > around.xMin && b.Center.x - b.Reach < around.xMax));
                bool[] reached = grid.Reach(new Vector2(CheckpointPlan.WallWest - 1.5f, p.Z));
                if (!grid.Near(reached, new Vector2(CheckpointPlan.ApronEast + 2f, p.Z), 1f))
                    problems.Add($"the passage {p.Id} does not lead through the wall by itself");
            }
        }

        // The upper floors: north of the breach they hang together, so does the whole wall walk. Where the stairs are the
        // NavMesh knows.
        static void Above(List<string> problems, List<Box> solids, int level)
        {
            CheckpointPlan.Section breach = System.Array.Find(CheckpointPlan.Sections, s => s.Kind == Kind.Breach);
            var parts = new List<Rect> { CheckpointPlan.Wall };
            if (level == 1)
                parts = new List<Rect>
                {
                    Rect.MinMaxRect(CheckpointPlan.WallWest, -CheckpointPlan.HalfZ, CheckpointPlan.WallEast, breach.South), Rect.MinMaxRect(CheckpointPlan.WallWest, breach.North, CheckpointPlan.WallEast, CheckpointPlan.HalfZ),
                    new Rect(Flat(CheckpointPlan.Eye) - Vector2.one * CheckpointPlan.EyeRadius, Vector2.one * CheckpointPlan.EyeRadius * 2f)
                };
            foreach (Rect part in parts)
            {
                var places = new List<(string what, Vector3 at, float within)>();
                foreach (var place in Places())
                    if (Layout.LevelOf(place.at) == level && part.Contains(Flat(place.at)))
                        places.Add(place);
                foreach (CheckpointPlan.Section s in CheckpointPlan.Sections)
                    if (part.Contains(s.Area.center) && !(level == 1 && s.Kind == Kind.Breach))
                        places.Add(("the storey of " + s.Id, Layout.At(s.Area.center.x, s.Area.center.y, level), 3.5f));
                if (places.Count < 2)
                    continue;
                var grid = new Grid(part, solids.FindAll(b => b.Center.x + b.Reach > part.xMin && b.Center.x - b.Reach < part.xMax && b.Center.y + b.Reach > part.yMin && b.Center.y - b.Reach < part.yMax));
                // the largest piece counts as the floor, whatever is not on it is cut off
                bool[] best = null;
                int most = -1;
                foreach (var seed in places)
                {
                    bool[] reached = grid.Reach(Flat(seed.at));
                    int hits = places.FindAll(p => grid.Near(reached, Flat(p.at), p.within)).Count;
                    if (hits > most)
                        (best, most) = (reached, hits);
                    if (most == places.Count)
                        break;
                }
                foreach (var place in places)
                    if (!grid.Near(best, Flat(place.at), place.within))
                        problems.Add($"level {level}: {place.what} at {place.at.x:0.#},{place.at.z:0.#} is cut off from the rest of the floor");
            }
        }

        // Every end of a road or way lies on another one, on a yard, at a building, or goes on out of the map.
        static void Roads(List<string> problems)
        {
            foreach (SuburbsLayout.Road road in Layout.Ways)
                foreach (Vector2 at in new[] { road.Points[0], road.Points[road.Points.Length - 1] })
                {
                    if (!CheckpointPlan.InMap(at.x, at.y))
                        continue;
                    Layout.GroundKind kind = Layout.GroundAt(at);
                    bool leads = kind != Layout.GroundKind.Meadow && kind != Layout.GroundKind.Lawn && kind != Layout.GroundKind.Strip;
                    // onto the road, or as far as its paint
                    leads |= Mathf.Abs(at.y) < CheckpointPlan.RoadWidth * 0.5f + 1f;
                    foreach (SuburbsLayout.Road other in Layout.Ways)
                        for (int i = 1; other.Id != road.Id && i < other.Points.Length; i++)
                            leads |= Layout.SegmentDistance(at, other.Points[i - 1], other.Points[i]) < other.HalfWidth + 0.6f;
                    foreach (Layout.Landmark m in Layout.Landmarks)
                        leads |= Near(m.Area, at) < 3f;
                    foreach (Layout.Prop p in Layout.Piers)
                        leads |= (new Vector2(p.X, p.Z) - at).magnitude < 6f;
                    foreach (Vector2 start in Layout.PlayerStarts)
                        leads |= (start - at).magnitude < 5f;
                    if (!leads)
                        problems.Add($"the way {road.Id} ends nowhere at {at.x:0.#},{at.y:0.#}");
                }
        }
    }
}
#endif
