using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Raid;
using Dustline.UI;
using NUnit.Framework;

namespace Dustline.Tests
{
    public class RaidShowTests
    {
        [Test]
        public void Records_TheFirstValueIsQuiet_BeatingItIsARecord()
        {
            var stats = new PlayerStats();
            Assert.AreEqual((false, false), RaidShowMath.UpdateRecords(stats, true, 200, 3));
            Assert.AreEqual(200, stats.bestLootValue);
            Assert.AreEqual(3, stats.bestKills);

            Assert.AreEqual((false, false), RaidShowMath.UpdateRecords(stats, true, 200, 3), "equal is no record");
            Assert.AreEqual((true, false), RaidShowMath.UpdateRecords(stats, true, 201, 2));
            // dead: the loot is gone, the kills count
            Assert.AreEqual((false, true), RaidShowMath.UpdateRecords(stats, false, 9000, 4));
            Assert.AreEqual(201, stats.bestLootValue);
            Assert.AreEqual(4, stats.bestKills);
        }

        [Test]
        public void Times_GoUp_WaitBeforeEpics_AndStayShort()
        {
            float[] few = RaidShowMath.Times(new[] { Rarity.Common, Rarity.Common, Rarity.Epic });
            Assert.Greater(few[2] - few[1], (few[1] - few[0]) * 2f);

            var many = new List<Rarity>();
            for (int i = 0; i < 60; i++)
                many.Add(Rarity.Common);
            float[] times = RaidShowMath.Times(many);
            for (int i = 1; i < times.Length; i++)
                Assert.Greater(times[i], times[i - 1]);
            Assert.Less(times[59], 3f);
            Assert.IsEmpty(RaidShowMath.Times(new Rarity[0]));
        }

        [Test]
        public void XpAt_EndsWhereTheProfileEnds()
        {
            foreach (int gained in new[] { 0, 120, 349, 350, 2500 })
            {
                var profile = new PlayerProfile();
                profile.AddXp(200);
                (int level, int xp) = (profile.Level, profile.Xp);
                profile.AddXp(gained);
                Assert.AreEqual((profile.Level, profile.Xp, profile.XpToNext), RaidShowMath.XpAt(level, xp, gained), $"+{gained}");
            }
            Assert.AreEqual((PlayerProfile.MaxLevel, 0, 0), RaidShowMath.XpAt(PlayerProfile.MaxLevel, 0, 500));
        }

        [Test]
        public void LootMoment_OnlyForEpicAndBetter_LongerForRarer()
        {
            Assert.IsFalse(LootMoment.Worth(Rarity.Rare));
            Assert.IsTrue(LootMoment.Worth(Rarity.Epic));
            Assert.Greater(LootMoment.Seconds(Rarity.Unique), LootMoment.Seconds(Rarity.Epic));
        }
    }
}
