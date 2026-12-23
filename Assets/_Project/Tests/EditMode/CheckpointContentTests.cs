using System.Collections.Generic;
using System.Linq;
using Dustline.Enemies;
using Dustline.Raid;
using Dustline.World;
using NUnit.Framework;
using UnityEngine;
using Box = Dustline.Raid.DepotCheck.Box;
using Layout = Dustline.Raid.CheckpointLayout;
using Scene = Dustline.Raid.CheckpointDressing.Scene;

namespace Dustline.Tests
{
    // Who waits at Checkpoint Zero, what lies there and what stands there: as numbers, without a scene. That props, crates and
    // posts do not stand in each other is CheckpointCheck (CheckpointLayoutTests); here is what only the content knows.
    public class CheckpointContentTests
    {
        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        static int Size(Layout.Squad s) => s.Members.Sum(m => m.Count);

        static IEnumerable<Layout.Squad> Guards => Layout.Squads.Where(s => !s.Boss);

        static void None(IEnumerable<string> problems)
        {
            string[] all = problems.Distinct().ToArray();
            Assert.IsEmpty(all, string.Join("\n", all.Take(40)));
        }

        // ----- people -----

        [Test]
        public void TwentyEightWithTheBoss()
        {
            Assert.AreEqual(28, Layout.Squads.Sum(Size));
            Assert.AreEqual(Layout.Squads.Length, Layout.Squads.Select(s => s.Id).Distinct().Count());
            Layout.Squad boss = Layout.Squads.Single(s => s.Boss);
            Assert.AreEqual("paulingo", boss.Id);
            Assert.AreEqual(CheckpointPlan.BossHome, boss.Position);
            Assert.AreEqual(1, Size(boss), "his crew comes with the fight");
            None(Layout.Squads.Where(s => Layout.ZoneAt(s.Position) != s.Zone).Select(s => $"{s.Id} says {s.Zone}, stands in {Layout.ZoneAt(s.Position)}"));
        }

        [Test]
        public void TheWestIsQuiet()
        {
            foreach (Layout.Squad s in Guards)
                foreach (Vector3 p in s.Waypoints.Append(s.Position))
                {
                    Assert.Greater(p.x, Layout.QuietWest, s.Id);
                    foreach (Vector2 start in Layout.PlayerStarts)
                        Assert.GreaterOrEqual((Flat(p) - start).magnitude, Layout.StartClear, $"{s.Id} and the start {start}");
                }
        }

        [Test]
        public void TheWallIsNotCrowded()
        {
            int empty = 0;
            foreach (CheckpointPlan.Section section in CheckpointPlan.Sections)
            {
                var here = Layout.Squads.Where(s => CheckpointPlan.SectionAt(s.Position.x, s.Position.z)?.Id == section.Id).ToArray();
                Assert.LessOrEqual(here.Sum(Size), 3, section.Id);
                if (here.All(s => s.Level == 2))
                    empty++;
            }
            Assert.GreaterOrEqual(empty, 2, "sections with nobody in their rooms");
            Assert.AreEqual(Layout.Snipers.Length, Layout.Squads.Count(s => s.Level == 2 && s.Members.All(m => m.Prefab == EnemyRoster.Marksman)));
            Assert.AreEqual(2, Layout.Squads.Count(s => s.Id.StartsWith("gate_") && s.Members.Any(m => m.Prefab == EnemyRoster.Tank)), "armour on both sides of the gate");
        }

        // quests: Mind the Flowers, Cracks, Lost and Found, and those that ask for veterans
        [Test]
        public void EnoughForTheQuests()
        {
            Assert.GreaterOrEqual(Layout.Squads.Where(s => CheckpointPlan.Strip.Contains(Flat(s.Position))).Sum(Size), 6, "in the strip");
            Assert.GreaterOrEqual(Layout.Squads.Where(s => CheckpointPlan.Wall.Contains(Flat(s.Position))).Sum(Size), 8, "in and on the wall");
            Assert.GreaterOrEqual(Layout.Containers.Count(c => CheckpointPlan.ImpoundYard.Contains(new Vector2(c.X, c.Z))), 8, "crates in the yard");
            RaidMap map = RaidMaps.Get(CheckpointPlan.MapId);
            Assert.GreaterOrEqual(SquadTiers.CheckpointElites - (Layout.Squads.Sum(Size) - map.EnemiesMin), 4, "veterans that stay in every raid");
        }

