#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using Box = Dustline.Raid.DepotCheck.Box;
using Grid = Dustline.Raid.OldTownCheck.Grid;
using Layout = Dustline.Raid.HarborLayout;

namespace Dustline.Raid
{
    // Looks at Rust Harbor as numbers, without a scene: does anything stand in something else, on the ring around the basin, on
    // a way or in the grove of the boss, are starts, exits, posts, guns, nets and landings free, does everything lie on the
    // storey it should and nothing in the water, can everything on the ground be walked to, is the casino an island, are
    // courses of the events where they belong. One line per problem. Walked cell by cell; stairs, gangways and upper floors
    // only the NavMesh knows (HarborNavCheck). Used by HarborLayoutTests and by the builder before it builds.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HarborCheck
    {
        // walls that nobody measured yet
        const float WallThick = 0.4f;

        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        public static bool Measured(string model) => HarborMeasures.Models.ContainsKey(model);

        public static IEnumerable<Box> Of(string name, string piece, float x, float z, float yaw, string variant = null, float feet = 0f)
        {
            foreach (Rect r in HarborKit.Footprint(piece, feet))
                yield return new Box(name, new Vector2(x, z) + Layout.Turn(r.center, yaw), r.width, r.height, yaw, HarborKit.Info(piece).Size.y, variant);
        }

        static IEnumerable<Box> Of(Layout.Prop p) => Of($"{p.Piece} at {p.X:0.#},{p.Z:0.#}", p.Piece, p.X, p.Z, p.Yaw, p.Variant);

        // the solid stretches of a side with a door in its middle
        static IEnumerable<(float from, float to)> Beside(float from, float to, float width)
        {
            float middle = (from + to) * 0.5f;
            yield return (from, middle - width * 0.5f);
            yield return (middle + width * 0.5f, to);
        }

        static IEnumerable<Box> Mark(Layout.Landmark m, int level)
        {
            if (level > 0 && !Layout.IsStoreyed(m))
                yield break;
            // what is below the water or up on trestles
            float feet = level * World.Storeys.Height + (level > 0 ? 0.05f : 0f) - m.Center.y;
            if (Measured(m.Model) || !m.Open)
            {
                foreach (Box b in Of(m.Id, m.Model, m.Center.x, m.Center.z, m.Yaw, null, feet))
                    yield return b;
                yield break;
            }
            if (level > 0 || !Layout.IsHouse(m) || m.Zone == HarborZone.Barge)
                yield break;
            // four walls, open to the south and west
            Vector2 half = m.Size * 0.5f;
            Box Wall(float x, float z, float width, float depth) => new Box(m.Id, m.Point(x, z), width, depth, m.Yaw, 4f);
            yield return Wall(0f, half.y - 0.2f, m.Size.x, WallThick);
            yield return Wall(half.x - 0.2f, 0f, WallThick, m.Size.y);
            foreach ((float from, float to) in Beside(-half.x, half.x, 2.4f))
                yield return Wall((from + to) * 0.5f, 0.2f - half.y, to - from, WallThick);
            foreach ((float from, float to) in Beside(-half.y, half.y, 2.4f))
                yield return Wall(0.2f - half.x, (from + to) * 0.5f, WallThick, to - from);
        }

        // Everything nobody walks on, in strips from west to east.
        public static List<Box> Water()
        {
            var list = new List<Box>();
            Layout.Cells(Layout.HalfX, Layout.HalfZ, out float[] xs, out float[] zs);
            for (int k = 1; k < zs.Length; k++)
                for (int i = 1, from = -1; i <= xs.Length; i++)
                {
                    bool wet = i < xs.Length && Layout.InWater(new Vector2((xs[i - 1] + xs[i]) * 0.5f, (zs[k - 1] + zs[k]) * 0.5f));
                    if (wet && from < 0)
                        from = i - 1;
                    if (wet || from < 0)
                        continue;
                    list.Add(new Box("water", new Vector2((xs[from] + xs[i - 1]) * 0.5f, (zs[k - 1] + zs[k]) * 0.5f), xs[i - 1] - xs[from], zs[k] - zs[k - 1], 0f, 0.7f));
                    from = -1;
                }
            return list;
        }

        // Everything that stands for good on a storey, by the layout.
        public static List<Box> Solids(int level)
        {
            var list = new List<Box>();
            foreach (Layout.Landmark m in Layout.Landmarks)
                list.AddRange(Mark(m, level));
            foreach (Layout.Prop p in Layout.Props)
                // what hangs over the heads stands in nobody's way
                if (p.Level == level && p.Lift < 2f)
                    list.AddRange(Of(p));
            if (level == Layout.DeckLevel)
                foreach (Layout.Prop p in System.Linq.Enumerable.Concat(Layout.BoxWalks, Layout.BoxBridges))
                    list.AddRange(Of("rail", p.Piece, p.X, p.Z, p.Yaw));
            if (level > 0)
                return list;
            foreach (Layout.FenceLine f in Layout.Fences)
                list.Add(new Box("fence", (f.From + f.To) * 0.5f, f.Length, Layout.FenceThick, f.Yaw, 2f));
            foreach (Layout.Prop p in Layout.Barricades)
                list.AddRange(Of(p));
            foreach (Layout.Prop p in Layout.Gangways)
                list.AddRange(Of("gangway", p.Piece, p.X, p.Z, p.Yaw));
            // the posts of what is up there
            foreach (Layout.Prop p in Layout.BoxWalks)
                list.AddRange(Of("post of a walk", p.Piece, p.X, p.Z, p.Yaw, null, -World.Storeys.Height));
            foreach (Layout.Prop p in Layout.BoxBridges)
                list.AddRange(Of("post of a bridge", p.Piece, p.X, p.Z, p.Yaw, null, -World.Storeys.Height));
            foreach (Layout.Prop p in Layout.BoxStairs)
                list.AddRange(Of("stair", p.Piece, p.X, p.Z, p.Yaw));
            return list;
        }

        // What a scene of small things puts in the way (BoxColliders of HarborDressing.Raise).
        public static IEnumerable<Box> Blocks(int level = 0)
        {
            foreach (HarborDressing.Scene s in HarborDressing.Scenes)
                if (s.Level == level)
                    foreach (var (area, yaw, height) in s.Blocks)
                        yield return new Box("scene " + s.Id, area.center, area.width, area.height, yaw, height);
        }

        public static IEnumerable<Box> CratesOn(int level)
        {
            foreach (Layout.ContainerSpot c in Layout.Containers)
                if (c.Level == level)
                {
                    Vector2 size = ForestDressing.Crate(c.Model);
                    yield return new Box($"crate {c.Model} at {c.X:0.#},{c.Z:0.#}", new Vector2(c.X, c.Z), size.x, size.y, c.Yaw, 0.8f);
                }
        }

        // ----- all of it -----

        public static List<string> Problems()
        {
            var problems = new List<string>();
            Names(problems);
            Storeys(problems);
            Plan(problems);
            Courses(problems);
            for (int level = 0; level < 3; level++)
            {
                List<Box> solids = Solids(level);
                Standing(problems, solids, level);
                Crates(problems, solids, level);
                Free(problems, solids, level);
                if (level > 0)
                    continue;
                Lanes(problems, solids);
                Starts(problems);
                Reach(problems, solids);
            }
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
                if (!HarborKit.Has(piece) && told.Add(piece))
                    problems.Add($"{what} {piece} is no piece of HarborKit");
            }
            foreach (Layout.Prop p in Layout.Props)
                Known("prop", p.Piece);
            foreach (Layout.Prop p in Layout.Backdrop)
                Known("backdrop", p.Piece);
            foreach (Layout.Prop p in Layout.Barricades)
                Known("barricade", p.Piece);
            foreach (Layout.Landmark m in Layout.Landmarks)
                Known("landmark", m.Model);
            foreach (Layout.FenceLine f in Layout.Fences)
                Known("fence", f.Piece);
        }

