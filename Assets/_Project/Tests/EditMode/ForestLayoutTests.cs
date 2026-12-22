using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;
using Layout = Dustline.Raid.ForestLayout;

namespace Dustline.Tests
{
    // The plan of Blackpine Forest, without a scene.
    public class ForestLayoutTests
    {
        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        static int Near(string place) =>
            Layout.Containers.Count(c => c.Variant == null && Vector2.Distance(Layout.QuestPlaces.First(p => p.Id == place).At, c.At) <= Layout.QuestPlaces.First(p => p.Id == place).Radius);

        // nothing stands in anything else, on a way or on the sled run, the traps lie beside the ways, nothing important is hidden,
        // and every start, exit, quest place, container and post can be reached
        [Test]
        public void TheWholePlan_HasNoProblems()
        {
            List<string> problems = ForestCheck.Problems();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void Counts_AreInTheRangeOfTheDesign()
        {
            Assert.That(Layout.Containers.Count(c => c.Variant == null), Is.InRange(70, 95));
            Assert.That(Layout.Squads.Length, Is.InRange(16, 24));
            Assert.That(Layout.PlayerStarts.Length, Is.EqualTo(6));
            Assert.AreEqual(3, Layout.Exits.Length);
            Assert.AreEqual(1, Layout.Squads.Count(s => s.Boss));
            foreach (ForestZone zone in System.Enum.GetValues(typeof(ForestZone)))
            {
                Assert.GreaterOrEqual(Layout.Containers.Count(c => c.Zone == zone && c.Variant == null), 4, zone.ToString());
                Assert.IsTrue(Layout.Squads.Any(s => s.Zone == zone), zone.ToString());
            }
        }

        [Test]
        public void Ids_AreUnique_AndVariantsExist()
        {
            foreach (var ids in new[] { Layout.Structures.Select(s => s.Id), Layout.Squads.Select(s => s.Id), Layout.Exits.Select(e => e.Id), Layout.QuestPlaces.Select(p => p.Id), Layout.Variants.Select(v => v.Id), Layout.Roads.Select(r => r.Id), Layout.Clearings.Select(c => c.Id) })
                Assert.AreEqual(ids.Count(), ids.Distinct().Count());
            string[] used = Layout.Containers.Select(c => c.Variant).Concat(Layout.Squads.Select(s => s.Variant)).Concat(Layout.Props.Select(p => p.Variant)).Where(v => v != null).Distinct().ToArray();
            CollectionAssert.AreEquivalent(Layout.Variants.Select(v => v.Id), used);
        }

        [Test]
        public void EveryPiece_IsKnown()
        {
            foreach (string piece in Pieces())
                Assert.IsTrue(ForestKit.Known(piece), piece);
        }

        [Test]
        public void EveryForestModel_IsThere_AndMeasured()
        {
            foreach (string piece in Pieces().Concat(ForestContent.Needed).Where(ForestKit.Has).Distinct())
            {
                Assert.IsTrue(File.Exists(ForestKit.PathOf(piece)), piece);
                Assert.IsTrue(ForestMeasures.Models.ContainsKey(piece), piece + ": run tools/forest_measures.py");
            }
        }

        static IEnumerable<string> Pieces() => Layout.Props.Select(p => p.Piece).Concat(ForestDressing.Generate().Select(s => s.Piece)).Concat(Layout.Structures.Select(s => s.Model)).Distinct();

        // a way must never just end: over the edge, on another way, in a clearing or at a door
        [Test]
        public void NoWay_JustEnds()
        {
            foreach (SuburbsLayout.Road road in Layout.Roads)
                foreach (Vector2 end in new[] { road.Points[0], road.Points[road.Points.Length - 1] })
                    Assert.IsTrue(Mathf.Max(Mathf.Abs(end.x), Mathf.Abs(end.y)) > Layout.Half ||
                                  Layout.Roads.Any(r => r != road && r.DistanceTo(end) < r.HalfWidth + 0.6f) ||
                                  Layout.Clearings.Any(c => c.Share(end) <= 1.03f) ||
                                  Layout.Structures.Any(s => Enumerable.Range(0, s.Doors.Length).Any(i => Vector2.Distance(Flat(s.Door(i)), end) < 3f)), $"{road.Id} ends at {end}");
        }

        [Test]
        public void TheWood_IsThick_ButThePhoneCanDrawIt()
        {
            List<PropSpot> trees = ForestDressing.Generate().Where(s => ForestKit.IsTree(s.Piece)).ToList();
            Assert.That(trees.Count, Is.InRange(800, 1150));
            Assert.LessOrEqual(trees.Select(t => t.Piece).Distinct().Count(), 7, "one crown mesh each");
            // what the camera sees at once: about 28 x 24 m along its own axes
            for (float x = -80f; x <= 80f; x += 8f)
                for (float z = -80f; z <= 80f; z += 8f)
                    Assert.LessOrEqual(trees.Count(t =>
                    {
                        float dx = t.Position.x - x, dz = t.Position.z - z;
                        return Mathf.Abs(dx - dz) * 0.7071f < 14f && Mathf.Abs(dx + dz) * 0.7071f < 12f;
                    }), 60, $"around {x},{z}");
        }

        [Test]
        public void CrownsAndDrifts_ReachIntoNothing()
        {
            // the check sees more than what stands on the ground: a crown beside the high seat, a tree beside the sled run
            var seat = Layout.Props.First(p => p.Piece == "Forest_HighSeat");
            var close = new ForestDressing.Body(new PropSpot("Forest_Pine_A", seat.Position + new Vector3(1.2f, 0f, 0f), 0f));
            Assert.IsTrue(ForestDressing.Standing().Any(b => ForestDressing.Body.Cuts(close, b)), "a pine in the high seat");
            Layout.SledLine.Sample(Layout.SledLine.Length * 0.5f, out Vector2 middle, out Vector2 way);
            Vector2 beside = middle + new Vector2(way.y, -way.x) * (Layout.SledLine.HalfWidth + 0.5f);
            Assert.IsTrue(ForestDressing.Overhangs(new PropSpot("Forest_Pine_A", Layout.On(beside), 0f)), "a crown over the sled run");
            string[] reaching = ForestCheck.Problems().Where(p => p.Contains("reaches")).ToArray();
            Assert.IsEmpty(reaching, string.Join("\n", reaching));
        }

        [Test]
        public void TheSledRun_IsFree_AndEndsInTheMarket()
        {
            Assert.IsFalse(ForestCheck.Problems().Any(p => p.Contains("sled run")));
            Assert.LessOrEqual(Layout.Clearings.First(c => c.Id == "market").Share(ForestPlan.SledRun[ForestPlan.SledRun.Length - 1]), 1.05f);
            // somebody to run over: beside the lower half, not on it
            float near = Layout.Squads.Where(s => s.Variant == null && s.Position.z < 10f).Min(s => Layout.SledLine.DistanceTo(Flat(s.Position)));
            Assert.That(near, Is.InRange(Layout.SledLine.HalfWidth + 1f, 8f));
        }

        [Test]
        public void TheIce_ThatHolds_LeadsFromTheShoreToTheHoldOfThePlane()
        {
            Vector2[] row = Layout.FirmIce;
            Assert.Greater(ForestPlan.LakeShare(row[0].x, row[0].y), ForestPlan.LakeSafe - 0.06f, "begins at the shore");
            Vector2 plane = Layout.Props.Where(p => p.Piece == "Forest_Seaplane").Select(p => new Vector2(p.X, p.Z)).Single();
            Assert.Less(Vector2.Distance(row[row.Length - 1], plane + new Vector2(-2.4f, 0.6f)), 1f, "its hold is open to -x");
            Assert.AreEqual(Layout.IceTop, Layout.HeightAt(plane.x, plane.y), 0.001f);
            Assert.AreEqual(0f, Layout.HeightAt(0f, 0f), 0.001f);
        }

        [Test]
        public void TheQuests_FindTheirContainers()
        {
            foreach (string place in new[] { "f_ranger_house", "f_market_tree", "f_plane", "f_boathouse", "f_gondola", "f_camp", "f_sawmill", "f_wolf_den" })
                Assert.GreaterOrEqual(Near(place), 1, place);
        }

        [Test]
        public void TheGondola_IsTheOnlyExitThatComesAndGoes()
        {
            ValeriaLayout.Exit exit = Layout.Exits.Single(e => e.Id == Layout.GondolaExit);
            Assert.AreEqual(ExitRule.Gondola, exit.Rule);
            Assert.AreEqual(ExitRules.GondolaFirst, exit.OpensAfter);
            Assert.AreEqual(Flat(ForestPlan.GondolaStop), Flat(exit.Position));
            Assert.AreEqual(1, Layout.Exits.Count(e => e.Rule == ExitRule.Gondola || e.Rule == ExitRule.Train));
        }

        [Test]
        public void TheBoss_WaitsInHisClearing()
        {
            Layout.Squad boss = Layout.Squads.Single(s => s.Boss);
            Assert.AreEqual(ForestPlan.BossHome, boss.Position);
            Assert.IsTrue(boss.Members.Any(m => m.Prefab == EnemyRoster.Poacher));
            foreach (PropSpot s in ForestDressing.Generate())
                Assert.Greater(Vector2.Distance(Flat(s.Position), Flat(ForestPlan.BossHome)), ForestPlan.ArenaRadius, s.Piece);
        }

        [Test]
        public void Dressing_IsTheSameEveryTime() =>
            CollectionAssert.AreEqual(ForestDressing.Generate().Select(s => (s.Piece, s.Position, s.Yaw)), ForestDressing.Generate().Select(s => (s.Piece, s.Position, s.Yaw)));

        [Test]
        public void TheBlueHour_IsColdAndDimmer_AndNightStaysNight()
        {
            var noon = new SkyState { SunColor = Color.white, SunIntensity = 1f, AmbientSky = Color.white, AmbientEquator = Color.white, AmbientGround = Color.white, Darkness = 0f };
            SkyState blue = ForestAmbience.Tint(noon);
            Assert.Less(blue.SunIntensity, 1f);
            Assert.Greater(blue.SunColor.b, blue.SunColor.r);
            noon.Darkness = 1f;
            Assert.AreEqual(1f, ForestAmbience.Tint(noon).SunIntensity, 0.001f);
        }
    }
}