        [Test]
        public void PatrolsKeepOutOfTheMines()
        {
            foreach (Layout.Squad s in Layout.Squads.Where(s => s.Waypoints.Length > 0 && s.Level == 0))
                for (int i = 0; i < s.Waypoints.Length; i++)
                {
                    Vector2 a = Flat(s.Waypoints[i]), b = Flat(s.Waypoints[(i + 1) % s.Waypoints.Length]);
                    for (float t = 0f; t <= 1f; t += 0.05f)
                    {
                        Vector2 at = Vector2.Lerp(a, b, t);
                        if (CheckpointPlan.MineFields.Any(f => f.Contains(at)))
                            Assert.IsTrue(Layout.OnSafePath(at), $"{s.Id} walks into the mines at {at}");
                    }
                }
        }

        // ----- the plaza and the lane of the getaway car -----

        [Test]
        public void ThePlazaAndTheGetawayLaneAreEmpty()
        {
            Rect lane = CheckpointPlan.GetawayLane;
            Vector2 home = Flat(CheckpointPlan.BossHome);
            var laneBox = new Box("lane", lane.center, lane.width, lane.height, 0f, 4f);
            var problems = new List<string>();
            void Clear(string what, Box b)
            {
                if (b.Distance(home) < CheckpointPlan.ArenaRadius)
                    problems.Add(what + " stands in the arena");
                if (Box.Overlap(b, laneBox) > 0f)
                    problems.Add(what + " stands in the getaway lane");
            }
            // the whole piece, crowns of trees as well
            foreach (Layout.Prop p in Layout.Props.Where(p => p.Level == 0))
            {
                Vector3 size = CheckpointKit.Info(p.Piece).Size;
                Clear($"{p.Piece} at {p.X},{p.Z}", new Box("prop", new Vector2(p.X, p.Z), size.x, size.z, p.Yaw, size.y));
            }
            foreach (Layout.ContainerSpot c in Layout.Containers)
                Clear($"{c.Model} at {c.X},{c.Z}", Crate(c));
            foreach (Scene s in CheckpointDressing.Scenes)
            {
                foreach (CheckpointDressing.Small small in s.Smalls)
                    Clear($"{s.Id}: a {small.Color} thing at {small.Center}", Of(small));
                foreach (Box b in Blocks(s))
                    Clear($"{s.Id}: a block at {b.Center}", b);
            }
            foreach (Layout.Squad s in Guards)
                foreach (Vector3 p in s.Waypoints.Append(s.Position))
                    if (CheckpointPlan.InArena(p) || lane.Contains(Flat(p)))
                        problems.Add($"{s.Id} stands on the plaza or in the lane");
            None(problems);
            // the reward for whoever came this far lies around it
            Assert.GreaterOrEqual(Layout.Containers.Count(c => c.Zone == CheckpointZone.ZeroPlaza), 4);
        }

        // ----- loot -----

        [Test]
        public void LootForAHardMap()
        {
            Layout.ContainerSpot[] all = Layout.Containers;
            Assert.That(all.Length, Is.InRange(150, 190));
            Assert.That(all.Count(c => c.Model == "WeaponCase"), Is.InRange(12, 26));
            Assert.That(all.Count(c => c.Model == "ArmoredCrate"), Is.InRange(6, 16));
            // plenty in the quiet west, and hardly any of the good ones there
            Layout.ContainerSpot[] west = all.Where(c => c.X < Layout.QuietWest).ToArray();
            Assert.GreaterOrEqual(west.Length, 35);
            Assert.AreEqual(0, west.Count(c => c.Model == "ArmoredCrate"));
            Assert.LessOrEqual(west.Count(c => c.Model == "WeaponCase"), 3);
            foreach (CheckpointZone zone in System.Enum.GetValues(typeof(CheckpointZone)))
                Assert.GreaterOrEqual(all.Count(c => c.Zone == zone), 2, zone.ToString());
            None(all.Where(c => c.Level == 0 && CheckpointPlan.MineFields.Any(f => f.Contains(new Vector2(c.X, c.Z))) && !Layout.OnSafePath(new Vector2(c.X, c.Z), 1.2f)).Select(c => $"{c.Model} at {c.X},{c.Z} lies in the mines"));
        }

