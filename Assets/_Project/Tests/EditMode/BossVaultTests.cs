using Dustline.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Running round a crate must not beat a boss any more, and his jump has to stay fair.
    public class BossVaultTests
    {
        const float Dt = 0.05f;
        // speed of the player and half the width of a body
        const float Walk = 4f, Body = 0.45f, React = 0.35f;

        static float FirstJump(ChasePatience patience, float from, System.Func<float, bool> blocked, bool chasing, float until = 60f)
        {
            for (float now = from; now < from + until; now += Dt)
                if (patience.Tick(now, Dt, blocked(now), chasing))
                    return now - from;
            return float.PositiveInfinity;
        }

        [Test]
        public void Enraged_JumpsAtOnce_ButOnlyAfterAPlayerOutOfReach()
        {
            ChasePatience patience = Fresh();
            patience.Enrage(1f);
            Assert.That(FirstJump(patience, 1f, _ => false, true), Is.LessThan(1.1f));
            patience = Fresh();
            patience.Enrage(1f);
            Assert.IsFalse(patience.Tick(1f, Dt, false, false));
        }

        static ChasePatience Fresh()
        {
            var patience = new ChasePatience();
            patience.Begin(0f);
            return patience;
        }

        [Test]
        public void HidingBehindACrate_EndsInAJump()
        {
            Assert.That(FirstJump(Fresh(), 0f, _ => true, false), Is.InRange(ChasePatience.FirstAfter - Dt, ChasePatience.FirstAfter + 2f * Dt));
        }

        [Test]
        public void CirclingACrate_CountsAlthoughHeSeesThePlayerNowAndThen()
        {
            // two of three moments something is between them
            Assert.Less(FirstJump(Fresh(), 0f, now => now % 1.5f < 1f, false), 5f);
        }

        [Test]
        public void KeepingAway_TakesLonger_AndStandingInTheOpenNeverMakesHimJump()
        {
            Assert.That(FirstJump(Fresh(), 0f, _ => false, true), Is.InRange(3.5f, 4.5f));
            Assert.IsTrue(float.IsPositiveInfinity(FirstJump(Fresh(), 0f, _ => false, false)));
        }

        [Test]
        public void BetweenTwoJumps_ThereIsTimeToHitHim([Values(0, 1, 2)] int phase)
        {
            ChasePatience patience = Fresh();
            patience.Jumped(10f, phase);
            float gap = phase > 0 ? ChasePatience.EveryLater : ChasePatience.Every;
            Assert.GreaterOrEqual(FirstJump(patience, 10f, _ => true, true), gap - Dt);
            Assert.Greater(gap, VaultMath.End + 2f);
        }

        [Test]
        public void NowhereToLand_HeLooksAgainSoon()
        {
            ChasePatience patience = Fresh();
            FirstJump(patience, 0f, _ => true, false);
            patience.Failed();
            Assert.That(FirstJump(patience, 20f, _ => true, false), Is.InRange(0.2f, 1f));
        }

        [Test]
        public void TheRing_CanBeLeft()
        {
            // he lands 1.2 m beside the player, the ring lies still from Follow on
            float way = VaultMath.Radius - 1.2f + Body;
            Assert.LessOrEqual(way / Walk, VaultMath.Land - VaultMath.Follow - React + 0.05f);
        }

        [Test]
        public void TheRing_ReachesWhoeverStandsStill()
        {
            for (int i = 0; i < VaultMath.Spots; i++)
                Assert.Less(Vector3.Distance(VaultMath.Spot(Vector3.zero, Vector3.forward, i), Vector3.zero), VaultMath.Radius - 0.5f);
        }

        [Test]
        public void HeClearsCratesAndCars_ButNoHouse()
        {
            Assert.IsTrue(VaultMath.Clears(h => h > 1f, out float crate));
            Assert.IsTrue(VaultMath.Clears(h => h > 2.4f, out float truck));
            Assert.Greater(truck, crate);
            Assert.IsFalse(VaultMath.Clears(h => h > 5f, out _));
        }

        [Test]
        public void TheFlight_BeginsAndEndsOnTheGround()
        {
            Assert.AreEqual(0f, VaultMath.Way(VaultMath.Start));
            Assert.AreEqual(1f, VaultMath.Way(VaultMath.Land));
            Assert.AreEqual(0f, VaultMath.Height(0f, 3f));
            Assert.AreEqual(0f, VaultMath.Height(1f, 3f));
            Assert.AreEqual(3f, VaultMath.Height(0.5f, 3f));
        }
    }
}
