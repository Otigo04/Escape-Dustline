using System.Collections.Generic;
using System.Linq;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Tests
{
    // Every boss is there in 40 % of the raids, on every map (Orhan, 25.12.2026).
    public class BossPresenceTests
    {
        [Test]
        public void EachBoss_IsThere_InFortyPercentOfTheRaids()
        {
            const int raids = 20000;
            var there = new int[3];
            // seeds as they come: milliseconds of the clock, some seconds apart
            for (int raid = 0; raid < raids; raid++)
            {
                bool[] rolled = BossPresence.Roll(3, 123456 + raid * 7919);
                for (int i = 0; i < 3; i++)
                    if (rolled[i])
                        there[i]++;
            }
            foreach (int count in there)
                Assert.AreEqual(0.4f, count / (float)raids, 0.02f);
        }

        // On a real map of each sort: one boss alone, and three with squads.
        [TestCase("Raid_Forest")]
        [TestCase("Raid_Industrial")]
        public void WhoIsAway_LeavesTheScene_AndHisSquadGoesOn(string name)
        {
            Scene scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{name}.unity", OpenSceneMode.Additive);
            try
            {
                GameObject[] roots = scene.GetRootGameObjects();
                List<BossBase> Bosses() => roots.SelectMany(r => r.GetComponentsInChildren<BossBase>(true)).ToList();
                int before = Bosses().Count, seed = 0;
                Assert.Greater(before, 0);
                while (BossPresence.Roll(before, seed).Any(b => b))
                    seed++;
                BossKind[] kinds = Bosses().Select(b => b.Kind).ToArray();
                Assert.IsEmpty(BossPresence.Apply(roots, seed));
                Assert.IsEmpty(Bosses());
                Assert.IsTrue(kinds.All(BossPresence.IsAway));
                foreach (SquadBrain brain in roots.SelectMany(r => r.GetComponentsInChildren<SquadBrain>(true)))
                {
                    Assert.Greater(brain.Members.Count, 0, brain.name);
                    Assert.IsTrue(brain.Members.All(m => m != null), brain.name);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                BossPresence.Apply(new GameObject[0], 0);
            }
        }

        [Test]
        public void GuardsOfABossWhoIsAway_KeepNoPlaces()
        {
            RaidMap map = RaidMaps.All.First(m => m.Id == "industrial");
            Assert.AreEqual(0, BossGuards.Extra(map, new BossKind[0]));
            Assert.AreEqual(BossGuards.AtStart(BossKind.Dynamo, map).Length, BossGuards.Extra(map, new[] { BossKind.Dynamo }));
            Assert.AreEqual(BossGuards.Extra(map), BossGuards.Extra(map, BossGuards.On(map.Id)));
        }
    }
}
