using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Tests
{
    // The random start points of the raid maps and the exits that open late next to them.
    public class RaidSpawnsTests
    {
        static readonly Vector2[] Sample = { new Vector2(0f, 0f), new Vector2(50f, 0f), new Vector2(0f, 50f), new Vector2(50f, 50f) };
        static readonly Vector3[] Nobody = new Vector3[0];

        static IEnumerable<RaidMap> Playable => RaidMaps.All.Where(m => m.Available);

        static (Vector3 at, ExitRule rule)[] Exits(string map)
        {
            switch (map)
            {
                case "valeria": return ValeriaLayout.Exits.Select(e => (e.Position, e.Rule)).ToArray();
                case "suburbs": return SuburbsLayout.Extractions.Select(e => (e.Position, ExitRule.Always)).ToArray();
                case "industrial": return IndustrialLayout.Exits.Where(e => !e.Hidden).Select(e => (new Vector3(e.At.x, 0f, e.At.y), e.Rule)).ToArray();
                case "fields": return HarvestLayout.Exits.Select(e => (e.Position, e.Rule)).ToArray();
                case "depot": return DepotLayout.Exits.Select(e => (e.Position, e.Rule)).ToArray();
                case "forest": return ForestLayout.Exits.Select(e => (e.Position, e.Rule)).ToArray();
                case "quarry": return QuarryLayout.Exits.Select(e => (QuarryLayout.ExitPosition(e), e.Rule)).ToArray();
                case "oldtown": return OldTownLayout.Exits.Select(e => (OldTownLayout.ExitPosition(e), e.Rule)).ToArray();
                case "checkpoint": return CheckpointLayout.Exits.Select(e => (e.Position, e.Rule)).ToArray();
                case "mine": return MineLayout.Exits.Select(e => (e.Position, e.Rule)).ToArray();
                case "harbor": return HarborLayout.Exits.Select(e => (e.Position, e.Rule)).ToArray();
                default: return null;
            }
        }

        [Test]
        public void EveryMap_HasFiveOrMoreStarts_FarApart()
        {
            foreach (RaidMap map in Playable)
            {
                Assert.That(map.Spawns.Length, Is.InRange(5, 6), map.Id);
                foreach (Vector2 a in map.Spawns)
                    Assert.AreEqual(1, map.Spawns.Count(b => Vector2.Distance(a, b) < 20f), $"{map.Id} {a}");
            }
        }

        [Test]
        public void EveryStart_HasAnExitThatIsOpenAtOnce_AndNoneThatCanBeTakenNextToIt()
        {
            foreach (RaidMap map in Playable)
            {
                var exits = Exits(map.Id);
                Assert.IsNotNull(exits, map.Id + ": add its exits to this test");
                foreach (Vector2 spawn in map.Spawns)
                {
                    var open = exits.Where(e => ExitRules.IsOpen(e.rule, 300f, 0f, false, RaidSpawns.ExitDelay(spawn, e.at))).ToArray();
                    Assert.That(open.Length, Is.GreaterThan(0), $"{map.Id} {spawn}: every exit is shut at the start");
                    foreach (var e in open)
                        Assert.That(Vector2.Distance(spawn, new Vector2(e.at.x, e.at.z)), Is.GreaterThanOrEqualTo(RaidSpawns.NearExit), $"{map.Id} {spawn}");
                }
            }
        }

        [Test]
        public void EveryStart_IsOnFreeGround_AwayFromTheBoss()
        {
            var meshes = new Dictionary<string, string> { ["valeria"] = "Raid", ["suburbs"] = "Raid_Suburbs", ["industrial"] = "Raid_Industrial", ["fields"] = "Raid_Harvest", ["depot"] = "Raid_Depot", ["forest"] = "Raid_Forest", ["quarry"] = "Raid_Quarry", ["oldtown"] = "Raid_OldTown", ["checkpoint"] = "Raid_Checkpoint", ["harbor"] = "Raid_Harbor", ["mine"] = "Raid_Mine" };
            // each map far away from the others and from the open scene, whose NavMesh is loaded as well
            Vector3 shift = Vector3.zero;
            foreach (RaidMap map in Playable)
            {
                shift += new Vector3(1000f, 0f, 0f);
                var data = AssetDatabase.LoadAssetAtPath<NavMeshData>($"Assets/_Project/Scenes/{meshes[map.Id]}_NavMesh.asset");
                Assert.IsNotNull(data, map.Id);
                NavMeshDataInstance mesh = NavMesh.AddNavMeshData(data, shift, Quaternion.identity);
                try
                {
                    foreach (Vector2 s in map.Spawns)
                    {
                        Assert.IsTrue(NavMesh.SamplePosition(shift + new Vector3(s.x, 0f, s.y), out NavMeshHit hit, 0.6f, NavMesh.AllAreas), $"{map.Id} {s}: not on the NavMesh");
                        Assert.That(hit.position.y, Is.LessThan(0.3f), $"{map.Id} {s}: not on the ground");
                        Assert.IsTrue(!NavMesh.FindClosestEdge(hit.position, out NavMeshHit edge, NavMesh.AllAreas) || edge.distance > 1f, $"{map.Id} {s}: too tight");
                    }
                }
                finally
                {
                    mesh.Remove();
                }

                foreach (Vector3 home in MapBosses.HomesFor(map.Scene))
                    foreach (Vector2 s in map.Spawns)
                        Assert.That(Vector2.Distance(s, new Vector2(home.x, home.z)), Is.GreaterThan(33f), $"{map.Id} {s}: next to a boss");
            }
        }

        [Test]
        public void Pick_ReachesEveryStart_NeverTheLastOne()
        {
            var seen = new HashSet<int>();
            for (int seed = 0; seed < 200; seed++)
            {
                seen.Add(RaidSpawns.Pick(Sample, Nobody, seed));
                Assert.AreNotEqual(2, RaidSpawns.Pick(Sample, Nobody, seed, 2));
                Assert.AreEqual(RaidSpawns.Pick(Sample, Nobody, seed), RaidSpawns.Pick(Sample, Nobody, seed), "same seed, same raid");
            }
            Assert.AreEqual(Sample.Length, seen.Count);
        }

        [Test]
        public void Pick_LeavesOutStartsWithEnemies()
        {
            var enemies = new[] { new Vector3(52f, 0f, 3f), new Vector3(1f, 0f, 45f), new Vector3(50f, 0f, 50f) };
            for (int seed = 0; seed < 50; seed++)
                Assert.AreEqual(0, RaidSpawns.Pick(Sample, enemies, seed, 0), "the only free one, even twice in a row");
            Assert.AreEqual(0, RaidSpawns.Pick(Sample, enemies.Append(Vector3.zero).ToArray(), 1), "none free: the first");
        }

        [Test]
        public void HeldBackExit_OpensLater_ButNotEarlierThanItsRule()
        {
            Assert.IsFalse(ExitRules.IsOpen(ExitRule.Always, 0f, 239f, false, 240f));
            Assert.IsTrue(ExitRules.IsOpen(ExitRule.Always, 0f, 240f, false, 240f));
            Assert.IsFalse(ExitRules.IsOpen(ExitRule.CallIn, 0f, 10f, false, 240f));
            Assert.IsFalse(ExitRules.IsOpen(ExitRule.OpensAfter, 300f, 250f, false, 240f));
            Assert.IsTrue(ExitRules.IsOpen(ExitRule.Always, 0f, 1f, true, 240f), "the storm opens every exit");
            Assert.AreEqual("opens in 4:00", ExitRules.Status(ExitRule.CallIn, 0f, 0f, false, 240f));
            Assert.AreEqual("call-in, loud", ExitRules.Status(ExitRule.CallIn, 0f, 240f, false, 240f));
        }
    }
}
