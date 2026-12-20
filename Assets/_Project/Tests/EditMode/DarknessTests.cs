using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class DarknessTests
    {
        [TestCase(13f, 0f)]
        [TestCase(7.5f, 0f)]
        [TestCase(19f, 0.2f)]
        [TestCase(20.5f, 0.6f)]
        [TestCase(22f, 1f)]
        [TestCase(23f, 1f)]
        [TestCase(2f, 1f)]
        [TestCase(4f, 1f)]
        [TestCase(5f, 0.5f)]
        public void DarknessAtTheKeyHours(float hour, float expected)
        {
            Assert.AreEqual(expected, SkyKeyframes.Evaluate(hour).Darkness, 1e-4f);
        }

        [Test]
        public void DarknessStaysBetweenZeroAndOne()
        {
            for (int minute = 0; minute < 24 * 60; minute++)
            {
                float d = SkyKeyframes.Evaluate(minute / 60f).Darkness;
                Assert.GreaterOrEqual(d, 0f, $"minute {minute}");
                Assert.LessOrEqual(d, 1f, $"minute {minute}");
            }
        }

        [Test]
        public void DarknessNeverJumpsBetweenNeighbouringMinutes()
        {
            float previous = SkyKeyframes.Evaluate(0f).Darkness;
            for (int minute = 1; minute <= 24 * 60; minute++)
            {
                float d = SkyKeyframes.Evaluate(minute / 60f).Darkness;
                Assert.Less(Mathf.Abs(d - previous), 0.02f, $"minute {minute}");
                previous = d;
            }
        }
    }
}
