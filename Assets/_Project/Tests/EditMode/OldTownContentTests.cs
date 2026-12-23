using System.Collections.Generic;
using System.Linq;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;
using Box = Dustline.Raid.DepotCheck.Box;
using House = Dustline.Raid.OldTownPlan.House;
using Layout = Dustline.Raid.OldTownLayout;

namespace Dustline.Tests
{
    // Who is in Old Tungelheim, what there is to find and how the houses are furnished, as numbers and without a scene.
    // Streets and tunnel are walked by OldTownCheck (OldTownLayoutTests), the rooms and roofs here.
    public class OldTownContentTests
    {
        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
        static Vector2 Local(House h, float x, float z) => new Vector2(x, z) - h.Area.center;
        static int Count(Layout.Squad s) => s.Members.Sum(m => m.Count);
        static bool In(House h, Vector3 p) => !OldTownPlan.InTunnel(p) && h.Area.Contains(Flat(p));

        // ----- people -----

        // at least the most a raid leaves standing (26 with the boss), or the range could never be reached
        [Test]
        public void Enemies_AreEnough_ButFew()
        {
            Assert.That(Layout.Squads.Sum(Count), Is.InRange(26, 28));
            Assert.AreEqual(EnemyRoster.Bullnuss, Layout.Squads.Single(s => s.Boss).Members.Single().Prefab);
            Assert.AreEqual(Layout.Squads.Length, Layout.Squads.Select(s => s.Id).Distinct().Count());
            Assert.IsTrue(Layout.Squads.All(s => Count(s) <= 3), "no crowd in one place");
        }

        // everything to find is there in every raid, whoever is missing
        [Test]
        public void Nothing_DependsOnARoll()
        {
            Assert.IsEmpty(Layout.Variants);
            Assert.IsTrue(Layout.Squads.All(s => s.Variant == null) && Layout.Containers.All(c => c.Variant == null) && Layout.Props.All(p => p.Variant == null));
        }

        [Test]
        public void Nobody_StandsNearAStart()
        {
            foreach (Layout.Squad s in Layout.Squads)
                foreach (Vector2 start in Layout.PlayerStarts)
                {
                    Assert.GreaterOrEqual((Flat(s.Position) - start).magnitude, 25f, $"{s.Id} at {start}");
                    foreach (Vector3 w in s.Waypoints)
                        Assert.GreaterOrEqual((Flat(w) - start).magnitude, 25f, $"round of {s.Id} at {start}");
                }
        }

        [Test]
        public void Nobody_WaitsAtTheTunnelStairs()
        {
            foreach (Layout.Squad s in Layout.Squads)
                foreach (OldTownPlan.TunnelStair stair in OldTownPlan.Stairs)
                    foreach (Vector3 end in new[] { stair.Town, stair.Below })
                        Assert.Greater((Flat(s.Position) - Flat(end)).magnitude, 15f, $"{s.Id} at the stair {stair.Id}");
        }

        [Test]
        public void Houses_AreMostlyQuiet()
        {
            int empty = 0;
            foreach (House h in OldTownPlan.Houses)
            {
                Layout.Squad[] here = Layout.Squads.Where(s => In(h, s.Position)).ToArray();
                Assert.LessOrEqual(here.Where(s => s.Level == 0).Sum(Count), 2, h.Id);
                empty += here.Length == 0 ? 1 : 0;
            }
            Assert.GreaterOrEqual(empty, OldTownPlan.Houses.Length / 3);
        }

        [Test]
        public void FourMarksmen_StandAtTheirPosts()
        {
            Layout.Squad[] roofs = Layout.Squads.Where(s => s.Level == 2).ToArray();
            Assert.AreEqual(Layout.Snipers.Length, roofs.Length);
            foreach (Layout.Sniper post in Layout.Snipers)
            {
                Layout.Squad squad = roofs.Single(s => (s.Position - post.Position).magnitude < 0.05f);
                Assert.AreEqual(EnemyRoster.Marksman, squad.Members.Single().Prefab);
                Assert.AreEqual(1, Count(squad));
            }
        }

        [Test]
        public void Smugglers_AreThreePairs()
        {
            Layout.Squad[] below = Layout.Squads.Where(s => OldTownPlan.InTunnel(s.Position)).ToArray();
            Assert.AreEqual(3, below.Length);
            Assert.IsTrue(below.All(s => Count(s) == 2 && s.Zone == OldTownZone.Tunnel));
        }

