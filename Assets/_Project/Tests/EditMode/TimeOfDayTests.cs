using Dustline.Raid;
using NUnit.Framework;

namespace Dustline.Tests
{
    public class TimeOfDayTests
    {
        [Test]
        public void SixtyRealSecondsAreHalfAGameHour()
        {
            var clock = new TimeOfDay(10f);
            clock.Advance(60f);
            Assert.AreEqual(10.5f, clock.Hour, 1e-4f);
        }

        [Test]
        public void OneRealMinuteIsThirtyGameMinutes()
        {
            Assert.AreEqual(0.5f / 60f, TimeOfDay.HoursPerRealSecond, 1e-6f);
        }

        [Test]
        public void ClockWrapsAtMidnight()
        {
            var clock = new TimeOfDay(23.9f);
            clock.Advance(60f);
            Assert.AreEqual(0.4f, clock.Hour, 1e-3f);
        }

        [Test]
        public void StartHourIsWrapped()
        {
            Assert.AreEqual(23f, new TimeOfDay(-1f).Hour, 1e-4f);
            Assert.AreEqual(1f, new TimeOfDay(25f).Hour, 1e-4f);
            Assert.AreEqual(0f, new TimeOfDay(24f).Hour, 1e-4f);
        }

        [Test]
        public void NegativeOrZeroAdvanceIsIgnored()
        {
            var clock = new TimeOfDay(12f);
            clock.Advance(-30f);
            clock.Advance(0f);
            Assert.AreEqual(12f, clock.Hour, 1e-6f);
        }

        [Test]
        public void SetJumpsToThatHour()
        {
            var clock = new TimeOfDay(3f);
            clock.Set(18.25f);
            Assert.AreEqual(18.25f, clock.Hour, 1e-6f);
        }

        [TestCase(21.99f, false)]
        [TestCase(22f, true)]
        [TestCase(23.5f, true)]
        [TestCase(0f, true)]
        [TestCase(4.99f, true)]
        [TestCase(5f, false)]
        [TestCase(13f, false)]
        public void NightRunsFromTwentyTwoToFive(float hour, bool night)
        {
            Assert.AreEqual(night, new TimeOfDay(hour).IsNight);
        }
    }
}
