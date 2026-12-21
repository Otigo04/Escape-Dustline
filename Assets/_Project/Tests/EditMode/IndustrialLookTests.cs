using Dustline.Raid;
using Dustline.World;
using NUnit.Framework;

namespace Dustline.Tests
{
    public class IndustrialLookTests
    {
        [TearDown]
        public void TearDown() => MapSky.Modifier = null;

        [Test]
        public void MapSky_LeavesTheSkyAlone_WithoutAModifier()
        {
            MapSky.Modifier = null;
            Assert.AreEqual(SkyKeyframes.Day.SunIntensity, MapSky.Apply(SkyKeyframes.Day).SunIntensity);
            MapSky.Modifier = s => { s.SunIntensity = 7f; return s; };
            Assert.AreEqual(7f, MapSky.Apply(SkyKeyframes.Day).SunIntensity);
        }

        [Test]
        public void Tint_IsPaler_LampsGlowByDay_NightStaysNight()
        {
            SkyState day = IndustrialLook.Tint(SkyKeyframes.Day, 0f);
            Assert.AreEqual(SkyKeyframes.Day.SunIntensity * 0.95f, day.SunIntensity, 0.001f);
            Assert.AreEqual(IndustrialLook.LampDarkness, day.Darkness, 0.001f);
            Assert.AreEqual(SkyKeyframes.Day.SunPitch, day.SunPitch);
            Assert.AreEqual(1f, IndustrialLook.Tint(SkyKeyframes.Night, 0f).Darkness, 0.001f);
        }

        [Test]
        public void Blackout_IsDarkerThanTheDay_NeverBrighterThanTheNight()
        {
            SkyState day = IndustrialLook.Tint(SkyKeyframes.Day, 0f);
            SkyState outage = IndustrialLook.Tint(SkyKeyframes.Day, 1f);
            Assert.Less(outage.SunIntensity, day.SunIntensity);
            Assert.AreEqual(IndustrialLook.BlackoutDarkness, outage.Darkness, 0.001f);
            Assert.AreEqual(day.SunPitch, outage.SunPitch, "the shadows stay where they are");
            Assert.AreEqual(IndustrialLook.Tint(SkyKeyframes.Night, 0f).SunIntensity, IndustrialLook.Tint(SkyKeyframes.Night, 1f).SunIntensity, 0.001f);
            Assert.AreEqual(1f, IndustrialLook.Tint(SkyKeyframes.Night, 1f).Darkness, 0.001f);
        }

        [Test]
        public void NothingFallsInsideTheBuildings()
        {
            foreach (IndustrialLayout.Building b in IndustrialLayout.Buildings)
                Assert.IsTrue(IndustrialAmbience.Roofed(b.Footprint.center.x, b.Footprint.center.y), b.Id);
            Assert.IsFalse(IndustrialAmbience.Roofed(IndustrialLayout.PlayerStart.x, IndustrialLayout.PlayerStart.z));
        }
    }
}
