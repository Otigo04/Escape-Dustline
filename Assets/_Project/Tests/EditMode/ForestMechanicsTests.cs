using System;
using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;
using TrapKind = Dustline.Raid.ForestLayout.TrapKind;

namespace Dustline.Tests
{
    // The rules of footprints, ice, sled, traps and gondola in Blackpine Forest: fair, readable, and nobody ever gets stuck.
    public class ForestMechanicsTests
    {
        static readonly Func<Vector2, bool> Anywhere = p => true;
        static readonly Func<Vector2, bool> Nowhere = p => false;

        // ---------- ice ----------

        static int Thin(LakeIceGrid grid)
        {
            for (int i = 0; i < LakeIceGrid.Count; i++)
                if (grid.CanBreak(i))
                    return i;
            return -1;
        }

        // The player walks from the shore to the plane and back without ever treading on thin ice.
        [Test]
        public void FirmIce_LeadsFromTheShoreToThePlane_InEveryRaid()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var grid = new LakeIceGrid(seed);
                var seen = new HashSet<int>();
                var open = new Queue<int>();
                // where one climbs into the plane: its local (-2.4, 0, 0.6), turned by 180 degrees
                int plane = LakeIceGrid.IndexAt(-42.6f + 2.4f, 25f - 0.6f);
                Assert.IsTrue(grid.IsFirm(plane));
                open.Enqueue(plane);
                seen.Add(plane);
                bool shore = false;
                while (open.Count > 0)
                {
                    int i = open.Dequeue();
                    foreach (int step in new[] { 1, -1, LakeIceGrid.Columns, -LakeIceGrid.Columns })
                    {
                        int n = i + step;
                        if (n < 0 || n >= LakeIceGrid.Count)
                            continue;
                        // ice that is no floe is the shore
                        shore |= !grid.IsFloe(n);
                        if (grid.IsFirm(n) && seen.Add(n))
                            open.Enqueue(n);
                    }
                }
                Assert.IsTrue(shore, $"seed {seed}");
            }
        }

        [Test]
        public void ThinIce_IsALargePartOfTheLake()
        {
            var grid = new LakeIceGrid(1);
            int thin = 0, all = 0;
            for (int i = 0; i < LakeIceGrid.Count; i++)
            {
                all += grid.IsFloe(i) ? 1 : 0;
                thin += grid.CanBreak(i) ? 1 : 0;
            }
            Assert.Greater(thin, all * 0.4f, $"{thin} of {all}");
        }

        [Test]
        public void Containers_StandOnFirmIce()
        {
            var grid = new LakeIceGrid(3);
            foreach (ForestLayout.ContainerSpot spot in ForestLayout.Containers)
                Assert.IsFalse(grid.CanBreak(LakeIceGrid.IndexAt(spot.X, spot.Z)), $"{spot.Model} at {spot.X}, {spot.Z}");
        }

        // Whoever stands there sees both stages of cracks and the last warning before it gives way.
        [Test]
        public void Ice_CracksBeforeItBreaks()
        {
            var grid = new LakeIceGrid(5);
            int cell = Thin(grid);
            Vector2 at = LakeIceGrid.Center(cell);
            var stages = new List<int>();
            float t = 0f, warned = -1f;
            while (!grid.IsHole(cell) && t < 30f)
            {
                grid.Stand(at.x, at.y, false, 0.02f);
                grid.Step(0.02f);
                t += 0.02f;
                if (stages.Count == 0 || stages[stages.Count - 1] != grid.Stage(cell))
                    stages.Add(grid.Stage(cell));
                if (warned < 0f && grid.IsBreaking(cell))
                    warned = t;
            }
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, stages);
            Assert.Greater(t, LakeIceGrid.StandSeconds + LakeIceGrid.WarnSeconds);
            Assert.AreEqual(LakeIceGrid.WarnSeconds, t - warned, 0.05f);
        }

        [Test]
        public void WalkingAcross_IsSafe()
        {
            var grid = new LakeIceGrid(7);
            // 4.5 m/s, straight over the lake
            for (float x = -72f; x < -12f; x += 0.09f)
            {
                grid.Stand(x, 27f, false, 0.02f);
                grid.Step(0.02f);
                Assert.AreEqual(0, grid.Broke.Count);
            }
        }

        [Test]
        public void Hole_FreezesOver()
        {
            var grid = new LakeIceGrid(9);
            int cell = Thin(grid);
            Vector2 at = LakeIceGrid.Center(cell);
            grid.Blast(at.x, at.y, 1f);
            for (float t = 0f; t < LakeIceGrid.WarnSeconds + 0.1f; t += 0.05f)
                grid.Step(0.05f);
            Assert.IsTrue(grid.IsHole(cell));
            for (float t = 0f; t < LakeIceGrid.FrozenAfter + 0.1f; t += 0.05f)
                grid.Step(0.05f);
            Assert.AreEqual(0, grid.Stage(cell));
            Assert.IsTrue(grid.CanBreak(cell) && !grid.IsHole(cell));
        }

        // Wherever somebody falls in, there is a place to climb out that never breaks, and it is on the map.
        [Test]
        public void EveryFloe_HasAWayOut()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var grid = new LakeIceGrid(seed);
                for (int i = 0; i < LakeIceGrid.Count; i++)
                {
                    if (!grid.CanBreak(i))
                        continue;
                    Vector2 at = LakeIceGrid.Center(i);
                    // even when everything around seems to be blocked there is an answer
                    foreach (Func<Vector2, bool> room in new[] { Anywhere, Nowhere })
                    {
                        Vector2 way = grid.NearestFirm(at.x, at.y, room);
                        Assert.IsFalse(grid.CanBreak(LakeIceGrid.IndexAt(way.x, way.y)), $"seed {seed} floe {i}: {way}");
                        Assert.Less((way - at).magnitude, 32f);
                        Assert.Less(Mathf.Max(Mathf.Abs(way.x), Mathf.Abs(way.y)), ForestPlan.Half);
                    }
                }
            }
        }

        // An hour of people running, standing, shooting and throwing things on the lake.
        [Test]
        public void Ice_LongRandomRun_KeepsItsRules()
        {
            var random = new System.Random(20261222);
            var grid = new LakeIceGrid(11);
            var stage = new int[LakeIceGrid.Count];
            var walkers = new Vector2[8];
            for (int i = 0; i < walkers.Length; i++)
                walkers[i] = ForestPlan.LakeCenter;
            var firm = new List<int>();
            for (int i = 0; i < LakeIceGrid.Count; i++)
                if (grid.IsFirm(i))
                    firm.Add(i);
            int broke = 0, frozen = 0;
            const float dt = 1f / 30f;
            for (int frame = 0; frame < 30 * 3600; frame++)
            {
                for (int w = 0; w < walkers.Length; w++)
                {
                    bool running = (frame / 200 + w) % 3 == 0;
                    if ((frame / 200 + w) % 3 != 1)
                    {
                        double angle = w + frame / 300 * 1.7;
                        walkers[w] += new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * ((running ? 6f : 4f) * dt);
                        if (!ForestPlan.OnLake(walkers[w].x, walkers[w].y))
                            walkers[w] = ForestPlan.LakeCenter + (ForestPlan.LakeCenter - walkers[w]) * 0.8f;
                    }
                    grid.Stand(walkers[w].x, walkers[w].y, running, dt);
                    if (random.Next(20) == 0)
                        grid.Shot(walkers[w].x, walkers[w].y);
                }
                if (random.Next(2000) == 0)
                    grid.Blast(walkers[0].x, walkers[0].y, 3.2f);
                grid.Step(dt);
                broke += grid.Broke.Count;
                foreach (int i in grid.Broke)
                    // the second stage was shown before
                    Assert.AreEqual(2, stage[i]);
                foreach (int i in grid.Changed)
                {
                    int now = grid.Stage(i);
                    frozen += stage[i] == 3 && now == 0 ? 1 : 0;
                    Assert.IsFalse(stage[i] == 3 && now != 0);
                    stage[i] = now;
                }
            }
            foreach (int i in firm)
                Assert.IsTrue(grid.IsFirm(i));
            for (int i = 0; i < LakeIceGrid.Count; i++)
                Assert.AreEqual(grid.Stage(i), stage[i]);
            Assert.Greater(broke, 50);
            Assert.Greater(frozen, 20);
        }

        // ---------- footprints ----------

        [Test]
        public void Prints_FadeAfterTheirTime_DeeperOnesLater()
        {
            var log = new SnowTrackLog();
            int soft = log.Add(0f, 0f, 0f, TrackKind.Player, 0f, 0f), deep = log.Add(5f, 0f, 0f, TrackKind.Player, 1f, 0f);
            Assert.IsTrue(log.IsAlive(soft, 10f) && log.IsAlive(deep, 10f));
            float between = (SnowTrackLog.LifeOf(TrackKind.Player, 0f) + SnowTrackLog.LifeOf(TrackKind.Player, 1f)) * 0.5f;
            Assert.IsFalse(log.IsAlive(soft, between));
            Assert.IsTrue(log.IsAlive(deep, between));
        }

        // Crowds of raiders never push out the player's own trail, and the stag's stays as well.
        [Test]
        public void Prints_KeepTheirShareOfTheStorage()
        {
            var log = new SnowTrackLog();
            log.Add(1f, 1f, 0f, TrackKind.Player, 1f, 0f);
            log.Add(2f, 2f, 0f, TrackKind.Stag, 1f, 0f);
            for (int i = 0; i < 2000; i++)
                log.Add(i * 0.01f, 20f, 0f, TrackKind.Raider, 0.5f, 0.1f);
            Assert.GreaterOrEqual(log.Nearest(1f, 1f, TrackKind.Player, 1f), 0);
            Assert.GreaterOrEqual(log.Nearest(2f, 2f, TrackKind.Stag, 1f), 0);
        }

        [Test]
        public void Storm_TakesThePrints()
        {
            var log = new SnowTrackLog();
            log.Add(0f, 0f, 0f, TrackKind.Player, 1f, 0f);
            log.LongestLife = 3f;
            log.Blow(3f, 1f);
            Assert.GreaterOrEqual(log.Nearest(0f, 0f, TrackKind.Player, 2f), 0);
            Assert.AreEqual(-1, log.Nearest(0f, 0f, TrackKind.Player, 5f));
            log.Add(0f, 0f, 0f, TrackKind.Player, 1f, 10f);
            Assert.AreEqual(-1, log.Nearest(0f, 0f, TrackKind.Player, 13.5f));
        }

        // Somebody who lost the player walks along the prints. Returns where he ends up, and when he gave up (-1: never).
        static Vector3 Follow(SnowTrackLog log, Vector3 from, float now, float seconds, out float gaveUp, out int hops)
        {
            var trail = new TrailFollower();
            Vector3 at = from, to = from;
            bool walking = false;
            gaveUp = -1f;
            hops = 0;
            // the fight, and then he loses him
            trail.Tick(MindState.Engaged, true, false, from, at, log, now, out _);
            for (float t = 0f; t < seconds; t += 0.1f)
            {
                if (trail.Tick(walking ? MindState.Alerted : MindState.Search, false, walking, to, at, log, now + t, out Vector3 next))
                {
                    to = next;
                    walking = true;
                    hops++;
                }
                at = Vector3.MoveTowards(at, to, 0.35f);
                walking &= (at - to).sqrMagnitude > 1f;
                if (trail.Following)
                    gaveUp = -1f;
                else if (gaveUp < 0f)
                    gaveUp = t;
            }
            return at;
        }

        [Test]
        public void Hunters_FollowTheTrail_ToItsEnd()
        {
            var log = new SnowTrackLog();
            for (int i = 0; i <= 50; i++)
                log.Add(i, 0f, 90f, TrackKind.Player, 0.8f, i * 0.2f);
            Vector3 end = Follow(log, Vector3.zero, 10f, 60f, out float gaveUp, out int hops);
            Assert.Greater(end.x, 45f);
            Assert.Greater(hops, 5);
            Assert.GreaterOrEqual(gaveUp, 0f, "the trail ends, so does the hunt");
        }

        [Test]
        public void Hunters_LoseTheTrail_WhereItStops()
        {
            var log = new SnowTrackLog();
            // over a wide way the player leaves no prints
            for (int i = 0; i <= 50; i++)
                if (i < 15 || i > 30)
                    log.Add(i, 0f, 90f, TrackKind.Player, 0.8f, i * 0.2f);
            Vector3 end = Follow(log, Vector3.zero, 10f, 60f, out float gaveUp, out _);
            Assert.Less(end.x, 20f);
            Assert.GreaterOrEqual(gaveUp, 0f);
        }

        [Test]
        public void NobodyFollows_WithoutAFight()
        {
            var log = new SnowTrackLog();
            for (int i = 0; i <= 30; i++)
                log.Add(i, 0f, 90f, TrackKind.Player, 0.8f, i * 0.2f);
            var trail = new TrailFollower();
            for (float t = 6f; t < 30f; t += 0.1f)
                Assert.IsFalse(trail.Tick(MindState.Routine, false, false, Vector3.zero, Vector3.zero, log, t, out _));
        }

        // Trails that cross themselves, thousands of prints: a hunter moves on to fresher ones, never in circles for ever,
        // and always comes to an end.
        [Test]
        public void Tracks_LongRandomRun_EveryHuntEnds()
        {
            var random = new System.Random(77);
            for (int run = 0; run < 150; run++)
            {
                var log = new SnowTrackLog();
                Vector2 at = Vector2.zero;
                double way = 0.0;
                for (int i = 0; i < 400; i++)
                {
                    way += (random.NextDouble() - 0.5) * 1.4;
                    at += new Vector2((float)Math.Cos(way), (float)Math.Sin(way));
                    log.Add(at.x, at.y, 0f, TrackKind.Player, (float)random.NextDouble(), i * 0.2f);
                    if (random.Next(3) == 0)
                        log.Add(at.x + 1f, at.y, 0f, TrackKind.Raider, 0.5f, i * 0.2f);
                }
                int oldest = log.Nearest(0f, 0f, TrackKind.Player, 80f);
                Assert.GreaterOrEqual(oldest, 0);
                Follow(log, new Vector3(log[oldest].X, 0f, log[oldest].Z), 80f, 130f, out float gaveUp, out int hops);
                Assert.GreaterOrEqual(gaveUp, 0f, $"run {run}");
                Assert.Less(hops, 200, $"run {run}");
            }
        }

        // ---------- held and slow ----------

        [Test]
        public void Holds_EndByThemselves_AndLeaveTimeToWalkAway()
        {
            var holds = new BodyHolds();
            var body = new object();
            Assert.AreEqual(1f, holds.Speed(body, 0f));
            Assert.IsTrue(holds.Hold(body, Vector3.zero, 1.5f, 0f));
            Assert.AreEqual(0f, holds.Speed(body, 1f));
            Assert.AreEqual(1f, holds.Speed(body, 1.6f));
            // the next trap does not hold him again at once
            Assert.IsFalse(holds.CanHold(body, 1.6f));
            Assert.IsTrue(holds.CanHold(body, 1.5f + BodyHolds.Grace + 0.1f));
            holds.Slow(body, 0.6f, 6f, 5f);
            Assert.AreEqual(0.6f, holds.Speed(body, 6f), 0.001f);
            Assert.AreEqual(1f, holds.Speed(body, 11.1f));
            holds.Hold(body, Vector3.zero, 2f, 20f);
            holds.Clear();
            Assert.AreEqual(1f, holds.Speed(body, 20.5f));
        }

        // Traps on every step, for ten minutes: a good part of the time he can walk.
        [Test]
        public void Holds_NeverChain()
        {
            var holds = new BodyHolds();
            var body = new object();
            float free = 0f, held = 0f, longest = 0f;
            for (float t = 0f; t < 600f; t += 0.05f)
            {
                holds.Hold(body, Vector3.zero, TrapRules.NetHold, t);
                holds.Tidy(t);
                if (holds.IsHeld(body, t))
                {
                    held += 0.05f;
                    longest = Mathf.Max(longest, held);
                }
                else
                {
                    held = 0f;
                    free += 0.05f;
                }
            }
            Assert.LessOrEqual(longest, TrapRules.NetHold + 0.1f);
            Assert.Greater(free, 180f);
        }

        // ---------- sled ----------

        [Test]
        public void SledCourse_StaysOnTheRun()
        {
            Assert.Less((SledCourse.Point(0f) - ForestPlan.SledRun[0]).magnitude, 0.1f);
            Assert.Less((SledCourse.Point(SledCourse.Length) - ForestPlan.SledRun[ForestPlan.SledRun.Length - 1]).magnitude, 0.1f);
            for (float s = 0f; s < SledCourse.Length; s += 0.25f)
            {
                Vector2 p = SledCourse.Point(s);
                float off = float.MaxValue;
                for (int i = 1; i < ForestPlan.SledRun.Length; i++)
                {
                    Vector2 a = ForestPlan.SledRun[i - 1], leg = ForestPlan.SledRun[i] - a;
                    off = Mathf.Min(off, (a + leg * Mathf.Clamp01(Vector2.Dot(p - a, leg) / leg.sqrMagnitude) - p).magnitude);
                }
                Assert.Less(off, 0.75f, $"at {s}");
                Assert.AreEqual(1f, SledCourse.Way(s).magnitude, 0.01f);
            }
        }

        // Whatever the rider does with the stick, short of braking for good, he arrives, and slowly.
        [Test]
        public void Sled_AlwaysArrives()
        {
            var random = new System.Random(4);
            for (int run = 0; run < 40; run++)
            {
                var motion = new SledMotion();
                float along = 0f, across = 0f, t = 0f, before = 0f;
                while (!motion.AtEnd && t < 120f)
                {
                    if (random.Next(30) == 0)
                    {
                        along = (float)random.NextDouble() * 1.3f - 0.3f;
                        across = (float)random.NextDouble() * 2f - 1f;
                    }
                    motion.Tick(along, across, 1f / 30f);
                    t += 1f / 30f;
                    Assert.LessOrEqual(motion.Speed, SledMotion.Fastest);
                    Assert.LessOrEqual(Mathf.Abs(motion.Side), SledMotion.SideMost);
                    Assert.GreaterOrEqual(motion.At, before);
                    before = motion.At;
                }
                Assert.IsTrue(motion.AtEnd, $"run {run}");
                Assert.Less(t, 40f);
                Assert.Less(motion.Speed, 2f);
            }
        }

        [Test]
        public void Sled_BrakesToAStop_Anywhere()
        {
            for (float ride = 0.5f; ride < 10f; ride += 0.5f)
            {
                var motion = new SledMotion();
                for (float t = 0f; t < ride; t += 0.02f)
                    motion.Tick(1f, 0f, 0.02f);
                float braked = 0f;
                while (motion.Stopped < 0.35f && !motion.AtEnd && braked < 5f)
                {
                    motion.Tick(-1f, 0f, 0.02f);
                    braked += 0.02f;
                }
                Assert.Less(braked, 2.2f, $"after {ride} s");
            }
        }

        // ---------- traps ----------

        [Test]
        public void Trap_GoesOffOnce()
        {
            TrapTimer trap = TrapTimer.Laid;
            Assert.IsFalse(trap.Tick(1000f));
            Assert.IsTrue(trap.Trigger(TrapKind.Log));
            Assert.IsFalse(trap.Trigger(TrapKind.Log));
            Assert.IsFalse(trap.Tick(0.3f));
            Assert.IsTrue(trap.Tick(0.3f));
            Assert.AreEqual(TrapState.Sprung, trap.State);
            Assert.IsFalse(trap.Trigger(TrapKind.Log));
            Assert.IsFalse(trap.Tick(1000f));
            Assert.AreEqual(TrapState.Sprung, trap.State);
        }

        [Test]
        public void ThrownTrap_WarnsFirst_AndDoesNotStay()
        {
            TrapTimer trap = TrapTimer.Toss(1.2f);
            trap.Tick(1f);
            Assert.IsFalse(trap.Trigger(TrapKind.Bear), "still in the air");
            trap.Tick(0.3f);
            Assert.AreEqual(TrapState.Armed, trap.State);
            trap.Tick(TrapTimer.ThrownSeconds);
            Assert.AreEqual(TrapState.Gone, trap.State);

            trap = TrapTimer.Toss(1f);
            Assert.IsTrue(trap.Disarm());
            Assert.IsFalse(trap.Disarm());
            trap.Tick(TrapTimer.UsedSeconds);
            Assert.AreEqual(TrapState.Gone, trap.State);
        }

        // Whoever keeps running is out of the net and from under the log before it comes; the jaws are quicker.
        [Test]
        public void NetAndLog_CanBeOutrun()
        {
            const float run = 6f;
            foreach (TrapKind kind in new[] { TrapKind.Net, TrapKind.Log, TrapKind.Bear })
            {
                float z = -3f;
                TrapTimer trap = TrapTimer.Laid;
                bool hit = false;
                for (int i = 0; i < 200; i++)
                {
                    z += run * 0.01f;
                    if (TrapRules.SetsOff(kind, new Vector2(0f, z)))
                        trap.Trigger(kind);
                    if (trap.Tick(0.01f))
                        hit = TrapRules.Strikes(kind, new Vector2(0f, z));
                }
                Assert.AreEqual(TrapState.Sprung, trap.State, kind.ToString());
                Assert.AreEqual(kind == TrapKind.Bear, hit, kind.ToString());
            }
        }

        [Test]
        public void ShotLine_HitsWhatIsInItsWay()
        {
            Assert.IsTrue(TrapRules.Hit(Vector2.zero, Vector2.up, 10f, new Vector2(0.3f, 6f)));
            Assert.IsFalse(TrapRules.Hit(Vector2.zero, Vector2.up, 10f, new Vector2(1f, 6f)));
            Assert.IsFalse(TrapRules.Hit(Vector2.zero, Vector2.up, 10f, new Vector2(0f, 11f)));
            Assert.IsFalse(TrapRules.Hit(Vector2.zero, Vector2.up, 10f, new Vector2(0f, -2f)));
        }

        [Test]
        public void Traps_AreNotOnTheSledRunOrTheIce()
        {
            foreach (ForestLayout.Trap trap in ForestLayout.Traps)
            {
                Assert.IsFalse(ForestPlan.OnThinIce(trap.At.x, trap.At.y), trap.At.ToString());
                for (float s = 0f; s <= SledCourse.Length; s += 0.5f)
                    Assert.Greater((SledCourse.Point(s) - trap.At).magnitude, ForestPlan.SledWidth * 0.5f, trap.At.ToString());
            }
        }

        // ---------- gondola ----------

        [Test]
        public void Gondola_IsOpenWhileItStands()
        {
            float first = ExitRules.GondolaFirst;
            Assert.IsFalse(ExitRules.IsOpen(ExitRule.Gondola, first, first - 1f, false));
            Assert.IsTrue(ExitRules.IsOpen(ExitRule.Gondola, first, first + 1f, false));
            Assert.IsFalse(ExitRules.IsOpen(ExitRule.Gondola, first, first + ExitRules.GondolaStands + 1f, false));
            Assert.IsTrue(ExitRules.IsOpen(ExitRule.Gondola, first, first + ExitRules.GondolaEvery + 1f, false));
            Assert.IsTrue(ExitRules.IsOpen(ExitRule.Gondola, first, 5f, true), "the storm opens every exit");
            Assert.AreEqual("gondola in 1:00", ExitRules.Status(ExitRule.Gondola, first, first - 60f, false));
            Assert.AreEqual("leaves in 0:30", ExitRules.Status(ExitRule.Gondola, first, first + 10f, false));
        }

        // The cabin is at the stop exactly as long as the exit is open, and never jumps.
        [Test]
        public void Cabin_StandsWhileTheExitIsOpen()
        {
            float before = GondolaCourse.Near(0f, false);
            Assert.AreEqual(0f, before);
            for (int i = 1; i < 13000; i++)
            {
                float t = i * 0.1f + 0.05f, near = GondolaCourse.Near(t, false);
                if (ExitRules.IsOpen(ExitRule.Gondola, ExitRules.GondolaFirst, t, false))
                    Assert.AreEqual(1f, near, 0.0001f, $"at {t}");
                else
                    Assert.Less(near, 1f, $"at {t}");
                Assert.Less(Mathf.Abs(near - before), 0.05f, $"at {t}");
                before = near;
            }
            Assert.Less((ForestPlan.GondolaStop - GondolaCourse.Place(1f)).magnitude, 0.001f);
            Assert.AreEqual(1f, GondolaCourse.Near(10f, true));
        }
    }
}
