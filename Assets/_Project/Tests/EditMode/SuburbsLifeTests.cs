using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class SuburbsLifeTests
    {
        [Test]
        public void Flicker_StaysBetweenDimAndFull()
        {
            for (float t = 0f; t < 30f; t += 0.07f)
                Assert.That(LifeMath.Flicker(t, 3), Is.InRange(0.55f, 1f));
        }

        [Test]
        public void Flicker_DiffersBetweenLamps()
        {
            Assert.AreNotEqual(LifeMath.Flicker(4.2f, 1), LifeMath.Flicker(4.2f, 2));
        }

        [Test]
        public void Wander_StaysNearHome_AndRepeatsForTheSameSeed()
        {
            var home = new Vector3(10f, 0f, -5f);
            for (int step = 0; step < 50; step++)
            {
                Vector3 target = LifeMath.Wander(home, 5f, 7, step);
                Assert.LessOrEqual(Vector3.Distance(home, target), 5f + 1e-4f);
                Assert.AreEqual(home.y, target.y, 1e-4f);
                Assert.AreEqual(target, LifeMath.Wander(home, 5f, 7, step));
            }

            Assert.AreNotEqual(LifeMath.Wander(home, 5f, 7, 1), LifeMath.Wander(home, 5f, 7, 2));
        }

        [Test]
        public void Crows_TakeOff_WhenThePlayerComesClose()
        {
            var crow = new Vector3(0f, 0f, 0f);
            Assert.IsTrue(LifeMath.Startled(crow, new Vector3(4f, 1f, 4f)));
            Assert.IsFalse(LifeMath.Startled(crow, new Vector3(5f, 0f, 5f)));
        }
    }
}
