using System.Collections.Generic;
using Dustline.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The decisions of the Reaper without a scene: which attack when, the way of the sickle, the trail in the wheat.
    public class ReaperTests
    {
        const float Far = 7f, Near = 2f;

        static ReaperAttack Next(ReaperPlan plan, float now, int phase, float distance = Far, bool clear = true, bool wheat = true, float ring = 1f) =>
            plan.Next(now, phase, distance, clear, wheat, ring);

        // Seconds, attack: what he does while nothing around him changes. Every attack takes this long.
        static List<(float at, ReaperAttack attack)> Fight(int phase, float seconds, float distance, bool wheat, float ring = 1f, float takes = 2f, bool furious = false)
        {
            var plan = new ReaperPlan { Furious = furious };
            var done = new List<(float, ReaperAttack)>();
            for (float now = 0f; now < seconds; now += 0.1f)
            {
                ReaperAttack next = Next(plan, now, phase, distance, true, wheat, ring);
                if (next == ReaperAttack.None)
                    continue;
                done.Add((now, next));
                now += takes;
                plan.Done(next, now);
            }
            return done;
        }

        [Test]
        public void Phases_BeginAt65And30()
        {
            Assert.AreEqual(0, BossMath.PhaseFor(0.66f, ReaperPlan.Phases));
            Assert.AreEqual(1, BossMath.PhaseFor(0.65f, ReaperPlan.Phases));
            Assert.AreEqual(1, BossMath.PhaseFor(0.31f, ReaperPlan.Phases));
            Assert.AreEqual(2, BossMath.PhaseFor(0.3f, ReaperPlan.Phases));
        }

        [Test]
        public void FirstPhase_NoWheatNoHandsNoFire([Values(Near, Far)] float distance)
        {
            List<(float, ReaperAttack attack)> fight = Fight(0, 90f, distance, true);
            Assert.IsNotEmpty(fight);
            if (distance == Near)
                Assert.IsTrue(fight.TrueForAll(a => a.attack == ReaperAttack.Sweep));
            else
                Assert.IsTrue(fight.TrueForAll(a => a.attack == ReaperAttack.Sickle || a.attack == ReaperAttack.Rows));
        }

        [Test]
        public void Rows_ReachThePlayerBehindCover([Values(0, 1, 2)] int phase)
        {
            var plan = new ReaperPlan();
            var seen = new List<ReaperAttack>();
            for (float now = 0f; now < 60f; now += 0.1f)
            {
                ReaperAttack next = Next(plan, now, phase, Far, clear: false, wheat: false);
                if (next == ReaperAttack.None)
                    continue;
                seen.Add(next);
                now += 2f;
                plan.Done(next, now);
            }
            Assert.IsFalse(seen.Contains(ReaperAttack.Sickle));
            Assert.GreaterOrEqual(seen.FindAll(a => a == ReaperAttack.Rows).Count, 5);
        }

        [Test]
        public void Furious_AttacksMoreOften_FromTheSecondPhaseOn([Values(1, 2)] int phase)
        {
            Assert.AreEqual(Fight(0, 90f, Far, false).Count, Fight(0, 90f, Far, false, furious: true).Count);
            Assert.Greater(Fight(phase, 90f, Far, false, takes: 1f, furious: true).Count, Fight(phase, 90f, Far, false, takes: 1f).Count);
        }

        [Test]
        public void Hands_GetUpOnceInEachLaterPhase()
        {
            Assert.IsFalse(Fight(0, 90f, Far, true).Exists(a => a.attack == ReaperAttack.Hands));
            Assert.AreEqual(1, Fight(1, 90f, Far, true).FindAll(a => a.attack == ReaperAttack.Hands).Count);

            var plan = new ReaperPlan();
            Assert.AreEqual(ReaperAttack.Hands, Next(plan, 0f, 1));
            // thrown over by a blast before anybody got up: he calls again
            plan.HandsBroken(0.2f);
            Assert.AreNotEqual(ReaperAttack.Hands, Next(plan, 1.5f, 1));
            Assert.AreEqual(ReaperAttack.Hands, Next(plan, 3f, 1));
            plan.Done(ReaperAttack.Hands, 4f);
            Assert.AreEqual(ReaperAttack.Harvest, Next(plan, 10f, 2));
            plan.Done(ReaperAttack.Harvest, 12f);
            Assert.AreEqual(ReaperAttack.Hands, Next(plan, 14f, 2), "the last phase has its own");
        }

        [Test]
        public void EveryPhase_IsHarderThanTheOneBefore()
        {
            for (int phase = 1; phase < 3; phase++)
            {
                Assert.Less(ReaperPlan.Breather(phase), ReaperPlan.Breather(phase - 1));
                Assert.Greater(ReaperPlan.Pace(phase), ReaperPlan.Pace(phase - 1));
                Assert.Greater(ReaperPlan.SicklesIn(phase), ReaperPlan.SicklesIn(phase - 1));
                Assert.Greater(ReaperPlan.LeapsIn(phase), ReaperPlan.LeapsIn(phase - 1));
                Assert.Greater(ReaperPlan.HandsIn(phase), ReaperPlan.HandsIn(phase - 1));
                Assert.GreaterOrEqual(ReaperPlan.SweepsIn(phase), ReaperPlan.SweepsIn(phase - 1));
            }
            Assert.GreaterOrEqual(ReaperPlan.SweepsIn(0), 2, "one step back must not be the whole answer");
        }

        // Every set leaves room to stand in, and the next set takes exactly that room.
        [Test]
        public void Rows_LeaveRoom_AndTheNextSetTakesIt()
        {
            const float body = 0.4f;
            for (int i = 0; i < ReaperMath.RowsOf(0) - 1; i++)
            {
                float gap = (ReaperMath.RowAngle(0, i) + ReaperMath.RowAngle(0, i + 1)) * 0.5f;
                bool taken = false;
                for (int k = 0; k < ReaperMath.RowsOf(1); k++)
                    taken |= Mathf.Abs(ReaperMath.RowAngle(1, k) - gap) < 0.01f;
                Assert.IsTrue(taken, "gap at " + gap);
                Vector3 stand = Quaternion.Euler(0f, gap, 0f) * Vector3.forward * 5f;
                for (int k = 0; k < ReaperMath.RowsOf(0); k++)
                    Assert.IsFalse(BossMath.InLane(Vector3.zero, Quaternion.Euler(0f, ReaperMath.RowAngle(0, k), 0f) * Vector3.forward, stand, ReaperMath.RowLength, ReaperMath.RowWidth * 0.5f + body));
            }
        }

        [Test]
        public void Lead_FollowsTheRunner_ButNotForever()
        {
            Assert.AreEqual(new Vector3(3f, 0f, 5f), ReaperMath.Lead(new Vector3(0f, 0f, 5f), Vector3.right * 4f, 0.75f));
            Assert.AreEqual(ReaperMath.LongestLead, ReaperMath.Lead(Vector3.zero, Vector3.right * 40f, 1f).magnitude, 0.001f);
            Assert.AreEqual(Vector3.zero, ReaperMath.Lead(Vector3.zero, Vector3.zero, 1f));
        }

        [Test]
        public void NoStalk_WithoutWheat([Values(0, 1, 2)] int phase, [Values(Near, Far)] float distance)
        {
            Assert.IsFalse(Fight(phase, 120f, distance, false).Exists(a => a.attack == ReaperAttack.Stalk));
        }

        [Test]
        public void Stalks_FromTheSecondPhase_NeverTwiceInARow()
        {
            List<(float at, ReaperAttack attack)> fight = Fight(1, 120f, Far, true);
            Assert.IsTrue(fight.Exists(a => a.attack == ReaperAttack.Stalk));
            for (int i = 1; i < fight.Count; i++)
                Assert.IsFalse(fight[i].attack == ReaperAttack.Stalk && fight[i - 1].attack == ReaperAttack.Stalk);
        }

        [Test]
        public void EveryAttack_IsFollowedByABreather([Values(0, 1, 2)] int phase, [Values(Near, Far)] float distance)
        {
            const float takes = 2f;
            List<(float at, ReaperAttack attack)> fight = Fight(phase, 120f, distance, true, 1f, takes);
            for (int i = 1; i < fight.Count; i++)
                Assert.GreaterOrEqual(fight[i].at, fight[i - 1].at + takes + ReaperPlan.Breather(phase) - 0.01f, $"{fight[i - 1].attack} to {fight[i].attack}");
        }

        [Test]
        public void Harvest_ComesFirstInTheLastPhase_AndTwiceAtMost()
        {
            List<(float, ReaperAttack attack)> fight = Fight(2, 200f, Far, true);
            Assert.AreEqual(ReaperAttack.Harvest, fight[0].attack);
            Assert.AreEqual(ReaperPlan.HarvestsAtMost, fight.FindAll(a => a.attack == ReaperAttack.Harvest).Count);
            // the ring is mostly gone: the rest of it stays
            fight = Fight(2, 200f, Far, true, ReaperPlan.HarvestNeeds - 0.1f);
            Assert.AreEqual(1, fight.FindAll(a => a.attack == ReaperAttack.Harvest).Count);
        }

        [Test]
        public void NoSickle_ThroughAWall()
        {
            var plan = new ReaperPlan();
            // before the first rows are due
            Next(plan, 0f, 0);
            Assert.AreEqual(ReaperAttack.None, Next(plan, 4f, 0, Far, clear: false));
            Assert.AreEqual(ReaperAttack.Sickle, Next(plan, 4f, 0, Far, clear: true));
        }

        [Test]
        public void Sickle_FliesOutAndBack()
        {
            const float length = 11f;
            float all = ReaperMath.SickleSeconds(length);
            Assert.AreEqual(0f, ReaperMath.SickleAt(0f, length));
            Assert.AreEqual(length, ReaperMath.SickleAt(all * 0.5f, length), 0.001f);
            Assert.AreEqual(0f, ReaperMath.SickleAt(all, length), 0.001f);
            Assert.IsFalse(ReaperMath.SickleReturns(all * 0.4f, length));
            Assert.IsTrue(ReaperMath.SickleReturns(all * 0.6f, length));
        }

        [Test]
        public void Trail_StaysInTheWheat()
        {
            // a ring of wheat, he goes round it to the other side
            bool Tall(Vector3 p)
            {
                float r = new Vector2(p.x, p.z).magnitude;
                return r > 13f && r < 24f;
            }
            var at = new Vector3(18f, 0f, 0f);
            var goal = new Vector3(-10f, 0f, 9f);
            float before = Vector3.Distance(at, goal);
            for (int i = 0; i < 150; i++)
            {
                at += ReaperMath.Steer(at, goal, Tall, 1.6f) * 0.25f;
                Assert.IsTrue(Tall(at), $"out of the wheat at {at}");
            }
            Assert.Less(Vector3.Distance(at, goal), before - 8f);
            Assert.AreEqual(Vector3.zero, ReaperMath.Steer(at, goal, p => false, 1.6f));
        }

        [Test]
        public void FindWheat_OnlyWhereItIsDeepEnough()
        {
            Assert.IsFalse(ReaperMath.FindWheat(Vector3.zero, p => false, 14f, out _));
            // one lonely row hides nobody
            Assert.IsFalse(ReaperMath.FindWheat(Vector3.zero, p => Mathf.Abs(p.x - 6f) < 0.3f, 14f, out _));
            Assert.IsTrue(ReaperMath.FindWheat(Vector3.zero, p => p.x > 6f, 14f, out Vector3 spot));
            Assert.Less(spot.magnitude, 9.1f);
            Assert.IsFalse(ReaperMath.FindWheat(Vector3.zero, p => p.x > 20f, 14f, out _));
        }

        [Test]
        public void FindWheat_TakesAnotherPlace_WhenTheWayIsBlocked()
        {
            bool Tall(Vector3 p) => new Vector2(p.x, p.z).magnitude > 6f;
            Assert.IsTrue(ReaperMath.FindWheat(Vector3.zero, Tall, 14f, out Vector3 first));
            Assert.IsTrue(ReaperMath.FindWheat(Vector3.zero, Tall, 14f, out Vector3 other, p => Vector3.Angle(p, first) > 40f));
            Assert.Greater(Vector3.Angle(first, other), 40f);
            Assert.IsFalse(ReaperMath.FindWheat(Vector3.zero, Tall, 14f, out _, p => false));
        }

        [Test]
        public void Harvest_BrokenOff_DoesNotCount()
        {
            var plan = new ReaperPlan();
            Assert.AreEqual(ReaperAttack.Harvest, Next(plan, 0f, 2));
            plan.HarvestBroken(1f);
            Assert.AreNotEqual(ReaperAttack.Harvest, Next(plan, 1f + ReaperPlan.HarvestRetry - 0.1f, 2));
            // even without a ring: the first real one is still to come
            Assert.AreEqual(ReaperAttack.Harvest, Next(plan, 1f + ReaperPlan.HarvestRetry, 2, ring: 0f));
        }

        [Test]
        public void Fire_TakesOneSideOfTheRing()
        {
            var home = new Vector3(58f, 0f, 58f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 at = ReaperMath.RingPoint(home, Vector3.right, 18.5f, i, 5, 100f);
                Assert.AreEqual(18.5f, Vector3.Distance(home, at), 0.01f);
                Assert.Greater(at.x, home.x, "the other side is left alone");
            }
        }
    }
}
