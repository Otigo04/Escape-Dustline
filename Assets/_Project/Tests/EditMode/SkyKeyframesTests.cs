using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class SkyKeyframesTests
    {
        static void AssertColor(Color expected, Color actual)
        {
            Assert.AreEqual(expected.r, actual.r, 1e-4f, "r");
            Assert.AreEqual(expected.g, actual.g, 1e-4f, "g");
            Assert.AreEqual(expected.b, actual.b, 1e-4f, "b");
        }

        [Test]
        public void DayAnchorKeepsTodaysSceneLook()
        {
            // The literals are copied from SceneLook (sun, ambient, post). Keep them in sync by hand.
            SkyState s = SkyKeyframes.Evaluate(13f);
            AssertColor(new Color(1f, 0.86f, 0.66f), s.SunColor);
            Assert.AreEqual(1.5f, s.SunIntensity, 1e-4f);
            Assert.AreEqual(50f, s.SunPitch, 1e-4f);
            Assert.AreEqual(1f, s.ShadowStrength, 1e-4f);
            AssertColor(new Color(0.36f, 0.49f, 0.53f), s.AmbientSky);
            AssertColor(new Color(0.31f, 0.35f, 0.33f), s.AmbientEquator);
            AssertColor(new Color(0.16f, 0.15f, 0.12f), s.AmbientGround);
            Assert.AreEqual(-0.1f, s.Exposure, 1e-4f);
            Assert.AreEqual(8f, s.Temperature, 1e-4f);
        }

        [Test]
        public void KeyframeHoursReturnTheirExactState()
        {
            AssertColor(SkyKeyframes.Night.SunColor, SkyKeyframes.Evaluate(22f).SunColor);
            AssertColor(SkyKeyframes.Night.SunColor, SkyKeyframes.Evaluate(4f).SunColor);
            AssertColor(SkyKeyframes.Dawn.SunColor, SkyKeyframes.Evaluate(5f).SunColor);
            AssertColor(SkyKeyframes.Morning.SunColor, SkyKeyframes.Evaluate(7.5f).SunColor);
            AssertColor(SkyKeyframes.Evening.SunColor, SkyKeyframes.Evaluate(19f).SunColor);
            AssertColor(SkyKeyframes.Dusk.SunColor, SkyKeyframes.Evaluate(20.5f).SunColor);
        }

        [Test]
        public void MidpointBetweenTwoKeyframesIsTheAverage()
        {
            // 16:00 is halfway between Day (13:00) and Evening (19:00)
            SkyState s = SkyKeyframes.Evaluate(16f);
            Assert.AreEqual((1.5f + 1.1f) / 2f, s.SunIntensity, 1e-4f);
            Assert.AreEqual((50f + 25f) / 2f, s.SunPitch, 1e-4f);
        }

        [Test]
        public void NightHoldsFromTwentyTwoToFour()
        {
            AssertColor(SkyKeyframes.Night.SunColor, SkyKeyframes.Evaluate(23.5f).SunColor);
            AssertColor(SkyKeyframes.Night.SunColor, SkyKeyframes.Evaluate(0f).SunColor);
            AssertColor(SkyKeyframes.Night.SunColor, SkyKeyframes.Evaluate(2f).SunColor);
        }

        [Test]
        public void HoursOutsideTheDayWrap()
        {
            Assert.AreEqual(SkyKeyframes.Evaluate(13f).SunIntensity, SkyKeyframes.Evaluate(37f).SunIntensity, 1e-4f);
            Assert.AreEqual(SkyKeyframes.Evaluate(23f).SunIntensity, SkyKeyframes.Evaluate(-1f).SunIntensity, 1e-4f);
        }

        [Test]
        public void EveryMinuteOfTheDayIsFiniteAndAboveTheHorizon()
        {
            for (int minute = 0; minute < 24 * 60; minute++)
            {
                SkyState s = SkyKeyframes.Evaluate(minute / 60f);
                foreach (float v in new[] { s.SunIntensity, s.SunPitch, s.ShadowStrength, s.Exposure, s.Temperature,
                                            s.SunColor.r, s.SunColor.g, s.SunColor.b,
                                            s.AmbientSky.r, s.AmbientEquator.g, s.AmbientGround.b })
                    Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), $"minute {minute}");

                Assert.GreaterOrEqual(s.SunPitch, SkyKeyframes.MinSunPitch - 1e-4f, $"minute {minute}");
                Assert.Greater(s.SunIntensity, 0f, $"minute {minute}");
            }
        }

        [Test]
        public void NeighbouringMinutesNeverJump()
        {
            float previous = SkyKeyframes.Evaluate(0f).SunIntensity;
            for (int minute = 1; minute <= 24 * 60; minute++)
            {
                float intensity = SkyKeyframes.Evaluate(minute / 60f).SunIntensity;
                Assert.Less(Mathf.Abs(intensity - previous), 0.02f, $"minute {minute}");
                previous = intensity;
            }
        }

        [Test]
        public void KeyHoursAreAscendingAndInsideTheDay()
        {
            for (int i = 0; i < SkyKeyframes.KeyHours.Length; i++)
            {
                Assert.GreaterOrEqual(SkyKeyframes.KeyHours[i], 0f);
                Assert.Less(SkyKeyframes.KeyHours[i], 24f);
                if (i > 0)
                    Assert.Greater(SkyKeyframes.KeyHours[i], SkyKeyframes.KeyHours[i - 1]);
            }
        }
    }
}
