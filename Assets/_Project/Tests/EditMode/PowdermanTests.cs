using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The Powderman without a scene: he announces everything long enough to get out of it, he does not leave anybody in
    // peace, a circle round a rock is no hiding place, and his big blast always leaves somewhere to stand.
    public class PowdermanTests
    {
        // speed of the player, half the width of a body, and the time to see a warning
        const float Walk = 4f, Body = 0.45f, React = 0.35f;
        const float Step = 0.05f;

        // how long he is busy with each attack, see PowdermanBoss
        static float Busy(PowdermanAttack attack) => attack switch
        {
            PowdermanAttack.Sticks => 1.7f,
            PowdermanAttack.Keg => 1.5f,
            PowdermanAttack.Drill => 1.45f,
            PowdermanAttack.Slam => PowdermanMath.SlamWarn + 0.65f,
            PowdermanAttack.Clear => 1.3f,
            PowdermanAttack.BigOne => PowdermanMath.HornWarn + 1.5f,
            _ => PowdermanMath.FuseLight + PowdermanMath.FuseSeconds + 0.7f
        };

        static List<(float at, PowdermanAttack attack)> Fight(int phase, float seconds, float distance, bool clear = true, bool hidden = false, int rocks = 6, bool circling = false, int seed = 7)
        {
            var plan = new PowdermanPlan(seed);
            var done = new List<(float, PowdermanAttack)>();
            for (float now = 0f; now < seconds; now += Step)
            {
                PowdermanAttack next = plan.Next(now, phase, distance, clear, hidden, rocks, circling);
                if (next == PowdermanAttack.None)
                    continue;
                done.Add((now, next));
                now += Busy(next);
                plan.Done(next, now, phase);
            }
            return done;
        }

        static HashSet<PowdermanAttack> Kinds(List<(float at, PowdermanAttack attack)> fight)
        {
            var kinds = new HashSet<PowdermanAttack>();
            foreach (var a in fight)
                kinds.Add(a.attack);
            return kinds;
        }

        [Test]
        public void Phases_BeginAt65And30()
        {
            Assert.AreEqual(0, BossMath.PhaseFor(0.66f, PowdermanPlan.Phases));
            Assert.AreEqual(1, BossMath.PhaseFor(0.65f, PowdermanPlan.Phases));
            Assert.AreEqual(2, BossMath.PhaseFor(0.3f, PowdermanPlan.Phases));
        }

        [Test]
        public void EveryPhase_HasItsAttacks()
        {
            CollectionAssert.AreEquivalent(new[] { PowdermanAttack.Sticks, PowdermanAttack.Keg, PowdermanAttack.Drill }, Kinds(Fight(0, 60f, 8f)));
            CollectionAssert.AreEquivalent(new[] { PowdermanAttack.Sticks, PowdermanAttack.Keg, PowdermanAttack.Drill, PowdermanAttack.BigOne }, Kinds(Fight(1, 60f, 8f)));
            CollectionAssert.AreEquivalent(new[] { PowdermanAttack.Sticks, PowdermanAttack.Keg, PowdermanAttack.Drill, PowdermanAttack.BigOne, PowdermanAttack.ShortFuse }, Kinds(Fight(2, 60f, 8f)));
            for (int phase = 0; phase < 3; phase++)
                Assert.IsTrue(Kinds(Fight(phase, 20f, 2f)).Contains(PowdermanAttack.Slam), $"phase {phase}: nothing for somebody close");
        }

        [Test]
        public void HeNeverIdles([Values(0, 1, 2)] int phase, [Values(2f, 5f, 9f, 13f)] float distance, [Values(true, false)] bool clear)
        {
            float free = 0f;
            foreach (var a in Fight(phase, 90f, distance, clear, circling: !clear))
            {
                Assert.LessOrEqual(a.at - free, 1.6f, $"nothing happens before {a.attack} at {a.at:0.0} s");
                free = a.at + Busy(a.attack);
            }
        }

        [Test]
        public void SameSeed_SameFight() => CollectionAssert.AreEqual(Fight(2, 60f, 8f, seed: 3), Fight(2, 60f, 8f, seed: 3));

        [Test]
        public void Reset_BeginsTheFightAnew()
        {
            var plan = new PowdermanPlan(1);
            plan.Next(0f, 1, 8f, true, false, 6, false);
            Assert.AreEqual(PowdermanAttack.BigOne, plan.Next(1f, 1, 8f, true, false, 6, false));
            plan.Done(PowdermanAttack.BigOne, 6f, 1);
            Assert.AreNotEqual(PowdermanAttack.BigOne, plan.Next(8f, 1, 8f, true, false, 6, false));
            plan.Reset();
            Assert.AreEqual(PowdermanAttack.None, plan.Next(9f, 1, 8f, true, false, 6, false));
            Assert.AreEqual(PowdermanAttack.BigOne, plan.Next(10f, 1, 8f, true, false, 6, false));
        }

        [Test]
        public void ARockIsBlastedAway_ButSomeAlwaysStay()
        {
            Assert.IsFalse(Kinds(Fight(0, 60f, 8f, false, true)).Contains(PowdermanAttack.Clear));
            for (int phase = 1; phase < 3; phase++)
            {
                int rocks = 6;
                for (int i = 0; i < 10; i++)
                    if (Kinds(Fight(phase, 40f, 8f, false, true, rocks, seed: i)).Contains(PowdermanAttack.Clear))
                        rocks--;
                Assert.AreEqual(PowdermanPlan.RocksKept(phase), rocks);
                Assert.GreaterOrEqual(rocks, 1);
            }
        }

        // ----- the warnings are enough -----

        [Test]
        public void EveryWarning_IsLongEnough()
        {
            Assert.LessOrEqual(PowdermanMath.StickRadius + Body, (PowdermanMath.StickWarn - React) * Walk);
            // sideways out of the row
            Assert.LessOrEqual(PowdermanMath.DrillRadius + Body, (PowdermanMath.DrillWarn - React) * Walk);
            Assert.LessOrEqual(PowdermanMath.KegRadius + Body, (PowdermanMath.KegWarn + 4f / PowdermanMath.KegSpeed - React) * Walk);
            Assert.LessOrEqual(PowdermanMath.ClearRadius + Body, (PowdermanMath.ClearWarn - React) * Walk);
            // from where he hits with the box
            Assert.LessOrEqual(PowdermanMath.SlamRadius - 2.3f, (PowdermanMath.SlamWarn - React) * Walk);
            // from his toes, once he stands still for the last moment
            Assert.Greater(PowdermanMath.FuseSeconds - React, PowdermanMath.FuseRadius / Walk);
        }

        [Test]
        public void WhoeverLeavesARing_IsNotHitByTheNextOne()
        {
            // two drill rows cross: a corner between them is free, and the next charge of a row never comes back
            Vector3 way = Vector3.forward, across = PowdermanMath.Turned(way, 90f), middle = way * 7f;
            Vector3 corner = middle + (way + across) * 2f;
            for (int i = 0; i < PowdermanMath.DrillCharges; i++)
            {
                Assert.Greater(BossMath.FlatDistance(corner, PowdermanMath.DrillPoint(Vector3.zero, way, i)), PowdermanMath.DrillRadius);
                Assert.Greater(BossMath.FlatDistance(corner, PowdermanMath.DrillPoint(PowdermanMath.CrossStart(middle, across), across, i)), PowdermanMath.DrillRadius);
            }
        }

        // ----- running in circles -----

        [Test]
        public void Arc_IsTheCircleHeRunsOn([Values(2.2f, 3f, 4.5f)] float radius, [Values(1f, -1f)] float side)
        {
            var runner = new RunnerWatch();
            float now = 0f;
            for (; now < 5f; now += 1f / 60f)
                runner.See(OnCircle(radius, side, now), now);
            Assert.Less(BossMath.FlatDistance(runner.Round(OnCircle(radius, side, now), 1.2f), OnCircle(radius, side, now + 1.2f)), 1.3f);
            Assert.IsTrue(runner.Circling);
        }

        [Test]
        public void AStraightRunner_DoesNotCircle_AndIsLed()
        {
            var runner = new RunnerWatch();
            float now = 0f;
            for (; now < 3f; now += 1f / 60f)
                runner.See(Vector3.right * (Walk * now), now);
            Assert.IsFalse(runner.Circling);
            Assert.Greater(runner.Straight(Vector3.zero, 1f).x, 2.5f);
            Assert.Greater(runner.Round(Vector3.zero, 1f).x, 3f);
        }

        static Vector3 OnCircle(float radius, float side, float now) => PowdermanMath.Turned(Vector3.forward, side * now * Walk / radius * Mathf.Rad2Deg) * radius;

        // A player who does nothing but run round a rock while the Powderman stands on the other side.
        [Test]
        public void WhoeverOnlyCirclesARock_IsHit([Values(2.2f, 2.8f, 3.6f)] float radius, [Values(1f, -1f)] float side, [Values(0, 1)] int phase)
        {
            Vector3 boss = new Vector3(0f, 0f, -6.5f);
            var runner = new RunnerWatch();
            var plan = new PowdermanPlan(11);
            var blasts = new List<(float at, Vector3 where, float radius)>();
            float busyUntil = 0f;
            PowdermanAttack attack = PowdermanAttack.None;
            var late = new List<(float at, System.Action does)>();
            int hits = 0;

            for (float now = 0f; now < 25f; now += 1f / 60f)
            {
                Vector3 player = OnCircle(radius, side, now);
                runner.See(player, now);
                foreach (var job in late.ToArray())
                    if (now >= job.at)
                    {
                        job.does();
                        late.Remove(job);
                    }
                for (int i = blasts.Count - 1; i >= 0; i--)
                    if (now >= blasts[i].at)
                    {
                        if (BossMath.FlatDistance(player, blasts[i].where) <= blasts[i].radius)
                            hits++;
                        blasts.RemoveAt(i);
                    }
                if (now < busyUntil)
                    continue;
                if (attack != PowdermanAttack.None)
                    plan.Done(attack, now, phase);
                // no rock may be blown up here: the circle alone has to be enough
                attack = plan.Next(now, phase, BossMath.FlatDistance(boss, player), false, false, 2, runner.Circling);
                if (attack == PowdermanAttack.None)
                    continue;
                busyUntil = now + Busy(attack);
                float start = now;
                if (attack == PowdermanAttack.Sticks)
                    for (int i = 0; i < PowdermanMath.Sticks; i++)
                    {
                        int n = i;
                        float at = start + i * PowdermanMath.StickGap;
                        late.Add((at, () => blasts.Add((at + PowdermanMath.StickWarn, PowdermanMath.StickTarget(n, OnCircle(radius, side, at), runner), PowdermanMath.StickRadius))));
                    }
                if (attack == PowdermanAttack.Drill)
                {
                    Vector3 way = (runner.Straight(player, PowdermanMath.DrillWarn) - boss).normalized;
                    for (int i = 0; i < PowdermanMath.DrillCharges; i++)
                        blasts.Add((start + PowdermanMath.DrillAt(0, i), PowdermanMath.DrillPoint(boss, way, i), PowdermanMath.DrillRadius));
                }
            }
            Assert.GreaterOrEqual(hits, 4, "he can be ignored by running in circles");
        }

        // ----- the big one -----

        [Test]
        public void TheBigOne_AlwaysLeavesASafePlace()
        {
            var rocks = new List<Vector3>();
            foreach (QuarryLayout.ArenaRockSpot rock in QuarryLayout.ArenaRocks)
                rocks.Add(new Vector3(rock.Position.x, 0f, rock.Position.z));
            Vector3 home = new Vector3(QuarryPlan.BossHome.x, 0f, QuarryPlan.BossHome.z);
            float walked = (PowdermanMath.HornWarn - React) * Walk;

            for (float turn = 0f; turn < 360f; turn += 15f)
                for (float far = 1f; far <= QuarryPlan.ArenaRadius; far += 2f)
                {
                    Vector3 player = home + PowdermanMath.Turned(Vector3.forward, turn) * far;
                    // all rocks stand: nobody has to take anything
                    Assert.AreEqual(0f, Best(home, player, rocks, walked), $"no rock in reach from {turn} degrees, {far} m");
                    // whichever rocks are left: never the whole blow
                    for (int a = 0; a < rocks.Count; a++)
                        Assert.LessOrEqual(Best(home, player, new List<Vector3> { rocks[a] }, walked), 0.5f, $"rock {a} alone, {turn} degrees, {far} m");
                }
            foreach (Vector3 rock in rocks)
                Assert.AreEqual(0f, Best(home, rock, new List<Vector3> { rock }, walked), "one rock is one safe place");
        }

        // The smallest share of the damage somebody can walk to.
        static float Best(Vector3 blast, Vector3 player, List<Vector3> rocks, float walked)
        {
            float best = PowdermanMath.WaveShare(blast, player, false);
            Vector3 edge = (player - blast).normalized * (PowdermanMath.WaveEdge + 0.1f) + blast;
            if (BossMath.FlatDistance(player, edge) <= walked)
                best = Mathf.Min(best, PowdermanMath.WaveShare(blast, edge, false));
            foreach (Vector3 rock in rocks)
            {
                Vector3 behind = rock + (rock - blast).normalized * 2f;
                // round the rock, not through it
                if (BossMath.FlatDistance(player, behind) + 1.5f <= walked && PowdermanMath.InShadow(blast, behind, rock, 1.15f))
                    best = 0f;
            }
            return best;
        }

        [Test]
        public void OnlyBehindTheRock_IsBehindTheRock()
        {
            Vector3 rock = Vector3.forward * 6f;
            Assert.IsTrue(PowdermanMath.InShadow(Vector3.zero, Vector3.forward * 8f, rock, 1.15f));
            Assert.IsTrue(PowdermanMath.InShadow(Vector3.zero, new Vector3(1f, 0f, 8f), rock, 1.15f));
            Assert.IsFalse(PowdermanMath.InShadow(Vector3.zero, new Vector3(2.5f, 0f, 8f), rock, 1.15f));
            Assert.IsFalse(PowdermanMath.InShadow(Vector3.zero, Vector3.forward * 4f, rock, 1.15f), "in front of it");
            Assert.IsFalse(PowdermanMath.InShadow(Vector3.zero, Vector3.back * 8f, rock, 1.15f));
        }

        // ----- keg and barrel -----

        [Test]
        public void TheKeg_BouncesTwice_AndEnds()
        {
            // a yard with walls 6 m to each side
            (float, Vector3) Box(Vector3 from, Vector3 way, float length)
            {
                float best = length;
                Vector3 face = Vector3.zero;
                foreach (Vector3 side in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                {
                    float toward = Vector3.Dot(way, side);
                    float free = toward > 0.001f ? (6f - Vector3.Dot(from, side)) / toward : float.MaxValue;
                    if (free >= best)
                        continue;
                    best = free;
                    face = -side;
                }
                return (best, face);
            }

            var way = new List<Vector3>();
            PowdermanMath.KegPath(Vector3.zero, PowdermanMath.Turned(Vector3.forward, 30f), Box, way);
            Assert.AreEqual(PowdermanMath.KegBounces + 2, way.Count);
            float whole = 0f;
            for (int i = 1; i < way.Count; i++)
            {
                whole += Vector3.Distance(way[i - 1], way[i]);
                Assert.LessOrEqual(Mathf.Max(Mathf.Abs(way[i].x), Mathf.Abs(way[i].z)), 6.01f);
            }
            Assert.LessOrEqual(whole, PowdermanMath.KegLength + 0.01f);

            PowdermanMath.KegPath(Vector3.zero, Vector3.forward, (_, _, length) => (length, Vector3.zero), way);
            Assert.AreEqual(2, way.Count);
        }

        [Test]
        public void OnlyHisBack_IsTheBarrel()
        {
            Assert.IsTrue(PowdermanMath.HitsBack(Vector3.forward, Vector3.zero, new Vector3(0.1f, 0f, -0.5f)));
            Assert.IsTrue(PowdermanMath.HitsBack(Vector3.right, Vector3.zero, new Vector3(-0.5f, 0f, 0.3f)));
            Assert.IsFalse(PowdermanMath.HitsBack(Vector3.forward, Vector3.zero, new Vector3(0.1f, 0f, 0.5f)));
            Assert.IsFalse(PowdermanMath.HitsBack(Vector3.forward, Vector3.zero, new Vector3(0.5f, 0f, 0.1f)));
            // fire and poison hit nowhere
            Assert.IsFalse(PowdermanMath.HitsBack(Vector3.forward, Vector3.zero, Vector3.zero));
        }

        // Whoever steps aside while he runs sees his back, and he stands still long enough to get away from him.
        [Test]
        public void TheShortFuse_RunsPast_WhoeverStepsAside()
        {
            Vector3 boss = Vector3.zero, way = Vector3.forward, player = new Vector3(0f, 0f, 7f);
            bool back = false;
            float distance = 0f;
            for (float t = 0f; t < PowdermanMath.FuseSeconds; t += 1f / 60f)
            {
                Vector3 to = player - boss;
                if (t < PowdermanMath.FuseSeconds - PowdermanMath.FuseLock)
                {
                    way = PowdermanMath.TurnTowards(way, to, PowdermanMath.FuseTurn / 60f);
                    boss += way * (PowdermanMath.FuseSpeed / 60f);
                    // across his way when he is near, else he waits
                    if (to.magnitude < 5f)
                        player += PowdermanMath.Turned(way, 90f) * (Walk / 60f);
                }
                else
                {
                    player += to.normalized * (Walk / 60f);
                }
                distance = BossMath.FlatDistance(boss, player);
                back |= PowdermanMath.HitsBack(way, boss, boss + (player - boss).normalized);
            }
            Assert.IsTrue(back, "his back is never to be seen");
            Assert.Greater(distance, PowdermanMath.FuseRadius);
        }
    }
}
