using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;
using Layout = Dustline.Raid.IndustrialLayout;

namespace Dustline.Tests
{
    public class IndustrialLayoutTests
    {
        const float Wall = 0.4f, Body = 0.5f;

        static Layout.Building[] Halls => Layout.Buildings.Where(b => b.Id != "cooling_tower_a").ToArray();

        [Test]
        public void Counts_LikeTheLayout()
        {
            Assert.AreEqual(26, Layout.Buildings.Length);
            Assert.AreEqual(6, Layout.Roads.Length);
            Assert.AreEqual(35, Layout.Lanes.Length);
            Assert.AreEqual(130, Layout.Containers.Length);
            Assert.AreEqual(24, Layout.Squads.Length);
            Assert.AreEqual(4, Layout.Exits.Length);
            Assert.AreEqual(18, Layout.Hazards.Length);
            Assert.AreEqual(26, Layout.Stories.Length);
            Assert.AreEqual(8, Layout.Variants.Length);
            Assert.AreEqual(436, Layout.Props.Length);
            Assert.AreEqual(3, Layout.BossHomes().Count());
        }

        [Test]
        public void Ids_AreUnique_AndVariantsExist()
        {
            foreach (var ids in new[]
                     {
                         Layout.Buildings.Select(b => b.Id), Layout.Squads.Select(s => s.Id), Layout.Exits.Select(e => e.Id),
                         Layout.Hazards.Select(h => h.Id), Layout.Stories.Select(s => s.Id), Layout.Variants.Select(v => v.Id),
                     })
                Assert.AreEqual(ids.Count(), ids.Distinct().Count());
            foreach (string variant in Layout.Containers.Select(c => c.Variant).Concat(Layout.Squads.Select(s => s.Variant)).Where(v => v != null))
                Assert.IsTrue(Layout.Variants.Any(v => v.Id == variant), variant);
        }

        [Test]
        public void SolidThings_DoNotOverlap()
        {
            var solid = Layout.Buildings.Where(b => b.Id != "cooling_tower_a").Select(b => (b.Id, b.Footprint, 0f))
                .Concat(Layout.Blocks.Select(b => (b.Piece, b.Area, b.Radius)))
                .Concat(Layout.Roads.Select(r => (r.Id, Inside(r), 0f))).ToArray();
            for (int i = 0; i < solid.Length; i++)
                for (int j = i + 1; j < solid.Length; j++)
                {
                    bool bothRoads = i >= solid.Length - Layout.Roads.Length && j >= solid.Length - Layout.Roads.Length;
                    if (!bothRoads)
                        Assert.IsFalse(Overlap(solid[i].Item2, solid[i].Item3, solid[j].Item2, solid[j].Item3),
                            $"{solid[i].Item1} {solid[i].Item2} and {solid[j].Item1} {solid[j].Item2}");
                }
        }

        [Test]
        public void BuiltArea_IsAtLeastThirtyPercent()
        {
            float area = Halls.Sum(b => b.Footprint.width * b.Footprint.height) + Mathf.PI * 64f;
            Assert.That(area / (Layout.Half * Layout.Half * 4f), Is.GreaterThanOrEqualTo(0.3f));
        }

        [Test]
        public void ContainersAndProps_StayOutOfLanesRoadsAndDoors()
        {
            var things = Layout.Containers.Select(c => ($"container {c.Kind} {c.At}", c.At, c.Floor))
                .Concat(Layout.Props.Select(p => ($"{p.Piece} {p.At}", p.At, p.Floor)));
            foreach (var (what, at, floor) in things.Where(t => t.Item3 == 0))
            {
                foreach (Layout.Road r in Layout.Roads)
                    Assert.IsFalse(r.Area.Contains(at), $"{what} on road {r.Id}");
                foreach (Layout.Lane lane in Layout.Lanes)
                    for (int i = 1; i < lane.Points.Length; i++)
                        Assert.That(ToSegment(at, lane.Points[i - 1], lane.Points[i]), Is.GreaterThan(lane.Width * 0.5f), $"{what} in lane {lane.Name}");
                foreach (Layout.Building b in Layout.Buildings)
                    foreach (Layout.Opening d in b.Doors)
                        Assert.That(Vector2.Distance(at, DoorPoint(b, d)), Is.GreaterThan(1.4f), $"{what} in a door of {b.Id}");
            }
        }