        // A quest wants four elites in one raid: likely with the smallest crowd (18 with the boss), whoever is missing.
        [Test]
        public void FourElites_AreThereInNearlyEveryRaid()
        {
            float[] all = Layout.Squads.Where(s => !s.Boss).SelectMany(s => Enumerable.Repeat(Layout.Difficulty(s.Zone), Count(s))).ToArray();
            const int Raids = 4000;
            int enough = 0;
            for (int seed = 0; seed < Raids; seed++)
            {
                var random = new System.Random(seed);
                int elites = all.OrderBy(_ => random.NextDouble()).Take(17).ToArray().Count(d => EnemyTiers.Roll(d, random) != EnemyTier.Standard);
                enough += elites >= 4 ? 1 : 0;
            }
            Assert.Greater(enough / (float)Raids, 0.95f);
        }

        // ----- loot -----

        [Test]
        public void Loot_IsSpreadOverAllThreeTowns()
        {
            Assert.That(Layout.Containers.Length, Is.InRange(80, 110));
            foreach (OldTownZone zone in System.Enum.GetValues(typeof(OldTownZone)))
                Assert.GreaterOrEqual(Layout.Containers.Count(c => c.Zone == zone), 4, zone.ToString());
            Assert.GreaterOrEqual(Layout.Containers.Count(c => c.Level == 2), 8, "roofs");
            Assert.GreaterOrEqual(Layout.Containers.Count(c => OldTownPlan.InTunnel(c.Position)), 8, "tunnel");
            Assert.GreaterOrEqual(Layout.Containers.Count(c => c.Level == 0 && OldTownPlan.Theatre.Contains(new Vector2(c.X, c.Z))), 3, "theatre");
            foreach (House h in OldTownPlan.Houses)
                foreach (int level in new[] { 0, 1 })
                    Assert.IsTrue(Layout.Containers.Any(c => c.Level == level && In(h, c.Position)), $"nothing to find in {h.Id} on level {level}");
        }

        // what is really good is there, but one has to look for it
        [Test]
        public void TheBest_IsRare()
        {
            Assert.That(Layout.Containers.Count(c => c.Model == "WeaponCase"), Is.InRange(10, 18));
            Assert.That(Layout.Containers.Count(c => c.Model == "ArmoredCrate"), Is.InRange(4, 8));
        }

        [Test]
        public void EveryHourVault_HoldsSomethingGood()
        {
            foreach (Layout.Vault v in Layout.HourVaults)
            {
                Layout.ContainerSpot[] inside = Layout.Containers.Where(c => c.Level == 0 && v.Area.Contains(new Vector2(c.X, c.Z))).ToArray();
                Assert.IsTrue(inside.Any(c => c.Model == "ArmoredCrate" || c.Model == "WeaponCase"), v.Id);
                Rect room = Rect.MinMaxRect(v.Area.xMin + Layout.VaultWall, v.Area.yMin + 0.25f, v.Area.xMax - Layout.VaultWall, v.Area.yMax - Layout.VaultWall);
                foreach (Layout.ContainerSpot c in inside)
                {
                    Assert.AreEqual(Layout.ZoneAt(c.Position), c.Zone, v.Id);
                    foreach (Vector2 corner in Crate(c).Corners())
                        Assert.IsTrue(room.Contains(corner), $"{c.Model} stands in the wall or the door of {v.Id}");
                }
            }
        }

        // ----- rooms -----

        [Test]
        public void EveryHouse_TellsItsStory()
        {
            CollectionAssert.AreEquivalent(OldTownPlan.Houses.Select(h => h.Id), OldTownRooms.Homes.Select(h => h.House));
            Assert.AreEqual(OldTownPlan.Houses.Length, OldTownRooms.Homes.Select(h => h.Tale).Distinct().Count());
            foreach (OldTownRooms.Home home in OldTownRooms.Homes)
            {
                Assert.Greater(home.Tale.Length, 60, home.House);
                Assert.GreaterOrEqual(home.Items.Count(i => i.Level == 0), 3, home.House + " below");
                Assert.IsTrue(home.Items.Any(i => i.Level == 1 && i.Piece.StartsWith("Room_Flat_")), home.House + " flat");
                Assert.GreaterOrEqual(home.Items.Count(i => i.Level == 2), 3, home.House + " roof");
                // no two houses are the same
                foreach (OldTownRooms.Home other in OldTownRooms.Homes)
                    if (other != home)
                        CollectionAssert.AreNotEquivalent(home.Items.Select(i => (i.Piece, i.Level)), other.Items.Select(i => (i.Piece, i.Level)), home.House + " and " + other.House);
            }
        }

        [Test]
        public void EveryPiece_IsKnown()
        {
            foreach (string piece in Layout.Props.Select(p => p.Piece).Distinct())
                Assert.IsTrue(OldTownKit.Has(piece), piece);
        }

