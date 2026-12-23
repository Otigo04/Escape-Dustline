#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using Box = Dustline.Raid.DepotCheck.Box;
using Layout = Dustline.Raid.OldTownLayout;

namespace Dustline.Raid
{
    // Looks at Old Tungelheim as numbers, without a scene: does anything stand in something else, on a street or in the lane of
    // a tram or the parade float, are doors, starts, exits, posts, crates and the ends of the ways free, does every place lie on
    // the storey it should, can all of the town and all of the tunnel be walked to, do all roofs hang together, does every
    // street lead somewhere. One line per problem. Streets and tunnel are walked cell by cell; the stairs in the houses only
    // the NavMesh knows (OldTownNavCheck). Used by OldTownLayoutTests and by the builder before it builds.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class OldTownCheck
    {
        // walls that nobody measured yet
        const float WallThick = 0.4f, DoorWidth = 1.8f;

        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        static Box Of(string name, Rect area, float height) => new Box(name, area.center, area.width, area.height, 0f, height);

        public static IEnumerable<Box> Of(string piece, float x, float z, float yaw, string variant = null, float feet = 0f)
        {
            foreach (Rect r in OldTownKit.Footprint(piece, feet))
                yield return new Box($"{piece} at {x:0.#},{z:0.#}", new Vector2(x, z) + Layout.Turn(r.center, yaw), r.width, r.height, yaw, OldTownKit.Info(piece).Size.y, variant);
        }

        // Four walls with openings in the middle of some sides (N, E, S, W; 0 = none).
        static IEnumerable<Box> Walls(string name, Rect area, float height, params float[] openings)
        {
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side % 2 == 0;
                float sign = side < 2 ? 1f : -1f, length = alongX ? area.width : area.height, off = (alongX ? area.height : area.width) * 0.5f - WallThick * 0.5f, open = openings[side];
                float wide = (length - open) * 0.5f;
                foreach (float half in open > 0f ? new[] { -1f, 1f } : new[] { 0f })
                {
                    float size = open > 0f ? wide : length, along = half * (open + wide) * 0.5f;
                    yield return new Box(name, area.center + (alongX ? new Vector2(along, sign * off) : new Vector2(sign * off, along)), alongX ? size : WallThick, alongX ? WallThick : size, 0f, height);
                }
            }
        }

        static bool Measured(string model) => OldTownMeasures.Models.ContainsKey(model);

        // What a house has in the way on one of its storeys.
        public static IEnumerable<Box> House(OldTownPlan.House h, int level)
        {
            Layout.HouseLook look = Layout.LookOf(h.Id);
            if (Measured(look.Model))
            {
                foreach (Rect r in OldTownKit.Footprint(look.Model, level * World.Storeys.Height + 0.05f))
                    yield return new Box("house " + h.Id, h.Area.center + r.center, r.width, r.height, 0f, 8f);
                // stands on the upper floor
                if (h.RoofStairs && level > 0 && Measured("Town_RoofStair"))
                    foreach (Rect r in OldTownKit.Footprint("Town_RoofStair", (level - 1) * World.Storeys.Height + 0.05f))
                        yield return new Box("house " + h.Id, h.Area.center + Hole(h).center + r.center, r.width, r.height, 0f, 8f);
            }
            else
                foreach (Box b in Walls("house " + h.Id, h.Area, level == 2 ? 0.9f : 8f, level == 0 ? DoorWidth : 0f, 0f, level == 0 ? DoorWidth : 0f, 0f))
                    yield return b;
        }

        // The hole of the stair, meters from the middle of the house: in the north east, in house D in the north west. One goes up
        // in its western half and comes out of its eastern half, both at its southern end (tools/blender/oldtown/houses.py).
        public static Rect Hole(OldTownPlan.House h)
        {
            const float Wide = 3.4f, Deep = 5.2f, Wall = 0.3f;
            float x = Layout.LookOf(h.Id).Model == "Town_House_D" ? -h.Area.width * 0.5f + Wall : h.Area.width * 0.5f - Wall - Wide;
            return new Rect(x, h.Area.height * 0.5f - Wall - Deep, Wide, Deep);
        }

