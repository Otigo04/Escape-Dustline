using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The raiders who walk into a raid under way (Raid/Arrivals): few, late, far apart, only on hard maps.
    public class ArrivalTests
    {
        static IEnumerable<RaidMap> Maps => RaidMaps.All.Where(m => m.Available && m.Clock != null);

        [Test]
        public void EasyAndMediumMaps_HaveNone()
        {
            foreach (RaidMap map in Maps)
            {
                DifficultyRules.Row rules = DifficultyRules.Of(map);
                Assert.AreEqual(map.Difficulty >= RaidDifficulty.Hard, rules.ArrivalsMax > 0, map.Id);
                if (rules.ArrivalsMax == 0)
                    Assert.AreEqual(0, new ArrivalClock(rules, map.Clock.Duration, new System.Random(1)).Left, map.Id);
            }
        }

        [Test]
        public void Groups_KeepTheirGap_AndNobodyComesEarlyOrAtTheEnd()
        {
            foreach (RaidMap map in Maps)
            {
                DifficultyRules.Row rules = DifficultyRules.Of(map);
                var counts = new HashSet<int>();
                for (int seed = 0; seed < 200; seed++)
                {
                    IReadOnlyList<float> times = new ArrivalClock(rules, map.Clock.Duration, new System.Random(seed)).Times;
                    counts.Add(times.Count);
                    Assert.That(times.Count, Is.InRange(rules.ArrivalsMin, rules.ArrivalsMax), map.Id);
                    for (int i = 0; i < times.Count; i++)
                    {
                        Assert.That(times[i], Is.InRange(rules.FirstArrival, map.Clock.Duration * ArrivalClock.LatestShare + 0.01f), map.Id);
                        if (i > 0)
                            Assert.GreaterOrEqual(times[i] - times[i - 1], rules.ArrivalGap - 0.01f, map.Id);
                    }
                }
                Assert.AreEqual(rules.ArrivalsMax - rules.ArrivalsMin + 1, counts.Count, map.Id + ": every number comes up");
            }
        }

        [Test]
        public void ThereAreMinutesOfQuietBetweenThem()
        {
            foreach (RaidDifficulty difficulty in new[] { RaidDifficulty.Hard, RaidDifficulty.VeryHard })
            {
                Assert.GreaterOrEqual(DifficultyRules.Of(difficulty).ArrivalGap, 180f);
                Assert.GreaterOrEqual(DifficultyRules.Of(difficulty).FirstArrival, 180f);
            }
        }

        // The player fights for a long time: whoever is due waits, and those after him do not come right behind.
        [Test]
        public void AFight_HoldsThemBack_AndTheGapCountsFromTheRealArrival()
        {
            DifficultyRules.Row rules = DifficultyRules.Of(RaidDifficulty.VeryHard);
            for (int seed = 0; seed < 50; seed++)
            {
                var clock = new ArrivalClock(rules, 1400f, new System.Random(seed));
                var came = new List<float>();
                for (float t = 0f; t < 1500f; t += 1f)
                    if (clock.Due(t, t > 640f))
                    {
                        clock.Came(t);
                        came.Add(t);
                    }
                Assert.IsNotEmpty(came);
                Assert.Greater(came[0], 640f);
                Assert.LessOrEqual(came.Last(), 1400f * ArrivalClock.LatestShare);
                for (int i = 1; i < came.Count; i++)
                    Assert.GreaterOrEqual(came[i] - came[i - 1], rules.ArrivalGap);
            }
        }

        [Test]
        public void WithoutAWayIn_TheyTryAgainLater()
        {
            var clock = new ArrivalClock(DifficultyRules.Of(RaidDifficulty.VeryHard), 1400f, new System.Random(3));
            float due = clock.Times[0] + 1f;
            Assert.IsTrue(clock.Due(due, true));
            int left = clock.Left;
            clock.NoWayIn(due);
            Assert.IsFalse(clock.Due(due + ArrivalClock.RetrySeconds - 1f, true));
            Assert.IsTrue(clock.Due(due + ArrivalClock.RetrySeconds, true));
            Assert.AreEqual(left, clock.Left);
        }

        [Test]
        public void Quiet_MeansNoFight_NoBoss_NoExit()
        {
            Assert.IsTrue(ArrivalClock.Quiet(float.PositiveInfinity, float.PositiveInfinity, false, false));
            Assert.IsFalse(ArrivalClock.Quiet(5f, float.PositiveInfinity, false, false));
            Assert.IsFalse(ArrivalClock.Quiet(100f, 30f, false, false));
            Assert.IsFalse(ArrivalClock.Quiet(100f, 100f, true, false));
            Assert.IsFalse(ArrivalClock.Quiet(100f, 100f, false, true));
        }

        [Test]
        public void AFullMap_TakesNoMore()
        {
            var random = new System.Random(5);
            foreach (RaidDifficulty difficulty in new[] { RaidDifficulty.Hard, RaidDifficulty.VeryHard })
            {
                DifficultyRules.Row rules = DifficultyRules.Of(difficulty);
                for (int i = 0; i < 100; i++)
                {
                    Assert.AreEqual(0, ArrivalClock.Size(rules, rules.Most, random));
                    Assert.AreEqual(0, ArrivalClock.Size(rules, rules.Most + 5, random));
                    Assert.LessOrEqual(ArrivalClock.Size(rules, rules.Most - 1, random), 1);
                    Assert.That(ArrivalClock.Size(rules, 10, random), Is.InRange(rules.ArrivalSizeMin, rules.ArrivalSizeMax));
                }
            }
        }

        [Test]
        public void WayIn_IsFarOutOfThePicture_AndNotAtTheBoss()
        {
            var none = new List<Vector3>();
            var player = new Vector3(10f, 0f, 10f);
            var far = new Vector3(80f, 0f, 10f);
            Assert.IsTrue(ArrivalPlan.MayEnter(far, player, false, none));
            Assert.IsFalse(ArrivalPlan.MayEnter(far, player, true, none));
            Assert.IsFalse(ArrivalPlan.MayEnter(new Vector3(40f, 0f, 10f), player, false, none));
            Assert.IsFalse(ArrivalPlan.MayEnter(far, player, false, new List<Vector3> { new Vector3(90f, 0f, 20f) }));
            Assert.Greater(ArrivalPlan.FromPlayer, Dustline.Combat.NoiseBus.Explosion, "out of earshot");
        }

        // Wherever the player is, some way in is far enough away.
        [Test]
        public void EveryHardMap_AlwaysHasAWayIn()
        {
            foreach (RaidMap map in Maps.Where(m => m.Difficulty >= RaidDifficulty.Hard))
                for (float x = -100f; x <= 100f; x += 20f)
                    for (float z = -100f; z <= 100f; z += 20f)
                        Assert.IsTrue(map.Spawns.Any(s => Vector2.Distance(s, new Vector2(x, z)) >= ArrivalPlan.FromPlayer), $"{map.Id} {x}, {z}");
        }

        [Test]
        public void NobodyWalksThroughTheMines()
        {
            Rect field = CheckpointPlan.MineFields[0];
            var west = new Vector3(field.xMin - 5f, 0f, field.center.y);
            var east = new Vector3(field.xMax + 5f, 0f, field.center.y);
            Assert.IsTrue(ArrivalPlan.Dangerous(CheckpointPlan.MapId, west, east));
            Assert.IsFalse(ArrivalPlan.Dangerous(CheckpointPlan.MapId, west, west + Vector3.left * 10f));
            Assert.IsFalse(ArrivalPlan.Dangerous("depot", west, east));
        }
    }
}