        // Below, the tall furniture has its back in the north east, away from the camera. Upstairs its lane has to face the door.
        [Test]
        public void Furniture_OpensToTheDoor()
        {
            foreach (Layout.Prop p in Layout.Props.Where(p => p.Piece.StartsWith("Room_")))
                Assert.IsTrue(p.Yaw == 0f || p.Level == 1 && (p.Yaw == 90f || p.Yaw == 180f), $"{p.Piece} on level {p.Level} is turned by {p.Yaw}");
        }

        [Test]
        public void Smoke_ComesOutOfChimneys()
        {
            foreach (Vector3 smoke in OldTownDressing.WarmChimneys)
                Assert.IsTrue(Layout.Props.Any(p => p.Level == 2 && p.Piece.StartsWith("Town_Chimney") && (new Vector2(p.X, p.Z) - Flat(smoke)).magnitude < 0.1f), smoke.ToString());
            Assert.LessOrEqual(OldTownAmbience.MostParticles, OldTownAmbience.MaxParticles);
        }

        // Below the zip lines, at the awnings and before the tunnel stairs.
        [Test]
        public void Landings_AreFree()
        {
            foreach (Vector3 at in OldTownDressing.Landings)
            {
                foreach (Layout.Prop p in Layout.Props.Where(p => p.Level == 0))
                    foreach (Box b in OldTownCheck.Of(p.Piece, p.X, p.Z, p.Yaw))
                        Assert.Greater(b.Distance(Flat(at)), at.y - 0.4f, $"{b.Name} at the landing {at.x}, {at.z}");
                foreach (Layout.ContainerSpot c in Layout.Containers.Where(c => c.Level == 0))
                    Assert.Greater(Crate(c).Distance(Flat(at)), at.y - 0.4f, $"{c.Model} at the landing {at.x}, {at.z}");
            }
        }

        static Box Crate(Layout.ContainerSpot c)
        {
            Vector2 size = ForestDressing.Crate(c.Model);
            return new Box($"{c.Model} at {c.X:0.#},{c.Z:0.#}", new Vector2(c.X, c.Z), size.x, size.y, c.Yaw, 0.8f);
        }

        // ----- walking through the houses -----

        // The inside of a house as tools/blender/oldtown/houses.py builds it, in local meters. OldTownMeasures has no stairs
        // (one walks on them), so this is written down here.
        sealed class Inside
        {
            public readonly House House;
            public readonly string Kind;
            // the hole of the stairs; up in its western lane, down again in the eastern one
            public readonly Rect Stair;
            public readonly float Half;
            bool NorthWest => Kind == "D";

            public Inside(House house)
            {
                House = house;
                Kind = Layout.LookOf(house.Id).Model.Substring("Town_House_".Length);
                Half = house.Area.width * 0.5f - 0.3f;
                Stair = new Rect(NorthWest ? -Half : Half - 3.4f, 1.5f, 3.4f, 5.2f);
            }

            public Vector2 Foot => new Vector2(Stair.xMin + 0.85f, 0.9f);
            public Vector2 Head => new Vector2(Stair.xMax - 0.85f, 0.9f);

            Box Wall(float x1, float z1, float x2, float z2) => new Box("wall", House.Area.center + new Vector2((x1 + x2) * 0.5f, (z1 + z2) * 0.5f), x2 - x1, z2 - z1, 0f, 4f);

            public IEnumerable<Box> Walls(int level)
            {
                float hw = House.Area.width * 0.5f;
                bool open = level == 0;
                yield return Wall(-hw, -7f, -Half, 7f);
                yield return Wall(Half, -7f, hw, 7f);
                foreach (float z in new[] { -7f, 6.7f })
                {
                    float door = !open ? 0f : z < 0f ? 0.95f : 0.8f;
                    yield return Wall(-hw, z, -door, z + 0.3f);
                    yield return Wall(door, z, hw, z + 0.3f);
                }
                if (level == 2 && !House.RoofStairs)
                    yield break;
                yield return Wall(Stair.xMin, Stair.yMin + 0.05f, Stair.xMax, Stair.yMax);
                if (level == 2)
                    yield break;

                float from = NorthWest ? Stair.xMax + 0.1f : -Half, to = NorthWest ? Half : Stair.xMin - 0.1f, part = level == 1 ? 1.2f : Kind == "C" ? -0.6f : 1.2f;
                float gap = level == 1 ? (NorthWest ? from + 1.4f : to - 1.4f) : Kind == "C" ? -3.4f : NorthWest ? 2.4f : -2.6f;
                if (level == 0 && Kind == "C")
                    to = 1.7f;
                yield return Wall(from, part - 0.08f, gap - 0.75f, part + 0.08f);
                yield return Wall(gap + 0.75f, part - 0.08f, to, part + 0.08f);
                if (level == 0)
                    yield break;
                float flat = Kind == "A" || Kind == "C" ? 0.9f : Kind == "B" ? -1.3f : Kind == "D" ? 1.2f : -1.2f;
                yield return Wall(flat - 0.08f, -6.7f, flat + 0.08f, -1.75f);
                yield return Wall(flat - 0.08f, -0.25f, flat + 0.08f, 1.1f);
            }
        }