        [Test]
        public void Doors_LieInTheirWall()
        {
            foreach (Layout.Building b in Layout.Buildings)
                foreach (Layout.Opening d in b.Doors)
                {
                    bool alongX = d.Side == DoorSide.North || d.Side == DoorSide.South;
                    float from = alongX ? b.Footprint.xMin : b.Footprint.yMin, to = alongX ? b.Footprint.xMax : b.Footprint.yMax;
                    Assert.That(d.At - d.Width * 0.5f, Is.GreaterThanOrEqualTo(from + Wall), $"{b.Id} {d.Side} {d.At}");
                    Assert.That(d.At + d.Width * 0.5f, Is.LessThanOrEqualTo(to - Wall), $"{b.Id} {d.Side} {d.At}");
                }
        }

        [Test]
        public void Stairs_LieUnderAPlate_AndEndOnIt()
        {
            foreach (Layout.Building b in Layout.Buildings.Append(Layout.Catwalk))
                foreach (Layout.Stair s in b.Stairs)
                {
                    Rect[] upper = b.Plates.Where(p => p.Floor == s.From + 1).Select(p => p.Area).ToArray();
                    Assert.IsTrue(upper.Any(p => p.Contains(Mouth(s, true))), $"{b.Id}: stair {s.Area} ends in the air");
                    if (b != Layout.Catwalk)
                        Assert.IsTrue(upper.Any(p => p.Overlaps(s.Area)), $"{b.Id}: stair {s.Area} is not under its floor");
                    if (s.From > 0)
                        Assert.IsTrue(b.Plates.Any(p => p.Floor == s.From && p.Area.Contains(Mouth(s, false))), $"{b.Id}: stair {s.Area} starts in the air");
                    Assert.AreEqual(7f, Mathf.Max(s.Area.width, s.Area.height), 0.01f);
                    Assert.AreEqual(2.4f, Mathf.Min(s.Area.width, s.Area.height), 0.01f);
                }
        }

        [Test]
        public void Squads_OnOneFloor_KeepFifteenMeters()
        {
            for (int i = 0; i < Layout.Squads.Length; i++)
                for (int j = i + 1; j < Layout.Squads.Length; j++)
                    if (Layout.Squads[i].Floor == Layout.Squads[j].Floor)
                        Assert.That(Vector2.Distance(Layout.Squads[i].At, Layout.Squads[j].At), Is.GreaterThanOrEqualTo(15f), Layout.Squads[i].Id + " and " + Layout.Squads[j].Id);
        }

        [Test]
        public void FindSquad_ByTheNameOfItsBrain()
        {
            Assert.AreEqual("refinery", Layout.FindSquad("Squad refinery").Id);
            Assert.IsNull(Layout.FindSquad("Squad nobody"));
        }

        [Test]
        public void LootTier_OneMoreUpstairs_AtMostThree()
        {
            Assert.AreEqual(1, Layout.LootTier(IndustrialZone.Gate, 0));
            Assert.AreEqual(2, Layout.LootTier(IndustrialZone.Gate, 2));
            Assert.AreEqual(3, Layout.LootTier(IndustrialZone.Factory, 1));
            Assert.AreEqual(3, Layout.LootTier(IndustrialZone.Foundry, 1));
        }

        // The grid search of the layout, section 2: from the start over all floors and stairs, a body of 0.5 m radius.
        [Test]
        public void EverythingIsReachable_OnFoot()
        {
            var grid = new Grid();
            grid.Fill(Layout.PlayerStart);
            var missing = new List<string>();
            void Check(string what, Vector2 at, int floor, float within)
            {
                if (!grid.Reached(at, floor, within))
                    missing.Add($"{what} at {at} floor {floor}");
            }

            foreach (Layout.Exit e in Layout.Exits)
                Check("exit " + e.Id, e.At, 0, 0.6f);
            foreach (Layout.Container c in Layout.Containers)
                Check("container " + c.Kind, c.At, c.Floor, 1.5f);
            foreach (Layout.Squad s in Layout.Squads)
            {
                Check("squad " + s.Id, s.At, s.Floor, 0.8f);
                foreach (Vector2 w in s.Way)
                    Check($"squad {s.Id} waypoint", w, s.Floor, 0.8f);
            }
            foreach (Layout.Story s in Layout.Stories)
                Check("story " + s.Id, s.At, s.Floor, 1.2f);
            foreach (Layout.QuestSpot q in Layout.QuestSpots)
                Check("quest place " + q.Id, q.At, q.Floor, q.Radius);
            foreach (Vector2 spot in Layout.ReinforcementSpots)
                Check("reinforcements", spot, 0, 1f);
            Assert.IsEmpty(missing, string.Join("\n", missing));
        }

        // ----- geometry -----

        static Rect Inside(Layout.Road r) => Rect.MinMaxRect(Mathf.Max(r.Area.xMin, -Layout.Inner), Mathf.Max(r.Area.yMin, -Layout.Inner),
            Mathf.Min(r.Area.xMax, Layout.Inner), Mathf.Min(r.Area.yMax, Layout.Inner));