        public static Vector2 StairFoot(OldTownPlan.House h) => h.Area.center + new Vector2(Hole(h).xMin + 0.85f, Hole(h).yMin - 0.6f);
        public static Vector2 StairHead(OldTownPlan.House h) => h.Area.center + new Vector2(Hole(h).xMax - 0.85f, Hole(h).yMin - 0.6f);

        static IEnumerable<Box> Mark(Layout.Landmark m)
        {
            if (!m.Open && m.Id != "tower" || Measured(m.Model))
            {
                foreach (Rect r in OldTownKit.Footprint(m.Model))
                    yield return new Box(m.Id, Flat(m.Center) + Layout.Turn(r.center, m.Yaw), r.width, r.height, m.Yaw, OldTownKit.Info(m.Model).Size.y);
                yield break;
            }
            float[] open = m.Id == "city_gate" ? new[] { 5f, 0f, 5f, 0f } : m.Id == "hall" ? new[] { 0f, 0f, 6f, 0f } : m.Id == "tower" ? new[] { 0f, 0f, 3f, 0f } : m.Id == "theatre" ? new[] { 0f, 0f, 0f, 4f } : new[] { 2f, 0f, 2f, 0f };
            foreach (Box b in Walls(m.Id, m.Area, OldTownKit.Info(m.Model).Size.y, open))
                yield return b;
        }

        // walls and roof of a strong room, with its opening
        static IEnumerable<Box> Vault(Layout.Vault v)
        {
            float half = v.Width * 0.5f + Layout.VaultWall * 0.5f;
            foreach (float side in new[] { -half, half })
                yield return new Box("vault " + v.Id, Flat(v.Inside(side, v.Depth * 0.5f)), Layout.VaultWall, v.Depth, v.Yaw, Layout.VaultHeight);
            yield return new Box("vault " + v.Id, Flat(v.Inside(0f, v.Depth + Layout.VaultWall * 0.5f)), v.Width + Layout.VaultWall * 2f, Layout.VaultWall, v.Yaw, Layout.VaultHeight);
        }

        // Everything that stands for good on the streets and in the tunnel, with the things in the ground floors.
        public static List<Box> Solids(int level)
        {
            var list = new List<Box>();
            foreach (OldTownPlan.House h in OldTownPlan.Houses)
                list.AddRange(House(h, level));
            foreach (Layout.Prop p in Layout.Props)
                if (p.Level == level)
                    list.AddRange(Of(p.Piece, p.X, p.Z, p.Yaw, p.Variant));
            if (level > 0)
                return list;

            foreach (Layout.Landmark m in Layout.Landmarks)
                list.AddRange(Mark(m));
            foreach (Layout.FacadeRow r in Layout.FacadeRows)
                list.Add(Of("facades", r.Area, 11f));
            foreach (Layout.CityWall w in Layout.CityWalls)
                list.Add(Of("city wall", w.Area, w.Height));
            foreach (Layout.Prop p in System.Linq.Enumerable.Concat(Layout.Barricades, Layout.TunnelColumns))
                list.AddRange(Of(p.Piece, p.X, p.Z, p.Yaw));
            foreach (Layout.Vault v in Layout.Vaults())
                list.AddRange(Vault(v));
            foreach (Vector3 c in OldTownPlan.Columns)
                list.AddRange(Of("Town_HallColumn", c.x, c.z, 0f));
            list.AddRange(Of("Town_FallenBell", OldTownPlan.FallenBell.x, OldTownPlan.FallenBell.z, 0f));
            foreach (OldTownPlan.House h in OldTownPlan.Houses)
                foreach (Rect r in OldTownKit.Footprint(Layout.LookOf(h.Id).Front))
                    if (Measured(Layout.LookOf(h.Id).Front))
                        list.Add(new Box("front of " + h.Id, new Vector2(h.Area.center.x, h.Area.yMin - Layout.FrontDepth * 0.5f) + r.center, r.width, r.height, 0f, 4f));
            foreach (OldTownPlan.TunnelStair s in OldTownPlan.Stairs)
            {
                float yaw = Layout.StairYaw(s.Id);
                list.Add(Of($"stair {s.Id}", Layout.StairArea(s.Town, yaw), 3f));
                // the steps up to the wall of the tunnel
                list.Add(new Box($"stair {s.Id} below", Flat(s.Below) + Layout.Turn(new Vector2(0f, 2.5f), yaw), 4f, 3f, 0f, 2f));
            }
            return list;
        }

