using System.Collections.Generic;
using System.Linq;
using Dustline.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class EnemyRingTests
    {
        static float SmallestGap(List<float> angles)
        {
            float best = 360f;
            for (int i = 0; i < angles.Count; i++)
                for (int j = i + 1; j < angles.Count; j++)
                    best = Mathf.Min(best, Mathf.Abs(Mathf.DeltaAngle(angles[i], angles[j])));
            return best;
        }

        [Test]
        public void Spread_AFileBecomesARing()
        {
            var angles = new List<float> { 90f, 91f, 92f, 90.5f, 89f, 90f };
            EnemyRing.Spread(angles, new List<bool>(new bool[6]), 50f);
            Assert.Greater(SmallestGap(angles), 30f);
        }

        [Test]
        public void Spread_AcrossNorth_AndTheBossStays()
        {
            var angles = new List<float> { 358f, 2f, 0f };
            EnemyRing.Spread(angles, new List<bool> { false, false, true }, 55f);
            Assert.AreEqual(0f, angles[2], 0.01f);
            Assert.Greater(SmallestGap(angles), 45f);
        }

        [Test]
        public void Spread_LeavesThoseWithRoomAlone()
        {
            var angles = new List<float> { 10f, 130f, 250f };
            EnemyRing.Spread(angles, new List<bool>(new bool[3]), 55f);
            CollectionAssert.AreEqual(new[] { 10f, 130f, 250f }, angles.ToArray());
        }

        [Test]
        public void Pushers_NeverAlone_NeverAll()
        {
            Assert.AreEqual(0, EnemyRing.Pushers(1));
            foreach (int count in Enumerable.Range(2, 10))
                Assert.That(EnemyRing.Pushers(count), Is.InRange(1, count - 1));
        }

        [Test]
        public void Push_OnlyWithinArmsLength()
        {
            Assert.AreEqual(0f, EnemySteps.Push(1.4f, 1.35f));
            Assert.Greater(EnemySteps.Push(0.2f, 1.35f), EnemySteps.Push(1f, 1.35f));
        }
    }
}
