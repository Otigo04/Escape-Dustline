using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class NightFillTests
    {
        [Test]
        public void Fill_IsOffByDay_AndFullAtNight()
        {
            Assert.AreEqual(0f, NightFill.IntensityAt(0f));
            Assert.AreEqual(NightFill.MaxIntensity, NightFill.IntensityAt(1f), 1e-5);
            Assert.AreEqual(NightFill.MaxIntensity, NightFill.IntensityAt(3f), 1e-5);
        }

        [Test]
        public void EnemyGear_IsLit_OnlyLightSourcesGlow()
        {
            Material gear = EnemyAccents.MaterialFor(Color.yellow, false);
            Material glow = EnemyAccents.MaterialFor(Color.yellow, true);
            Assert.AreNotSame(gear, glow);
            StringAssert.Contains("Lit", gear.shader.name);
            Assert.IsFalse(gear.shader.name.Contains("Unlit"));
        }
    }
}
