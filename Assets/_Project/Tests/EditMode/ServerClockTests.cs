using System;
using Dustline.Pass;
using Dustline.Profile;
using Dustline.Save;
using NUnit.Framework;

namespace Dustline.Tests
{
    // The time of the server against a device clock that is wrong.
    public class ServerClockTests
    {
        static readonly DateTime Real = new DateTime(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc);
        static long RealUnix => LiveClock.ToUnix(Real);

        DateTime device;
        double uptime;
        LiveClock clock;

        [SetUp]
        public void SetUp()
        {
            device = Real.AddDays(40);
            uptime = 100;
            clock = new LiveClock(() => device, _ => TimeSpan.Zero, () => uptime);
        }

        [Test]
        public void Correct_BringsAClockBackFromTheFuture()
        {
            Assert.AreEqual(device, clock.NowUtc);

            clock.Correct(RealUnix);

            Assert.AreEqual(Real, clock.NowUtc);
            Assert.AreEqual(RealUnix, clock.LastSeenUtc);
        }

        [Test]
        public void AfterCorrect_TheDeviceClockNoLongerCounts()
        {
            clock.Correct(RealUnix);
            device = Real.AddYears(3);
            uptime += 90;

            Assert.AreEqual(Real.AddSeconds(90), clock.NowUtc);
        }

        [Test]
        public void AfterCorrect_AnOldSaveCannotMoveItForward()
        {
            clock.Correct(RealUnix);
            clock.Restore(RealUnix + 1_000_000);

            Assert.AreEqual(Real, clock.NowUtc);
        }

        [Test]
        public void WithoutServer_ItStillNeverGoesBack()
        {
            DateTime ahead = clock.NowUtc;
            device = Real;

            Assert.AreEqual(ahead, clock.NowUtc);
            Assert.IsFalse(clock.Trusted);
        }

        [Test]
        public void Correct_IgnoresNonsense()
        {
            clock.Correct(0);
            clock.Correct(-5);

            Assert.IsFalse(clock.Trusted);
        }

        [Test]
        public void GameState_FreesDailyBonusAndLoyaltyFromTheFuture()
        {
            GameState state = GameState.CreateNew();
            int today = DailyBonus.DayNumber(Real);
            state.Daily.Restore(today + 40, 3);
            state.OrdersSave.loyaltyDay = LiveClock.DayKeyOf(Real) + 40;
            state.OrdersSave.loyaltyDays = 2;

            state.CorrectClock(RealUnix);

            Assert.IsFalse(state.Daily.CanClaim(today), "no second gift today");
            Assert.IsTrue(state.Daily.CanClaim(today + 1));
            Assert.AreEqual(4, state.Daily.NextDay(today + 1));
            Assert.AreEqual(state.Clock.DayKey, state.OrdersSave.loyaltyDay);
            Assert.AreEqual(2, state.OrdersSave.loyaltyDays);
        }

        [Test]
        public void GameState_LeavesAnHonestPlayerAlone()
        {
            GameState state = GameState.CreateNew();
            int today = DailyBonus.DayNumber(Real);
            state.Daily.Restore(today - 1, 3);

            state.CorrectClock(RealUnix);

            Assert.AreEqual(today - 1, state.Daily.LastClaimDay);
            Assert.IsTrue(state.Daily.CanClaim(today));
        }
    }
}
