using System.Collections.Generic;
using System.Linq;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dustline.Tests
{
    // Every raid rolls how many enemies stand on the map, within the range of the map.
    public class EnemyRangeTests
    {
        static RaidMap[] Playable => RaidMaps.All.Where(m => m.Available).ToArray();

        static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        [Test]
        public void EveryPlayableMap_HasARange()
        {
            foreach (RaidMap map in Playable)
            {
                Assert.That(map.EnemiesMin, Is.GreaterThanOrEqualTo(5), map.Id);
                // Checkpoint Zero has more than half as much ground again as the other late maps
                Assert.That(map.EnemiesMax, Is.InRange(map.EnemiesMin + 4, map.Id == CheckpointPlan.MapId ? 28 : 26), map.Id);
            }
        }

        [Test]
        public void Roll_StaysInTheRange_ReachesBothEnds_AndIsHigherAtNight()
        {
            var random = new System.Random(5);
            int[] day = Enumerable.Range(0, 400).Select(_ => EnemyRange.Roll(8, 14, false, random)).ToArray();
            int[] night = Enumerable.Range(0, 400).Select(_ => EnemyRange.Roll(8, 14, true, random)).ToArray();
            Assert.AreEqual(8, day.Min());
            Assert.AreEqual(14, day.Max());
            Assert.AreEqual(11, night.Min());
            Assert.AreEqual(14, night.Max());
        }

        [Test]
        public void Choose_KeepsTheBoss_AndBothKinds_AndHitsTheNumber()
        {
            var squads = new List<EnemyRange.Squad> { new EnemyRange.Squad(new Vector3(60f, 0f, 60f), 5, EnemyRank.Boss) };
            for (int i = 0; i < 16; i++)
                squads.Add(new EnemyRange.Squad(new Vector3(i % 4 * 25f - 40f, 0f, i / 4 * 25f - 40f), 2 + i % 3, i < 14 ? EnemyRank.Raider : EnemyRank.Scavenger));
            for (int seed = 0; seed < 60; seed++)
            {
                int target = 9 + seed % 10;
                int[] keep = EnemyRange.Choose(squads, new Vector3(-40f, 0f, -40f), target, new System.Random(seed));
                Assert.AreEqual(target, keep.Sum(), $"seed {seed}");
                Assert.That(keep[0], Is.GreaterThan(0));
                Assert.IsTrue(Enumerable.Range(0, keep.Length).Any(i => keep[i] > 0 && squads[i].Rank == EnemyRank.Scavenger));
                Assert.AreEqual(0, keep[1], "next to the start");
            }
        }

        [Test]
        public void EveryScene_EndsUpInItsRange_WithItsBosses_AndNobodyNextToTheStart([ValueSource(nameof(Ids))] string id)
        {
            RaidMap map = RaidMaps.All.First(m => m.Id == id);
            var counts = new HashSet<int>();
            for (int seed = 0; seed < 5; seed++)
            {
                Vector2 spawn = map.Spawns[seed % map.Spawns.Length];
                var start = new Vector3(spawn.x, 0f, spawn.y);
                var scene = EditorSceneManager.OpenPreviewScene($"Assets/_Project/Scenes/{map.Scene}.unity");
                try
                {
                    GameObject[] roots = scene.GetRootGameObjects();
                    int Bosses() => roots.SelectMany(r => r.GetComponentsInChildren<RangedEnemy>(true)).Count(e => e.Definition.Rank == EnemyRank.Boss);
                    int bosses = Bosses();
                    int left = EnemyRange.Apply(roots, map, start, seed == 4, seed * 7919);
                    RangedEnemy[] enemies = roots.SelectMany(r => r.GetComponentsInChildren<RangedEnemy>(true)).ToArray();
                    counts.Add(left);

                    Assert.AreEqual(left, enemies.Length);
                    Assert.That(left, Is.InRange(map.EnemiesMin, map.EnemiesMax), $"seed {seed}");
                    Assert.AreEqual(bosses, Bosses());
                    SquadBrain[] brains = roots.SelectMany(r => r.GetComponentsInChildren<SquadBrain>(true)).ToArray();
                    Assert.IsTrue(brains.All(b => b.Members.Count > 0 && b.Members.All(m => m != null)), "no holes in a squad");
                    int near = enemies.Count(e => e.Definition.Rank != EnemyRank.Boss && Flat(e.transform.position, start) < EnemyRange.StartClear - 5f);
                    Assert.AreEqual(0, near, $"start {seed % map.Spawns.Length}");
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                }
            }
            Assert.That(counts.Count, Is.GreaterThan(1), "not the same number every time");
        }

        static IEnumerable<string> Ids => Playable.Select(m => m.Id);
    }
}