        // ----- cars -----

        [Test]
        public void ManyCarsAndNoTwinsSideBySide()
        {
            CheckpointDressing.Car[] cars = CheckpointDressing.AllCars().ToArray();
            Assert.That(cars.Length, Is.InRange(48, 70));
            Assert.GreaterOrEqual(cars.Select(c => c.Model).Distinct().Count(), 18, "kinds of cars");
            static Vector2 P(CheckpointDressing.Car c) => new Vector2(c.X, c.Z);
            None(from a in cars from b in cars
                 where P(a) != P(b) && a.Model == b.Model && a.Paint == b.Paint && (P(a) - P(b)).magnitude < 24f
                 select $"{a.Model} {a.Paint} at {a.X},{a.Z} and {b.X},{b.Z}");
            // the next car is never the same model
            None(from a in cars
                 let next = cars.Where(b => P(b) != P(a)).OrderBy(b => (P(a) - P(b)).sqrMagnitude).First()
                 where next.Model == a.Model
                 select $"{a.Model} at {a.X},{a.Z} stands next to another one");
            foreach (CheckpointDressing.Car c in cars)
                Assert.IsTrue(c.Paint == null || CheckpointDressing.Palette.ContainsKey(c.Paint), c.Paint);
            Assert.AreEqual(cars[0].Paint, CheckpointDressing.PaintOf(cars[0].Model, cars[0].X, cars[0].Z));
        }

        // Doors, awnings and loads are colliders of their own: no car may cut into another one, those of the tank included.
        [Test]
        public void NoCarCutsIntoAnother()
        {
            var cars = CheckpointDressing.AllCars().Select(c => (name: $"{c.Model} at {c.X},{c.Z}", boxes: CheckpointCheck.Of(c.Model, c.Model, c.X, c.Z, c.Yaw).ToArray())).ToArray();
            var problems = new List<string>();
            for (int i = 0; i < cars.Length; i++)
                for (int k = i + 1; k < cars.Length; k++)
                    if (cars[i].boxes.Any(a => cars[k].boxes.Any(b => Box.Overlap(a, b) > 0.01f)))
                        problems.Add($"{cars[i].name} cuts into {cars[k].name}");
            None(problems);
        }

        // ----- scenes -----

        [Test]
        public void EverySceneTellsSomethingElse()
        {
            Scene[] all = CheckpointDressing.Scenes;
            Assert.GreaterOrEqual(all.Length, 50);
            Assert.AreEqual(all.Length, all.Select(s => s.Id).Distinct().Count());
            Assert.AreEqual(all.Length, all.Select(s => s.Tale).Distinct().Count());
            foreach (Scene s in all)
            {
                Assert.Greater(s.Tale.Length, 20, s.Id);
                Assert.Greater(s.Props.Count + s.Smalls.Count, 0, s.Id);
                foreach (CheckpointDressing.Small small in s.Smalls)
                {
                    Assert.IsTrue(CheckpointDressing.Palette.ContainsKey(small.Color), $"{s.Id}: {small.Color}");
                    Assert.IsTrue(CheckpointPlan.InMap(small.Center.x, small.Center.z), s.Id);
                }
            }
        }

        // On the road and on both sides of it, from the end of the queue to the Border House: every 25 m something else.
        [Test]
        public void SomethingNewEveryTwentyFiveMeters()
        {
            Vector2[] places = CheckpointDressing.Scenes.Select(s => s.At).Concat(Layout.Landmarks.Select(l => Flat(l.Center))).Concat(CheckpointDressing.Scenes.SelectMany(s => s.Props).Select(p => new Vector2(p.X, p.Z)))
                .Concat(CheckpointPlan.Sections.Select(s => s.Area.center)).Concat(CheckpointRooms.All.Select(r => new Vector2(r.Prop.X, r.Prop.Z))).ToArray();
            var problems = new List<string>();
            for (float x = -124f; x <= 122f; x += 4f)
                foreach (float z in new[] { 0f, -45f, 44f })
                {
                    var at = new Vector2(x, z);
                    bool water = x > CheckpointPlan.RiverWest && x < CheckpointPlan.RiverEast;
                    if (!water && !CheckpointPlan.InArena(Layout.At(x, z)) && !places.Any(p => (p - at).magnitude < 13f))
                        problems.Add($"nothing around {at}");
                }
            None(problems);
        }

