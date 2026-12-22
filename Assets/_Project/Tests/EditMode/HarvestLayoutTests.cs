using System.Collections.Generic;
using System.Linq;
using Dustline.Combat;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;
using Layout = Dustline.Raid.HarvestLayout;

namespace Dustline.Tests
{
    public class HarvestLayoutTests
    {
        const float Cell = 0.5f, Body = 0.4f, Speed = 4f;

        // something on the floor, turned
        readonly struct Box
        {
            public readonly string Name;
            public readonly Vector2 Middle, Half;
            public readonly float Yaw;

            public Box(string name, Vector2 middle, Vector2 size, float yaw)
            {
                Name = name;
                Middle = middle;
                Half = size * 0.5f;
                Yaw = yaw;
            }

            public override string ToString() => $"{Name} {Middle}";

            public float Distance(Vector2 p)
            {
                Vector2 local = Layout.Turn(p - Middle, -Yaw);
                return new Vector2(Mathf.Max(0f, Mathf.Abs(local.x) - Half.x), Mathf.Max(0f, Mathf.Abs(local.y) - Half.y)).magnitude;
            }

            // how deep the two stand in each other, negative when apart
            public float Overlap(Box other)
            {
                Vector2 x = Layout.Turn(Vector2.right, Yaw), y = Layout.Turn(Vector2.up, Yaw), u = Layout.Turn(Vector2.right, other.Yaw), v = Layout.Turn(Vector2.up, other.Yaw);
                float least = float.MaxValue;
                foreach (Vector2 axis in new[] { x, y, u, v })
                {
                    float mine = Half.x * Mathf.Abs(Vector2.Dot(x, axis)) + Half.y * Mathf.Abs(Vector2.Dot(y, axis));
                    float its = other.Half.x * Mathf.Abs(Vector2.Dot(u, axis)) + other.Half.y * Mathf.Abs(Vector2.Dot(v, axis));
                    least = Mathf.Min(least, mine + its - Mathf.Abs(Vector2.Dot(Middle - other.Middle, axis)));
                }
                return least;
            }
        }

        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        static Box Of(ValeriaLayout.Prop p)
        {
            Vector3 size = HarvestKit.Info(p.Piece).Size;
            return new Box(p.Piece, new Vector2(p.X, p.Z), new Vector2(size.x, size.z), p.Yaw);
        }

        static Box Of(Layout.ContainerSpot c) => new Box(c.Model, new Vector2(c.X, c.Z), new Vector2(0.9f, 0.7f), c.Yaw);
        static Box Of(Layout.Structure s) => new Box(s.Id, Flat(s.Center), s.Size, s.Yaw);
        static Box Of(Rect r, string name) => new Box(name, r.center, r.size, 0f);
        // a bridge high above and what stands on it blocks nobody
        static bool Overhead(string piece) => piece == "ConveyorBridge" || piece == "PivotArm";

        static IEnumerable<Vector2> Posts(bool always) => Layout.Squads.Where(s => !always || s.Variant == null).SelectMany(s => s.Waypoints.Append(s.Position)).Select(Flat);

        [Test]
        public void Counts_AreInTheRangeOfTheDesign()
        {
            Assert.That(Layout.Containers.Count(c => c.Variant == null), Is.InRange(70, 90));
            Assert.That(Layout.Squads.Length, Is.InRange(14, 18));
            Assert.That(Layout.Variants.Length, Is.InRange(8, 12));
            Assert.AreEqual(3, Layout.Exits.Length);
            Assert.AreEqual(11, Layout.QuestPlaces.Length);
            foreach (HarvestZone zone in System.Enum.GetValues(typeof(HarvestZone)))
            {
                Assert.GreaterOrEqual(Layout.Containers.Count(c => c.Zone == zone && c.Variant == null), 4, zone.ToString());
                Assert.IsTrue(Layout.Squads.Any(s => s.Zone == zone), zone.ToString());
            }
        }

        [Test]
        public void Ids_AreUnique_AndVariantsExist()
        {
            foreach (var ids in new[] { Layout.Structures.Select(s => s.Id), Layout.Squads.Select(s => s.Id), Layout.Exits.Select(e => e.Id), Layout.QuestPlaces.Select(p => p.Id), Layout.Variants.Select(v => v.Id) })
                Assert.AreEqual(ids.Count(), ids.Distinct().Count());
            string[] used = Layout.Containers.Select(c => c.Variant).Concat(Layout.Squads.Select(s => s.Variant)).Concat(Layout.Props.Select(p => p.Variant)).Where(v => v != null).Distinct().ToArray();
            CollectionAssert.AreEquivalent(Layout.Variants.Select(v => v.Id), used);
        }

