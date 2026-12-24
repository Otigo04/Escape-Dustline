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

        // ----- the second round of houses -----

        static DepotCheck.Box Whole(Layout.Landmark m) => new DepotCheck.Box(m.Id, Layout.Flat(m.Center), m.Size.x, m.Size.y, m.Yaw, 4f);

        [Test]
        public void NoHouse_StandsInAnother()
        {
            Layout.Landmark[] all = Layout.Landmarks;
            // the bandstand and the bridge belong to the plaza and the road
            for (int i = 0; i < all.Length; i++)
                for (int k = i + 1; k < all.Length; k++)
                    if (!all[i].Id.StartsWith("plaza") && !all[k].Id.StartsWith("plaza"))
                        Assert.LessOrEqual(DepotCheck.Box.Overlap(Whole(all[i]), Whole(all[k])), 0.05f, $"{all[i].Id} and {all[k].Id}");
        }

        [Test]
        public void EveryHouse_HasADoorToTheSouthOrWest_ThatIsFree()
        {
            DepotCheck.Box[] things = CheckpointCheck.Blocks().Concat(CheckpointCheck.CratesOn(0)).ToArray();
            foreach (string house in Layout.Doors.Select(d => d.House).Distinct())
                Assert.IsTrue(Layout.Doors.Any(d => d.House == house && (d.Out.y < -0.9f || d.Out.x < -0.9f)), house);
            foreach (Layout.Door d in Layout.Doors)
                foreach (float out_ in new[] { -0.6f, 0f, 1f })
                    foreach (DepotCheck.Box b in things)
                        Assert.GreaterOrEqual(b.Distance(d.At + d.Out * out_), 0.45f, $"{b.Name} at {b.Center} in the door of {d.House} at {d.At}");
        }

        [Test]
        public void NoMine_LiesAtADoorOrOnTheWayToIt()
        {
            foreach (Layout.Door d in Layout.Doors)
                for (float a = 0f; a < 360f; a += 15f)
                    for (float r = 0f; r <= 3f; r += 0.5f)
                        Assert.IsTrue(!CheckpointPlan.MineFields.Any(f => f.Contains(d.At + Layout.Turn(new Vector2(0f, r), a))) || Layout.OnSafePath(d.At + Layout.Turn(new Vector2(0f, r), a), 0.9f), $"{d.House}: {d.At}");
            // from the step to a way without mines, never off the safe ground
            foreach (Layout.Door d in Layout.Doors.Where(d => CheckpointPlan.Strip.Contains(d.At)))
                Assert.IsTrue(Layout.OnSafePath(d.Step) && Layout.SafePaths.Any(p => p.Distance(d.Step) < p.Width * 0.5f + Layout.DoorClear), $"no path to {d.House} at {d.At}");
        }

        static bool OnTankCourse(Vector2 p)
        {
            for (int i = 1; i < Layout.TankCourse.Length; i++)
                if (Layout.SegmentDistance(p, Layout.Flat(Layout.TankCourse[i - 1]), Layout.Flat(Layout.TankCourse[i])) < Layout.TankLane * 0.5f + 1.5f)
                    return true;
            return false;
        }

        // Orhan found the map too empty: from everywhere in the strip and the village something solid is near, but on the ways,
        // the lanes of the tank and the car, the plaza and where things land.
        [Test]
        public void NothingIsEmpty_InTheStripAndTheVillage()
        {
            DepotCheck.Box[] solids = CheckpointCheck.Solids(0).Concat(CheckpointCheck.Blocks()).Concat(CheckpointCheck.CratesOn(0)).Where(b => b.Name != "river").ToArray();
            var empty = new List<string>();
            foreach (Rect area in new[] { Rect.MinMaxRect(-10f, -78f, 47f, 78f), Rect.MinMaxRect(70f, -78f, 129f, 78f) })
                for (float x = area.xMin; x <= area.xMax; x += 1.5f)
                    for (float z = area.yMin; z <= area.yMax; z += 1.5f)
                    {
                        var p = new Vector2(x, z);
                        if ((p - Layout.Flat(CheckpointPlan.BossHome)).magnitude < CheckpointPlan.ArenaRadius + 2.5f || CheckpointPlan.GetawayLane.Contains(p) || Layout.SafePaths.Any(s => s.Distance(p) < s.Width * 0.5f) ||
                            Mathf.Abs(z) < 7f || OnTankCourse(p) || Layout.EventSpots.Any(e => (Layout.Flat(e.Position) - p).magnitude < 6f) || Layout.Exits.Any(e => (Layout.Flat(e.Position) - p).magnitude < 5f))
                            continue;
                        float near = solids.Min(b => b.Distance(p));
                        if (near > 7f)
                            empty.Add($"{near:0.0} m around {p}");
                    }
            Assert.IsEmpty(empty, string.Join("\n", empty.Take(12)));
        }

        // Whoever opens a crate stands before it.
        [Test]
        public void NoCrateInTheNewHouses_FacesAWall()
        {
            DepotCheck.Box[] solids = CheckpointCheck.Solids(0).Concat(CheckpointCheck.Blocks()).ToArray();
            var shut = new List<string>();
            foreach (Layout.ContainerSpot c in Layout.Containers.Where(c => c.Level == 0))
                if (Layout.Landmarks.Any(m => Layout.Doors.Any(d => d.House == m.Id) && m.Holds(new Vector2(c.X, c.Z))))
                {
                    Vector2 before = new Vector2(c.X, c.Z) + Layout.Turn(new Vector2(0f, ForestDressing.Crate(c.Model).y * 0.5f + 0.4f), c.Yaw);
                    foreach (DepotCheck.Box b in solids.Where(b => b.Distance(before) < 0.2f))
                        shut.Add($"{c.Model} at {c.X:0.0},{c.Z:0.0} faces {b.Name}");
                }
            Assert.IsEmpty(shut, string.Join("\n", shut));
        }

        // Kept free by the plan of the second round.
        [Test]
        public void TheStarts_HaveRoom()
        {
            string[] second = Layout.Doors.Select(d => d.House).Concat(new[] { "speakers", "windmill", "mail_plane", "market", "ferris_wheel", "treehouse" }).Distinct().ToArray();
            // the border house can be entered as well since it has rooms
            Assert.AreEqual(22, second.Length);
            foreach (Layout.Landmark m in Layout.Landmarks.Where(m => second.Contains(m.Id)))
                foreach (Vector2 start in Layout.PlayerStarts)
                    Assert.GreaterOrEqual(Whole(m).Distance(start), 12f, $"{m.Id} and the start {start}");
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
