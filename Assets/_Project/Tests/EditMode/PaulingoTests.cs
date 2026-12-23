using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The rules of the fight with Paulingo: what comes next, how strong he gets, and that no fire of his closes anybody in.
    public class PaulingoTests
    {
        static readonly PaulingoArena Arena = new PaulingoArena(CheckpointPlan.BossHome);
        static Vector3 Middle => CheckpointPlan.BossHome;

        static PaulingoSight Sight(float distance = 7f, int crew = 2, bool ring = false, bool lane = true) =>
            new PaulingoSight { Distance = distance, CrewRoom = crew, RingRuns = ring, HasLane = lane };

        static List<PaulingoAttack> Run(int seed, int phase, PaulingoSight sight, float seconds = 200f, float missing = 0.5f)
        {
            var plan = new PaulingoPlan(seed);
            var all = new List<PaulingoAttack>();
            for (float now = 0f; now < seconds; now += 0.1f)
            {
                PaulingoAttack next = plan.Next(now, phase, sight);
                if (next == PaulingoAttack.None)
                    continue;
                all.Add(next);
                now += 1.5f;
                plan.Done(next, now, phase, missing);
            }
            return all;
        }

        // ----- the plan -----

        [Test]
        public void Plan_NeverRepeats_AndNeverTwoBigOnes()
        {
            for (int seed = 0; seed < 20; seed++)
                for (int phase = 0; phase < 3; phase++)
                {
                    List<PaulingoAttack> all = Run(seed, phase, Sight());
                    Assert.Greater(all.Count, 30);
                    Assert.AreEqual(PaulingoAttack.Molotov, all[0]);
                    for (int i = 0; i < all.Count; i++)
                    {
                        Assert.IsTrue(PaulingoPlan.Knows(all[i], phase), $"{all[i]} in phase {phase}");
                        if (i == 0)
                            continue;
                        Assert.AreNotEqual(all[i - 1], all[i]);
                        Assert.IsFalse(PaulingoPlan.IsBig(all[i - 1]) && PaulingoPlan.IsBig(all[i]), $"{all[i - 1]}, {all[i]}");
                    }
                }
        }

        [Test]
        public void Plan_UsesEveryAttackOfThePhase()
        {
            for (int phase = 0; phase < 3; phase++)
            {
                var seen = new HashSet<PaulingoAttack>();
                for (int seed = 0; seed < 10; seed++)
                    seen.UnionWith(Run(seed, phase, Sight()));
                for (PaulingoAttack a = PaulingoAttack.Molotov; a <= PaulingoAttack.LastCall; a++)
                    Assert.AreEqual(PaulingoPlan.Knows(a, phase), seen.Contains(a), $"{a} in phase {phase}");
            }
        }

        [Test]
        public void Plan_MolotovIsWhatHeDoesMost()
        {
            var count = new Dictionary<PaulingoAttack, int>();
            for (int seed = 0; seed < 20; seed++)
                foreach (PaulingoAttack a in Run(seed, 0, Sight()))
                    count[a] = count.TryGetValue(a, out int n) ? n + 1 : 1;
            foreach (KeyValuePair<PaulingoAttack, int> pair in count)
                Assert.LessOrEqual(pair.Value, count[PaulingoAttack.Molotov], pair.Key.ToString());
        }

        [Test]
        public void Plan_CarOpensTheSecondPhase_OnlyWhereThereIsARoad()
        {
            var plan = new PaulingoPlan(1);
            plan.Next(0f, 0, Sight());
            plan.Done(PaulingoAttack.Molotov, 5f, 0, 0f);
            Assert.AreEqual(PaulingoAttack.Getaway, plan.Next(20f, 1, Sight()));
            Assert.IsFalse(Run(3, 1, Sight(lane: false)).Contains(PaulingoAttack.Getaway));
        }

        [Test]
        public void Plan_WhileTheRingBurns_OnlyWhatLeavesTheGapsOpen()
        {
            foreach (PaulingoAttack a in Run(4, 2, Sight(ring: true)))
                Assert.IsTrue(a is PaulingoAttack.Molotov or PaulingoAttack.HoldUp, a.ToString());
        }

        [Test]
        public void Plan_NoWhistleWithoutRoom() => Assert.IsFalse(Run(5, 2, Sight(crew: 0)).Contains(PaulingoAttack.Crew));

        [Test]
        public void Plan_AfterHisOwnBottle_NoBottleForAWhile()
        {
            var plan = new PaulingoPlan(2);
            plan.Next(0f, 0, Sight());
            plan.Broken(PaulingoAttack.Molotov, 1f, 0, 0f);
            plan.Done(PaulingoAttack.HoldUp, 1f, 0, 0f);
            plan.Burnt(1f);
            for (float now = 1f; now < 1f + PaulingoPlan.OnceBurnt - 0.1f; now += 0.1f)
                Assert.IsFalse(plan.Next(now, 0, Sight()) is PaulingoAttack.Molotov or PaulingoAttack.Round);
        }

        [Test]
        public void Strength_RisesWithEveryBitOfMissingHealth()
        {
            Assert.AreEqual(1f, PaulingoPlan.Tempo(0f));
            Assert.AreEqual(1f, PaulingoPlan.Power(0f));
            Assert.AreEqual(1.35f, PaulingoPlan.Tempo(1f), 0.0001f);
            Assert.AreEqual(1.3f, PaulingoPlan.Power(1f), 0.0001f);
            for (float m = 0.05f; m <= 1f; m += 0.05f)
            {
                Assert.Greater(PaulingoPlan.Tempo(m), PaulingoPlan.Tempo(m - 0.05f));
                Assert.Greater(PaulingoPlan.Power(m), PaulingoPlan.Power(m - 0.05f));
                for (int phase = 0; phase < 3; phase++)
                    Assert.Less(PaulingoPlan.Breather(phase, m), PaulingoPlan.Breather(phase, m - 0.05f));
            }
        }

        // ----- shapes -----

        [Test]
        public void Arc_BeginsInTheHand_EndsOnTheGround_AndGoesOverHeads()
        {
            Vector3 from = new Vector3(0f, 2f, 0f), to = new Vector3(8f, 0f, 3f);
            Assert.Less((PaulingoMath.Arc(from, to, 0f) - from).magnitude, 0.001f);
            Assert.Less((PaulingoMath.Arc(from, to, 1f) - to).magnitude, 0.001f);
            Assert.Greater(PaulingoMath.Arc(from, to, 0.5f).y, 3f);
        }

        [Test]
        public void Fan_HasGapsABodyFitsThrough([Values(3, 5)] int count, [Values(3f, 6f, 10f, 16f)] float distance)
        {
            Vector3 aimed = Middle + new Vector3(0f, 0f, distance);
            var spots = new List<Vector3>();
            for (int i = 0; i < count; i++)
                spots.Add(PaulingoMath.FanSpot(i, count, Middle, aimed));
            Assert.Less(BossMath.FlatDistance(spots[count / 2], aimed), 0.001f);
            for (int i = 0; i < count; i++)
                for (int k = i + 1; k < count; k++)
                    Assert.GreaterOrEqual(BossMath.FlatDistance(spots[i], spots[k]) - 2f * PaulingoMath.FanRadius, 1f, $"{i}, {k}");
        }

        [Test]
        public void FusePath_GoesRoundThePlayer_NeverAllTheWay()
        {
            var path = new List<Vector3>();
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 24; i++)
                {
                    Vector3 player = Middle + PowdermanMath.Turned(Vector3.forward, i * 15f) * (i % 4 * 6f), from = Arena.Clamp(player + PowdermanMath.Turned(Vector3.right, i * 40f) * 7f, 1f);
                    PaulingoMath.FusePath(from, player, side, Arena, path);
                    Assert.Greater(path.Count, 15);
                    Assert.LessOrEqual(path.Count, PaulingoLine.Longest - 4);
                    for (int k = 1; k < path.Count; k++)
                    {
                        Assert.IsTrue(Arena.Inside(path[k], 0.5f) || !Arena.Inside(from, 0.5f));
                        Assert.LessOrEqual(BossMath.FlatDistance(path[k - 1], path[k]), PaulingoMath.LineStep + 0.01f);
                    }
                    // the way out between the end and the beginning
                    Assert.Greater(BossMath.FlatDistance(path[0], path[path.Count - 1]), 2f * PaulingoMath.LineHalf + 1.5f);
                }
        }

        [Test]
        public void Line_ShinesFirst_ThenBurnsAlongItsLength()
        {
            var line = new PaulingoLine();
            for (int i = 0; i < 33; i++)
                Assert.IsTrue(line.Add(new Vector3(i * PaulingoMath.LineStep, 0f, 0f)));
            Assert.IsFalse(line.Hits(Vector3.zero, 100f, 1f));
            line.Ignite(16f, PaulingoMath.FuseShine, 1.6f);
            Assert.IsFalse(line.Hits(line.Points[32], PaulingoMath.FuseShine - 0.05f, 0.7f));
            Assert.IsTrue(line.Burns(32, PaulingoMath.FuseShine + 0.05f));
            Assert.IsFalse(line.Burns(0, PaulingoMath.FuseShine + 0.9f));
            Assert.IsTrue(line.Burns(0, PaulingoMath.FuseShine + 1.1f));
            Assert.IsTrue(line.Over(PaulingoMath.FuseShine + 3f));
        }

        [Test]
        public void Line_ShotWhileHeRuns_CatchesHim()
        {
            var line = new PaulingoLine();
            for (int i = 0; i < 16; i++)
                line.Add(new Vector3(i * PaulingoMath.LineStep, 0f, 0f));
            line.Ignite(2f, 0f, 1.6f);
            float caught = -1f, speed = PaulingoMath.FuseSpeed * PaulingoPlan.Tempo(1f);
            for (float now = 0f; now < 4f && caught < 0f; now += 0.01f)
            {
                while (line.Count * PaulingoMath.LineStep <= 7.5f + speed * now)
                    Assert.IsTrue(line.Add(new Vector3(line.Count * PaulingoMath.LineStep, 0f, 0f)));
                if (line.ReachedEnd(now))
                    caught = now;
            }
            Assert.Greater(caught, 0.2f);
            Assert.Less(caught, 2.5f);
        }

        [Test]
        public void Line_IsAsLongAsItsMeshAndNoLonger()
        {
            var line = new PaulingoLine();
            for (int i = 0; i < PaulingoLine.Longest; i++)
                Assert.IsTrue(line.Add(Vector3.zero));
            Assert.IsFalse(line.Add(Vector3.zero));
        }

        [Test]
        public void Shot_CrossesTheLine_WhereTheAimSays()
        {
            var line = new List<Vector3>();
            for (int i = 0; i < 20; i++)
                line.Add(new Vector3(i * 0.5f - 5f, 0f, 6f));
            Assert.AreEqual(5f, PaulingoMath.Crossing(Vector3.zero, Vector3.forward, 14f, line, 0.5f), 0.01f);
            Assert.AreEqual(-1f, PaulingoMath.Crossing(Vector3.zero, Vector3.back, 14f, line, 0.5f));
            Assert.AreEqual(-1f, PaulingoMath.Crossing(Vector3.zero, Vector3.forward, 5f, line, 0.5f));
        }

        [Test]
        public void Bottle_IsMeant_WhenTheAimIsNearerToItThanToHim()
        {
            Assert.IsTrue(PaulingoMath.MeansBottle(3f, 7f));
            Assert.IsTrue(PaulingoMath.MeansBottle(7.5f, 12f));
            Assert.IsFalse(PaulingoMath.MeansBottle(5f, 1f));
            Assert.IsFalse(PaulingoMath.MeansBottle(12f, 20f));
        }

        [Test]
        public void Ring_AlwaysHasTwoGaps_ThatWalkSlowerThanAPlayer()
        {
            for (float age = PaulingoMath.RingWarn; age < PaulingoMath.RingWarn + PaulingoMath.RingCloses; age += 0.1f)
            {
                float r = PaulingoMath.RingRadius(Arena, age);
                int open = 0;
                for (int d = 0; d < 360; d++)
                    if (!PaulingoMath.RingHits(Arena, age, 40f, Middle + PowdermanMath.Turned(Vector3.forward, d) * r))
                        open++;
                Assert.That(open, Is.InRange(68, 76));
                Assert.Greater(PaulingoMath.RingGapHalf * 2f * Mathf.Deg2Rad * r, 2.4f);
                float walked = Mathf.Abs(PaulingoMath.RingGap(0, age + 0.1f, 40f) - PaulingoMath.RingGap(0, age, 40f)) * Mathf.Deg2Rad * r / 0.1f;
                // where it matters: beside the player, not out at the edge
                if (r < 12f)
                    Assert.Less(walked, 4.5f);
                Assert.LessOrEqual(PaulingoMath.RingRadius(Arena, age + 0.1f), r);
            }
            Assert.IsFalse(PaulingoMath.RingHits(Arena, PaulingoMath.RingWarn - 0.1f, 0f, Middle + Vector3.forward * PaulingoMath.RingRadius(Arena, 0f)));
        }

        [Test]
        public void LastCall_LeavesLanes_AndTwelveBottles()
        {
            Vector3 way = PowdermanMath.Turned(Vector3.forward, 33f);
            Assert.AreEqual(12, PaulingoMath.RainBottles);
            bool onHim = false;
            for (int i = 0; i < PaulingoMath.RainBottles; i++)
            {
                Vector3 off = PaulingoMath.RainSpot(i, Middle, way) - Middle;
                float along = Vector3.Dot(off, way);
                onHim |= off.magnitude < 0.1f;
                // the lanes between the rows
                Assert.GreaterOrEqual(Mathf.Abs(Mathf.Abs(along) - PaulingoMath.RainRow * 0.5f) - PaulingoMath.RainRadius, 1f);
                Assert.GreaterOrEqual(PaulingoMath.RainAt(i), 1.5f);
            }
            Assert.IsTrue(onHim, "standing still is no answer");
        }

        // ----- the car -----

        [Test]
        public void Car_ComesNoEarlierThanItsLaneWasShown()
        {
            float edge = Middle.x + CheckpointPlan.ArenaRadius;
            Assert.AreEqual(edge, PaulingoMath.CarX(PaulingoMath.CarWarn), 0.01f);
            Assert.IsFalse(PaulingoMath.CarSeen(0f));
            Assert.IsTrue(PaulingoMath.CarSeen(PaulingoMath.CarWarn));
            Assert.AreEqual(CheckpointPlan.GetawayLane.center.y, PaulingoMath.CarAt(2f, 0f).z);
        }

        [Test]
        public void Car_StaysInItsLane_AndEndsInTheRiver()
        {
            Assert.LessOrEqual(PaulingoMath.CarHalf * 2f, CheckpointPlan.GetawayLane.height);
            float gone = 0f;
            while (!PaulingoMath.CarGone(gone))
                gone += 0.02f;
            Assert.Less(gone, 5f);
            Assert.That(PaulingoMath.CarX(gone), Is.InRange(CheckpointPlan.RiverWest, CheckpointPlan.RiverEast));
            Assert.AreEqual(0f, PaulingoMath.CarDrop(CheckpointPlan.GetawayLane.xMin));
            Assert.Less(PaulingoMath.CarAt(gone, 0f).y, -1f);
        }

        // ----- limits -----

        [Test]
        public void Crew_ThreeAtOnce_EightInAFight()
        {
            var crew = new PaulingoCrew();
            int alive = 0;
            for (int i = 0; i < 10; i++)
                if (crew.Take(alive))
                    alive++;
            Assert.AreEqual(3, alive);
            for (int i = 0; i < 40; i++)
            {
                Assert.LessOrEqual(crew.Room(i % 4), 3 - i % 4 < 0 ? 0 : 3 - i % 4);
                crew.Take(0);
            }
            Assert.AreEqual(8, crew.Came);
            Assert.AreEqual(0, crew.Room(0));
            crew.Reset();
            Assert.AreEqual(2, crew.Room(0));
        }

        [Test]
        public void Crew_ComesOverTheEdge_AwayFromThePlayer()
        {
            for (int i = 0; i < 40; i++)
            {
                Vector3 player = Middle + PowdermanMath.Turned(Vector3.forward, i * 27f) * (2f + i % 5 * 4f);
                Vector3 spot = PaulingoMath.CrewSpot(i % 2, Arena, player, i / 40f);
                Assert.IsTrue(Arena.Inside(spot, 1f));
                Assert.Greater(BossMath.FlatDistance(spot, player), 12f);
            }
        }

        [Test]
        public void Pools_NeverMoreThanTen()
        {
            var pools = new PaulingoPools();
            for (int i = 0; i < 30; i++)
                pools.Add(Middle + new Vector3(i % 6 * 6f - 15f, 0f, i / 6 * 6f - 12f), 1f, 6f + i, 0f, Middle + Vector3.forward * 40f, Arena);
            Assert.AreEqual(PaulingoPools.Most, pools.Count(1f));
            pools.Clear();
            Assert.AreEqual(0, pools.Count(1f));
        }

        [Test]
        public void Pools_NeverCloseThePlayerIn()
        {
            var dice = new System.Random(7);
            for (int round = 0; round < 60; round++)
            {
                var pools = new PaulingoPools();
                Vector3 player = Arena.Clamp(Middle + new Vector3(dice.Next(-20, 21), 0f, dice.Next(-20, 21)), 0.6f);
                for (int i = 0; i < 25; i++)
                {
                    Vector3 at = player + PowdermanMath.Turned(Vector3.forward, dice.Next(360)) * (float)(dice.NextDouble() * 6.0);
                    pools.Add(at, dice.Next(2) == 0 ? PaulingoMath.PoolRadius : PaulingoMath.FanRadius, PaulingoMath.PoolSeconds, i * 0.1f, player, Arena);
                    Assert.IsTrue(pools.WayOut(player, i * 0.1f, Arena), $"round {round}, bottle {i}");
                }
            }
        }

        [Test]
        public void Pools_AClosedCircleIsRefused()
        {
            var pools = new PaulingoPools();
            int refused = 0;
            for (int i = 0; i < 8; i++)
                if (pools.Add(Middle + PowdermanMath.Turned(Vector3.forward, i * 45f) * 4.5f, 2.5f, 6f, 0f, Middle, Arena) < 0)
                    refused++;
            Assert.Greater(refused, 0);
            Assert.IsTrue(pools.WayOut(Middle, 0f, Arena));
        }

        [Test]
        public void Water_RunsSixSeconds_ThenFillsUp()
        {
            var water = new PaulingoWater();
            Assert.IsTrue(water.Open(10f));
            Assert.AreEqual(WaterState.Open, water.State(15.9f));
            Assert.AreEqual(WaterState.Empty, water.State(16.1f));
            Assert.IsFalse(water.Open(40.9f));
            Assert.IsTrue(water.Open(41.1f));

            var pools = new PaulingoPools();
            pools.Add(Middle, 2.5f, 6f, 0f, Middle + Vector3.forward * 12f, Arena);
            pools.PutOut(Middle + Vector3.right * 6f, PaulingoMath.WaterRadius, 1f);
            Assert.AreEqual(0, pools.Count(1f));
        }

        // ----- the plaza -----

        [Test]
        public void Shove_NeverEndsBeyondTheEdge()
        {
            for (int i = 0; i < 200; i++)
            {
                Vector3 at = Middle + PowdermanMath.Turned(Vector3.forward, i * 37f) * (i % 24), way = PowdermanMath.Turned(Vector3.forward, i * 91f);
                float speed = Arena.Shove(at, way, 11f);
                Assert.LessOrEqual(speed, 11f);
                if (speed > 0f)
                    Assert.IsTrue(Arena.Inside(at + way * (speed / PaulingoArena.Brake), PaulingoArena.ShoveMargin - 0.01f));
                else
                    Assert.GreaterOrEqual(BossMath.FlatDistance(at, Middle), CheckpointPlan.ArenaRadius - PaulingoArena.ShoveMargin - 0.01f);
            }
        }

        [Test]
        public void Arena_WorksAnywhere_WithoutRoadAndHydrants()
        {
            var field = new PaulingoArena(new Vector3(300f, 0f, -20f));
            Assert.IsFalse(field.IsPlaza);
            Assert.Greater(field.Radius, 10f);
            Assert.IsTrue(Arena.IsPlaza);
            foreach (Vector3 hydrant in CheckpointPlan.Hydrants)
                Assert.IsTrue(Arena.Inside(hydrant, 0.5f));
        }

        [Test]
        public void Daze_SkipsTheMiddleOfTheClip_AndEndsWithIt()
        {
            foreach (float seconds in new[] { PaulingoMath.StunSeconds, PaulingoMath.SoakedSeconds })
            {
                Assert.AreEqual(0f, PaulingoMath.DazeClip(0f, seconds));
                Assert.AreEqual(PaulingoMath.StunClip, PaulingoMath.DazeClip(seconds, seconds), 0.001f);
            }
        }
    }
}
