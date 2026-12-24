using System;
using System.IO;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The one table behind the difficulties: every column gets harder, every map is rated along the way they unlock, and
    // the player can read it.
    public class DifficultyRulesTests
    {
        static readonly RaidDifficulty[] All = { RaidDifficulty.Easy, RaidDifficulty.Medium, RaidDifficulty.Hard, RaidDifficulty.VeryHard };

        [Test]
        public void SavedNumbers_StayValid()
        {
            CollectionAssert.AreEqual(All, Enum.GetValues(typeof(RaidDifficulty)));
            for (int i = 0; i < All.Length; i++)
                Assert.AreEqual(i, (int)All[i]);
        }

        [Test]
        public void EveryColumn_GetsHarder()
        {
            (string name, Func<DifficultyRules.Row, float> of)[] columns =
            {
                ("sent away", r => -r.SentAway), ("extra member", r => r.ExtraMember),
                ("patrolmen", r => r.Patrols * r.PatrolSize), ("camps", r => r.CampsMin + r.CampsMax), ("specialists", r => r.Specialists),
                ("alarm time", r => -r.AlarmSeconds), ("alarm reach", r => r.AlarmReach), ("stronghold", r => r.FortMen), ("at home", r => r.Indoors), ("lived in", r => r.Homes), ("men at home", r => r.HomeMen), ("most", r => r.Most)
            };
            foreach (var column in columns)
                for (int i = 1; i < All.Length; i++)
                    Assert.Greater(column.of(DifficultyRules.Of(All[i])), column.of(DifficultyRules.Of(All[i - 1])), $"{column.name}, {All[i]}");
            for (int i = 1; i < All.Length; i++)
            {
                DifficultyRules.Row row = DifficultyRules.Of(All[i]), before = DifficultyRules.Of(All[i - 1]);
                Assert.GreaterOrEqual(row.CampGuards, before.CampGuards);
                Assert.GreaterOrEqual(row.AlarmSquads, before.AlarmSquads);
                Assert.GreaterOrEqual(row.ArrivalsMin, before.ArrivalsMin);
                Assert.GreaterOrEqual(row.ArrivalsMax, before.ArrivalsMax);
                Assert.GreaterOrEqual(row.ArrivalSizeMax, before.ArrivalSizeMax);
                Assert.GreaterOrEqual(row.BodySight, before.BodySight);
                Assert.GreaterOrEqual(row.BodySeconds, before.BodySeconds);
                Assert.GreaterOrEqual(row.WarySeconds, before.WarySeconds);
                Assert.GreaterOrEqual(row.PatrolSize, before.PatrolSize);
                Assert.GreaterOrEqual(row.CampsMin, before.CampsMin);
                Assert.GreaterOrEqual(row.CampsMax, row.CampsMin);
            }
        }

        [Test]
        public void Maps_GetHarderInTheOrderTheyOpen()
        {
            RaidMap[] maps = RaidMaps.All.OrderBy(m => m.UnlockLevel).ToArray();
            for (int i = 1; i < maps.Length; i++)
                Assert.GreaterOrEqual(maps[i].Difficulty, maps[i - 1].Difficulty, maps[i].Id);
            Assert.AreEqual(RaidDifficulty.Easy, RaidMaps.Get("valeria").Difficulty);
            Assert.AreEqual(RaidDifficulty.VeryHard, RaidMaps.Get("checkpoint").Difficulty);
            foreach (RaidDifficulty difficulty in All)
                Assert.IsTrue(maps.Any(m => m.Available && m.Difficulty == difficulty), difficulty + " is on no map");
        }

        [Test]
        public void HardMaps_SendFewerAway_ButNeverOutsideTheRange()
        {
            foreach (RaidMap map in RaidMaps.All.Where(m => m.Available))
            {
                Assert.That(DifficultyRules.Fewest(map), Is.InRange(map.EnemiesMin, map.EnemiesMax - 3), map.Id);
                Assert.Greater(DifficultyRules.Of(map).Most, map.EnemiesMax, map.Id + ": room for camps");
            }
            Assert.AreEqual(10, DifficultyRules.Fewest(RaidMaps.Get("valeria")));
            Assert.AreEqual(25, DifficultyRules.Fewest(RaidMaps.Get("checkpoint")));
        }

        [Test]
        public void ThePlayerCanReadIt_AndEveryDifficultyHasItsColor()
        {
            Assert.AreEqual("Very Hard", RaidDifficulty.VeryHard.Label());
            string map = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Resources/UI/WorldMap.uss"));
            string hub = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/UI/Hub/HubScreen.uss"));
            foreach (RaidDifficulty difficulty in All)
            {
                Assert.AreEqual(difficulty.ToString().ToLowerInvariant(), difficulty.Css());
                StringAssert.Contains($".wm-{difficulty.Css()} .wm-badge", map);
                StringAssert.Contains($".wm-{difficulty.Css()} .wm-badge", map);
                StringAssert.Contains($".rs-diff-{difficulty.Css()} ", hub);
            }
        }

        // How hard one enemy hits and how many are veterans has one source, by map: RaidThreat. It has to agree with the names.
        [Test]
        public void ThreatOfTheMaps_AgreesWithTheirDifficulty()
        {
            RaidMap[] maps = RaidMaps.All.Where(m => m.Available).ToArray();
            foreach (RaidMap a in maps)
                foreach (RaidMap b in maps.Where(b => b.Difficulty > a.Difficulty))
                {
                    Assert.Greater(Dustline.Enemies.RaidThreat.For(b.Id, 60).Damage, Dustline.Enemies.RaidThreat.For(a.Id, 60).Damage, $"{a.Id}, {b.Id}");
                    Assert.GreaterOrEqual(Dustline.Enemies.RaidThreat.For(b.Id, 60).Elite, Dustline.Enemies.RaidThreat.For(a.Id, 60).Elite, $"{a.Id}, {b.Id}");
                }
        }
    }
}
