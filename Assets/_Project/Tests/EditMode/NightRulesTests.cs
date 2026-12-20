using Dustline.Raid;
using NUnit.Framework;

namespace Dustline.Tests
{
    public class NightRulesTests
    {
        [TestCase(0f, false)]
        [TestCase(0.49f, false)]
        [TestCase(0.5f, true)]
        [TestCase(1f, true)]
        public void LightsGoOnFromHalfDarkness(float darkness, bool on)
        {
            Assert.AreEqual(on, NightLights.On(darkness));
        }

        [TestCase(0f, true, 1f)]
        [TestCase(0f, false, 1f)]
        [TestCase(1f, true, 1.5f)]
        [TestCase(1f, false, 0.7f)]
        [TestCase(0.5f, true, 1.25f)]
        [TestCase(0.5f, false, 0.85f)]
        [TestCase(2f, true, 1.5f)]
        [TestCase(-1f, false, 1f)]
        public void SightScaleFollowsDarknessAndLamp(float darkness, bool lamp, float expected)
        {
            Assert.AreEqual(expected, NightSight.Scale(darkness, lamp), 1e-4f);
        }

        [TestCase(NightGlowKind.Loot, 1f, 0.6f)]
        [TestCase(NightGlowKind.Container, 1f, 0.3f)]
        [TestCase(NightGlowKind.Enemy, 1f, 0.3f)]
        [TestCase(NightGlowKind.Loot, 0.5f, 0.3f)]
        [TestCase(NightGlowKind.Enemy, 0f, 0f)]
        [TestCase(NightGlowKind.Container, 3f, 0.3f)]
        public void GlowStrengthPerKind(NightGlowKind kind, float darkness, float expected)
        {
            Assert.AreEqual(expected, NightGlowStrength.For(kind, darkness), 1e-4f);
        }
    }
}