        // Is this a place for feet?
        public static bool Holds(Vector2 p, int level)
        {
            if (level == 0)
                return HarborPlan.InMap(p.x, p.y) && !Layout.InWater(p);
            foreach (Layout.Building b in Layout.Buildings)
                if (b.Storeys > level && b.Holds(p))
                    // beside the boxes only their walks are up there
                    return !b.Name.StartsWith("Box") || OnBoxFloor(p);
            return false;
        }

        static bool OnBoxFloor(Vector2 p)
        {
            foreach (Rect deck in Layout.BoxDecks)
                if (deck.Contains(p))
                    return true;
            foreach (Layout.Landmark m in Layout.Landmarks)
                if (m.Id.StartsWith("box_") && m.Holds(p))
                    return true;
            foreach (Layout.Prop b in Layout.BoxBridges)
                if (Mathf.Abs(p.x - b.X) < 1f && Mathf.Abs(p.y - b.Z) < 3f)
                    return true;
            return false;
        }

        static void Storeys(List<string> problems)
        {
            void On(string what, Vector3 p)
            {
                int level = Layout.LevelOf(p);
                if (!Holds(Flat(p), level))
                    problems.Add($"{what} at {p.x:0.#},{p.z:0.#} is in the air or in the water on level {level}");
            }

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
            foreach (Layout.Sniper s in Layout.Snipers)
                On("marksman " + s.Id, s.Position);
            foreach (HarborPlan.Landing l in HarborPlan.Landings)
                On("landing " + l.Id, l.Land);
            foreach (var (at, _) in HarborPlan.Harpoons)
                On("harpoon", at);
            foreach (var (at, _) in HarborPlan.WaterCannons)
                On("water cannon", at);
            foreach (Vector3 at in HarborPlan.FishNets)
                On("fish net", at);
            foreach (Vector3 at in Layout.BloomSpots)
                On("blossom", at);
            On("the gangway of the liner", Layout.LinerGangway);
            On("the safe", Layout.SafeSpot.at);
            On("the lamp switch", HarborPlan.LampSwitch);
        }

