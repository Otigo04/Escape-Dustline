using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The decisions of the Switchman without a scene: the lantern never lies, the last train keeps its order, and every
    // warning is long enough to walk away from.
    public class SwitchmanTests
    {
        const float Far = 8f, Near = 2f;
        // speed of the player, and half the width of a body
        const float Walk = 4f, Body = 0.45f;
        // to see a warning and to react
        const float React = 0.35f;

        // What he does while nothing around him changes. Every attack takes this long.
        static List<(float at, SwitchmanAttack attack)> Fight(int phase, float seconds, float distance, bool clear = true, bool turntable = true, float takes = 2f)
        {
            var plan = new SwitchmanPlan();
            var done = new List<(float, SwitchmanAttack)>();
            for (float now = 0f; now < seconds; now += 0.1f)
            {
                SwitchmanAttack next = plan.Next(now, phase, distance, clear, turntable);
                if (next == SwitchmanAttack.None)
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
            Assert.AreEqual(0, BossMath.PhaseFor(0.66f, SwitchmanPlan.Phases));
            Assert.AreEqual(1, BossMath.PhaseFor(0.65f, SwitchmanPlan.Phases));
            Assert.AreEqual(1, BossMath.PhaseFor(0.31f, SwitchmanPlan.Phases));
            Assert.AreEqual(2, BossMath.PhaseFor(0.3f, SwitchmanPlan.Phases));
        }

        [Test]
        public void Lantern_IsGreenOnlyForTheLever()
        {
            foreach (SwitchmanAttack attack in System.Enum.GetValues(typeof(SwitchmanAttack)))
                Assert.AreEqual(attack == SwitchmanAttack.None ? LanternSignal.Off : attack == SwitchmanAttack.Lever ? LanternSignal.Green : LanternSignal.Red,
                    SwitchmanPlan.SignalOf(attack), attack.ToString());
        }

        [Test]
        public void Lantern_ShowsTheColour_LongEnoughBeforeEveryAttack([Values(0, 1, 2)] int phase, [Values(Near, 4f, Far, 14f)] float distance, [Values(true, false)] bool turntable)
        {
            var plan = new SwitchmanPlan();
            var signal = LanternSignal.Off;
            float since = 0f;
            for (float now = 0f; now < 120f; now += 0.05f)
            {
                SwitchmanAttack next = plan.Next(now, phase, distance, true, turntable);
                if (plan.Signal != signal)
                {
                    signal = plan.Signal;
                    since = now;
                }
                if (next == SwitchmanAttack.None)
                    continue;
                Assert.AreEqual(SwitchmanPlan.SignalOf(next), signal, "the lantern lies");
                Assert.GreaterOrEqual(now - since, SwitchmanPlan.Lead - 0.001f, next.ToString());
                now += 2f;
                plan.Done(next, now);
                signal = LanternSignal.Off;
            }
        }

        [Test]
        public void FirstPhase_HasNoTurntableAndNoLastTrain([Values(Near, Far)] float distance) =>
            Assert.IsFalse(Fight(0, 120f, distance).Exists(a => a.attack == SwitchmanAttack.Turntable || a.attack == SwitchmanAttack.LastTrain));

        [Test]
        public void SecondPhase_TurnsTheTable_NotTooOften([Values(Near, Far)] float distance)
        {
            List<(float at, SwitchmanAttack attack)> turns = Fight(1, 120f, distance).FindAll(a => a.attack == SwitchmanAttack.Turntable);
            Assert.GreaterOrEqual(turns.Count, 3);
            for (int i = 1; i < turns.Count; i++)
                Assert.GreaterOrEqual(turns[i].at - turns[i - 1].at, SwitchmanPlan.TurntableEvery);
        }

        [Test]
        public void WithoutATurntable_NothingTurns([Values(0, 1, 2)] int phase, [Values(Near, Far)] float distance)
        {
            List<(float, SwitchmanAttack attack)> fight = Fight(phase, 120f, distance, true, false);
            Assert.IsNotEmpty(fight);
            Assert.IsFalse(fight.Exists(a => a.attack == SwitchmanAttack.Turntable));
        }

        [Test]
        public void LastPhase_BeginsWithTheLastTrain_AndRepeatsIt([Values(Near, Far)] float distance, [Values(true, false)] bool turntable)
        {
            List<(float at, SwitchmanAttack attack)> fight = Fight(2, 150f, distance, true, turntable, 3f);
            Assert.AreEqual(SwitchmanAttack.LastTrain, fight[0].attack);
            List<(float at, SwitchmanAttack attack)> trains = fight.FindAll(a => a.attack == SwitchmanAttack.LastTrain);
            Assert.GreaterOrEqual(trains.Count, 3);
            for (int i = 1; i < trains.Count; i++)
                Assert.GreaterOrEqual(trains[i].at - trains[i - 1].at, SwitchmanPlan.LastTrainEvery);
        }

        [Test]
        public void NeverTheSameColourAllTheTime([Values(0, 1, 2)] int phase)
        {
            // at the lever's reach both colours are possible
            List<(float, SwitchmanAttack attack)> fight = Fight(phase, 180f, 3.2f);
            int same = 0;
            for (int i = 1; i < fight.Count; i++)
            {
                same = SwitchmanPlan.SignalOf(fight[i].attack) == SwitchmanPlan.SignalOf(fight[i - 1].attack) ? same + 1 : 0;
                // two of the plan, and the turntable or the last train on top
                Assert.LessOrEqual(same, 3);
            }
            Assert.IsTrue(fight.Exists(a => a.attack == SwitchmanAttack.Lever));
            Assert.IsTrue(fight.Exists(a => a.attack == SwitchmanAttack.Points));
            Assert.IsTrue(fight.Exists(a => a.attack == SwitchmanAttack.Lantern));
        }

        [Test]
        public void GreenThatNeverArrives_TurnsRed()
        {
            var plan = new SwitchmanPlan();
            Assert.AreEqual(SwitchmanAttack.None, plan.Next(0f, 0, 4.5f, true, true));
            Assert.AreEqual(LanternSignal.Green, plan.Signal);
            plan.Next(SwitchmanPlan.HuntSeconds + 0.1f, 0, 4.5f, true, true);
            Assert.AreEqual(LanternSignal.Red, plan.Signal);
        }

        [Test]
        public void RedWithoutAFreeLine_TurnsGreen()
        {
            var plan = new SwitchmanPlan();
            plan.Next(0f, 0, Far, true, false);
            Assert.AreEqual(LanternSignal.Red, plan.Signal);
            Assert.AreEqual(SwitchmanAttack.None, plan.Next(SwitchmanPlan.RedPatience + 0.1f, 0, Far, false, false));
            Assert.AreEqual(LanternSignal.Green, plan.Signal);
        }

        [Test]
        public void StoppedLastTrain_ComesAgainSoon()
        {
            var plan = new SwitchmanPlan();
            plan.Next(0f, 2, Far, true, true);
            Assert.AreEqual(SwitchmanAttack.LastTrain, plan.Announced);
            plan.LastTrainStopped(1f);
            Assert.AreNotEqual(SwitchmanAttack.LastTrain, plan.Next(1.1f, 2, Far, true, true));
            plan.Next(1f + SwitchmanPlan.LastTrainRetry, 2, Far, true, true);
            Assert.AreEqual(SwitchmanAttack.LastTrain, plan.Announced);
        }

        // ----- tracks -----

        [Test]
        public void Orders_ThreeTracks_NeverSideBySide()
        {
            Assert.Greater(SwitchmanMath.Orders.Length, 20);
            foreach (int[] order in SwitchmanMath.Orders)
            {
                Assert.AreEqual(SwitchmanMath.Trains, order.Length);
                foreach (int stall in order)
                    Assert.That(stall, Is.InRange(0, DepotPlan.Stalls - 1));
                Assert.GreaterOrEqual(SwitchmanMath.Between(order[0], order[1]), SwitchmanMath.ApartDegrees);
                Assert.GreaterOrEqual(SwitchmanMath.Between(order[1], order[2]), SwitchmanMath.ApartDegrees);
                Assert.Greater(SwitchmanMath.Between(order[0], order[2]), 1f, "the same track twice");
            }
            Assert.AreSame(SwitchmanMath.Orders[0], SwitchmanMath.Order(0f));
            Assert.AreSame(SwitchmanMath.Orders[SwitchmanMath.Orders.Length - 1], SwitchmanMath.Order(1f));
        }

        [Test]
        public void FirstAndLastStall_ShareOneTrack() => Assert.AreEqual(0f, SwitchmanMath.Between(0, DepotPlan.Stalls - 1), 0.01f);

        [Test]
        public void Points_PickTheTrackUnderThePlayer()
        {
            for (int stall = 0; stall < DepotPlan.Stalls; stall++)
            {
                Vector3 at = DepotPlan.Turntable + DepotPlan.StallDirection(stall) * 7f;
                Assert.Less(SwitchmanMath.TrackDistance(SwitchmanMath.StallThrough(at, -1), at), SwitchmanMath.WagonHalf);
            }
        }

        [Test]
        public void Points_DoNotUseTheSameGateTwice_InTheMiddle()
        {
            int first = SwitchmanMath.StallThrough(DepotPlan.Turntable, -1);
            Assert.AreNotEqual(first, SwitchmanMath.StallThrough(DepotPlan.Turntable, first));
        }

        // ----- fairness -----

        [Test]
        public void EveryWagon_CanBeLeft_InTime([Values(0f, 0.3f, 0.6f, 0.9f, 1.1f, 1.3f)] float inside, [Values(0f, 1f)] float turning)
        {
            // at the edge of the turntable the ground is fastest
            float carry = turning * SwitchmanBoss.SpinSpeed * Mathf.Deg2Rad * DepotPlan.TurntableRadius;
            Assert.Less(carry, Walk, "the turntable is faster than he can walk");
            float needs = React + SwitchmanMath.EscapeSeconds(SwitchmanMath.WagonHalf + Body, inside, Walk, carry);
            Assert.LessOrEqual(needs, SwitchmanBoss.WagonWarn);
            Assert.LessOrEqual(needs, SwitchmanMath.TrainWarn);
        }

        [Test]
        public void LastTrain_LeavesTimeToRead_AndOneTrackAtATime()
        {
            Assert.GreaterOrEqual(SwitchmanMath.LaunchAt(0), 2.5f);
            for (int i = 1; i < SwitchmanMath.Trains; i++)
                // the next gate lights up only when the wagon before has started
                Assert.GreaterOrEqual(SwitchmanMath.LaunchAt(i) - SwitchmanMath.LaunchAt(i - 1), SwitchmanMath.TrainWarn);
            Assert.Greater(SwitchmanMath.LastTrainSeconds, SwitchmanMath.LaunchAt(SwitchmanMath.Trains - 1) + SwitchmanMath.TrainWarn);
            // he is not out of breath before the last wagon is
            Assert.GreaterOrEqual(SwitchmanMath.Passing, (DepotPlan.ArenaRadius * 2f + 7f) / DepotTurntable.RollSpeed);
            Assert.Greater(SwitchmanPlan.LastTrainEvery, SwitchmanBoss.ExhaustedSeconds + 10f);
        }

        [Test]
        public void Fire_CanBeLeft_BeforeTheLanternLands() =>
            Assert.LessOrEqual(React + (LanternFire.FireRadius + Body) / Walk, SwitchmanBoss.ThrowWarn + 0.6f);
    }
}
