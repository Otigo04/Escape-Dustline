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

        // Tester of 0.6.1: "the flashlight does practically nothing". On the ground before the player it must be several times
        // what the night gives by itself, and still show at the edge of what one can shoot at.
        [Test]
        public void Flashlight_OutshinesTheNight()
        {
            SkyState night = SkyKeyframes.Night;
            float own = NightFill.MaxIntensity * Mathf.Sin(70f * Mathf.Deg2Rad) + night.SunIntensity * Mathf.Sin(night.SunPitch * Mathf.Deg2Rad) + night.AmbientSky.grayscale;
            Assert.Greater(PlayerFlashlight.OnGround(3f), own * 2.5f);
            Assert.Greater(PlayerFlashlight.OnGround(5f), own * 1.2f);
            Assert.Greater(PlayerFlashlight.OnGround(9f), own * 0.3f);
            // without glaring at his feet, and the night itself stays readable
            Assert.Less(PlayerFlashlight.OnGround(1.5f), 3.5f);
            Assert.Greater(own, 0.35f);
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
