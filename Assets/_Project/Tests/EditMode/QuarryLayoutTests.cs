using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;
using Layout = Dustline.Raid.QuarryLayout;

namespace Dustline.Tests
{
    // The plan of Kestrel Quarry, without a scene.
    public class QuarryLayoutTests
    {
        // nothing stands in anything else, on a way or in a lane, nothing important is hidden, and every start, exit, quest
        // place, container and post can be reached, also by the haul road alone
        [Test]
        public void TheWholePlan_HasNoProblems()
        {
            List<string> problems = QuarryCheck.Problems();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void Counts_AreInTheRangeOfTheDesign()
        {
            Assert.That(Layout.Containers.Count(c => c.Variant == null), Is.InRange(70, 100));
            Assert.That(Layout.Squads.Length, Is.InRange(16, 30));
            Assert.AreEqual(6, Layout.PlayerStarts.Length);
            Assert.AreEqual(3, Layout.Exits.Length);
            Assert.AreEqual(6, Layout.ArenaRocks.Length);
            Assert.AreEqual(1, Layout.Squads.Count(s => s.Boss));
            foreach (QuarryZone zone in System.Enum.GetValues(typeof(QuarryZone)))
            {
                Assert.GreaterOrEqual(Layout.Containers.Count(c => c.Zone == zone && c.Variant == null), 4, zone.ToString());
                Assert.IsTrue(Layout.Squads.Any(s => s.Zone == zone), zone.ToString());
            }
            for (int level = 0; level < 3; level++)
                Assert.GreaterOrEqual(Layout.Squads.Count(s => s.Level == level), 4, "squads on level " + level);
        }

        [Test]
        public void Ids_AreUnique_AndVariantsExist()
        {
            foreach (var ids in new[] { Layout.Structures.Select(s => s.Id), Layout.Squads.Select(s => s.Id), Layout.Exits.Select(e => e.Id), Layout.QuestPlaces.Select(p => p.Id), Layout.Variants.Select(v => v.Id), Layout.Roads.Select(r => r.Id), Layout.BlastSites.Select(b => b.Id) })
                Assert.AreEqual(ids.Count(), ids.Distinct().Count());
            string[] used = Layout.Containers.Select(c => c.Variant).Concat(Layout.Squads.Select(s => s.Variant)).Concat(Layout.Props.Select(p => p.Variant)).Where(v => v != null).Distinct().ToArray();
            CollectionAssert.AreEquivalent(Layout.Variants.Select(v => v.Id), used);
        }

        [Test]
        public void EveryModel_IsThere_AndMeasured()
        {
            IEnumerable<string> pieces = Layout.Props.Select(p => p.Piece).Concat(QuarryDressing.Generate().Concat(QuarryDressing.Outside()).Select(s => s.Piece)).Concat(Layout.Structures.Select(s => s.Model))
                .Concat(QuarryWalls.Pieces().Concat(QuarryWalls.Behind()).Select(w => w.Model)).Concat(QuarryContent.Needed)
                .Concat(new[] { "Quarry_Ramp_6", "Quarry_Ramp_9", "Quarry_Siren", "Quarry_CableMast", "Quarry_ArenaRock", "Quarry_HaulTruck_Wreck" });
            foreach (string piece in pieces.Distinct())
            {
                Assert.IsTrue(File.Exists(QuarryKit.PathOf(piece)), piece);
                Assert.IsTrue(QuarryMeasures.Models.ContainsKey(piece), piece + ": run tools/quarry_measures.py");
            }
        }

        // the three levels meet at the edges, and the ramps lead from one to the next without a step
        [Test]
        public void Ramps_JoinTheLevels()
        {
            foreach (QuarryPlan.Ramp ramp in QuarryPlan.Ramps)
            {
                Assert.AreEqual(World.Storeys.Height, ramp.To.y - ramp.From.y, 0.001f, ramp.Id);
                Vector3 way = ramp.To - ramp.From;
                way.y = 0f;
                way.Normalize();
                Assert.AreEqual(ramp.From.y, QuarryPlan.GroundAt(ramp.From.x - way.x, ramp.From.z - way.z), 0.001f, ramp.Id + " foot");
                Assert.AreEqual(ramp.To.y, QuarryPlan.GroundAt(ramp.To.x + way.x, ramp.To.z + way.z), 0.001f, ramp.Id + " top");
            }
            Assert.AreEqual(2, QuarryPlan.Ramps.Count(r => !r.Buried), "the haul road");
        }

        // QuarryBlasts looks for the lamps of the sirens this far around a site
        [Test]
        public void EveryBlast_HasASirenNearby()
        {
            foreach (Layout.BlastSite site in Layout.BlastSites)
                Assert.IsTrue(Layout.Sirens.Any(s => Vector2.Distance(Layout.Flat(s), Layout.Flat(site.Center)) < 45f), site.Id);
        }

        [Test]
        public void Reinforcements_ComeFromEveryLevel()
        {
            Assert.IsTrue(Layout.ReinforcementSpots.Any(s => Layout.On(s).y < 1f));
            Assert.GreaterOrEqual(Layout.ReinforcementSpots.Count(s => Layout.On(s).y > 7f), 2);
        }

        [Test]
        public void TheBoss_WaitsInHisYard()
        {
            Layout.Squad boss = Layout.Squads.Single(s => s.Boss);
            Assert.AreEqual(QuarryPlan.BossHome, boss.Position);
            Assert.IsTrue(boss.Members.Any(m => m.Prefab == EnemyRoster.Powderman));
            foreach (Layout.ArenaRockSpot rock in Layout.ArenaRocks)
                Assert.Less(Vector2.Distance(Layout.Flat(rock.Position), Layout.Flat(QuarryPlan.BossHome)), QuarryPlan.ArenaRadius);
        }

        // the lever that is pulled is the one of the hut (kit_buildings.json), and one stands before its front
        [Test]
        public void TheLever_BelongsToTheControlHut()
        {
            Layout.Structure hut = Layout.Structures.Single(s => s.Id == "control_hut");
            Assert.Less(Vector2.Distance(Layout.Flat(hut.Center) + new Vector2(-1.45f, -1.5f), Layout.Flat(Layout.CrusherLever)), 0.05f);
            Assert.AreEqual(180f, Layout.CrusherLeverYaw);
        }

        // the lanes of the ropes hang 1.7 m beside the middle of both stations
        [Test]
        public void TheRopeway_RunsThroughItsStations()
        {
            foreach (var (id, at) in new[] { ("cable_top", QuarryPlan.Ropeway[0]), ("cable_end", QuarryPlan.Ropeway[QuarryPlan.Ropeway.Length - 1]) })
                Assert.AreEqual(Layout.Structures.Single(s => s.Id == id).Center.x - Layout.CableLane, at.x, 0.05f, id);
        }

        [Test]
        public void Dressing_IsTheSameEveryTime() =>
            CollectionAssert.AreEqual(QuarryDressing.Generate().Select(s => (s.Piece, s.Position, s.Yaw)), QuarryDressing.Generate().Select(s => (s.Piece, s.Position, s.Yaw)));

        [Test]
        public void Noon_IsWarmAndBright_AndNightStaysNight()
        {
            var noon = new SkyState { SunColor = Color.white, SunIntensity = 1f, AmbientSky = Color.white, AmbientEquator = Color.white, AmbientGround = Color.white, Darkness = 0f };
            SkyState hot = QuarryAmbience.Tint(noon);
            Assert.Greater(hot.SunIntensity, 1f);
            Assert.Greater(hot.SunColor.r, hot.SunColor.b);
            noon.Darkness = 1f;
            Assert.AreEqual(1f, QuarryAmbience.Tint(noon).SunIntensity, 0.001f);
        }
    }
}
