using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Raid;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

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

        [TestCase(RaidState.Extracted, 30)]
        [TestCase(RaidState.Extracted, 3)]
        [TestCase(RaidState.Extracted, 0)]
        [TestCase(RaidState.Died, 8)]
        public void Show_EndsByItself_WithEveryNumberInPlace(RaidState outcome, int count)
        {
            var items = new List<ItemStack>();
            foreach (ItemDefinition item in Resources.Load<ItemCatalog>("ItemCatalog").Items)
                if (items.Count < count && item != null)
                    items.Add(new ItemStack(item, 1));
            var result = new RaidResult(outcome, items, 0, 5, 900)
                { LootValue = outcome == RaidState.Extracted ? 5000 : 0, KillRecord = true, LevelBefore = 1, XpBefore = 100 };
            var show = new RaidResultShow(result, "T", "S", () => { });

            float seconds = 0f;
            while (!show.Done && seconds < 20f)
            {
                show.Advance(0.033f);
                seconds += 0.033f;
            }
            Assert.Less(seconds, 8f, "nobody waits longer than this");

            Assert.AreEqual("LEVEL 2", show.Q<Label>(className: "result-level").text);
            StringAssert.Contains("+900 XP", show.Q<Label>(className: "result-xp-gain").text);
            Assert.AreEqual(outcome == RaidState.Extracted ? "5000 c" : "5", show.Q<Label>(className: "result-number-value").text);
            Assert.IsEmpty(show.Query(className: "result-item").Where(e => e.ClassListContains("pop")).ToList(), "all items shown");
            Assert.LessOrEqual(show.Query(className: "result-item").ToList().Count, 18);

            // Continue stands in the row of buttons at the bottom, never inside a part that scrolls away
            VisualElement button = show.Q("result-continue"), foot = show.Q(className: "result-foot");
            Assert.AreSame(foot, button.parent);
            Assert.AreSame(show, foot.parent);
            Assert.AreSame(foot, show.ElementAt(show.childCount - 1));
            Assert.AreSame(show, show.Q(className: "result-head").parent);
            Assert.AreEqual(1, show.Query(className: "result-record").Where(e => !e.ClassListContains("pop")).ToList().Count);
        }
    }
}