        static float Near(Rect r, Vector2 p) => new Vector2(Mathf.Max(0f, Mathf.Max(r.xMin - p.x, p.x - r.xMax)), Mathf.Max(0f, Mathf.Max(r.yMin - p.y, p.y - r.yMax))).magnitude;

        // The numbers of the layout against those of HarborPlan and of the models.
        static void Plan(List<string> problems)
        {
            foreach (Layout.Landmark m in Layout.Landmarks)
            {
                if (m.Id != "grove" && Near(m.Area, Flat(HarborPlan.BossHome)) < HarborPlan.ArenaRadius)
                    problems.Add($"{m.Id} reaches into the grove of the boss");
                Vector3 size = HarborKit.Info(m.Model).Size;
                if (Measured(m.Model) && (size.x > m.Size.x + 1.6f || size.z > m.Size.y + 1.6f))
                    problems.Add($"{m.Model} is {size.x:0.#} x {size.z:0.#} m, its place {m.Size.x:0.#} x {m.Size.y:0.#}");
            }
            foreach (Layout.Building b in Layout.Buildings)
                foreach (string id in b.Marks)
                    if (Layout.FindLandmark(id) == null)
                        problems.Add($"{b.Name} has no landmark {id}");
            foreach (Rect obstacle in HarborPlan.BoatObstacles)
                if (Near(obstacle, Flat(Layout.LinerBerth.at)) < 6f)
                    problems.Add("the liner lies on another ship");
        }

