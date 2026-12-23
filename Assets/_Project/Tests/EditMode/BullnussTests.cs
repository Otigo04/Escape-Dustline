using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The Bullnuss without a scene: every warning is long enough, every attack has an answer, a circle round a column is no
    // hiding place, and nobody is ever thrown out of the hall.
    public class BullnussTests
    {
        // speed of the player, half the width of a body, and the time to see a warning
        const float Walk = 4f, Body = 0.45f, React = 0.35f;
        const float Step = 0.05f, Frame = 1f / 60f;
        static readonly Rect Hall = OldTownPlan.Arena;
        static readonly List<Vector3> None = new List<Vector3>();

        // how long he is busy with each attack, see BullnussBoss.Attacks
        static float Busy(BullnussAttack attack) => attack switch
        {
            BullnussAttack.Rush => BullnussMath.RushWarn + 1.2f + BullnussMath.ColumnStun,
            BullnussAttack.Nut => BullnussMath.NutWarn + 0.6f + BullnussMath.PullWarn + 1.3f,
            BullnussAttack.Carousel => BullnussMath.CarouselWarn + BullnussMath.CarouselSeconds + 0.7f,
            BullnussAttack.Nutcracker => BullnussMath.CrackerWarn + 1f,
            BullnussAttack.HardShell => BullnussMath.ShellClose + BullnussMath.ShellSeconds + 0.45f,
            BullnussAttack.Bell => 2f + BullnussMath.BellWarn + 3 * BullnussMath.BellGap + 0.6f,
            BullnussAttack.Doorman => BullnussMath.DoormanWarn + BullnussMath.DoormanHold + 0.9f,
            BullnussAttack.Stampede => 5f + BullnussMath.LongStun,
            _ => 2.3f
        };

        static List<(float at, BullnussAttack attack)> Fight(int phase, float seconds, float distance, bool circling = false, bool hidden = false, bool shells = true, int seed = 7)
        {
            var plan = new BullnussPlan(seed);
            var done = new List<(float, BullnussAttack)>();
            for (float now = 0f; now < seconds; now += Step)
            {
                BullnussAttack next = plan.Next(now, phase, new BullnussSight { Distance = distance, Circling = circling, Hidden = hidden, Shells = shells });
                if (next == BullnussAttack.None)
                    continue;
                done.Add((now, next));
                now += Busy(next);
                plan.Done(next, now, phase);
                if (next == BullnussAttack.ShellShot)
                    shells = false;
            }
            return done;
        }

        static HashSet<BullnussAttack> Kinds(int phase, params float[] distances)
        {
            var kinds = new HashSet<BullnussAttack>();
            foreach (float distance in distances)
                for (int seed = 0; seed < 6; seed++)
                    foreach (var a in Fight(phase, 120f, distance, seed: seed))
                        kinds.Add(a.attack);
            return kinds;
        }

        static Vector3 On(float degrees, float metres) => PowdermanMath.Turned(Vector3.forward, degrees) * metres;

        // ----- the plan -----

        [Test]
        public void Phases_BeginAt65And30()
        {
            Assert.AreEqual(0, BossMath.PhaseFor(0.66f, BullnussPlan.Phases));
            Assert.AreEqual(1, BossMath.PhaseFor(0.65f, BullnussPlan.Phases));
            Assert.AreEqual(2, BossMath.PhaseFor(0.3f, BullnussPlan.Phases));
        }

        [Test]
        public void HeOpensWithTheRush() => Assert.AreEqual(BullnussAttack.Rush, Fight(0, 5f, 9f)[0].attack);

        [Test]
        public void EveryPhase_BringsItsAttacks()
        {
            HashSet<BullnussAttack> first = Kinds(0, 2f, 7f), second = Kinds(1, 2f, 7f), third = Kinds(2, 2f, 7f);
            Assert.AreEqual(5, first.Count);
            Assert.IsFalse(first.Contains(BullnussAttack.Bell) || first.Contains(BullnussAttack.Doorman));
            Assert.IsTrue(second.Contains(BullnussAttack.Bell) && second.Contains(BullnussAttack.Doorman));
            Assert.IsFalse(second.Contains(BullnussAttack.Stampede) || second.Contains(BullnussAttack.ShellShot));
            Assert.IsTrue(third.Contains(BullnussAttack.Stampede) && third.Contains(BullnussAttack.ShellShot));
            Assert.IsFalse(third.Contains(BullnussAttack.HardShell), "he shot his shells away");
        }

        [Test]
        public void NothingComesTwiceInARow_AndHeKeepsAtIt([Values(0, 1, 2)] int phase, [Values(1.5f, 4f, 9f, 14f)] float distance, [Values(false, true)] bool circling)
        {
            for (int seed = 0; seed < 10; seed++)
            {
                List<(float at, BullnussAttack attack)> fight = Fight(phase, 180f, distance, circling, seed: seed);
                for (int i = 1; i < fight.Count; i++)
                {
                    Assert.AreNotEqual(fight[i - 1].attack, fight[i].attack);
                    float idle = fight[i].at - fight[i - 1].at - Busy(fight[i - 1].attack);
                    Assert.Less(idle, 6.5f, $"nothing for {idle} s after {fight[i - 1].attack}");
                }
            }
        }

        [Test]
        public void ShellShot_ComesOnce()
        {
            int times = 0;
            foreach (var a in Fight(2, 300f, 7f))
                times += a.attack == BullnussAttack.ShellShot ? 1 : 0;
            Assert.AreEqual(1, times);
        }

        [Test]
        public void Reset_BeginsFromTheStart()
        {
            var plan = new BullnussPlan(1);
            var sight = new BullnussSight { Distance = 8f, Shells = true };
            plan.Next(0f, 0, sight);
            plan.Done(BullnussAttack.Rush, 5f, 0);
            plan.Reset();
            plan.Next(6f, 0, sight);
            Assert.AreEqual(BullnussAttack.Rush, plan.Next(8f, 0, sight));
        }

        // ----- the rush -----

        [Test]
        public void Rush_CanBeWalkedOutOf_AfterTheLaneLiesStill()
        {
            Assert.Less(BullnussMath.RushHalf + 0.05f, Walk * BullnussMath.RushLock + 0.0001f);
            // and with the whole warning, whoever sees it late still makes it
            Assert.Less(BullnussMath.RushHalf, Walk * (BullnussMath.RushWarn - React));
        }

        [Test]
        public void Rush_IntoAColumn_BreaksIt()
        {
            RushEnd end = BullnussMath.Rush(Hall, new Vector3(-10f, 0f, 58f), Vector3.back, 20f, 3.6f, OldTownPlan.Columns);
            Assert.AreEqual(RushStop.Column, end.Stop);
            Assert.AreEqual(OldTownPlan.Columns[0], OldTownPlan.Columns[end.Column]);
            Assert.AreEqual(5f - BullnussMath.ColumnTouch, end.Metres, 0.01f);
        }

        [Test]
        public void Rush_TakesTheNearestColumn_AndMissesTheOneBeside()
        {
            var two = new List<Vector3> { new Vector3(0f, 0f, 68f), new Vector3(0.3f, 0f, 55f) };
            Assert.AreEqual(1, BullnussMath.Rush(Hall, new Vector3(0f, 0f, 48f), Vector3.forward, 20f, 99f, two).Column);
            RushEnd past = BullnussMath.Rush(Hall, new Vector3(-4f, 0f, 48f), Vector3.forward, 20f, 99f, two);
            Assert.AreEqual(RushStop.Open, past.Stop);
            Assert.AreEqual(20f, past.Metres);
        }

        [Test]
        public void EveryRush_EndsInsideTheHall()
        {
            for (int d = 0; d < 360; d += 5)
                for (float x = Hall.xMin + 1.2f; x < Hall.xMax - 1f; x += 3f)
                    for (float z = Hall.yMin + 1.2f; z < Hall.yMax - 1f; z += 3f)
                    {
                        var from = new Vector3(x, 0f, z);
                        RushEnd end = BullnussMath.Rush(Hall, from, On(d, 1f), BullnussMath.RushEndless, 999f, OldTownPlan.Columns);
                        Assert.AreNotEqual(RushStop.Open, end.Stop, "the last one of the stampede always ends at something");
                        Assert.IsTrue(BullnussMath.Inside(Hall, from + On(d, end.Metres), 0.9f));
                    }
        }

        [Test]
        public void Daze_ColumnLong_WallHalf_OnlyWithoutColumns()
        {
            Assert.AreEqual(3.5f, BullnussMath.Daze(RushStop.Column, 5, false));
            Assert.AreEqual(0f, BullnussMath.Daze(RushStop.Wall, 3, false));
            Assert.AreEqual(1.75f, BullnussMath.Daze(RushStop.Wall, 0, false));
            Assert.AreEqual(0f, BullnussMath.Daze(RushStop.Open, 0, false));
            Assert.AreEqual(BullnussMath.LongStun, BullnussMath.Daze(RushStop.Wall, 6, true));
        }

        [Test]
        public void DazeClip_EndsWithTheDaze_AndSkipsWholeBreaths([Values(BullnussMath.ColumnStun, BullnussMath.WallStun, BullnussMath.LongStun)] float seconds)
        {
            Assert.AreEqual(BullnussMath.LongStun, BullnussMath.DazeClip(seconds, seconds), 0.0001f);
            float skipped = (BullnussMath.LongStun - seconds) / BullnussMath.DazeBreath;
            Assert.AreEqual(Mathf.Round(skipped), skipped, 0.0001f);
        }

        [Test]
        public void Stones_LeaveTheOtherSideOfTheLane()
        {
            Assert.Greater(BullnussMath.StoneWarn, BullnussMath.StampedeWarn);
            for (int i = 0; i < BullnussMath.Stones; i++)
                for (float r = 0f; r <= 1f; r += 0.25f)
                    Assert.Greater(BullnussMath.StoneSpot(i, Vector3.zero, Vector3.forward, 1f, r).x - BullnussMath.StoneRadius, BullnussMath.RushHalf);
            // out of the ring as well
            Assert.Less(BullnussMath.StoneRadius, Walk * (BullnussMath.StoneWarn - React));
        }

        // ----- the nut -----

        [Test]
        public void Nut_BothWays_CanBeWalkedOutOf()
        {
            Assert.Less(BullnussMath.NutHalf, Walk * BullnussMath.NutLock);
            Assert.Less(BullnussMath.NutHalf, Walk * (BullnussMath.PullWarn - React));
        }

        [Test]
        public void Pull_GoesThroughThePlayer_AndHome()
        {
            var corners = new List<Vector3>();
            Vector3 nut = new Vector3(0f, 0f, 14f), player = new Vector3(3f, 0f, 9f);
            BullnussMath.PullPath(nut, player, Vector3.zero, None, corners);
            Assert.AreEqual(3, corners.Count);
            Assert.Less(BullnussMath.ToSegment(player, corners[0], corners[1]), 0.01f);
            Assert.AreEqual(Vector3.zero, BullnussMath.Along(corners, BullnussMath.Length(corners) + 1f));
            // a column in between: straight home
            BullnussMath.PullPath(nut, player, Vector3.zero, new List<Vector3> { new Vector3(1.5f, 0f, 11.5f) }, corners);
            Assert.AreEqual(2, corners.Count);
        }

        // ----- the carousel -----

        [Test]
        public void Carousel_IsSafeUnderTheChain_AndFarOut()
        {
            for (float age = 0f; age < BullnussMath.CarouselSeconds; age += 0.05f)
            {
                float chain = BullnussMath.Chain(age);
                Assert.LessOrEqual(chain + BullnussMath.CarouselNut, BullnussMath.CarouselOuter + 0.001f);
                for (int d = 0; d < 360; d += 15)
                {
                    Assert.IsFalse(BullnussMath.CarouselHits(Vector3.zero, 0f, 360f, chain, On(d, BullnussMath.CarouselInner - 0.05f)));
                    Assert.IsFalse(BullnussMath.CarouselHits(Vector3.zero, 0f, 360f, chain, On(d, BullnussMath.CarouselOuter + 0.05f)));
                    Assert.IsTrue(BullnussMath.CarouselHits(Vector3.zero, 0f, 360f, chain, On(d, 6f)));
                }
            }
            // from the worst place out or in before it starts
            float middle = (BullnussMath.CarouselOuter - BullnussMath.CarouselInner) * 0.5f;
            Assert.Less(middle, Walk * (BullnussMath.CarouselWarn - React) + 0.3f * Walk);
        }

        [Test]
        public void Carousel_MissesNobody_WhateverTheFrameRate([Values(15, 30, 60)] int rate)
        {
            for (int d = 0; d < 360; d += 7)
            {
                bool hit = false;
                for (float a = 0f; a < 360f; a += BullnussMath.CarouselTurn / rate)
                    hit |= BullnussMath.CarouselHits(Vector3.zero, a, a + BullnussMath.CarouselTurn / rate, 8f, On(d, 7f));
                Assert.IsTrue(hit);
            }
        }

        // ----- the nutcracker -----

        [Test]
        public void Landing_CanBeLeft_AndLiesBesideTheColumns()
        {
            Assert.Less(BullnussMath.CrackerRadius, Walk * (BullnussMath.CrackerWarn - React));
            for (float x = Hall.xMin - 2f; x <= Hall.xMax + 2f; x += 0.7f)
                for (float z = Hall.yMin - 2f; z <= Hall.yMax + 2f; z += 0.7f)
                {
                    Vector3 at = BullnussMath.Landing(Hall, new Vector3(x, 0f, z), OldTownPlan.Columns);
                    Assert.IsTrue(BullnussMath.Inside(Hall, at, 1.5f));
                    foreach (Vector3 column in OldTownPlan.Columns)
                        Assert.Greater(BossMath.FlatDistance(at, column), 2f);
                }
        }

        [Test]
        public void Cracks_LeaveRoomBetweenThem()
        {
            // on the edge of the shock wave the gap between two cracks is wide enough to stand in
            float gap = 2f * BullnussMath.CrackerRadius * Mathf.Sin(180f / BullnussMath.Cracks * Mathf.Deg2Rad) - 2f * BullnussMath.CrackHalf;
            Assert.Greater(gap, 4f * Body);
            Assert.Less(BullnussMath.CrackHalf, Walk * (BullnussMath.CrackWarn - React));
            Assert.AreEqual(0f, PowdermanMath.SignedAngle(Vector3.right, BullnussMath.CrackWay(Vector3.right, 0)), 0.01f);
        }

        // Whoever runs in circles round a column is hit by the leap: it comes down where the circle leads.
        [Test]
        public void CirclingAColumn_IsNotSafe([Values(1.6f, 2f, 2.6f, 3.4f)] float radius, [Values(1f, -1f)] float side)
        {
            var runner = new RunnerWatch();
            Vector3 column = OldTownPlan.Columns[1];
            float turn = Walk / radius * Mathf.Rad2Deg * side, now = 0f;
            Vector3 At(float t) => column + On(turn * t, radius);
            float before = 0f;
            for (; now < 8f; now += Frame)
            {
                runner.See(At(now), now);
                if (runner.Circling && before == 0f)
                    before = now;
            }
            Assert.IsTrue(runner.Circling);
            Assert.Less(before, 5f);

            Vector3 landing = BullnussMath.Landing(Hall, runner.Round(At(now), BullnussMath.CrackerLead), OldTownPlan.Columns);
            Assert.Less(BossMath.FlatDistance(landing, At(now + BullnussMath.CrackerWarn)), BullnussMath.CrackerRadius);
        }

        [Test]
        public void WhoeverCircles_IsNotRushed_ButGetsWhatDoesNotCareAboutColumns()
        {
            int cracker = 0;
            foreach (var a in Fight(0, 60f, 5f, circling: true, hidden: true))
            {
                Assert.AreNotEqual(BullnussAttack.Rush, a.attack);
                Assert.AreNotEqual(BullnussAttack.HardShell, a.attack);
                cracker += a.attack == BullnussAttack.Nutcracker ? 1 : 0;
            }
            Assert.GreaterOrEqual(cracker, 4);
        }

        // ----- the shell -----

        [Test]
        public void Shell_StopsTheFront_NotTheBack()
        {
            Assert.IsTrue(BullnussMath.ShellStops(Vector3.forward, On(0f, 5f)));
            Assert.IsTrue(BullnussMath.ShellStops(Vector3.forward, On(70f, 5f)));
            Assert.IsFalse(BullnussMath.ShellStops(Vector3.forward, On(100f, 5f)));
            Assert.IsFalse(BullnussMath.ShellStops(Vector3.forward, On(180f, 5f)));
        }

        // Whoever keeps walking round him close by is faster than he turns.
        [Test]
        public void Shell_CanBeWalkedRound()
        {
            const float close = 3.5f;
            float facing = 0f, at = 0f, open = 0f;
            for (float t = 0f; t < BullnussMath.ShellSeconds; t += Frame)
            {
                at += Walk / close * Mathf.Rad2Deg * Frame;
                facing = Mathf.MoveTowardsAngle(facing, at, BullnussMath.ShellTurn * Frame);
                open += Mathf.Abs(Mathf.DeltaAngle(facing, at)) > BullnussMath.ShellHalfAngle ? Frame : 0f;
            }
            Assert.Greater(open, 1f);
        }

        [Test]
        public void Bounce_GoesBack_AndNeverOnIntoHim()
        {
            Vector3 back = BullnussMath.Bounce(Vector3.back, Vector3.zero, Vector3.forward);
            Assert.AreEqual(0f, Vector3.Angle(Vector3.forward, back), 0.1f);
            for (int d = -80; d <= 80; d += 5)
                Assert.GreaterOrEqual(Vector3.Dot(BullnussMath.Bounce(Vector3.back, Vector3.zero, On(d, 1f)), On(d, 1f)), -0.001f);
        }

        // ----- the bell -----

        // Somebody who sees the gap and walks to it, from anywhere in the hall, is not hit once.
        [Test]
        public void SoundRings_CanAllBeWalkedThrough()
        {
            var random = new System.Random(3);
            Vector3 bell = OldTownPlan.FallenBell;
            for (float x = Hall.xMin + 1f; x < 11f; x += 3f)
                for (float z = Hall.yMin + 1f; z < Hall.yMax; z += 3f)
                    for (int n = 0; n < 6; n++)
                    {
                        var gaps = new float[BullnussMath.BellRings];
                        BullnussMath.Gaps(Hall, bell, BullnussMath.Bearing(bell, new Vector3(x, 0f, z)), random, gaps);
                        Assert.IsTrue(Survives(bell, new Vector3(x, 0f, z), gaps), $"from {x}, {z}: {string.Join(", ", gaps)}");
                    }
        }

        static bool Survives(Vector3 bell, Vector3 at, float[] gaps)
        {
            var radius = new float[gaps.Length];
            for (float t = 0f; t < BullnussMath.BellWarn + gaps.Length * BullnussMath.BellGap + 7f; t += Frame)
            {
                int next = -1;
                for (int i = 0; i < gaps.Length; i++)
                {
                    float struck = BullnussMath.BellWarn + i * BullnussMath.BellGap, before = radius[i];
                    if (t >= struck)
                    {
                        radius[i] += BullnussMath.RingSpeed * Frame;
                        if (BullnussMath.RingHits(bell, gaps[i], before, radius[i], at))
                            return false;
                    }
                    // the gap is shown before the blow
                    bool shown = t >= (i == 0 ? React : struck - BullnussMath.BellGap + React);
                    if (next < 0 && shown && radius[i] < BossMath.FlatDistance(bell, at))
                        next = i;
                }
                if (next < 0)
                    continue;
                Vector3 way = Nearest(bell, at, gaps[next]) - at;
                way.y = 0f;
                at = BullnussMath.Clamp(Hall, at + Vector3.ClampMagnitude(way, Walk * Frame), Body);
            }
            return true;
        }

        // The nearest place well inside the gap.
        static Vector3 Nearest(Vector3 bell, Vector3 at, float gap)
        {
            Vector3 best = at;
            float least = float.MaxValue;
            for (float a = -BullnussMath.GapHalf + 20f; a <= BullnussMath.GapHalf - 20f; a += 3f)
                for (float r = 3f; r < 34f; r += 1f)
                {
                    Vector3 p = bell + On(gap + a, r);
                    float far = BossMath.FlatDistance(p, at);
                    if (far >= least || !BullnussMath.Inside(Hall, p, Body))
                        continue;
                    least = far;
                    best = p;
                }
            return best;
        }

        [Test]
        public void SoundRing_HitsOnce_AndNotInTheGap()
        {
            Assert.IsTrue(BullnussMath.RingHits(Vector3.zero, 0f, 4.9f, 5.1f, On(90f, 5f)));
            Assert.IsFalse(BullnussMath.RingHits(Vector3.zero, 0f, 5.1f, 5.3f, On(90f, 5f)));
            Assert.IsFalse(BullnussMath.RingHits(Vector3.zero, 0f, 4.9f, 5.1f, On(20f, 5f)));
            Assert.IsFalse(BullnussMath.RingHits(Vector3.zero, 350f, 4.9f, 5.1f, On(10f, 5f)), "the gap goes over north");
        }

        // ----- nobody leaves the hall -----

        [Test]
        public void Toss_EndsInTheHall_AndBeforeAnythingSolid()
        {
            for (int d = 0; d < 360; d += 10)
                for (float x = Hall.xMin; x <= Hall.xMax; x += 2f)
                    for (float z = Hall.yMin; z <= Hall.yMax; z += 2f)
                    {
                        var from = new Vector3(x, 0f, z);
                        Vector3 way = BullnussMath.Toss(Hall, from, On(d, 1f), w => 5f);
                        Assert.LessOrEqual(way.magnitude, 5f);
                        if (way != Vector3.zero)
                            Assert.IsTrue(BullnussMath.Inside(Hall, from + way, -0.01f));
                    }
            Assert.AreEqual(Vector3.zero, BullnussMath.Toss(Hall, new Vector3(0f, 0f, 60f), Vector3.forward, w => 1f), "walls all round: he only lets go");
            Assert.Greater(BullnussMath.Toss(Hall, new Vector3(0f, 0f, 60f), Vector3.right, w => 99f).x, 9f);
        }

        [Test]
        public void Shove_EndsInTheHall()
        {
            for (int d = 0; d < 360; d += 10)
                for (float x = Hall.xMin; x <= Hall.xMax; x += 2f)
                {
                    var at = new Vector3(x, 0f, 60f);
                    float speed = BullnussMath.Shove(Hall, at, On(d, 1f), 14f);
                    Assert.IsTrue(BullnussMath.Inside(Hall, at + On(d, speed / BullnussMath.Brake), -0.001f));
                }
        }

        [Test]
        public void Toss_NeverKills()
        {
            Assert.AreEqual(35f, BullnussMath.NotTheLast(35f, 100f, 1f));
            Assert.AreEqual(19f, BullnussMath.NotTheLast(35f, 20f, 1f));
            Assert.AreEqual(38f, BullnussMath.NotTheLast(40f, 20f, 0.5f));
            Assert.AreEqual(0f, BullnussMath.NotTheLast(35f, 1f, 1f));
            // out of the cone while he reaches out
            Assert.Less(BullnussMath.DoormanReach - 1f, Walk * (BullnussMath.DoormanWarn - React));
        }

        [Test]
        public void Splinters_LeaveGaps_AndTheSecondVolleyFillsThem()
        {
            Vector3 a = BullnussMath.Splinter(Vector3.forward, 0, 3), b = BullnussMath.Splinter(Vector3.forward, 0, 4), c = BullnussMath.Splinter(Vector3.forward, 1, 3);
            Assert.AreEqual(Vector3.Angle(a, c), Vector3.Angle(c, b), 0.1f);
            // at five metres one stands between two of them
            Assert.Greater((a * 5f - b * 5f).magnitude, 2f * (BullnussMath.SplinterRadius + 0.35f));
        }

        [Test]
        public void Field_IsTheHall_OrASquareElsewhere()
        {
            Assert.AreEqual(OldTownPlan.Arena, BullnussMath.Field(OldTownPlan.BossHome));
            Assert.IsTrue(BullnussMath.Inside(BullnussMath.Field(new Vector3(200f, 0f, 200f)), new Vector3(210f, 0f, 190f)));
        }
    }
}
