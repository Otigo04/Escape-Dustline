using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Blocker = Dustline.Raid.SuburbsLayout.Blocker;
using Squad = Dustline.Raid.SuburbsLayout.Squad;

namespace Dustline.Tests
{
    public class SuburbsLayoutTests
    {
        static IEnumerable<(string label, Vector3 point)> AllPoints()
        {
            yield return ("start", SuburbsLayout.PlayerStart);
            foreach (var e in SuburbsLayout.Extractions)
                yield return ("extraction " + e.Id, e.Position);
            foreach (var s in SuburbsLayout.Squads)
                yield return ("squad " + s.Id, s.Position);
            foreach (var c in SuburbsLayout.Containers)
                yield return ($"container {c.Model} at {c.X},{c.Z}", new Vector3(c.X, 0f, c.Z));
        }

        [Test]
        public void Buildings_StayInsideTheMap_AndDoNotOverlap()
        {
            var all = SuburbsLayout.Buildings.Select(b => (b.Id, b.Footprint))
                .Concat(SuburbsLayout.Blockers.Select(b => (b.Id, b.Area))).ToList();

            foreach (var (id, rect) in all)
            {
                Assert.GreaterOrEqual(rect.xMin, -SuburbsLayout.Half, id);
                Assert.LessOrEqual(rect.xMax, SuburbsLayout.Half, id);
                Assert.GreaterOrEqual(rect.yMin, -SuburbsLayout.Half, id);
                Assert.LessOrEqual(rect.yMax, SuburbsLayout.Half, id);
            }

            for (int i = 0; i < all.Count; i++)
                for (int j = i + 1; j < all.Count; j++)
                    Assert.IsFalse(all[i].Item2.Overlaps(all[j].Item2), $"{all[i].Item1} overlaps {all[j].Item1}");
        }

        [Test]
        public void EveryPoint_IsInsideTheMap_AndNotInsideSolidThings()
        {
            foreach (var (label, p) in AllPoints())
            {
                Assert.LessOrEqual(Mathf.Abs(p.x), SuburbsLayout.Half - 1f, label);
                Assert.LessOrEqual(Mathf.Abs(p.z), SuburbsLayout.Half - 1f, label);
                Assert.IsFalse(SuburbsLayout.IsSolid(p), label + " stands inside something solid");
            }
        }

        [Test]
        public void ThreeExtractions_AreFarApart_AndNotRightAtTheStart()
        {
            Assert.AreEqual(3, SuburbsLayout.Extractions.Length);
            foreach (var e in SuburbsLayout.Extractions)
                Assert.GreaterOrEqual(Vector3.Distance(e.Position, SuburbsLayout.PlayerStart), 15f, e.Id);

            for (int i = 0; i < 3; i++)
                for (int j = i + 1; j < 3; j++)
                    Assert.GreaterOrEqual(Vector3.Distance(SuburbsLayout.Extractions[i].Position, SuburbsLayout.Extractions[j].Position), 30f);
        }

        [Test]
        public void Squads_FollowTheGdd_WithOneBossBehindTheGate()
        {
            Assert.That(SuburbsLayout.Squads.Length, Is.InRange(6, 8));
            Squad[] bosses = SuburbsLayout.Squads.Where(s => s.Boss).ToArray();
            Assert.AreEqual(1, bosses.Length);
            Assert.AreEqual(SuburbsZone.SunsetHeights, bosses[0].Zone);
            foreach (Squad s in SuburbsLayout.Squads)
            {
                Assert.IsNotEmpty(s.Members, s.Id);
                Assert.IsTrue(s.Members.All(m => m.Count > 0), s.Id);
            }
        }

        [Test]
        public void EveryZone_HasABuilding_AndAtLeastThreeContainers()
        {
            foreach (SuburbsZone zone in System.Enum.GetValues(typeof(SuburbsZone)))
            {
                Assert.IsTrue(SuburbsLayout.Buildings.Any(b => b.Zone == zone), zone + " has no building");
                Assert.GreaterOrEqual(SuburbsLayout.Containers.Count(c => c.Zone == zone), 3, zone + " has too few containers");
            }
        }

        [Test]
        public void ContainerModels_AndEnemyPrefabs_Exist()
        {
            foreach (string model in SuburbsLayout.Containers.Select(c => c.Model).Distinct())
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Containers/Container_{model}.prefab"), model);

            foreach (string prefab in SuburbsLayout.Squads.SelectMany(s => s.Members).Select(m => m.Prefab).Distinct())
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Enemies/{prefab}.prefab"), prefab);
        }

        [Test]
        public void TheGate_IsTheOnlyWayNorth()
        {
            Blocker[] fence = SuburbsLayout.Blockers.Where(b => b.Id.StartsWith("fence")).OrderBy(b => b.Area.xMin).ToArray();
            Assert.AreEqual(2, fence.Length);
            Assert.AreEqual(-SuburbsLayout.Half, fence[0].Area.xMin, 0.01f);
            Assert.AreEqual(SuburbsLayout.Half, fence[1].Area.xMax, 0.01f);
            Assert.AreEqual(SuburbsLayout.GateWidth, fence[1].Area.xMin - fence[0].Area.xMax, 0.01f);
            Assert.AreEqual(fence[0].Area.yMin, fence[1].Area.yMin, 0.01f);

            // everything past the fence lies north of it
            float fenceZ = fence[0].Area.yMax;
            Assert.Greater(SuburbsLayout.Extractions.First(e => e.Id == "rail").Position.z, fenceZ);
        }
    }
}