        static Box Of(CheckpointDressing.Small s) => new Box("small", Flat(s.Center), s.Size.x, s.Size.z, s.Yaw, s.Center.y + s.Size.y * 0.5f);

        static IEnumerable<Box> Blocks(Scene s) => s.Blocks.Select(b => new Box(s.Id, b.area.center, b.area.width, b.area.height, b.yaw, b.height));

        static Box Crate(Layout.ContainerSpot c)
        {
            Vector2 size = ForestDressing.Crate(c.Model);
            return new Box(c.Model, new Vector2(c.X, c.Z), size.x, size.y, c.Yaw, 0.8f);
        }

        [Test]
        public void SmallThingsStandInNothing()
        {
            List<Box> solids = CheckpointCheck.Solids(0);
            solids.AddRange(Layout.Containers.Where(c => c.Level == 0).Select(Crate));
            var problems = new List<string>();
            foreach (Scene s in CheckpointDressing.Scenes)
            {
                foreach (Box block in Blocks(s))
                    foreach (Box b in solids)
                        if (Box.Overlap(block, b) > 0.05f)
                            problems.Add($"{s.Id}: its block at {block.Center} stands in {b.Name}");
                // what stands on the ground; what is higher may lie on a bonnet or hang from a roof
                foreach (CheckpointDressing.Small small in s.Smalls)
                    if (small.Center.y - small.Size.y * 0.5f < 0.3f && small.Size.y >= 0.05f && small.Pitch == 0f)
                        foreach (Box b in solids)
                            if (Box.Overlap(Of(small), b) > 0.06f)
                                problems.Add($"{s.Id}: a {small.Color} thing at {small.Center} stands in {b.Name}");
            }
            None(problems);
        }

        [Test]
        public void WaysStayFree()
        {
            Box[] blocks = CheckpointDressing.Scenes.SelectMany(Blocks).ToArray();
            var problems = new List<string>();
            void Free(string what, Vector2 at, float radius) => problems.AddRange(blocks.Where(b => b.Distance(at) < radius).Select(b => $"{b.Name} is in the way of {what} at {at}"));
            foreach (Vector2 start in Layout.PlayerStarts)
                Free("a start", start, 1.6f);
            foreach (var exit in Layout.Exits)
                Free("an exit", Flat(exit.Position), 2f);
            foreach (Layout.Squad s in Layout.Squads.Where(s => s.Level == 0))
                foreach (Vector3 p in s.Waypoints.Append(s.Position))
                    Free(s.Id, Flat(p), 0.6f);
            for (int i = 1; i < Layout.TankCourse.Length; i++)
                for (float t = 0f; t <= 1f; t += 0.02f)
                    Free("the tank", Vector2.Lerp(Flat(Layout.TankCourse[i - 1]), Flat(Layout.TankCourse[i]), t), Layout.TankLane * 0.5f);
            foreach (Layout.SafePath path in Layout.SafePaths)
                for (int i = 1; i < path.Points.Length; i++)
                    for (float t = 0f; t <= 1f; t += 0.02f)
                        Free(path.Id, Vector2.Lerp(path.Points[i - 1], path.Points[i], t), path.Width * 0.5f - 0.4f);
            foreach (CheckpointPlan.Passage p in CheckpointPlan.Passages)
            {
                Free(p.Id, new Vector2(CheckpointPlan.WallWest - 1.5f, p.Z), 1.2f);
                Free(p.Id, new Vector2(CheckpointPlan.ApronEast + 1.5f, p.Z), 1.2f);
            }
            None(problems);
        }

