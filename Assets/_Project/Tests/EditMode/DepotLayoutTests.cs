using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;
using Layout = Dustline.Raid.DepotLayout;

namespace Dustline.Tests
{
    // The plan of Tungelheim Depot, without a scene.
    public class DepotLayoutTests
    {
        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        static int Near(string place, float within)
        {
            Vector2 at = Layout.QuestPlaces.First(p => p.Id == place).At;
            return Layout.Containers.Count(c => c.Variant == null && Vector2.Distance(at, new Vector2(c.X, c.Z)) <= within);
        }

        // nothing stands in anything else, on the rails or in the way of the shunter, and every start, exit, quest place,
        // container and post can be reached, also after the shunter has moved the wagons
        [Test]
        public void TheWholePlan_HasNoProblems()
        {
            List<string> problems = DepotCheck.Problems();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void Counts_AreInTheRangeOfTheDesign()
        {
            Assert.That(Layout.Containers.Count(c => c.Variant == null), Is.InRange(70, 95));
            Assert.That(Layout.Squads.Length, Is.InRange(16, 22));
            Assert.That(Layout.PlayerStarts.Length, Is.InRange(5, 6));
            Assert.AreEqual(3, Layout.Exits.Length);
            Assert.AreEqual(1, Layout.Squads.Count(s => s.Boss));
            foreach (DepotZone zone in System.Enum.GetValues(typeof(DepotZone)))
            {
                Assert.GreaterOrEqual(Layout.Containers.Count(c => c.Zone == zone && c.Variant == null), 4, zone.ToString());
                Assert.IsTrue(Layout.Squads.Any(s => s.Zone == zone), zone.ToString());
            }
        }

        [Test]
        public void Ids_AreUnique_AndVariantsExist()
        {
            foreach (var ids in new[] { Layout.Structures.Select(s => s.Id), Layout.Squads.Select(s => s.Id), Layout.Exits.Select(e => e.Id), Layout.QuestPlaces.Select(p => p.Id), Layout.Variants.Select(v => v.Id), Layout.Tracks.Select(t => t.Id), Layout.Floors.Select(f => f.Id) })
                Assert.AreEqual(ids.Count(), ids.Distinct().Count());
            string[] used = Layout.Containers.Select(c => c.Variant).Concat(Layout.Squads.Select(s => s.Variant)).Concat(Layout.Props.Select(p => p.Variant)).Where(v => v != null).Distinct().ToArray();
            CollectionAssert.AreEquivalent(Layout.Variants.Select(v => v.Id), used);
        }

        [Test]
        public void EveryPiece_IsKnown()
        {
            foreach (string piece in Layout.Props.Concat(Layout.LineProps).Select(p => p.Piece).Concat(DepotDressing.Generate().Select(s => s.Piece)).Concat(Layout.Wagons.Select(w => w.Model)).Distinct())
                Assert.IsTrue(DepotKit.Known(piece), piece);
        }

        [Test]
        public void EveryDepotModel_IsThere()
        {
            foreach (string piece in Layout.Props.Concat(Layout.LineProps).Select(p => p.Piece).Concat(Layout.Structures.Select(s => s.Model)).Concat(Layout.Wagons.Select(w => w.Model))
                         .Concat(new[] { "Depot_Platform", "Depot_PlatformRamp", "Depot_Buffer", "Depot_Turntable", "Depot_Roundhouse_Stall", "Nordstern_Gangway" }).Where(DepotKit.Has).Distinct())
                Assert.IsTrue(File.Exists(DepotKit.PathOf(piece)), piece);
        }

        // a way must never just end: over the edge, on another way or yard, or at a buffer
        [Test]
        public void NoTrackAndNoRoad_JustEnds()
        {
            foreach (Layout.Track track in Layout.Tracks)
                foreach (Vector2 end in new[] { track.Points[0], track.Points[track.Points.Length - 1] })
                    Assert.IsTrue(Mathf.Max(Mathf.Abs(end.x), Mathf.Abs(end.y)) > Layout.Half ||
                                  Layout.Buffers.Any(b => Vector2.Distance(b.at, end) < 1.6f) ||
                                  Layout.Tracks.Any(t => t != track && t.DistanceTo(end) < 0.3f) ||
                                  Vector2.Distance(end, Flat(DepotPlan.Turntable)) < DepotPlan.TurntableRadius + 0.2f || Layout.InStalls(end, 0.1f), $"{track.Id} ends at {end}");
            foreach (SuburbsLayout.Road road in Layout.Roads)
                foreach (Vector2 end in new[] { road.Points[0], road.Points[road.Points.Length - 1] })
                    Assert.IsTrue(Mathf.Max(Mathf.Abs(end.x), Mathf.Abs(end.y)) > Layout.Half ||
                                  Layout.Roads.Any(r => r != road && r.DistanceTo(end) < r.HalfWidth + 0.6f) ||
                                  Layout.Patches.Any(p => new Rect(p.Area.xMin - 1f, p.Area.yMin - 1f, p.Area.width + 2f, p.Area.height + 2f).Contains(end)) ||
                                  Layout.Exits.Any(e => Vector2.Distance(Flat(e.Position), end) < 3f), $"{road.Id} ends at {end}");
        }

        [Test]
        public void TheQuests_FindTheirContainers()
        {
            Assert.GreaterOrEqual(Near("d_signal_box", 9f), 1);
            Assert.GreaterOrEqual(Near("d_platform", 9f), 1);
            Assert.GreaterOrEqual(Near("d_hump_tower", 9f), 1);
            Assert.GreaterOrEqual(Near("d_goods_shed", 6f), 3);
            Layout.ContainerSpot[] train = Layout.Containers.Where(c => c.Variant == null && Mathf.Abs(c.X + 39f) <= 31f && Mathf.Abs(c.Z - 66f) <= 3f).ToArray();
            Assert.GreaterOrEqual(train.Length, 4);
            Assert.GreaterOrEqual(Layout.Structures.Where(s => s.Model.StartsWith("Nordstern")).Count(s => train.Any(c => s.Inside(c.Position, 0f))), 3, "spread over the carriages");
        }

        [Test]
        public void TheHeights_FitTheTrains()
        {
            Assert.AreEqual(DepotPlan.DeckHeight, Layout.HeightAt(20f, 15f), 0.001f, "the platform where the 4:15 stops");
            Assert.AreEqual(DepotPlan.DeckHeight + DepotPlan.RailTop, Layout.HeightAt(-34f, 66f), 0.001f, "the dining car");
            Assert.AreEqual(0f, Layout.HeightAt(0f, 16f), 0.001f, "the way out of the hall is level");
            foreach (Layout.Floor f in Layout.Floors)
                if (f.Ramp)
                    Assert.LessOrEqual(Mathf.Abs(f.East - f.West) / f.Area.width, 0.4f, f.Id);
        }

        [Test]
        public void The415_IsTheOnlyExitWithATimetable()
        {
            Assert.AreEqual(ExitRule.Train, Layout.Exits.Single(e => e.Id == Layout.TrainExit).Rule);
            Assert.AreEqual(1, Layout.Exits.Count(e => e.Rule == ExitRule.Train));
        }

        [Test]
        public void TheBoss_WaitsAtTheTurntable()
        {
            Layout.Squad boss = Layout.Squads.Single(s => s.Boss);
            Assert.AreEqual(DepotPlan.BossHome, boss.Position);
            Assert.IsTrue(boss.Members.Any(m => m.Prefab == EnemyRoster.Switchman));
        }

        [Test]
        public void Dressing_IsTheSameEveryTime() =>
            CollectionAssert.AreEqual(DepotDressing.Generate().Select(s => (s.Piece, s.Position, s.Yaw)), DepotDressing.Generate().Select(s => (s.Piece, s.Position, s.Yaw)));

        [Test]
        public void Evening_IsDimmer_AndNightStaysNight()
        {
            var noon = new SkyState { SunColor = Color.white, SunIntensity = 1f, AmbientSky = Color.white, AmbientEquator = Color.white, AmbientGround = Color.white, Darkness = 0f };
            SkyState evening = DepotAmbience.Tint(noon);
            Assert.Less(evening.SunIntensity, 1f);
            Assert.Greater(evening.SunColor.r, evening.SunColor.b);
            noon.Darkness = 1f;
            Assert.AreEqual(1f, DepotAmbience.Tint(noon).SunIntensity, 0.001f);
        }
    }
}
