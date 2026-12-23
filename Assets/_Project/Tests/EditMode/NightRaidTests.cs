using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;

namespace Dustline.Tests
{
    public class NightRaidTests
    {
        [TearDown]
        public void ResetChoice() => RaidTimeChoice.Reset();

        [Test]
        public void Xp_IsAQuarterMore_OnlyAtNight()
        {
            Assert.AreEqual(100, NightRaid.Xp(100, false));
            Assert.AreEqual(125, NightRaid.Xp(100, true));
        }

        [Test]
        public void ExtraItems_AverageAQuarterOfTheContainer_AndNoneByDay()
        {
            var random = new System.Random(7);
            Assert.AreEqual(0, NightRaid.ExtraItems(2, 4, false, random));

            int total = 0;
            const int runs = 4000;
            for (int i = 0; i < runs; i++)
                total += NightRaid.ExtraItems(2, 4, true, random);
            // average of 2..4 is 3, a quarter of it 0.75
            Assert.AreEqual(0.75, total / (double)runs, 0.05);
        }

        [Test]
        public void ExtraItems_DrawNoRandomByDay()
        {
            var a = new System.Random(3);
            var b = new System.Random(3);
            NightRaid.ExtraItems(1, 3, false, a);
            Assert.AreEqual(b.Next(), a.Next());
        }

        [Test]
        public void Clock_AtNight_ReinforcesEarlierAndHarder_WithoutChangingTheMap()
        {
            var day = new RaidClockSettings { Reinforcements = true, Minutes = 12f, ReinforceAt = 0.6f, WaveEvery = 90f, WaveSize = 2, OvertimeWaveSize = 3, MaxAlive = 8 };
            RaidClockSettings night = NightRaid.Clock(day);

            Assert.AreEqual(NightRaid.ReinforceAt, night.ReinforceAt, 1e-5);
            Assert.Less(night.WaveEvery, day.WaveEvery);
            Assert.AreEqual(3, night.WaveSize);
            Assert.AreEqual(4, night.OvertimeWaveSize);
            Assert.AreEqual(11, night.MaxAlive);
            Assert.AreEqual(12f, night.Minutes);
            Assert.IsTrue(night.Reinforcements);
            Assert.IsFalse(NightRaid.Clock(new RaidClockSettings()).Reinforcements, "the night does not bring them back");
            // the map's own settings stay
            Assert.AreEqual(0.6f, day.ReinforceAt);
            Assert.AreEqual(2, day.WaveSize);
        }

        [Test]
        public void EnemyHealth_IsScaledOnlyAtNight()
        {
            RaidTimeChoice.Current = RaidTime.Day;
            Assert.IsFalse(NightRaid.Active);
            RaidTimeChoice.Current = RaidTime.Night;
            Assert.IsTrue(NightRaid.Active);
            Assert.AreEqual(1.2f, NightRaid.EnemyHealth);
        }

        [Test]
        public void TierRolls_AtNight_GiveMoreElites()
        {
            int Elites(bool night)
            {
                var random = new System.Random(11);
                int elites = 0;
                float bonus = night ? NightRaid.TierBonus : 0f;
                for (int i = 0; i < 3000; i++)
                    if (EnemyTiers.Roll(0.5f + bonus, random) != EnemyTier.Standard)
                        elites++;
                return elites;
            }

            Assert.Greater(Elites(true), Elites(false));
        }
    }
}