        // The school bus is walked through: its door on the side (local -x, z -3..-1.7), the one at the tail (+z), the aisle.
        [Test]
        public void TheSchoolBusIsOpen()
        {
            Layout.Landmark bus = Layout.FindLandmark("school_bus");
            Box Part(float x, float z, float w, float d) => new Box("bus", Flat(bus.Center) + Layout.Turn(new Vector2(x, z), bus.Yaw), w, d, bus.Yaw, 2f);
            Box[] open = { Part(-2.2f, -2.35f, 1.4f, 1.3f), Part(0f, 6.3f, 1.2f, 1.4f), Part(0f, 0f, 1.2f, 10f) };
            var problems = new List<string>();
            void Look(string what, Box b)
            {
                if (open.Any(o => Box.Overlap(o, b) > 0.03f))
                    problems.Add(what + " blocks the school bus");
            }
            foreach (Layout.ContainerSpot c in Layout.Containers)
                Look($"{c.Model} at {c.X},{c.Z}", Crate(c));
            foreach (Layout.Prop p in Layout.Props.Where(p => p.Level == 0))
                foreach (Box b in CheckpointCheck.Of(p.Piece, p.Piece, p.X, p.Z, p.Yaw))
                    Look($"{p.Piece} at {p.X},{p.Z}", b);
            foreach (Scene s in CheckpointDressing.Scenes)
                foreach (Box b in Blocks(s).Concat(s.Smalls.Where(a => a.Size.y > 0.2f).Select(Of)))
                    Look($"{s.Id} at {b.Center}", b);
            None(problems);
        }

        // ----- rooms -----

        [Test]
        public void EveryRoomIsFurnished()
        {
            CheckpointRooms.Room[] rooms = CheckpointRooms.All;
            Assert.AreEqual(rooms.Length, rooms.Select(r => r.Tale).Distinct().Count());
            foreach (CheckpointPlan.Section s in CheckpointPlan.Sections)
                for (int level = 0; level < 2; level++)
                    if (s.Kind != CheckpointPlan.SectionKind.Breach)
                        Assert.IsTrue(rooms.Any(r => r.Prop.Level == level && s.Area.Contains(new Vector2(r.Prop.X, r.Prop.Z))), $"{s.Id} level {level} is empty");
            foreach (string id in new[] { "hall", "guest_house", "cafe", "duty_free" })
                Assert.IsTrue(rooms.Any(r => Layout.FindLandmark(id).Area.Contains(new Vector2(r.Prop.X, r.Prop.Z))), id);
            // tall backs to the north and east or to the west and north, never to the south, where the camera is
            foreach (CheckpointRooms.Room r in rooms)
                Assert.IsTrue(r.Prop.Yaw == 0f || r.Prop.Yaw == 270f, r.Prop.Piece);
            Assert.AreEqual(1, rooms.Count(r => r.Prop.Piece == "Room_EyeControl" && r.Prop.Level == 1), "BorderPaths looks for it");
        }

        // What has to stay free in the wall, from the middle of a section: the flights with the storey they start on, a meter
        // before and behind them, and the ways through (P1, docs/devlog/checkpoint/kit_wall.json).
        static readonly (string section, int level, Rect area, bool flight, bool north)[] free =
        {
            ("barracks", 0, Rect.MinMaxRect(-1.5f, -9f, 4.9f, -7f), true, false), ("barracks", 1, Rect.MinMaxRect(4.4f, -5.5f, 6.4f, 0.9f), true, true),
            ("armoury", 0, Rect.MinMaxRect(4.4f, -13.5f, 6.4f, -7.1f), true, true), ("armoury", 1, Rect.MinMaxRect(4.4f, -5.7f, 6.4f, 0.7f), true, true),
            ("cells", 0, Rect.MinMaxRect(4.4f, 3.2f, 6.4f, 9.6f), true, true), ("cells", 1, Rect.MinMaxRect(4.4f, -9.5f, 6.4f, -3.1f), true, true),
            ("armoury", 0, Rect.MinMaxRect(-6.5f, -1.6f, 6.5f, 1.6f), false, false), ("cells", 0, Rect.MinMaxRect(-6.5f, -1.5f, 6.5f, 1.5f), false, false), ("cells", 0, Rect.MinMaxRect(-1.5f, -12f, 1.5f, 12f), false, false),
            ("scanner", 0, Rect.MinMaxRect(-6.5f, -1.7f, 6.5f, 1.7f), false, false), ("signals", 2, Rect.MinMaxRect(4f, -7.3f, 7f, -4.7f), false, false),
        };