        // ----- all of it -----

        public static List<string> Problems()
        {
            var problems = new List<string>();
            Names(problems);
            Storeys(problems);
            for (int level = 0; level < 3; level++)
            {
                List<Box> solids = Solids(level);
                Standing(problems, solids, level);
                Crates(problems, solids, level);
                Free(problems, solids, level);
                Indoors(problems, solids, level);
                if (level == 0)
                {
                    Lanes(problems, solids);
                    Starts(problems);
                    Reach(problems, solids);
                }
            }
            Streets(problems);
            Roofs(problems);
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
            foreach (Layout.Prop p in Layout.Props)
                if (!OldTownKit.Has(p.Piece) && told.Add(p.Piece))
                    problems.Add($"prop {p.Piece} is no piece of OldTownKit");
        }

        // Is this a place for feet: the streets, the inside of a house, a roof, the tunnel?
        static bool Holds(Vector2 p, int level)
        {
            if (level > 0)
                return OldTownPlan.HouseAt(p.x, p.y) != null;
            return Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) <= Layout.Half || OldTownPlan.Tunnel.Contains(p) || System.Array.Exists(Layout.Shutters, v => v.Area.Contains(p));
        }

        static void Storeys(List<string> problems)
        {
            void On(string what, Vector3 p)
            {
                int level = Layout.LevelOf(p);
                if (!Holds(Flat(p), level))
                    problems.Add($"{what} at {p.x:0.#},{p.z:0.#} is in the air on level {level}");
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
                On("exit " + e.Id, Layout.ExitPosition(e));
            foreach (Layout.Sniper s in Layout.Snipers)
            {
                On("sniper on " + s.House, s.Position);
                if (OldTownPlan.HouseAt(s.Position.x, s.Position.z)?.Id != s.House)
                    problems.Add($"the sniper of {s.House} stands on another house");
            }
        }

        static bool IsShell(Box b) => b.Name.StartsWith("house ") || b.Name == "city wall" || b.Name == "facades" || b.Name.StartsWith("vault ") || b.Name.StartsWith("front of ") || System.Array.Exists(Layout.Landmarks, m => m.Id == b.Name);

        static bool Fixed(Box b) => IsShell(b) || b.Name.StartsWith("stair ") || b.Name.StartsWith("Town_HallColumn") || b.Name.StartsWith("Town_FallenBell") || b.Name.StartsWith("Town_Barricade") || b.Name.StartsWith("Town_TunnelColumn");

        static void Standing(List<string> problems, List<Box> solids, int level)
        {
            var told = new HashSet<string>();
            for (int i = 0; i < solids.Count; i++)
                for (int k = i + 1; k < solids.Count; k++)
                {
                    Box a = solids[i], b = solids[k];
                    if (a.Name == b.Name || (a.Center - b.Center).magnitude > a.Reach + b.Reach || IsShell(a) && IsShell(b) && !a.Name.StartsWith("vault ") && !b.Name.StartsWith("vault ") || !Together(a.Variant, b.Variant))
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

        // room for whoever has to stand there, and before every door
        static void Free(List<string> problems, List<Box> solids, int level)
        {
            void Room(string what, Vector2 p, float radius, string variant = null, string but = null)
            {
                foreach (Box b in solids)
                    if (Together(b.Variant, variant) && b.Distance(p) < radius && (but == null || !b.Name.StartsWith(but)))
                        problems.Add($"level {level}: {what} at {p.x:0.#},{p.y:0.#}: no room, {b.Name} is {b.Distance(p):0.##} away");
            }

            foreach (Layout.Squad s in Layout.Squads)
            {
                if (s.Level != level)
                    continue;
                Room("squad " + s.Id, Flat(s.Position), 0.6f, s.Variant);
                for (int i = 0; i < s.Waypoints.Length; i++)
                    Room($"squad {s.Id} waypoint {i}", Flat(s.Waypoints[i]), 0.5f, s.Variant);
            }
            foreach (ValeriaLayout.Exit e in Layout.Exits)
                if (Layout.ExitLevel(e) == level)
                    Room("exit " + e.Id, Flat(e.Position), level == 2 ? 0.5f : 1.8f);
            foreach (Layout.Sniper s in Layout.Snipers)
                if (level == 2)
                    Room("sniper on " + s.House, Flat(s.Position), 0.6f);
            foreach (OldTownPlan.Link link in OldTownPlan.Links)
                foreach (Vector3 end in new[] { link.From, link.To })
                    if (Layout.LevelOf(end) == level)
                        foreach (Box b in solids)
                            // the railing at the edge is opened there, or one goes over it
                            if (!b.Name.StartsWith("house ") && b.Distance(Flat(end)) < 1.1f)
                                problems.Add($"level {level}: {b.Name} stands at the end of the way {link.Id}");
            if (level != 0)
                return;

            foreach (Vector2 start in Layout.PlayerStarts)
                Room("start", start, 1.6f);
            foreach (OldTownPlan.House h in OldTownPlan.Houses)
            {
                Room("south door of " + h.Id, Flat(Layout.SouthDoor(h)), 0.55f);
                Room("north door of " + h.Id, Flat(Layout.NorthDoor(h)), 0.6f);
            }
            foreach (OldTownPlan.TunnelStair s in OldTownPlan.Stairs)
            {
                Room("the stair " + s.Id, Flat(s.Town), 0.9f);
                Room("the foot of the stair " + s.Id, Flat(s.Below), 0.9f);
            }
            foreach (Layout.Vault v in Layout.Vaults())
            {
                Room("before the vault " + v.Id, Flat(v.Inside(0f, -1.2f)), 0.8f);
                Room("in the vault " + v.Id, Flat(v.Inside(0f, 0.8f)), 0.6f);
            }
            Room("the last tram stops", Flat(Layout.TramStop) + new Vector2(0f, 2.6f), 0.7f);
            Room("the falling hand", Flat(Layout.FindEvent("falling_hand").Position), 1.5f);
            foreach (Box b in solids)
                if (!Fixed(b) && OldTownPlan.Arena.Contains(b.Center))
                    problems.Add($"{b.Name} stands in the arena");
        }

        // where a tram or the float comes along, the streets
        static void Lanes(List<string> problems, List<Box> solids)
        {
            void Lane(string what, Vector3[] way, float half)
            {
                var hit = new HashSet<string>();
                for (int i = 1; i < way.Length; i++)
                    for (float d = 0f; d <= (way[i] - way[i - 1]).magnitude; d += 0.5f)
                    {
                        Vector2 at = Flat(Vector3.MoveTowards(way[i - 1], way[i], d));
                        foreach (Box b in solids)
                            if (b.Distance(at) < half && hit.Add(b.Name))
                                problems.Add($"{b.Name} stands in the lane of {what} at {at.x:0.#},{at.y:0.#}");
                    }
            }

            Lane("the last tram", Layout.TramCourse, 1.4f);
            Lane("the parade float", Layout.FloatCourse, Layout.FloatLane * 0.5f);
            var track = new[] { Layout.At(OldTownPlan.Tunnel.xMin + 1f, OldTownPlan.TunnelTrackZ), Layout.At(OldTownPlan.Tunnel.xMax - 1f, OldTownPlan.TunnelTrackZ) };
            Lane("the ghost tram", track, OldTownPlan.TunnelTrackWidth * 0.5f - 0.6f);
        }

        // Every end of a street lies on another street, on a square, or goes on out of the town.
        static void Streets(List<string> problems)
        {
            foreach (SuburbsLayout.Road road in Layout.Roads)
                foreach (bool atEnd in new[] { false, true })
                {
                    road.Sample(atEnd ? road.Length : 0f, out Vector2 at, out Vector2 way);
                    if (Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.y)) > Layout.Half + 8f)
                        continue;
                    Vector2 next = at + way * (atEnd ? 1f : -1f), side = new Vector2(-way.y, way.x) * (road.HalfWidth + 1f);
                    // round a corner: another street begins beside its last meters
                    Vector2 back = at - way * (atEnd ? 2f : -2f);
                    bool leads = System.Array.Exists(Layout.Ground, g => g.Id != road.Id && g.Kind == Layout.GroundKind.Street && (g.Area.Contains(back + side) || g.Area.Contains(back - side)));
                    foreach (Layout.GroundArea g in Layout.Ground)
                        leads |= g.Id != road.Id && (g.Kind == Layout.GroundKind.Street || g.Kind == Layout.GroundKind.Square || g.Kind == Layout.GroundKind.Court) && (g.Area.Contains(next) || g.Area.Contains(at));
                    // the lanes end in front of the clock tower and the town hall
                    leads |= System.Array.Exists(Layout.Landmarks, m => (Flat(m.Center) - at).magnitude < 10f) || Layout.ZoneAt(Layout.At(at.x, at.y)) == OldTownZone.TownHall;
                    if (!leads)
                        problems.Add($"the street {road.Id} ends nowhere at {at.x:0.#},{at.y:0.#}");
                }
        }

        static void Roofs(List<string> problems)
        {
            HashSet<string> reached = OldTownPlan.ReachableRoofs();
            foreach (OldTownPlan.House h in OldTownPlan.Houses)
                if (!reached.Contains(h.Id))
                    problems.Add($"nobody gets onto the roof of {h.Id}");
            foreach (OldTownPlan.Link link in OldTownPlan.Links)
            {
                if (OldTownPlan.HouseAt(link.From.x, link.From.z) == null)
                    problems.Add($"the way {link.Id} does not begin on a roof");
                if (Layout.LevelOf(link.To) == 2 && OldTownPlan.HouseAt(link.To.x, link.To.z) == null)
                    problems.Add($"the way {link.Id} does not end on a roof");
            }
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
                        if ((Flat(w) - start).magnitude < Layout.StartClear - 5f)
                            problems.Add($"squad {s.Id} walks past start {start}");
                }
                foreach (Layout.ContainerSpot c in Layout.Containers)
                    if (c.Level == 0 && (new Vector2(c.X, c.Z) - start).magnitude < 3f)
                        problems.Add($"start {start} is on container {c.Model}");
            }
        }

        // ----- walking -----

        // The ground as cells: where a body fits.
        public sealed class Grid
        {
            public const float Cell = 0.25f, Body = 0.45f;
            readonly Rect area;
            readonly int width, height;
            readonly bool[] blocked;

            public Grid(Rect area, List<Box> solids)
            {
                this.area = area;
                width = Mathf.RoundToInt(area.width / Cell);
                height = Mathf.RoundToInt(area.height / Cell);
                blocked = new bool[width * height];
                foreach (Box b in solids)
                {
                    float reach = b.Reach + Body;
                    for (int y = Row(b.Center.y - reach); y <= Row(b.Center.y + reach); y++)
                        for (int x = Column(b.Center.x - reach); x <= Column(b.Center.x + reach); x++)
                            if (b.Distance(At(x, y)) < Body)
                                blocked[y * width + x] = true;
                }
            }

            Vector2 At(int x, int y) => new Vector2(area.xMin + (x + 0.5f) * Cell, area.yMin + (y + 0.5f) * Cell);
            int Column(float v) => Mathf.Clamp(Mathf.FloorToInt((v - area.xMin) / Cell), 0, width - 1);
            int Row(float v) => Mathf.Clamp(Mathf.FloorToInt((v - area.yMin) / Cell), 0, height - 1);

            public bool[] Reach(Vector2 from)
            {
                var seen = new bool[width * height];
                var open = new Queue<int>();
                void Visit(int i)
                {
                    if (seen[i] || blocked[i])
                        return;
                    seen[i] = true;
                    open.Enqueue(i);
                }

                Visit(Row(from.y) * width + Column(from.x));
                while (open.Count > 0)
                {
                    int i = open.Dequeue(), x = i % width, y = i / width;
                    if (x > 0) Visit(i - 1);
                    if (x < width - 1) Visit(i + 1);
                    if (y > 0) Visit(i - width);
                    if (y < height - 1) Visit(i + width);
                }
                return seen;
            }

            public bool Near(bool[] reached, Vector2 p, float within)
            {
                for (int y = Row(p.y - within); y <= Row(p.y + within); y++)
                    for (int x = Column(p.x - within); x <= Column(p.x + within); x++)
                        if (reached[y * width + x] && (At(x, y) - p).magnitude <= within)
                            return true;
                return false;
            }
        }

        // Every storey of every house by itself: from the street door to the back door and the stair, from the head of the stair
        // through the flat, over the roof from its hut or from where a way ends.
        static void Indoors(List<string> problems, List<Box> solids, int level)
        {
            foreach (OldTownPlan.House h in OldTownPlan.Houses)
            {
                Vector2 c = h.Area.center;
                var from = new List<Vector2>();
                var to = new List<(string what, Vector2 at, float within)>();
                bool Here(Vector3 p) => Layout.LevelOf(p) == level && h.Area.Contains(Flat(p));
                if (level == 0)
                {
                    from.Add(new Vector2(c.x, h.Area.yMin + 0.9f));
                    to.Add(("its back door", new Vector2(c.x, h.Area.yMax - 0.9f), 0.3f));
                    to.Add(("the foot of its stair", StairFoot(h), 0.4f));
                }
                else if (level == 1)
                {
                    from.Add(StairHead(h));
                    if (h.RoofStairs)
                        to.Add(("the stair to its roof", StairFoot(h), 0.4f));
                }
                else if (h.RoofStairs)
                    from.Add(StairHead(h));
                if (level == 2)
                    foreach (OldTownPlan.Link link in OldTownPlan.Links)
                        foreach (Vector3 end in new[] { link.From, link.To })
                            if (Here(end))
                            {
                                if (from.Count == 0 && link.Kind != OldTownPlan.LinkKind.Zipline && link.Kind != OldTownPlan.LinkKind.Awning)
                                    from.Add(Flat(end));
                                to.Add(("the end of the way " + link.Id, Flat(end), 0.4f));
                            }
                foreach (Layout.ContainerSpot s in Layout.Containers)
                    if (Here(s.Position))
                        to.Add(("container " + s.Model, Flat(s.Position), 1.2f));
                // furniture stands with its back to north and east, its free lane opens to the west: a door behind it leads nowhere
                foreach (Layout.Prop p in Layout.Props)
                    if (p.Piece.StartsWith("Room_") && Here(p.Position))
                        to.Add(("the free lane of " + p.Piece, Flat(p.Position) + new Vector2(-0.8f, -0.4f), 0.6f));
                foreach (Layout.Squad s in Layout.Squads)
                {
                    if (Here(s.Position))
                        to.Add(("squad " + s.Id, Flat(s.Position), 0.5f));
                    foreach (Vector3 w in s.Waypoints)
                        if (Here(w))
                            to.Add(("a waypoint of " + s.Id, Flat(w), 0.5f));
                }
                foreach (Layout.Sniper s in Layout.Snipers)
                    if (Here(s.Position))
                        to.Add(("its marksman", Flat(s.Position), 0.5f));
                foreach (Layout.QuestSpot q in Layout.QuestPlaces)
                    if (Here(q.Position))
                        to.Add(("quest place " + q.Id, Flat(q.Position), Mathf.Min(q.Radius - 0.5f, 5f)));
                foreach (ValeriaLayout.Exit e in Layout.Exits)
                    if (Here(Layout.ExitPosition(e)))
                        to.Add(("exit " + e.Id, Flat(e.Position), 0.5f));
                if (from.Count == 0)
                    continue;
                // the edge of the roof is no way out
                Rect inner = level == 0 ? h.Area : Rect.MinMaxRect(h.Area.xMin + 0.25f, h.Area.yMin + 0.25f, h.Area.xMax - 0.25f, h.Area.yMax - 0.25f);
                var grid = new Grid(inner, solids.FindAll(b => b.Distance(c) < 11f));
                bool[] reached = grid.Reach(from[0]);
                if (!grid.Near(reached, from[0], 0.5f))
                    problems.Add($"level {level}: {h.Id}: whoever comes in at {from[0].x:0.#},{from[0].y:0.#} stands in something");
                else
                    foreach ((string what, Vector2 at, float within) in to)
                        if (!grid.Near(reached, at, within))
                            problems.Add($"level {level}: {h.Id}: no way to {what} at {at.x:0.#},{at.y:0.#}");
            }
        }

        // The town and the tunnel each from one point to everything on level 0.
        static void Reach(List<string> problems, List<Box> solids)
        {
            var town = new Grid(Rect.MinMaxRect(-Layout.Half, -Layout.Half, Layout.Half + 4f, Layout.Half), solids);
            var tunnel = new Grid(OldTownPlan.Tunnel, solids);
            bool[] above = town.Reach(Layout.PlayerStarts[0]), below = tunnel.Reach(Flat(OldTownPlan.Stairs[0].Below));
            void Need(string what, Vector3 p, float within)
            {
                if (Layout.LevelOf(p) != 0)
                    return;
                bool under = OldTownPlan.InTunnel(p);
                if (!(under ? tunnel.Near(below, Flat(p), within) : town.Near(above, Flat(p), within)))
                    problems.Add($"{what} at {p.x:0.#},{p.z:0.#} cannot be reached {(under ? "in the tunnel" : "from the start")}");
            }

            foreach (Vector2 start in Layout.PlayerStarts)
                Need("start", Layout.At(start.x, start.y), 0.5f);
            foreach (ValeriaLayout.Exit e in Layout.Exits)
                Need("exit " + e.Id, Layout.ExitPosition(e), 0.5f);
            foreach (Layout.QuestSpot q in Layout.QuestPlaces)
                Need("quest place " + q.Id, q.Position, q.Radius - 0.5f);
            foreach (Layout.Squad s in Layout.Squads)
            {
                Need("squad " + s.Id, s.Position, 0.5f);
                foreach (Vector3 w in s.Waypoints)
                    Need($"waypoint of {s.Id}", w, 0.5f);
            }
            foreach (Layout.ContainerSpot c in Layout.Containers)
                Need("container " + c.Model, c.Position, 1.2f);
            foreach (OldTownPlan.House h in OldTownPlan.Houses)
            {
                Need("the south door of " + h.Id, Layout.SouthDoor(h), 0.4f);
                Need("the north door of " + h.Id, Layout.NorthDoor(h), 0.4f);
                Need("the hall of " + h.Id, Layout.At(h.Area.center.x, h.Area.yMin + 1.6f), 0.8f);
            }
            foreach (Layout.Vault v in Layout.Vaults())
                Need("the vault " + v.Id, v.Inside(0f, 0.8f), 0.5f);
            foreach (OldTownPlan.TunnelStair s in OldTownPlan.Stairs)
            {
                Need("the stair " + s.Id, s.Town, 0.4f);
                Need("the foot of the stair " + s.Id, s.Below, 0.4f);
            }
            foreach (OldTownPlan.Link link in OldTownPlan.Links)
                Need("the end of the way " + link.Id, link.To, 0.5f);
            foreach (Layout.Vault v in Layout.HourVaults)
                if (!System.Array.Exists(Layout.Containers, c => c.Level == 0 && v.Area.Contains(new Vector2(c.X, c.Z))))
                    problems.Add($"no container in the vault {v.Id}, a quest wants one");
            foreach (string kind in new[] { "SupplyCrate", "WeaponCase" })
                if (!System.Array.Exists(Layout.Containers, c => c.Model == kind))
                    problems.Add($"no {kind} on the map, the events copy it");
            foreach (Vector3 p in Layout.FloatCourse)
                Need("the way of the float", p, 0.5f);
            Need("the boss", OldTownPlan.BossHome, 0.5f);
        }
    }
}
#endif
