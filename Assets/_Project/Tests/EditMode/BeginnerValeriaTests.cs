using System.Collections.Generic;
using System.Linq;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dustline.Tests
{
    // The first map is easy up to level 10: single enemies, a boss without guards.
    public class BeginnerValeriaTests
    {
        static BeginnerValeria.Member M(EnemyRank rank, EnemyRole role = EnemyRole.Gunner) => new BeginnerValeria.Member(rank, role);

        [Test]
        public void OnlyValeria_AndOnlyUpToLevelTen()
        {
            Assert.IsTrue(BeginnerValeria.AppliesTo("valeria", 1));
            Assert.IsTrue(BeginnerValeria.AppliesTo("valeria", 10));
            Assert.IsFalse(BeginnerValeria.AppliesTo("valeria", 11));
            Assert.IsFalse(BeginnerValeria.AppliesTo("suburbs", 1));
            Assert.IsFalse(BeginnerValeria.AppliesTo(null, 1));
        }

        [Test]
        public void Boss_StandsAlone_EvenWhenAPairIsRolled()
        {
            var squad = new[] { M(EnemyRank.Raider), M(EnemyRank.Boss), M(EnemyRank.Raider, EnemyRole.Stormer) };
            CollectionAssert.AreEqual(new[] { 1 }, BeginnerValeria.Keep(squad, true, new System.Random(1)));
        }

        [Test]
        public void Squads_KeepOneOrTwo_PlainGunnersFirst()
        {
            var squad = new[] { M(EnemyRank.Raider, EnemyRole.Marksman), M(EnemyRank.Raider), M(EnemyRank.Raider) };
            for (int seed = 0; seed < 30; seed++)
            {
                List<int> one = BeginnerValeria.Keep(squad, false, new System.Random(seed));
                Assert.AreEqual(1, one.Count);
                Assert.AreNotEqual(0, one[0], "the marksman goes first");
                CollectionAssert.AreEqual(new[] { 1, 2 }, BeginnerValeria.Keep(squad, true, new System.Random(seed)));
            }
        }

        [Test]
        public void Reinforcements_ComeOneByOne_AndTheMapsOwnClockStays()
        {
            RaidClockSettings normal = RaidMaps.All.First(m => m.Id == "valeria").Clock;
            int before = normal.WaveSize;
            foreach (RaidClockSettings from in new[] { normal, NightRaid.Clock(normal) })
            {
                RaidClockSettings easy = BeginnerValeria.Clock(from);
                Assert.AreEqual(1, easy.WaveSize);
                Assert.That(easy.OvertimeWaveSize, Is.LessThanOrEqualTo(2));
                Assert.That(easy.MaxAlive, Is.LessThanOrEqualTo(2));
            }
            Assert.AreEqual(before, normal.WaveSize);
        }

        [Test]
        public void Scene_HasHalfTheEnemies_AFewPairs_AndALonelyWarlord()
        {
            const string Path = "Assets/_Project/Scenes/Raid.unity";
            for (int seed = 0; seed < 4; seed++)
            {
                var scene = EditorSceneManager.OpenPreviewScene(Path);
                try
                {
                    GameObject[] roots = scene.GetRootGameObjects();
                    SquadBrain[] brains = roots.SelectMany(r => r.GetComponentsInChildren<SquadBrain>(true)).ToArray();
                    int before = roots.Sum(r => r.GetComponentsInChildren<RangedEnemy>(true).Length);
                    BeginnerValeria.Thin(roots, seed * 7919);
                    RangedEnemy[] left = roots.SelectMany(r => r.GetComponentsInChildren<RangedEnemy>(true)).ToArray();

                    Assert.That(left.Length, Is.LessThanOrEqualTo(before * 6 / 10), $"{left.Length} of {before}");
                    Assert.That(brains.Count(b => b.Members.Count == 2), Is.LessThanOrEqualTo(BeginnerValeria.MostPairs));
                    Assert.IsTrue(brains.All(b => b.Members.Count >= 1 && b.Members.Count <= 2 && b.Members.All(m => m != null)));
                    Assert.AreEqual(1, brains.Single(b => b.Members.Any(m => m.Definition.Rank == EnemyRank.Boss)).Members.Count);
                    Assert.IsTrue(left.Any(e => e.Definition.Rank == EnemyRank.Raider), "raider quests stay possible");
                    CollectionAssert.AreEquivalent(brains.SelectMany(b => b.Members), left, "nobody without a squad");
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                }
            }
        }

        [Test]
        public void EveryStart_IsClear_AndTheSquadsStandApart()
        {
            RaidMap map = RaidMaps.All.First(m => m.Id == "valeria");
            for (int i = 0; i < map.Spawns.Length; i++)
            {
                int level = i % 2 == 0 ? 1 : 8;
                var start = new Vector3(map.Spawns[i].x, 0f, map.Spawns[i].y);
                var scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/Raid.unity");
                try
                {
                    GameObject[] roots = scene.GetRootGameObjects();
                    BeginnerValeria.Thin(roots, i * 31);
                    BeginnerValeria.Space(roots, start, level, i * 31);
                    SquadBrain[] brains = roots.SelectMany(r => r.GetComponentsInChildren<SquadBrain>(true)).ToArray();
                    RangedEnemy[] left = roots.SelectMany(r => r.GetComponentsInChildren<RangedEnemy>(true)).ToArray();
                    float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

                    Assert.That(left.Length, Is.InRange(4, BeginnerValeria.MostEnemies(level)), $"start {i}");
                    Assert.AreEqual(1, left.Count(e => e.Definition.Rank == EnemyRank.Boss));
                    Assert.IsTrue(left.Any(e => e.Definition.Rank == EnemyRank.Raider), "raider quests stay possible");
                    Assert.IsTrue(left.Any(e => e.Definition.Rank == EnemyRank.Scavenger), "scavenger quests stay possible");
                    CollectionAssert.AreEquivalent(brains.SelectMany(b => b.Members), left, "nobody without a squad");
                    foreach (RangedEnemy enemy in left)
                        Assert.That(Flat(enemy.transform.position, start), Is.GreaterThan(BeginnerValeria.StartClear - 4f), $"start {i}: {enemy.name}");
                    foreach (SquadBrain brain in brains)
                    {
                        Assert.IsTrue(brain.Waypoints.All(w => Flat(w, start) >= BeginnerValeria.RouteClear), $"start {i}: {brain.name} walks by");
                        foreach (SquadBrain other in brains)
                            if (other != brain)
                                Assert.That(Flat(brain.Members[0].transform.position, other.Members[0].transform.position), Is.GreaterThan(BeginnerValeria.Apart - 4f));
                    }
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                }
            }
        }
    }
}