        [Test]
        public void StairsAndPassagesStayFree()
        {
            var problems = new List<string>();
            void Look(string what, int level, Rect area)
            {
                var room = new Box(what, area.center, area.width, area.height, 0f, 4f);
                foreach (Layout.Prop p in Layout.Props.Where(p => p.Level == level && (CheckpointPlan.Wall.Contains(new Vector2(p.X, p.Z)) || Layout.InTower(p.X, p.Z))))
                    foreach (Box b in CheckpointCheck.Of(p.Piece, p.Piece, p.X, p.Z, p.Yaw))
                        if (Box.Overlap(b, room) > 0.03f)
                            problems.Add($"{p.Piece} on level {level} is in the way of {what}");
                foreach (Layout.ContainerSpot c in Layout.Containers.Where(c => c.Level == level))
                    if (Box.Overlap(Crate(c), room) > 0.03f)
                        problems.Add($"{c.Model} on level {level} is in the way of {what}");
            }
            void Flight(string what, int level, Rect r, bool north)
            {
                Look(what, level, north ? Rect.MinMaxRect(r.xMin, r.yMin - 1f, r.xMax, r.yMax) : Rect.MinMaxRect(r.xMin - 1f, r.yMin, r.xMax, r.yMax));
                Look(what, level + 1, north ? Rect.MinMaxRect(r.xMin, r.yMin, r.xMax, r.yMax + 1f) : Rect.MinMaxRect(r.xMin, r.yMin, r.xMax + 1f, r.yMax));
            }
            foreach (var (section, level, area, flight, north) in free)
            {
                Vector2 c = CheckpointPlan.Sections.First(s => s.Id == section).Area.center;
                var here = new Rect(area.position + c, area.size);
                if (flight)
                    Flight("the stairs of " + section, level, here, north);
                else
                    Look("the way through " + section, level, here);
            }
            Vector2 eye = Flat(CheckpointPlan.Eye);
            Flight("the stairs of The Eye", 0, Rect.MinMaxRect(eye.x + 3.4f, eye.y - 3.6f, eye.x + 5.4f, eye.y + 2.8f), true);
            // the doors from section to section; the breach has no upper floor and its neighbours no door to it
            foreach (CheckpointPlan.Section s in CheckpointPlan.Sections)
                for (int level = 0; level < 2; level++)
                    if (s.South > -CheckpointPlan.HalfZ && (level == 0 || s.Id != "breach" && s.Id != "armoury"))
                        Look("the door south of " + s.Id, level, Rect.MinMaxRect(s.Area.center.x - 1f, s.South - 1f, s.Area.center.x + 1f, s.South + 1f));
            None(problems);
        }

        // Whoever comes up or down gets off the stairs: nothing within 1.8 m of the top and the foot of a flight.
        [Test]
        public void NothingStandsAtTheEndOfAStair()
        {
            var problems = new List<string>();
            void End(string what, int level, Vector2 at)
            {
                foreach (Layout.Prop p in Layout.Props.Where(p => p.Level == level && (new Vector2(p.X, p.Z) - at).magnitude < 8f))
                    foreach (Box b in CheckpointCheck.Of(p.Piece, p.Piece, p.X, p.Z, p.Yaw))
                        if (b.Distance(at) < 1.8f)
                            problems.Add($"{p.Piece} at {p.X},{p.Z} stands {b.Distance(at):0.00} m from {what} on level {level}");
                foreach (Layout.ContainerSpot c in Layout.Containers.Where(c => c.Level == level))
                    if (Crate(c).Distance(at) < 1.8f)
                        problems.Add($"{c.Model} at {c.X},{c.Z} stands {Crate(c).Distance(at):0.00} m from {what} on level {level}");
            }
            void Ends(string what, int level, Rect r, bool north)
            {
                End("the foot of " + what, level, north ? new Vector2(r.center.x, r.yMin) : new Vector2(r.xMin, r.center.y));
                End("the top of " + what, level + 1, north ? new Vector2(r.center.x, r.yMax) : new Vector2(r.xMax, r.center.y));
            }
            foreach (var (section, level, area, flight, north) in free.Where(f => f.flight))
                Ends("the stairs of " + section, level, new Rect(area.position + CheckpointPlan.Sections.First(s => s.Id == section).Area.center, area.size), north);
            Vector2 eye = Flat(CheckpointPlan.Eye);
            Ends("the stairs of The Eye", 0, Rect.MinMaxRect(eye.x + 3.4f, eye.y - 3.6f, eye.x + 5.4f, eye.y + 2.8f), true);
            // the way from the stairs to the visa desk
            foreach (Vector2 at in new[] { new Vector2(21f, 49.8f), new Vector2(20f, 47.8f) })
                foreach (Layout.Prop p in Layout.Props.Where(p => p.Level == 1 && Layout.InTower(p.X, p.Z)))
                    foreach (Box b in CheckpointCheck.Of(p.Piece, p.Piece, p.X, p.Z, p.Yaw))
                        if (b.Distance(at) < 0.8f)
                            problems.Add($"{p.Piece} stands in the way to the desk at {at}");
            None(problems);
        }