        [Test]
        public void Everything_IsAKnownPiece_InsideTheMap()
        {
            foreach (string piece in Layout.Props.Select(p => p.Piece).Concat(HarvestDressing.Generate().Select(s => s.Piece)).Distinct())
                Assert.IsTrue(HarvestKit.Known(piece), piece);
            foreach (Vector2 p in Layout.Props.Select(p => new Vector2(p.X, p.Z)).Concat(Layout.Containers.Select(c => new Vector2(c.X, c.Z))).Concat(Posts(false))
                         .Concat(Layout.Exits.Select(e => Flat(e.Position))).Concat(Layout.PlayerStarts).Concat(Layout.ReinforcementSpots).Concat(HarvestDressing.Generate().Select(s => Flat(s.Position))))
                Assert.Less(Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)), Layout.Half, p.ToString());
        }

        // what the whole map is made of: buildings, props, containers, corn walls and the pond. Things of one variant only
        // meet what is always there.
        [Test]
        public void NothingStandsInSomethingElse()
        {
            var things = new List<(Box box, string variant, bool building)>();
            things.AddRange(Layout.Structures.Select(s => (Of(s), (string)null, s.Enterable)));
            things.AddRange(Layout.Props.Where(p => !Overhead(p.Piece)).Select(p => (Of(p), p.Variant, false)));
            things.AddRange(Layout.Containers.Select(c => (Of(c), c.Variant, false)));
            things.AddRange(Layout.MazeRuns.Select(r => (Of(r.Area, "maze"), (string)null, false)));
            things.AddRange(Layout.Blockers.Select(b => (Of(b.Area, b.Id), (string)null, false)));
            var bad = new List<string>();
            for (int i = 0; i < things.Count; i++)
                for (int j = i + 1; j < things.Count; j++)
                {
                    var (a, b) = (things[i], things[j]);
                    if (a.variant != null && b.variant != null && a.variant != b.variant)
                        continue;
                    // furniture belongs into a hall, but not into its wall
                    if (a.building && Layout.Structures[i].Inside(new Vector3(b.box.Middle.x, 0f, b.box.Middle.y), 0f))
                        continue;
                    if (a.box.Overlap(b.box) > 0.05f)
                        bad.Add($"{a.box} / {b.box}: {a.box.Overlap(b.box):F2}");
                }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void PostsExitsAndQuestPlaces_AreFree()
        {
            var solid = Solid(true);
            var points = Posts(false).Select(p => ("post", p, 0.5f)).Concat(Layout.Exits.Select(e => (e.Id, Flat(e.Position), 1.5f))).Concat(Layout.QuestPlaces.Select(p => (p.Id, p.At, 0.5f)));
            var bad = new List<string>();
            foreach (var (name, at, room) in points)
                foreach (Box box in solid)
                    if (box.Distance(at) < room)
                        bad.Add($"{name} {at} in {box}");
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void Dressing_IsTheSameEveryTime_AndKeepsOutOfTheWay()
        {
            List<PropSpot> spots = HarvestDressing.Generate();
            CollectionAssert.AreEqual(spots.Select(s => s.Position), HarvestDressing.Generate().Select(s => s.Position));
            foreach (PropSpot s in spots)
            {
                Assert.IsFalse(Layout.IsSolid(s.Position), $"{s.Piece} {s.Position}");
                foreach (Vector2 start in Layout.PlayerStarts)
                    Assert.Greater(Vector2.Distance(Flat(s.Position), start), 3f, $"{s.Piece} {s.Position} at a start");
                foreach (Layout.ContainerSpot c in Layout.Containers)
                    Assert.Greater(Vector2.Distance(Flat(s.Position), new Vector2(c.X, c.Z)), 0.6f, $"{s.Piece} {s.Position} on {c.Model}");
            }
        }

        // ----- the maze -----

        [Test]
        public void Maze_HasTwoWaysIn_DeadEnds_AndEveryCellIsReached()
        {
            const int n = Layout.MazeCells;
            var ways = new List<(int x, int y)>();
            for (int i = 0; i < n; i++)
            {
                if (!Layout.MazeWallSouth(i, 0)) ways.Add((i, 0));
                if (!Layout.MazeWallSouth(i, n)) ways.Add((i, n - 1));
                if (!Layout.MazeWallWest(0, i)) ways.Add((0, i));
                if (!Layout.MazeWallWest(n, i)) ways.Add((n - 1, i));
            }
            Assert.AreEqual(2, ways.Count, "ways in");

            foreach (var way in ways)
            {
                Dictionary<(int x, int y), int> steps = Walk(way);
                Assert.AreEqual(n * n, steps.Count, "cells reached");
                Assert.GreaterOrEqual(steps[(4, 4)], 12, "the heart is no walk in the park");
            }
            int deadEnds = Enumerable.Range(0, n * n).Count(i => Neighbours((i % n, i / n)).Count() == 1);
            Assert.GreaterOrEqual(deadEnds, 5);
        }

        static IEnumerable<(int x, int y)> Neighbours((int x, int y) c)
        {
            const int n = Layout.MazeCells;
            if (c.x > 0 && !Layout.MazeWallWest(c.x, c.y)) yield return (c.x - 1, c.y);
            if (c.x < n - 1 && !Layout.MazeWallWest(c.x + 1, c.y)) yield return (c.x + 1, c.y);
            if (c.y > 0 && !Layout.MazeWallSouth(c.x, c.y)) yield return (c.x, c.y - 1);
            if (c.y < n - 1 && !Layout.MazeWallSouth(c.x, c.y + 1)) yield return (c.x, c.y + 1);
        }

        static Dictionary<(int x, int y), int> Walk((int x, int y) from)
        {
            var steps = new Dictionary<(int x, int y), int> { [from] = 0 };
            var open = new Queue<(int x, int y)>(new[] { from });
            while (open.Count > 0)
            {
                var c = open.Dequeue();
                foreach (var next in Neighbours(c))
                    if (steps.TryAdd(next, steps[c] + 1))
                        open.Enqueue(next);
            }
            return steps;
        }

        // ----- ways -----

        static Box[] Solid(bool variants) => Layout.Structures.Where(s => !s.Enterable).Select(Of)
            .Concat(Layout.Props.Where(p => (variants || p.Variant == null) && HarvestKit.Info(p.Piece).Solid && !Overhead(p.Piece)).Select(Of))
            .Concat(Layout.MazeRuns.Select(r => Of(r.Area, "maze"))).Concat(Layout.Blockers.Select(b => Of(b.Area, b.Id))).ToArray();

        // Walking distances from a point on a grid, with every variant in place (as the NavMesh is baked). The walls of the
        // halls count, with gaps at their doors.
        static float[,] Distances(Vector2 from)
        {
            int n = Mathf.RoundToInt(Layout.Half * 2f / Cell);
            var shut = new bool[n, n];
            void Block(Box box, float body)
            {
                float reach = box.Half.magnitude + body;
                for (int i = Mathf.Max(0, Index(box.Middle.x - reach)); i <= Mathf.Min(n - 1, Index(box.Middle.x + reach)); i++)
                    for (int j = Mathf.Max(0, Index(box.Middle.y - reach)); j <= Mathf.Min(n - 1, Index(box.Middle.y + reach)); j++)
                        if (box.Distance(new Vector2(Middle(i), Middle(j))) < body)
                            shut[i, j] = true;
            }
            foreach (Box box in Solid(true))
                Block(box, Body);
            foreach (Layout.Structure s in Layout.Structures.Where(s => s.Enterable))
            {
                float x = s.Size.x * 0.5f, z = s.Size.y * 0.5f;
                foreach (float side in new[] { -1f, 1f })
                    Block(new Box(s.Id, Flat(s.Center) + Layout.Turn(new Vector2(side * x, 0f), s.Yaw), new Vector2(0.3f, s.Size.y), s.Yaw), Body);
                foreach (float side in new[] { -1f, 1f })
                {
                    float left = -x;
                    foreach (Vector2 door in s.LocalDoors.Where(d => d.y * side > 0f).OrderBy(d => d.x).Append(new Vector2(x + s.DoorWidth * 0.5f, 0f)))
                    {
                        float right = door.x - s.DoorWidth * 0.5f;
                        if (right > left)
                            Block(new Box(s.Id, Flat(s.Center) + Layout.Turn(new Vector2((left + right) * 0.5f, side * z), s.Yaw), new Vector2(right - left, 0.3f), s.Yaw), Body);
                        left = door.x + s.DoorWidth * 0.5f;
                    }
                }
            }

            var far = new float[n, n];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    far[i, j] = float.MaxValue;
            var open = new SortedSet<(float d, int i, int j)>();
            (int i, int j) start = (Index(from.x), Index(from.y));
            far[start.i, start.j] = 0f;
            open.Add((0f, start.i, start.j));
            while (open.Count > 0)
            {
                var (d, i, j) = open.Min;
                open.Remove(open.Min);
                for (int k = 0; k < 9; k++)
                {
                    int a = i + k % 3 - 1, b = j + k / 3 - 1;
                    if (a < 0 || b < 0 || a >= n || b >= n || shut[a, b] || shut[a, j] || shut[i, b])
                        continue;
                    float to = d + (a != i && b != j ? 1.414f : 1f) * Cell;
                    if (to >= far[a, b] - 0.001f)
                        continue;
                    open.Remove((far[a, b], a, b));
                    far[a, b] = to;
                    open.Add((to, a, b));
                }
            }
            return far;
        }

        static int Index(float x) => Mathf.FloorToInt((x + Layout.Half) / Cell);
        static float Middle(int i) => (i + 0.5f) * Cell - Layout.Half;

        // the way to the nearest open cell within reach of a point
        static float To(float[,] far, Vector2 p, float reach)
        {
            float best = float.MaxValue;
            for (int i = Index(p.x - reach); i <= Index(p.x + reach); i++)
                for (int j = Index(p.y - reach); j <= Index(p.y + reach); j++)
                    if (i >= 0 && j >= 0 && i < far.GetLength(0) && j < far.GetLength(1) && (new Vector2(Middle(i), Middle(j)) - p).magnitude <= reach)
                        best = Mathf.Min(best, far[i, j]);
            return best;
        }

        [Test]
        public void EverythingIsReached_FromTheStart_AndExitsAreFarEnough()
        {
            float[,] far = Distances(Layout.PlayerStarts[0]);
            var bad = new List<string>();
            void Reach(string what, Vector2 at, float reach)
            {
                if (To(far, at, reach) == float.MaxValue)
                    bad.Add($"{what} {at}");
            }
            foreach (Vector2 p in Layout.PlayerStarts) Reach("start", p, 0.8f);
            foreach (Vector2 p in Posts(false)) Reach("post", p, 0.8f);
            foreach (Layout.ContainerSpot c in Layout.Containers) Reach(c.Model, new Vector2(c.X, c.Z), 1.6f);
            foreach (Layout.Place p in Layout.QuestPlaces) Reach(p.Id, p.At, 1f);
            foreach (Vector2 p in Layout.ReinforcementSpots) Reach("reinforcements", p, 2f);
            Assert.IsEmpty(bad, string.Join("\n", bad));

            foreach (ValeriaLayout.Exit e in Layout.Exits)
                Assert.That(To(far, Flat(e.Position), 1f) / Speed, Is.InRange(30f, 90f), e.Id);
        }

        // ----- player starts (RaidSpawns) -----

        [Test]
        public void PlayerStarts_AreOpenQuietAndApart()
        {
            Vector2[] starts = Layout.PlayerStarts;
            Assert.AreEqual(6, starts.Length);
            Assert.AreEqual(Flat(Layout.PlayerStart), starts[0]);
            const float maze = Layout.MazeCells * Layout.MazePitch;
            Box[] solid = Solid(true).Concat(Layout.Structures.Select(Of)).Append(Of(new Rect(Layout.MazeCorner, new Vector2(maze, maze)), "maze"))
                .Concat(HarvestDressing.Generate().Where(s => HarvestKit.Info(s.Piece).Solid)
                    .Select(s => new Box(s.Piece, Flat(s.Position), new Vector2(HarvestKit.Info(s.Piece).Size.x, HarvestKit.Info(s.Piece).Size.z), s.Yaw))).ToArray();
            foreach (Vector2 s in starts)
            {
                Assert.AreEqual(1, starts.Count(o => Vector2.Distance(o, s) < 20f), $"{s}: apart");
                Assert.LessOrEqual(Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y)), Layout.Half - 1.6f, $"{s}: at the edge");
                Assert.GreaterOrEqual(Vector2.Distance(s, Flat(Layout.BossHome)), 40f, $"{s}: boss");
                foreach (Box box in solid)
                    Assert.Greater(box.Distance(s), 1.7f, $"{s}: {box}");
                foreach (Layout.Field f in Layout.Fields)
                    Assert.IsFalse(f.Contains(s.x, s.y) || f.Contains(s.x + 1f, s.y) || f.Contains(s.x - 1f, s.y) || f.Contains(s.x, s.y + 1f) || f.Contains(s.x, s.y - 1f), $"{s}: in {f.Id}");
                foreach (Vector2 post in Posts(true))
                    Assert.GreaterOrEqual(Vector2.Distance(s, post), 18f, $"{s}: post {post}");
                foreach (Vector2 c in Layout.Containers.Select(c => new Vector2(c.X, c.Z)).Concat(Layout.Nests.Select(n => new Vector2(n.x, n.y))))
                    Assert.Greater(Vector2.Distance(s, c), 3f, $"{s}: loot {c}");
                Assert.IsTrue(Layout.Exits.Any(e => e.Rule != ExitRule.OpensAfter && Vector2.Distance(s, Flat(e.Position)) >= 50f), $"{s}: no open exit");
            }
        }

        // ----- what others count on -----

        [Test]
        public void Quests_FindTheirContainersAndWheat()
        {
            Vector2 Of(string id) => Layout.QuestPlaces.First(p => p.Id == id).At;
            int Near(Vector2 at, float radius) => Layout.Containers.Count(c => c.Variant == null && Vector2.Distance(new Vector2(c.X, c.Z), at) <= radius);
            Assert.Greater(Near(Of("h_barn"), 9f), 0);
            Assert.Greater(Near(Of("h_cathedral"), 9f), 0);
            Assert.Greater(Near(Of("h_graveyard"), 9f), 0);
            Assert.Greater(Near(Of("h_maze_heart"), 4f), 0);
            Assert.GreaterOrEqual(Layout.Containers.Count(c => c.Variant == null && c.X >= -16f && c.X <= 28f && c.Z >= 38f && c.Z <= 78f), 3);

            int tall = 0, all = 0;
            for (float x = -26f; x <= -10f; x += 0.5f)
                for (float z = -14f; z <= 2f; z += 0.5f)
                    if (new Vector2(x + 18f, z + 6f).magnitude <= 8f)
                    {
                        all++;
                        if (Layout.Fields.Any(f => f.Crop == Crop.Wheat && f.Contains(x, z)) && !Layout.IsBare(x, z))
                            tall++;
                    }
            Assert.Greater(tall, all * 0.6f, "tall wheat around (-18, -6)");
        }

        // the runaway combine drives along z = -5.5, or 32 (CombineRun)
        [Test]
        public void TheLanesOfTheCombine_AreClear()
        {
            foreach (float lane in new[] { -5.5f, 32f })
            {
                var strip = Of(new Rect(-32f, lane - 3f, 64f, 6f), "lane");
                foreach (Box box in Layout.Props.Select(Of).Concat(Layout.Containers.Select(Of)))
                    Assert.LessOrEqual(box.Overlap(strip), 0f, $"{box} on the lane {lane}");
                foreach (Layout.Squad s in Layout.Squads)
                    Assert.Greater(strip.Distance(Flat(s.Position)), 0f, s.Id);
            }
        }

        [Test]
        public void TheReaper_StandsAlone_AndTheCathedralIsHard()
        {
            Layout.Squad boss = Layout.Squads.Single(s => s.Boss);
            Assert.AreEqual(Layout.BossHome, boss.Position);
            Assert.IsTrue(boss.Members.Any(m => m.Prefab == Enemies.EnemyRoster.Reaper));
            CollectionAssert.AreEqual(new[] { Layout.BossHome }, Layout.BossHomes());
            Assert.IsTrue(Layout.Squads.Where(s => s.Zone == HarvestZone.Cathedral).Any(s => s.Members.Any(m => m.Prefab == Enemies.EnemyRoster.Raider)));
            Assert.Greater(Layout.Difficulty(HarvestZone.Cathedral), Layout.Difficulty(HarvestZone.Roadside));
            Assert.Greater(Layout.LootTier(HarvestZone.Cathedral), Layout.LootTier(HarvestZone.Roadside));
            foreach (Layout.Squad s in Layout.Squads)
                Assert.AreSame(s, Layout.FindSquad("Squad " + s.Id));
        }
    }
}
