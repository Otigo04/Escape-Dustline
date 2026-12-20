using Dustline.Raid;
using NUnit.Framework;

namespace Dustline.Tests
{
    public class RaidTimeChoiceTests
    {
        [SetUp]
        public void SetUp() => RaidTimeChoice.Reset();

        [TearDown]
        public void TearDown() => RaidTimeChoice.Reset();

        [Test]
        public void DefaultIsDayAtThirteen()
        {
            Assert.AreEqual(RaidTime.Day, RaidTimeChoice.Current);
            Assert.AreEqual(13f, RaidTimeChoice.StartHour);
        }

        [Test]
        public void NightStartsAtTwentyTwo()
        {
            RaidTimeChoice.Current = RaidTime.Night;
            Assert.AreEqual(22f, RaidTimeChoice.StartHour);
        }

        [Test]
        public void UnknownValueFallsBackToDay()
        {
            Assert.AreEqual(13f, RaidTimeChoice.StartHourOf((RaidTime)7));
        }

        [Test]
        public void ResetGoesBackToDay()
        {
            RaidTimeChoice.Current = RaidTime.Night;
            RaidTimeChoice.Reset();
            Assert.AreEqual(RaidTime.Day, RaidTimeChoice.Current);
        }
    }
}