        // quest Fresh Sheets: nine beds, she counted them
        [Test]
        public void NineBedsAndCleanCups()
        {
            Scene beds = CheckpointDressing.Scenes.First(s => s.Id == "nine_beds");
            Assert.AreEqual(CheckpointRooms.Beds, beds.Blocks.Count(b => b.height == 0.6f));
            Assert.AreEqual(1, Layout.Props.Count(p => p.Piece == "Room_GuestBeds"), "two beds");
            Assert.AreEqual(9, CheckpointRooms.Beds + 2);
            Assert.GreaterOrEqual(CheckpointDressing.Scenes.First(s => s.Id == "clean_cups").Smalls.Count(s => s.Sides == 6 && s.Size.y < 0.1f), 12);
        }

        // ----- flowers -----

        [Test]
        public void ThePoppiesAreDenseAndThePathsOpen()
        {
            Layout.Prop[] meadow = CheckpointDressing.Meadow;
            // since the houses of the strip stand in it
            Assert.GreaterOrEqual(meadow.Length, 85);
            Assert.GreaterOrEqual(meadow.Count(p => p.Piece.StartsWith("Strip_Poppies")), meadow.Length * 0.6f);
            foreach (Layout.Prop p in meadow)
            {
                Assert.IsTrue(CheckpointPlan.Strip.Contains(new Vector2(p.X, p.Z)));
                Assert.IsFalse(Layout.SafePaths.Any(path => path.Distance(new Vector2(p.X, p.Z)) < 2.8f - 0.1f), $"flowers on a path at {p.X},{p.Z}");
            }
            for (int i = 0; i < meadow.Length; i++)
                for (int k = i + 1; k < meadow.Length; k++)
                    Assert.GreaterOrEqual(new Vector2(meadow[i].X - meadow[k].X, meadow[i].Z - meadow[k].Z).magnitude, 2.95f, "two patches on one place");
        }

        // Nobody sees a square from above: patches are turned freely, and most of the outline is single flowers.
        [Test]
        public void TheFieldsHaveNoStraightEdges()
        {
            Assert.GreaterOrEqual(CheckpointDressing.Meadow.Select(p => Mathf.Round(p.Yaw % 90f / 5f)).Distinct().Count(), 14);
            CheckpointDressing.Small[] strip = CheckpointDressing.Strays.Where(s => CheckpointPlan.Strip.Contains(Flat(s.Center))).ToArray();
            Assert.GreaterOrEqual(strip.Count(s => s.Color == "poppy"), 1200);
            foreach (CheckpointDressing.Small s in CheckpointDressing.Strays)
            {
                Assert.IsTrue(CheckpointPlan.InMap(s.Center.x, s.Center.z));
                Assert.IsFalse(Layout.SafePaths.Any(path => path.Distance(Flat(s.Center)) < 1.1f), $"a flower on a path at {s.Center}");
                Assert.IsFalse(CheckpointPlan.InArena(new Vector3(s.Center.x, 0f, s.Center.z)) || CheckpointPlan.GetawayLane.Contains(Flat(s.Center)), $"a flower on the plaza at {s.Center}");
            }
        }

        // ----- the air -----

        [Test]
        public void TheLightWalksEast()
        {
            var noon = new SkyState { SunColor = Color.white, SunIntensity = 1f, AmbientSky = Color.gray, AmbientEquator = Color.gray, AmbientGround = Color.gray };
            float Warm(float x)
            {
                SkyState s = CheckpointAmbience.Tint(noon, x);
                return s.SunColor.r - s.SunColor.b;
            }
            Assert.Less(Warm(-120f), 0f);
            Assert.Greater(Warm(100f), 0.1f);
            for (float x = -130f; x < 130f; x += 2f)
            {
                Assert.GreaterOrEqual(Warm(x + 2f), Warm(x) - 0.0001f);
                Assert.Less(Mathf.Abs(Warm(x + 2f) - Warm(x)), 0.02f, "a jump in the light at " + x);
            }
            SkyState night = noon;
            night.Darkness = 1f;
            SkyState dark = CheckpointAmbience.Tint(night, -120f);
            Assert.AreEqual(night.SunIntensity, dark.SunIntensity, 0.0001f);
            Assert.AreEqual(night.AmbientSky.b, dark.AmbientSky.b, 0.0001f);
        }