        // What swims stays in the water, and what lands meets the land.
        static void Courses(List<string> problems)
        {
            foreach (Vector3 at in Layout.WhaleSpots)
                if (!HarborPlan.IsBoatWater(at.x, at.z, Layout.WhaleRoom * 0.6f))
                    problems.Add($"the whale has no room at {at.x:0.#},{at.z:0.#}");
            Vector3[] fire = Layout.FireBargeCourse;
            for (int i = 1; i < fire.Length; i++)
                for (float t = 0f; t < 1f; t += 0.05f)
                {
                    Vector3 p = Vector3.Lerp(fire[i - 1], fire[i], t);
                    if (!HarborPlan.IsBoatWater(p.x, p.z, 1.6f))
                        problems.Add($"the fire barge runs aground at {p.x:0.#},{p.z:0.#}");
                }
            foreach (Vector3 p in Layout.SpoutCourse)
            {
                if (HarborPlan.InArena(p))
                    problems.Add("the waterspout reaches the grove");
                foreach (Vector2 start in Layout.PlayerStarts)
                    if ((Flat(p) - start).magnitude < 20f)
                        problems.Add($"the waterspout begins at the start {start}");
            }
        }

        static bool IsMark(string name) => System.Array.Exists(Layout.Landmarks, m => m.Id == name);

        static bool IsShell(Box b) => b.Name == "fence" || b.Name == "gangway" || b.Name == "stair" || b.Name == "rail" || b.Name.StartsWith("post of") || IsMark(b.Name);

        static void Standing(List<string> problems, List<Box> solids, int level)
        {
            var told = new HashSet<string>();
            for (int i = 0; i < solids.Count; i++)
                for (int k = i + 1; k < solids.Count; k++)
                {
                    Box a = solids[i], b = solids[k];
                    if (a.Name == b.Name || (a.Center - b.Center).magnitude > a.Reach + b.Reach || !Together(a.Variant, b.Variant))
                        continue;
                    // the parts of the freighter join, gangways and stairs lean on what they lead to
                    if (IsShell(a) && IsShell(b) && (!IsMark(a.Name) || !IsMark(b.Name) || a.Name.StartsWith("ship_") && b.Name.StartsWith("ship_")))
                        continue;
                    if (Box.Overlap(a, b) > 0.08f && told.Add(a.Name + b.Name))
                        problems.Add($"level {level}: {a.Name} stands in {b.Name}");
                }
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
                Room("marksman " + s.Id, s.Position, 0.5f);
            foreach (var (at, _) in HarborPlan.Harpoons)
                Room("harpoon", at, 1.1f);
            foreach (var (at, _) in HarborPlan.WaterCannons)
                Room("water cannon", at, 1.1f);
            foreach (Vector3 at in HarborPlan.FishNets)
                Room("fish net", at, 1.2f);
            foreach (HarborPlan.Landing l in HarborPlan.Landings)
                Room("landing " + l.Id, l.Land, 1f);
            foreach (Vector3 at in Layout.BloomSpots)
                Room("blossom", at, 1.4f);
            Room("the gangway of the liner", Layout.LinerGangway, 1.8f);
            Room("before the lamp switch", HarborPlan.LampSwitch, 0.5f);
            if (level != 0)
                return;
            foreach (Vector2 start in Layout.PlayerStarts)
                Room("start", Layout.At(start.x, start.y), 1.6f);
            foreach (Box b in solids)
                if (b.Name != "grove" && b.Distance(Flat(HarborPlan.BossHome)) < HarborPlan.ArenaRadius)
                    problems.Add($"{b.Name} stands in the grove of the boss");
        }