        static bool Overlap(Rect a, float ra, Rect b, float rb)
        {
            if (ra > 0f && rb > 0f)
                return Vector2.Distance(a.center, b.center) < ra + rb - 0.01f;
            if (ra > 0f)
                return ToRect(a.center, b) < ra - 0.01f;
            if (rb > 0f)
                return ToRect(b.center, a) < rb - 0.01f;
            return a.xMin < b.xMax - 0.01f && b.xMin < a.xMax - 0.01f && a.yMin < b.yMax - 0.01f && b.yMin < a.yMax - 0.01f;
        }

        static float ToRect(Vector2 p, Rect r)
        {
            float x = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax), z = Mathf.Max(r.yMin - p.y, 0f, p.y - r.yMax);
            return Mathf.Sqrt(x * x + z * z);
        }

        static float ToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / Mathf.Max(0.0001f, (b - a).sqrMagnitude));
            return Vector2.Distance(p, a + (b - a) * t);
        }

        static Vector2 DoorPoint(Layout.Building b, Layout.Opening d)
        {
            switch (d.Side)
            {
                case DoorSide.North: return new Vector2(d.At, b.Footprint.yMax);
                case DoorSide.South: return new Vector2(d.At, b.Footprint.yMin);
                case DoorSide.East: return new Vector2(b.Footprint.xMax, d.At);
                default: return new Vector2(b.Footprint.xMin, d.At);
            }
        }

        static Vector2 Dir(DoorSide side) => side == DoorSide.North ? Vector2.up : side == DoorSide.South ? Vector2.down
            : side == DoorSide.East ? Vector2.right : Vector2.left;

        // a point 0.6 m beyond the upper or the lower end of a stair
        static Vector2 Mouth(Layout.Stair s, bool top) => s.Area.center + Dir(s.Up) * ((top ? 1f : -1f) * 4.1f);

        sealed class Grid
        {
            const float Cell = 0.5f;
            const int N = 440;
            readonly bool[,,] free = new bool[3, N, N];
            readonly bool[,,] seen = new bool[3, N, N];
            readonly List<(Vector2 low, Vector2 high, int from)> links = new List<(Vector2, Vector2, int)>();

            public Grid()
            {
                Layout.Building[] all = Layout.Buildings.Append(Layout.Catwalk).ToArray();
                Paint(0, Rect.MinMaxRect(-Layout.Inner, -Layout.Inner, Layout.Inner, Layout.Inner), 0f, true, -Body);
                foreach (Layout.Building b in all)
                    foreach (Layout.Plate p in b.Plates)
                        Paint(p.Floor, p.Area, 0f, true, 0f);
                // the open edge of a plate keeps the body's radius away
                foreach (Layout.Building b in all)
                    for (int floor = 1; floor < 3; floor++)
                        Edge(b, floor);

                foreach (Layout.Block b in Layout.Blocks)
                    if (b.Piece != "Cooling_Tower_Broken")
                        Paint(0, b.Area, b.Radius, false, Body);
                Tower();
                foreach (Layout.Building b in Halls)
                    Walls(b);
                foreach (Layout.Building b in all)
                {
                    foreach (Layout.Fixture f in b.Fixtures)
                        Paint(f.Floor, f.Area, 0f, false, Body);
                    foreach (Layout.Stair s in b.Stairs)
                    {
                        Paint(s.From, s.Area, 0f, false, Body);
                        Paint(s.From + 1, s.Area, 0f, false, Body);
                        links.Add((Mouth(s, false), Mouth(s, true), s.From));
                    }
                }
            }

            void Edge(Layout.Building b, int floor)
            {
                Rect[] plates = b.Plates.Where(p => p.Floor == floor).Select(p => p.Area).ToArray();
                if (plates.Length == 0)
                    return;
                var close = new List<(int, int)>();
                Each(b.Footprint, 0f, (x, z, at) =>
                {
                    if (!free[floor, x, z])
                        return;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector2 near = at + new Vector2(Mathf.Cos(i * Mathf.PI / 4f), Mathf.Sin(i * Mathf.PI / 4f)) * Body;
                        if (!plates.Any(p => near.x >= p.xMin && near.x <= p.xMax && near.y >= p.yMin && near.y <= p.yMax))
                        {
                            close.Add((x, z));
                            return;
                        }
                    }
                });
                foreach (var (x, z) in close)
                    free[floor, x, z] = false;
            }

            void Walls(Layout.Building b)
            {
                Rect f = b.Footprint;
                for (int floor = 0; floor < b.Storeys; floor++)
                {
                    Paint(floor, Rect.MinMaxRect(f.xMin, f.yMin, f.xMax, f.yMin + Wall), 0f, false, Body);
                    Paint(floor, Rect.MinMaxRect(f.xMin, f.yMax - Wall, f.xMax, f.yMax), 0f, false, Body);
                    Paint(floor, Rect.MinMaxRect(f.xMin, f.yMin, f.xMin + Wall, f.yMax), 0f, false, Body);
                    Paint(floor, Rect.MinMaxRect(f.xMax - Wall, f.yMin, f.xMax, f.yMax), 0f, false, Body);
                }
                foreach (Layout.Opening d in b.Doors)
                {
                    Vector2 at = DoorPoint(b, d);
                    bool alongX = d.Side == DoorSide.North || d.Side == DoorSide.South;
                    float half = d.Width * 0.5f - Body, deep = Wall + Body;
                    Paint(0, alongX ? Rect.MinMaxRect(at.x - half, at.y - deep, at.x + half, at.y + deep)
                        : Rect.MinMaxRect(at.x - deep, at.y - half, at.x + deep, at.y + half), 0f, true, 0f);
                }
            }

            void Tower()
            {
                Layout.Block tower = Layout.Blocks.First(b => b.Piece == "Cooling_Tower_Broken");
                Vector2 c = tower.Area.center;
                Each(tower.Area, 1f, (x, z, at) =>
                {
                    float d = Vector2.Distance(at, c);
                    bool door = at.x > c.x && Mathf.Abs(at.y - c.y) < 1.75f - Body;
                    if (d > tower.Radius - 0.6f - Body && d < tower.Radius + Body && !door)
                        free[0, x, z] = false;
                });
            }

            void Paint(int floor, Rect area, float radius, bool value, float grow) =>
                Each(area, Mathf.Abs(grow), (x, z, at) =>
                {
                    bool inside = radius > 0f ? Vector2.Distance(at, area.center) < radius + grow
                        : grow >= 0f ? ToRect(at, area) <= grow && (grow == 0f || ToRect(at, area) < grow)
                        : at.x > area.xMin - grow && at.x < area.xMax + grow && at.y > area.yMin - grow && at.y < area.yMax + grow;
                    if (inside)
                        free[floor, x, z] = value;
                });

            static void Each(Rect area, float margin, System.Action<int, int, Vector2> visit)
            {
                int x0 = Index(area.xMin - margin) - 1, x1 = Index(area.xMax + margin) + 1;
                int z0 = Index(area.yMin - margin) - 1, z1 = Index(area.yMax + margin) + 1;
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(N - 1, x1); x++)
                    for (int z = Mathf.Max(0, z0); z <= Mathf.Min(N - 1, z1); z++)
                        visit(x, z, At(x, z));
            }

            static int Index(float v) => (int)Mathf.Floor((v + Layout.Half) / Cell);

            static Vector2 At(int x, int z) => new Vector2((x + 0.5f) * Cell - Layout.Half, (z + 0.5f) * Cell - Layout.Half);

            public void Fill(Vector3 start)
            {
                var open = new Queue<(int, int, int)>();
                void Visit(int f, int x, int z)
                {
                    if (x < 0 || z < 0 || x >= N || z >= N || !free[f, x, z] || seen[f, x, z])
                        return;
                    seen[f, x, z] = true;
                    open.Enqueue((f, x, z));
                }

                Visit(0, Index(start.x), Index(start.z));
                var used = new HashSet<int>();
                do
                {
                    while (open.Count > 0)
                    {
                        var (f, x, z) = open.Dequeue();
                        Visit(f, x + 1, z);
                        Visit(f, x - 1, z);
                        Visit(f, x, z + 1);
                        Visit(f, x, z - 1);
                    }
                    for (int i = 0; i < links.Count; i++)
                        if (!used.Contains(i) && (Reached(links[i].low, links[i].from, 0.8f) || Reached(links[i].high, links[i].from + 1, 0.8f)))
                        {
                            used.Add(i);
                            Near(links[i].low, links[i].from, 0.8f, (f, x, z) => Visit(f, x, z));
                            Near(links[i].high, links[i].from + 1, 0.8f, (f, x, z) => Visit(f, x, z));
                        }
                } while (open.Count > 0);
            }

            public bool Reached(Vector2 at, int floor, float within)
            {
                bool found = false;
                Near(at, floor, within, (f, x, z) => found |= seen[f, x, z]);
                return found;
            }

            static void Near(Vector2 at, int floor, float within, System.Action<int, int, int> visit) =>
                Each(new Rect(at.x, at.y, 0f, 0f), within, (x, z, p) =>
                {
                    if (Vector2.Distance(p, at) <= within)
                        visit(floor, x, z);
                });
        }
    }
}