        [Test]
        public void AirWithinTheLimits()
        {
            Assert.LessOrEqual(CheckpointAmbience.MostParticles, CheckpointAmbience.MaxParticles);
            Assert.LessOrEqual(CheckpointAmbience.Lights, 4);
            Assert.IsTrue(CheckpointAmbience.Has(CheckpointAmbience.Air.Mist, CheckpointPlan.ZeroLineX));
            Assert.IsTrue(CheckpointAmbience.Has(CheckpointAmbience.Air.Blossom, 100f));
            Assert.IsFalse(CheckpointAmbience.Has(CheckpointAmbience.Air.Blossom, 0f));
            Assert.IsTrue(CheckpointAmbience.IsLamp("Light_Lamp"));
            Assert.IsFalse(CheckpointAmbience.IsLamp("Light_Blink"));
        }

        // a voice at a place, never a noise that covers steps, and only sounds that exist
        [Test]
        public void VoicesAreQuietAndExist()
        {
            foreach (CheckpointAmbience.Voice v in CheckpointAmbience.Voices)
            {
                Assert.IsNotEmpty(System.IO.Directory.GetFiles("Assets/_Project/Audio/Sfx", v.Sound + "_*.wav", System.IO.SearchOption.AllDirectories), v.Sound);
                Assert.LessOrEqual(v.Volume, 0.4f, v.Sound);
                Assert.GreaterOrEqual(v.From, 3f, v.Sound);
                Assert.Greater(v.To, v.From, v.Sound);
                Assert.IsFalse(CheckpointPlan.InArena(v.At), v.Sound);
            }
        }

        // smoke, washing and pigeons: where one sees them, and none on the plaza
        [Test]
        public void LifeHasItsPlaces()
        {
            Assert.GreaterOrEqual(CheckpointLife.Smokes.Length, 6);
            Assert.GreaterOrEqual(CheckpointDressing.Scenes.Count(s => s.Cloths.Count > 0), 3);
            var solids = CheckpointCheck.Solids(0).Concat(CheckpointCheck.Blocks()).Concat(CheckpointCheck.CratesOn(0)).ToArray();
            None(CheckpointLife.Flocks.Where(f => solids.Any(b => b.Distance(f) < 1.3f)).Select(f => $"pigeons sit in something at {f}"));
            foreach (Vector2 f in CheckpointLife.Flocks)
                Assert.IsFalse(CheckpointPlan.InArena(Layout.At(f.x, f.y)) || CheckpointPlan.GetawayLane.Contains(f), $"{f}");
            Assert.AreEqual(-1, CheckpointLife.Nearest(new[] { Vector3.zero }, new Vector3(CheckpointLife.Within + 1f, 0f, 0f)));
            Assert.AreEqual(1, CheckpointLife.Nearest(new[] { Vector3.zero, new Vector3(20f, 0f, 0f) }, new Vector3(14f, 0f, 0f)));
        }

        // ----- small things as meshes -----

        [Test]
        public void SmallThingsAreCheap()
        {
            int triangles = 0;
            var perChunk = new Dictionary<(int, int), int>();
            foreach (CheckpointDressing.Small s in CheckpointDressing.Scenes.SelectMany(s => s.Smalls).Concat(CheckpointDressing.Strays))
            {
                var corners = new List<Vector3>();
                var list = new List<int>();
                CheckpointDressing.Shape(s, corners, list);
                Assert.IsTrue(list.All(i => i >= 0 && i < corners.Count));
                var chunk = (Mathf.FloorToInt(s.Center.x / 32f), Mathf.FloorToInt(s.Center.z / 32f));
                perChunk.TryGetValue(chunk, out int before);
                perChunk[chunk] = before + list.Count / 3;
                triangles += list.Count / 3;
            }
            Assert.Less(triangles, 150000);
            Assert.Less(perChunk.Values.Max(), 14000);
        }
    }
}
