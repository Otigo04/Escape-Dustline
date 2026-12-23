using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Raid;
using Dustline.World;
using NUnit.Framework;
using UnityEngine;
using Layout = Dustline.Raid.CheckpointLayout;

namespace Dustline.Tests
{
    // The plan of Checkpoint Zero, without a scene.
    public class CheckpointLayoutTests
    {
        // nothing stands in anything else or in a lane, every start, exit, quest place, container and post can be reached on its
        // storey, every passage leads through the wall by itself, the walk hangs together, every road leads somewhere
        [Test]
        public void TheWholePlan_HasNoProblems()
        {
            List<string> problems = CheckpointCheck.Problems();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void TheMap_IsWide_AndTheWallCutsItFromEdgeToEdge()
        {
            Assert.AreEqual(130f, Layout.HalfX);
            Assert.AreEqual(80f, Layout.HalfZ);
            Assert.AreEqual(-Layout.HalfZ, CheckpointPlan.Sections[0].South);
            Assert.AreEqual(Layout.HalfZ, CheckpointPlan.Sections[CheckpointPlan.Sections.Length - 1].North);
            Assert.AreEqual(5, CheckpointPlan.Passages.Length);
        }

        [Test]
        public void Ids_AreUnique()
        {
            foreach (var ids in new[] { Layout.Squads.Select(s => s.Id), Layout.Exits.Select(e => e.Id), Layout.QuestPlaces.Select(p => p.Id), Layout.Landmarks.Select(m => m.Id), Layout.Lockers.Select(l => l.Id), Layout.SafePaths.Select(p => p.Id), Layout.Ways.Select(w => w.Id) })
                CollectionAssert.AllItemsAreUnique(ids.ToArray());
        }

        // the director looks for them by name
        [Test]
        public void EveryEvent_HasItsSpot()
        {
            foreach (string id in new[] { "breakthrough", "balloon", "border_open", "lost_luggage", "fireworks", "thunderstorm" })
                Assert.IsTrue(Layout.EventSpots.Any(e => e.Id == id), id);
        }

        [Test]
        public void EverySection_HasItsLocker_ExceptTheBreach()
        {
            Assert.AreEqual(Storeys.Height * 2f, CheckpointPlan.WalkLevel, 0.001f);
            foreach (Layout.Locker l in Layout.Lockers)
                Assert.AreNotEqual(CheckpointPlan.SectionKind.Breach, CheckpointPlan.Sections.Single(s => s.Id == l.Id).Kind);
        }

        // the events copy them
        [Test]
        public void ACrateAndAWeaponCase_AreThere()
        {
            foreach (string kind in new[] { "SupplyCrate", "WeaponCase" })
                Assert.IsTrue(Layout.Containers.Any(c => c.Model == kind), kind);
        }

        [Test]
        public void TheTank_FindsCarsOnItsWay()
        {
            Assert.IsNotEmpty(Layout.CrushableCars);
            foreach (Layout.CrushableCar car in Layout.CrushableCars)
            {
                float near = float.MaxValue;
                for (int i = 1; i < Layout.TankCourse.Length; i++)
                    near = Mathf.Min(near, Layout.SegmentDistance(Layout.Flat(car.Position), Layout.Flat(Layout.TankCourse[i - 1]), Layout.Flat(Layout.TankCourse[i])));
                Assert.Less(near, Layout.TankLane * 0.5f, $"{car.Model} at {car.Position}");
            }
        }

        [Test]
        public void Paulingo_WaitsAloneOnThePlaza()
        {
            Layout.Squad boss = Layout.Squads.Single(s => s.Boss);
            Assert.AreEqual(CheckpointPlan.BossHome, boss.Position);
            Assert.AreEqual("Enemy_Paulingo", boss.Members.Single().Prefab);
            CollectionAssert.AreEqual(new[] { CheckpointPlan.BossHome }, Layout.BossHomes());
            foreach (Layout.Squad s in Layout.Squads.Where(s => !s.Boss))
                Assert.Greater(Vector2.Distance(Layout.Flat(s.Position), Layout.Flat(CheckpointPlan.BossHome)), CheckpointPlan.ArenaRadius, s.Id);
        }

        [Test]
        public void EveryModel_IsThere_AndMeasured()
        {
            IEnumerable<string> pieces = Layout.WallModels.Values.Concat(Layout.Landmarks.Select(m => m.Model)).Concat(Layout.CrushableCars.Select(c => c.Model)).Concat(Layout.Fences.Select(f => f.Piece))
                .Concat(Layout.Props.Concat(Layout.Barricades).Concat(Layout.Piers).Concat(Layout.Backdrop).Select(p => p.Piece)).Concat(CheckpointContent.Needed).Concat(new[] { "Wall_End", "Wall_Apron_8" });
            string[] missing = pieces.Distinct().Where(p => !File.Exists(CheckpointKit.PathOf(p)) || !CheckpointMeasures.Models.ContainsKey(p)).ToArray();
            Assert.IsEmpty(missing, "no model, or run tools/checkpoint_measures.py: " + string.Join(", ", missing));
        }
    }
}