        static IEnumerable<Box> Things(House h, int level)
        {
            foreach (Layout.Prop p in Layout.Props)
                if (p.Level == level && In(h, p.Position))
                    foreach (Box b in OldTownCheck.Of(p.Piece, p.X, p.Z, p.Yaw))
                        yield return b;
            foreach (Layout.ContainerSpot c in Layout.Containers)
                if (c.Level == level && In(h, c.Position))
                    yield return Crate(c);
        }

        [Test]
        public void Rooms_NothingStandsInAnythingElse()
        {
            var wrong = new List<string>();
            foreach (House h in OldTownPlan.Houses)
                for (int level = 0; level < 3; level++)
                {
                    List<Box> walls = new Inside(h).Walls(level).ToList(), things = Things(h, level).ToList();
                    for (int i = 0; i < things.Count; i++)
                    {
                        if (walls.Any(w => Box.Overlap(w, things[i]) > 0.05f))
                            wrong.Add($"{h.Id} level {level}: {things[i].Name} {Local(h, things[i].Center.x, things[i].Center.y)} stands in a wall or the stairs");
                        for (int k = i + 1; k < things.Count; k++)
                            if (things[i].Name != things[k].Name && Box.Overlap(things[i], things[k]) > 0.03f)
                                wrong.Add($"{h.Id} level {level}: {things[i].Name} stands in {things[k].Name}");
                    }
                }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        // A house on foot, finer than OldTownCheck.Grid and as wide as the player: 0.5 m to each side and a little air. What
        // 0.45 m get through can still be a dead end for him.
        sealed class Walk
        {
            const float Cell = 0.05f, Player = 0.53f;
            readonly Rect area;
            readonly int width, height;
            readonly bool[] blocked, reached;

            public Walk(Rect area, List<Box> solids, Vector2 from)
            {
                this.area = area;
                width = Mathf.RoundToInt(area.width / Cell);
                height = Mathf.RoundToInt(area.height / Cell);
                blocked = new bool[width * height];
                reached = new bool[width * height];
                foreach (Box b in solids)
                {
                    float far = b.Half.magnitude + Player;
                    for (int y = Row(b.Center.y - far); y <= Row(b.Center.y + far); y++)
                        for (int x = Column(b.Center.x - far); x <= Column(b.Center.x + far); x++)
                            if (!blocked[y * width + x] && b.Distance(At(x, y)) < Player)
                                blocked[y * width + x] = true;
                }
                var open = new Queue<int>();
                void Visit(int x, int y)
                {
                    int i = y * width + x;
                    if (x < 0 || y < 0 || x >= width || y >= height || blocked[i] || reached[i])
                        return;
                    reached[i] = true;
                    open.Enqueue(i);
                }

                Visit(Column(from.x), Row(from.y));
                while (open.Count > 0)
                {
                    int i = open.Dequeue(), x = i % width, y = i / width;
                    Visit(x + 1, y);
                    Visit(x - 1, y);
                    Visit(x, y + 1);
                    Visit(x, y - 1);
                }
            }

            Vector2 At(int x, int y) => new Vector2(area.xMin + (x + 0.5f) * Cell, area.yMin + (y + 0.5f) * Cell);
            int Column(float v) => Mathf.Clamp(Mathf.FloorToInt((v - area.xMin) / Cell), 0, width - 1);
            int Row(float v) => Mathf.Clamp(Mathf.FloorToInt((v - area.yMin) / Cell), 0, height - 1);

            public bool Near(Vector2 at, float within)
            {
                for (int y = Row(at.y - within); y <= Row(at.y + within); y++)
                    for (int x = Column(at.x - within); x <= Column(at.x + within); x++)
                        if (reached[y * width + x] && (At(x, y) - at).magnitude <= within)
                            return true;
                return false;
            }
        }

        // On foot: from the street through the shop to the back door and the stairs, from the stairs into every room, from the
        // hatch to every way over the roof, and to every crate, post, exit and quest place on the way.
        [Test]
        public void Rooms_CanBeWalked()
        {
            var wrong = new List<string>();
            foreach (House h in OldTownPlan.Houses)
            {
                var inside = new Inside(h);
                for (int level = 0; level < 3; level++)
                {
                    List<Box> solids = inside.Walls(level).Concat(Things(h, level)).ToList();
                    var needs = new List<(string what, Vector2 at, float within)>();
                    Vector2 middle = h.Area.center, from = middle + (level == 0 ? new Vector2(0f, -6f) : inside.Head);
                    if (level == 0)
                    {
                        needs.Add(("the back door", middle + new Vector2(0f, 6f), 0.4f));
                        needs.Add(("the stairs", middle + inside.Foot, 0.4f));
                    }
                    else if (level == 1 && h.RoofStairs)
                        needs.Add(("the stairs to the roof", middle + inside.Foot, 0.4f));
                    if (level == 2)
                    {
                        Vector2[] ends = OldTownPlan.Links.SelectMany(l => new[] { l.From, l.To }).Where(p => Layout.LevelOf(p) == 2 && In(h, p)).Select(Flat).ToArray();
                        from = h.RoofStairs ? from : ends[0];
                        foreach (Vector2 end in ends)
                            needs.Add(("the way over the roof", end, 0.5f));
                        foreach (ValeriaLayout.Exit e in Layout.Exits)
                            if (Layout.ExitLevel(e) == 2 && In(h, Layout.ExitPosition(e)))
                                needs.Add(("the exit", Flat(e.Position), 0.5f));
                    }
                    foreach (Layout.ContainerSpot c in Layout.Containers.Where(c => c.Level == level && In(h, c.Position)))
                        needs.Add((c.Model, new Vector2(c.X, c.Z), 1.2f));
                    foreach (Layout.Squad s in Layout.Squads.Where(s => s.Level == level && In(h, s.Position)))
                        needs.Add((s.Id, Flat(s.Position), 0.3f));
                    foreach (Layout.QuestSpot q in Layout.QuestPlaces.Where(q => q.Floor == level && In(h, q.Position)))
                        needs.Add((q.Id, q.Flat, q.Radius - 2f));
                    // the lane through the middle of every furniture group
                    foreach (Layout.Prop p in Layout.Props.Where(p => p.Level == level && p.Piece.StartsWith("Room_") && In(h, p.Position)))
                        needs.Add((p.Piece, new Vector2(p.X, p.Z) + Layout.Turn(new Vector2(-0.8f, -0.3f), p.Yaw), 0.3f));
                    var walk = new Walk(h.Area, solids, from);
                    foreach (var (what, at, within) in needs)
                        if (!walk.Near(at, within))
                            wrong.Add($"{h.Id} level {level}: {what} at {Local(h, at.x, at.y)} cannot be reached");
                }
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        // 1.4 m straight in from both doors, and at both ends of the stairs, without stepping around anything.
        [Test]
        public void DoorsAndStairs_AreFree()
        {
            var wrong = new List<string>();
            foreach (House h in OldTownPlan.Houses)
            {
                var inside = new Inside(h);
                var free = new List<(string, int, Vector2)>
                {
                    ("south door", 0, new Vector2(0f, -6.1f)), ("north door", 0, new Vector2(0f, 6.1f)), ("stairs", 0, inside.Foot), ("stairs", 1, inside.Head)
                };
                if (h.RoofStairs)
                {
                    free.Add(("stairs to the roof", 1, inside.Foot));
                    free.Add(("hatch", 2, inside.Head));
                }
                foreach (var (what, level, at) in free)
                    foreach (Box b in Things(h, level))
                        if (b.Distance(h.Area.center + at) < 0.7f)
                            wrong.Add($"{b.Name} {Local(h, b.Center.x, b.Center.y)} stands before the {what} of {h.Id}");
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [Test]
        public void TheSky_IsWarmAbove_AndDarkBelow()
        {
            var day = new SkyState { SunColor = Color.white, SunIntensity = 1f, AmbientSky = Color.white, AmbientEquator = Color.white, AmbientGround = Color.white };
            SkyState above = OldTownAmbience.Tint(day), below = OldTownAmbience.TintBelow(day);
            Assert.Greater(above.SunColor.r, above.SunColor.b);
            Assert.Less(below.SunIntensity, 0.2f);
            Assert.Greater(below.AmbientSky.g, below.AmbientSky.r);
            day.Darkness = 1f;
            Assert.AreEqual(1f, OldTownAmbience.Tint(day).SunIntensity, 0.001f, "night stays night");
        }
    }
}