        // The ring around the basin and every way: nobody has to squeeze past anything.
        static void Lanes(List<string> problems, List<Box> solids)
        {
            var all = new List<Box>(solids);
            all.AddRange(Blocks());
            all.AddRange(CratesOn(0));
            void Lane(string what, Vector2[] way, float half)
            {
                var hit = new HashSet<string>();
                for (int i = 1; i < way.Length; i++)
                    for (float d = 0f; d <= (way[i] - way[i - 1]).magnitude; d += 0.5f)
                    {
                        Vector2 at = Vector2.MoveTowards(way[i - 1], way[i], d);
                        // the road is barred where the map ends
                        if (Mathf.Abs(at.x) > Layout.HalfX - 2f || Mathf.Abs(at.y) > Layout.HalfZ - 1f)
                            continue;
                        if (Layout.InWater(at) && hit.Add("water"))
                            problems.Add($"{what} leads into the water at {at.x:0.#},{at.y:0.#}");
                        foreach (Box b in all)
                            if (b.Name != "grove" && b.Distance(at) < half && hit.Add(b.Name))
                                problems.Add($"{b.Name} stands in the way of {what} at {at.x:0.#},{at.y:0.#}");
                    }
            }

            Lane("the ring around the basin", Layout.QuayRing, Layout.RingWidth * 0.5f);
            foreach (SuburbsLayout.Road way in Layout.Ways)
                Lane("the way " + way.Id, way.Points, Mathf.Min(way.HalfWidth, 1.3f) - 0.2f);
        }

        static void Starts(List<string> problems)
        {
            for (int i = 0; i < Layout.PlayerStarts.Length; i++)
            {
                Vector2 start = Layout.PlayerStarts[i];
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

        static Rect Map => Rect.MinMaxRect(-HarborPlan.HalfX, -HarborPlan.HalfZ, HarborPlan.HalfX, HarborPlan.HalfZ);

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
            foreach (HarborPlan.Landing l in HarborPlan.Landings)
                yield return ("landing " + l.Id, l.Land, 0.5f);
            foreach (var (at, _) in HarborPlan.Harpoons)
                yield return ("harpoon", at, 1.2f);
            foreach (var (at, _) in HarborPlan.WaterCannons)
                yield return ("water cannon", at, 1.2f);
            foreach (Vector3 at in HarborPlan.FishNets)
                yield return ("fish net", at, 1f);
            foreach (Vector3 at in Layout.BloomSpots)
                yield return ("blossom", at, 0.7f);
            yield return ("the safe", Layout.SafeSpot.at, 1.4f);
            yield return ("the gangway of the liner", Layout.LinerGangway, 0.5f);
            yield return ("the grove", HarborPlan.BossHome, 0.5f);
            foreach (Layout.Landmark m in Layout.Landmarks)
                if (Layout.IsHouse(m))
                    yield return ("the room of " + m.Id, m.Center, 3f);
            foreach (Layout.Door d in Layout.Doors)
            {
                Vector2 behind = d.At - d.Out * 1.2f;
                yield return ("the step before " + d.House, Layout.At(d.Step.x, d.Step.y), 0.4f);
                yield return ("behind the door of " + d.House, Layout.At(behind.x, behind.y), 0.6f);
            }
        }

        // From the first start to everything on the ground, around the scenes and the crates. The casino from its landing.
        static void Reach(List<string> problems, List<Box> solids)
        {
            var all = new List<Box>(solids);
            all.AddRange(Water());
            all.AddRange(Blocks());
            all.AddRange(CratesOn(0));
            var grid = new Grid(Map, all);
            bool[] land = grid.Reach(Layout.PlayerStarts[0]);
            HarborPlan.Landing barge = System.Array.Find(HarborPlan.Landings, l => l.Id == "barge");
            bool[] ship = grid.Reach(Flat(barge.Land) + new Vector2(0f, -1f));
            if (grid.Near(land, Flat(barge.Land), 0.5f))
                problems.Add("one can walk to the casino");
            foreach ((string what, Vector3 at, float within) in Places())
                if (Layout.LevelOf(at) == 0 && !grid.Near(HarborPlan.Barge.Contains(Flat(at)) ? ship : land, Flat(at), within))
                    problems.Add($"{what} at {at.x:0.#},{at.z:0.#} cannot be reached from the start");
        }
    }
}
#endif
