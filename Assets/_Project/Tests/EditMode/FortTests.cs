using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Dustline.Characters;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The strongholds of the raiders (Raid/Forts): the wall never shuts, everything can be walked round, and the numbers fit.
    public class FortTests
    {
        static readonly Vector2[] Sizes = { new Vector2(9f, 8f), new Vector2(14f, 10f), new Vector2(28f, 14f), new Vector2(48f, 22f), new Vector2(24f, 30f) };

        // there are no houses under the ground
        static readonly string[] MapIds = RaidMaps.All.Where(m => m.Available && m.Id != MinePlan.MapId).Select(m => m.Id).ToArray();

        // open ground with a house in the middle that has a door in front, and rubble by the seed
        sealed class Ground
        {
            public readonly Vector2 Half;
            public readonly Vector2[] Doors;
            readonly List<Rect> rubble = new List<Rect>();

            public Ground(Vector2 size, int seed)
            {
                Half = size * 0.5f;
                Doors = new[] { new Vector2(0f, Half.y) };
                var random = new System.Random(seed);
                for (int i = 0; i < seed % 7; i++)
                {
                    var at = new Vector2((float)(random.NextDouble() * 2 - 1) * (Half.x + 8f), (float)(random.NextDouble() * 2 - 1) * (Half.y + 8f));
                    if (Mathf.Abs(at.x) > 3f)
                        rubble.Add(new Rect(at, new Vector2(1.5f, 1.2f)));
                }
            }

            public bool Free(Vector2 p)
            {
                // the wall of the house with half a metre to it; the door
                bool inX = Mathf.Abs(p.x) < Half.x + 0.5f, inY = Mathf.Abs(p.y) < Half.y + 0.5f;
                bool within = Mathf.Abs(p.x) < Half.x - 0.6f && Mathf.Abs(p.y) < Half.y - 0.6f;
                if (inX && inY && !within && !(p.y > 0f && Mathf.Abs(p.x) < 0.8f))
                    return false;
                return !rubble.Any(r => Away(r, p) < 0.5f);
            }
        }

        static float Away(Rect r, Vector2 p) => new Vector2(Mathf.Max(0f, r.xMin - p.x, p.x - r.xMax), Mathf.Max(0f, r.yMin - p.y, p.y - r.yMax)).magnitude;

        static Rect Area(FortPlanner.Piece piece)
        {
            Vector2 size = FortPlanner.Footprint(piece.Model);
            if (Mathf.RoundToInt(piece.Yaw / 90f) % 2 != 0)
                size = new Vector2(size.y, size.x);
            return new Rect(piece.At - size * 0.5f, size);
        }

        static IEnumerable<(Vector2 size, Ground ground, FortPlanner.Yard yard)> Yards()
        {
            foreach (Vector2 size in Sizes)
                for (int seed = 0; seed < 14; seed++)
                {
                    var ground = new Ground(size, seed);
                    yield return (size, ground, FortPlanner.Plan(size, ground.Free, ground.Doors, 9, seed % 3 != 0, new System.Random(seed)));
                }
        }

        // the solid parts: of the gate only its two posts
        static IEnumerable<Rect> Solid(FortPlanner.Yard yard)
        {
            foreach (FortPlanner.Piece piece in yard.Pieces.Concat(yard.Crates))
            {
                Rect area = Area(piece);
                if (FortPlanner.Footprint(piece.Model) == Vector2.zero)
                    continue;
                if (piece.Model != FortPlanner.Gate)
                {
                    yield return area;
                    continue;
                }
                bool wide = area.width > area.height;
                Vector2 post = Vector2.one * 0.4f;
                yield return new Rect(area.min, post);
                yield return new Rect(wide ? new Vector2(area.xMax - 0.4f, area.yMin) : new Vector2(area.xMin, area.yMax - 0.4f), post);
            }
        }

        [Test]
        public void TheWall_HasMoreThanOneWayIn_AndNothingIsShutOff()
        {
            foreach ((Vector2 size, Ground ground, FortPlanner.Yard yard) in Yards())
            {
                Assert.GreaterOrEqual(yard.Walls, 4, size.ToString());
                Assert.GreaterOrEqual(yard.WaysIn, 2, size.ToString());
                Assert.GreaterOrEqual(yard.Gates.Count, 1, size.ToString());
                Rect[] solid = Solid(yard).ToArray();
                // walk from outside over a fine grid, half a metre away from everything
                const float Cell = 0.25f;
                Vector2 half = ground.Half + Vector2.one * 9f;
                int columns = (int)(half.x * 2f / Cell), rows = (int)(half.y * 2f / Cell);
                Vector2 At(int i) => new Vector2((i % columns + 0.5f) * Cell, (i / columns + 0.5f) * Cell) - half;
                bool[] Flood(bool built)
                {
                    var free = new bool[columns * rows];
                    for (int i = 0; i < free.Length; i++)
                        free[i] = ground.Free(At(i)) && (!built || !solid.Any(r => Away(r, At(i)) < 0.45f));
                    var seen = new bool[free.Length];
                    var todo = new Stack<int>();
                    todo.Push(0);
                    seen[0] = true;
                    while (todo.Count > 0)
                    {
                        int i = todo.Pop(), x = i % columns, y = i / columns;
                        foreach ((int nx, int ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                        {
                            int n = ny * columns + nx;
                            if (nx < 0 || ny < 0 || nx >= columns || ny >= rows || seen[n] || !free[n])
                                continue;
                            seen[n] = true;
                            todo.Push(n);
                        }
                    }
                    return seen;
                }
                bool[] after = Flood(true);
                bool Reached(Vector2 p) => after[Mathf.Clamp((int)((p.y + half.y) / Cell), 0, rows - 1) * columns + Mathf.Clamp((int)((p.x + half.x) / Cell), 0, columns - 1)];
                Assert.IsTrue(Reached(Vector2.zero), size + ": into the house");
                foreach (Vector2 gate in yard.Gates)
                    Assert.IsTrue(Reached(gate), $"{size}: gate {gate}");
                foreach (FortPlanner.Post post in yard.Posts)
                    Assert.IsTrue(Enumerable.Range(0, 16).Any(k => Reached(post.At + new Vector2(k % 4 - 1.5f, k / 4 - 1.5f) * 0.3f)), $"{size}: {post.Task} {post.At}");
            }
        }

        [Test]
        public void Things_TouchOrLeaveAWay_AndNobodyStandsInThem()
        {
            foreach ((Vector2 size, Ground ground, FortPlanner.Yard yard) in Yards())
            {
                FortPlanner.Piece[] things = yard.Pieces.Concat(yard.Crates).Where(p => FortPlanner.Footprint(p.Model) != Vector2.zero && p.Model != FortPlanner.Gate).ToArray();
                for (int i = 0; i < things.Length; i++)
                {
                    Rect a = Area(things[i]);
                    for (int k = 0; k < i; k++)
                    {
                        // two pieces of the wall belong together
                        bool walls = IsWall(things[i]) && IsWall(things[k]);
                        Rect b = Area(things[k]);
                        float gap = new Vector2(Mathf.Max(0f, a.xMin - b.xMax, b.xMin - a.xMax), Mathf.Max(0f, a.yMin - b.yMax, b.yMin - a.yMax)).magnitude;
                        if (!walls)
                            Assert.GreaterOrEqual(gap, 1f, $"{size}: {things[i].Model} and {things[k].Model}");
                    }
                    foreach (FortPlanner.Post post in yard.Posts)
                        Assert.GreaterOrEqual(Away(a, post.At), 0.45f, $"{size}: {post.Task} in {things[i].Model}");
                    foreach (Vector2 door in ground.Doors)
                        Assert.GreaterOrEqual(Away(a, door), 1.9f, $"{size}: {things[i].Model} before the door");
                }
            }
        }

        static bool IsWall(FortPlanner.Piece piece) => piece.Model == FortPlanner.Wall || piece.Model == FortPlanner.Scrap;

        [Test]
        public void EveryYard_HasFireAlarmCrateAndEnoughPosts()
        {
            foreach ((Vector2 size, Ground _, FortPlanner.Yard yard) in Yards())
            {
                Assert.IsTrue(yard.Siren.HasValue, size.ToString());
                Assert.IsTrue(yard.Fire.HasValue, size.ToString());
                Assert.GreaterOrEqual(yard.Crates.Count, 1, size.ToString());
                Assert.GreaterOrEqual(yard.Posts.Count, 8, size.ToString());
                Assert.IsTrue(yard.Pieces.Any(p => p.Model == FortPlanner.Sign), size + ": a warning before the gate");
                foreach (FortPlanner.Piece piece in yard.Pieces)
                    CollectionAssert.Contains(FortPlanner.Models, piece.Model);
            }
        }

        [Test]
        public void EveryMap_HasAStronghold_FromEveryStart()
        {
            foreach (string id in MapIds)
            {
                bool valeria = id == "valeria";
                Assert.GreaterOrEqual(FortPlan.Sites(id).Count, 2, id);
                CollectionAssert.AllItemsAreUnique(FortPlan.Sites(id).Select(s => s.Id));
                foreach (Vector2 start in RaidMaps.Get(id).Spawns)
                    // half the longest building on top
                    Assert.IsTrue(FortPlan.Sites(id).Any(s => Vector2.Distance(s.At, start) > (valeria ? FortPlan.EasyFromStart : FortPlan.FromStart) + FortPlanner.WallAt + 7f), $"{id} from {start}");
            }
        }

        [Test]
        public void Men_RiseWithTheDifficulty_AndAreClearlyMoreThanACamp()
        {
            foreach (RaidDifficulty difficulty in Enum.GetValues(typeof(RaidDifficulty)))
            {
                DifficultyRules.Row rules = DifficultyRules.Of(difficulty);
                Assert.Greater(FortPlan.Men(rules, false, 30), CampPlan.MostGuards, difficulty.ToString());
                Assert.AreEqual(difficulty >= RaidDifficulty.Medium, FortPlan.Leader(rules) == EnemyRoster.CampChief);
                Assert.Less(FortPlan.Inside(rules.FortMen) + FortPlan.Walkers(rules.FortMen), rules.FortMen);
            }
            DifficultyRules.Row easy = DifficultyRules.Of(RaidDifficulty.Easy);
            for (int level = 1; level <= BeginnerValeria.LastFirstLevel; level++)
                Assert.AreEqual(0, FortPlan.Men(easy, true, level));
            Assert.AreEqual(FortPlan.EasyMen, FortPlan.Men(easy, true, 4));
            Assert.Less(FortPlan.EasyMen, easy.FortMen);
            StringAssert.Contains("GO AROUND", FortWatch.Warning(true));
        }

        [Test]
        public void ThePosts_ShowWhatTheyDoAllDay()
        {
            FortPlanner.Yard yard = FortPlanner.Plan(Sizes[1], new Ground(Sizes[1], 0).Free, new[] { new Vector2(0f, 5f) }, 9, true, new System.Random(3));
            List<FortPlanner.Post> posts = FortPlan.Posts(yard.Posts, 5);
            Assert.AreEqual(5, posts.Count);
            CollectionAssert.IsSubsetOf(new[] { FortPlanner.Task.Gate, FortPlanner.Task.Fire, FortPlanner.Task.Sleep }, posts.Select(p => p.Task).ToArray());
            Assert.AreEqual(yard.Posts.Count, FortPlan.Posts(yard.Posts, 99).Count);
            Assert.AreEqual(RestPose.Sleep, FortPlan.Pose(FortPlanner.Task.Sleep));
        }

        [Test]
        public void Content_EveryPieceIsReady()
        {
            var content = Resources.Load<RaiderCampContent>("Camps/RaiderCampContent");
            if (content == null || content.pieces.Length == 0)
                Assert.Ignore("Run Dustline > Build Raider Camps first.");
            foreach (string model in FortPlanner.Models)
            {
                GameObject piece = content.Piece(model);
                Assert.IsNotNull(piece, model);
                MeshFilter[] meshes = piece.GetComponentsInChildren<MeshFilter>(true);
                Assert.AreEqual(1, meshes.Length, model);
                Assert.IsTrue(meshes[0].sharedMesh.isReadable && meshes[0].sharedMesh.subMeshCount == 1, model + ": can be drawn with the others as one");
                Vector2 size = FortPlanner.Footprint(model);
                BoxCollider[] boxes = piece.GetComponentsInChildren<BoxCollider>(true);
                Assert.AreEqual(size != Vector2.zero, boxes.Length > 0, model);
                foreach (BoxCollider box in boxes)
                {
                    Assert.LessOrEqual(Mathf.Abs(box.center.x) + box.size.x * 0.5f, size.x * 0.5f + 0.06f, model);
                    Assert.LessOrEqual(Mathf.Abs(box.center.z) + box.size.z * 0.5f, size.y * 0.5f + 0.06f, model);
                }
            }
        }
    }
}
