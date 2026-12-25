using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The clock sends nobody, on no map, and no event of the three late maps does: there is time to loot. The few raiders who walk
    // in on Hard and Very Hard maps are ArrivalTests, the men a boss calls there BossFightTests. And what comes instead, the storm.
    public class NoReinforcementsTests
    {
        static List<RaidClockEvent> Run(RaidClock clock, float seconds, float step = 0.5f)
        {
            var all = new List<RaidClockEvent>();
            for (float t = 0f; t < seconds; t += step)
                all.AddRange(clock.Advance(step));
            return all;
        }

        static void SendsNobody(RaidClockSettings settings, string what)
        {
            var clock = new RaidClock(settings);
            List<RaidClockEvent> events = Run(clock, settings.Duration + 1800f);
            Assert.IsFalse(events.Any(e => e.Kind == RaidClockEventKind.Wave), what + " sends a wave");
            CollectionAssert.AreEqual(new[] { RaidPhase.LastCall, RaidPhase.Overtime }, events.Where(e => e.Kind == RaidClockEventKind.Phase).Select(e => e.Phase), what);
            Assert.AreEqual(1, events.Count(e => e.Kind == RaidClockEventKind.Warning), what);
            Assert.AreEqual(0, clock.Allowed(5, 0), what);
        }

        [Test]
        public void NoMap_SendsAnybody_ByDayByNightAndForBeginners()
        {
            Assert.IsFalse(new RaidClockSettings().Reinforcements, "the default");
            foreach (RaidMap map in RaidMaps.All.Where(m => m.Clock != null))
            {
                SendsNobody(map.Clock, map.Id);
                SendsNobody(NightRaid.Clock(map.Clock), map.Id + " at night");
                SendsNobody(BeginnerValeria.Clock(map.Clock), map.Id + " for beginners");
            }
        }

        [Test]
        public void SkippingAhead_SendsNobodyEither()
        {
            var clock = new RaidClock(new RaidClockSettings { Minutes = 12f });
            CollectionAssert.AreEqual(new[] { "Phase LastCall 0", "Phase Overtime 0" }, clock.Advance(5000f).Select(e => e.ToString()));
        }

        [Test]
        public void ItStaysCalm_UntilTheLastCall()
        {
            var clock = new RaidClock(new RaidClockSettings { Minutes = 10f });
            Run(clock, 599f);
            Assert.AreEqual(RaidPhase.Calm, clock.Phase);
            Assert.IsFalse(clock.ExitsForced);
            Run(clock, 1.5f);
            Assert.AreEqual(RaidPhase.LastCall, clock.Phase);
            Assert.IsTrue(clock.ExitsForced);
        }

        [Test]
        public void FactionWars_EverywhereButInTheOldTownAtTheBorderInTheHarborAndInTheMine()
        {
            foreach (RaidMap map in RaidMaps.All)
                Assert.AreEqual(map.Id != OldTownPlan.MapId && map.Id != CheckpointPlan.MapId && map.Id != HarborPlan.MapId && map.Id != MinePlan.MapId, FactionFeud.AllowedOn(map), map.Id);
            Assert.IsTrue(FactionFeud.AllowedOn(null));
        }

        // Nothing that belongs to Old Tungelheim may make an enemy or send for one. Reads the code itself, because an event
        // that did it would only show in a raid. Its boss does not either: his men come from BossBase, by the difficulty.
        [Test]
        public void OldTown_HasNoCodeThatMakesEnemiesOrCallsThem() => CallsNobody("Raid/OldTown", "Enemies/OldTown");

        // The same for Checkpoint Zero, its alarm and its events.
        [Test]
        public void Checkpoint_HasNoCodeThatMakesEnemiesOrCallsThem() => CallsNobody("Raid/Checkpoint", "Enemies/Checkpoint");

        // The same for Rust Harbor, its machines, its events and its boss.
        [Test]
        public void Harbor_HasNoCodeThatMakesEnemiesOrCallsThem() => CallsNobody("Raid/Harbor", "Enemies/Harbor");

        static void CallsNobody(string raid, string boss)
        {
            string scripts = Path.Combine(Application.dataPath, "_Project/Scripts");
            var files = new List<string>(Directory.GetFiles(Path.Combine(scripts, raid), "*.cs", SearchOption.AllDirectories));
            Assert.Greater(files.Count, 10);
            string enemies = Path.Combine(scripts, boss);
            if (Directory.Exists(enemies))
                files.AddRange(Directory.GetFiles(enemies, "*.cs", SearchOption.AllDirectories));
            string[] forbidden =
            {
                @"\bEnemyRoster\b", @"\bEventSquads\b", @"\bSirenSquads\b", @"\bEnemyContent\b", @"\bAddComponent<\s*(RangedEnemy|SquadBrain)", @"\bSquadBrain\s*\.\s*All\b", @"\.\s*SendTo\s*\(", @"\.\s*Alarm\s*\(",
                @"\bCallWave\b", @"\bCallHelp\b", @"\bSummon", @"""Enemy_", @"\bCheatActions\b"
            };
            var bad = new List<string>();
            foreach (string file in files)
            {
                string code = Regex.Replace(File.ReadAllText(file), @"//[^\n]*", "");
                foreach (string pattern in forbidden)
                    if (Regex.IsMatch(code, pattern))
                        bad.Add($"{Path.GetFileName(file)}: {pattern}");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        // ---------- the storm ----------

        [Test]
        public void Storm_HurtsOnlyAfterTheLastCall_AndLessIndoors()
        {
            var clock = new RaidClock(new RaidClockSettings { Minutes = 1f, LastCallSeconds = 60f });
            clock.Advance(119f);
            Assert.AreEqual(0f, StormToll.PerSecond(clock, false, false));
            clock.Advance(1f);
            Assert.AreEqual(3f, StormToll.PerSecond(clock, false, false));
            Assert.AreEqual(1f, StormToll.PerSecond(clock, true, false));
            Assert.AreEqual(1.5f, StormToll.PerSecond(clock, false, true), "a beginner loses half");
            Assert.AreEqual(0.5f, StormToll.PerSecond(clock, true, true));
        }

        [Test]
        public void Storm_DoesNotHurt_WhereWavesHunt()
        {
            var clock = new RaidClock(new RaidClockSettings { Reinforcements = true, Minutes = 1f });
            clock.Advance(1000f);
            Assert.AreEqual(RaidPhase.Overtime, clock.Phase);
            Assert.AreEqual(0f, StormToll.PerSecond(clock, false, false));
        }

        [Test]
        public void Storm_TakesTheSame_AtEveryFrameRate()
        {
            foreach (float dt in new[] { 1f / 120f, 1f / 30f, 0.4f, 2.5f })
            {
                float since = 0f;
                int bites = 0;
                for (int i = 0; i < Mathf.RoundToInt(60f / dt); i++)
                    bites += StormToll.Bites(ref since, dt);
                Assert.AreEqual(60f / StormToll.Tick, bites, 1f, $"dt {dt}");
            }
        }

        [Test]
        public void Storm_WarnsBeforeItHurts_BeginnersMoreOften()
        {
            StringAssert.Contains("2:00", StormToll.EarlyWarning(120f, false));
            StringAssert.Contains("health", StormToll.EarlyWarning(120f, true));
            StringAssert.Contains("exit", StormToll.EarlyWarning(120f, true));
            StringAssert.Contains("1:00", StormToll.LastCall(60f));
            int said = 0;
            for (float left = 120f; left > 0f; left -= 0.1f)
                said += StormToll.Reminder(left, left - 0.1f) >= 0 ? 1 : 0;
            Assert.AreEqual(2, said);
            foreach (RaidMap map in RaidMaps.All.Where(m => m.Clock != null))
            {
                Assert.GreaterOrEqual(map.Clock.WarnBefore, 120f, map.Id);
                Assert.GreaterOrEqual(map.Clock.LastCallSeconds, 30f, map.Id);
            }
        }

        [Test]
        public void Storm_LineShowsWhatItTakes()
        {
            Assert.AreEqual("", StormToll.LineFor(0f, false));
            Assert.AreEqual("STORM -3 HEALTH/S", StormToll.LineFor(3f, false));
            Assert.AreEqual("STORM -0.5 HEALTH/S INDOORS", StormToll.LineFor(0.5f, true));
        }

        [Test]
        public void OldTown_ShelterIsUnderTheRoofs_NotOnThem()
        {
            foreach (OldTownPlan.House house in OldTownPlan.Houses)
            {
                var middle = new Vector3(house.Area.center.x, 0f, house.Area.center.y);
                Assert.IsTrue(StormToll.UnderRoofOfOldTown(middle, 0f), house.Id);
                Assert.IsTrue(StormToll.UnderRoofOfOldTown(middle, 4f), house.Id);
                Assert.IsFalse(StormToll.UnderRoofOfOldTown(middle, OldTownPlan.RoofLevel), house.Id + " roof");
            }
            foreach (OldTownPlan.TunnelStair stair in OldTownPlan.Stairs)
            {
                Assert.IsTrue(StormToll.UnderRoofOfOldTown(stair.Below, 0f), stair.Id);
                Assert.IsFalse(StormToll.UnderRoofOfOldTown(stair.Town, 0f), stair.Id);
            }
            Assert.IsFalse(StormToll.UnderRoofOfOldTown(OldTownPlan.BossHome, 0f), "the hall has no roof");
            Assert.IsFalse(StormToll.UnderRoofOfOldTown(new Vector3(0f, 0f, 8f), 0f), "market");
        }
    }
}
