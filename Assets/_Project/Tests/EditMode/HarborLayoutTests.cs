using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;
using Layout = Dustline.Raid.HarborLayout;

namespace Dustline.Tests
{
    // The plan of Rust Harbor, without a scene.
    public class HarborLayoutTests
    {
        // nothing stands in anything else, on the ring around the basin or in a way, every start, exit, quest place, container
        // and post can be reached on its storey, the casino only from the water
        [Test]
        public void TheWholePlan_HasNoProblems()
        {
            List<string> problems = HarborCheck.Problems();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void Ids_AreUnique()
        {
            foreach (var ids in new[] { Layout.Squads.Select(s => s.Id), Layout.Exits.Select(e => e.Id), Layout.QuestPlaces.Select(p => p.Id), Layout.Landmarks.Select(m => m.Id), Layout.Ways.Select(w => w.Id), Layout.Boardwalks.Select(w => w.Id), Layout.Buildings.Select(b => b.Name) })
                CollectionAssert.AllItemsAreUnique(ids.ToArray());
        }

        // the director looks for them by name
        [Test]
        public void EveryEvent_HasItsSpot()
        {
            foreach (string id in new[] { "whale", "ghost_liner", "waterspout", "fire_barge", "shore_leave", "bloom" })
                Assert.IsTrue(Layout.EventSpots.Any(e => e.Id == id), id);
        }

        [System.Serializable]
        sealed class Place
        {
            public string id = "", map = "";
            public float x = 0f, z = 0f, r = 0f;
            public int floor = 0;
        }

        [System.Serializable]
        sealed class PlaceFile
        {
            public Place[] places = new Place[0];
        }

        // Quests know their places from a file of their own.
        [Test]
        public void QuestPlaces_AreWhereTheQuestsLookForThem()
        {
            Place[] places = JsonUtility.FromJson<PlaceFile>(File.ReadAllText("Assets/_Project/Resources/Quests/quests.places.json")).places;
            Assert.IsNotEmpty(places);
            foreach (Layout.QuestSpot q in Layout.QuestPlaces)
            {
                Place p = places.SingleOrDefault(o => o.id == q.Id && o.map == "harbor");
                Assert.IsNotNull(p, q.Id);
                Assert.Less(new Vector2(p.x - q.Position.x, p.z - q.Position.z).magnitude, 0.6f, q.Id);
                Assert.AreEqual(p.floor, Layout.LevelOf(q.Position), q.Id);
                Assert.AreEqual(p.r, q.Radius, 0.01f, q.Id);
            }
        }

        [Test]
        public void TheDschungelmungel_WaitsAloneInItsGrove()
        {
            Layout.Squad boss = Layout.Squads.Single(s => s.Boss);
            Assert.AreEqual(HarborPlan.BossHome, boss.Position);
            Assert.AreEqual("Enemy_Dschungelmungel", boss.Members.Single().Prefab);
            CollectionAssert.AreEqual(new[] { HarborPlan.BossHome }, Layout.BossHomes());
            foreach (Layout.Squad s in Layout.Squads.Where(s => !s.Boss))
                Assert.Greater(Vector2.Distance(Layout.Flat(s.Position), Layout.Flat(HarborPlan.BossHome)), HarborPlan.ArenaRadius, s.Id);
        }

        static DepotCheck.Box Whole(Layout.Landmark m) => new DepotCheck.Box(m.Id, Layout.Flat(m.Center), m.Size.x, m.Size.y, m.Yaw, 4f);

        [Test]
        public void NoHouse_StandsInAnother()
        {
            Layout.Landmark[] all = Layout.Landmarks;
            // the pond is a hollow in the forest, the parts of the freighter join
            for (int i = 0; i < all.Length; i++)
                for (int k = i + 1; k < all.Length; k++)
                    if (all[i].Id != "pond" && all[k].Id != "pond" && !(all[i].Id.StartsWith("ship_") && all[k].Id.StartsWith("ship_")))
                        Assert.LessOrEqual(DepotCheck.Box.Overlap(Whole(all[i]), Whole(all[k])), 0.05f, $"{all[i].Id} and {all[k].Id}");
        }

        [Test]
        public void EveryDoor_IsFree()
        {
            DepotCheck.Box[] things = HarborCheck.Blocks().Concat(HarborCheck.CratesOn(0)).ToArray();
            foreach (Layout.Door d in Layout.Doors)
                foreach (float out_ in new[] { -0.6f, 0f, 1f })
                    foreach (DepotCheck.Box b in things)
                        Assert.GreaterOrEqual(b.Distance(d.At + d.Out * out_), 0.45f, $"{b.Name} at {b.Center} in the door of {d.House} at {d.At}");
        }

        // Whoever walks here never crosses an empty field: something solid is near, but on ways, on the ring, in the grove, on
        // the pitch and where boats, liner and exits need the room.
        [Test]
        public void NothingIsEmpty()
        {
            DepotCheck.Box[] solids = HarborCheck.Solids(0).Concat(HarborCheck.Blocks()).Concat(HarborCheck.CratesOn(0)).Concat(HarborCheck.Water()).ToArray();
            var empty = new List<string>();
            for (float x = -Layout.HalfX + 3f; x < Layout.HalfX - 2f; x += 1.5f)
                for (float z = -Layout.HalfZ + 3f; z < Layout.HalfZ - 2f; z += 1.5f)
                {
                    var p = new Vector2(x, z);
                    if (Layout.InWater(p) || (p - Layout.Flat(HarborPlan.BossHome)).magnitude < HarborPlan.ArenaRadius + 2.5f || Layout.Pitch.Contains(p) || Layout.OnWay(p) || (Layout.Flat(Layout.LinerGangway) - p).magnitude < 7f ||
                        Layout.Exits.Any(e => (Layout.Flat(e.Position) - p).magnitude < 5f) || Layout.PlayerStarts.Any(s => (s - p).magnitude < 5f))
                        continue;
                    float near = solids.Min(b => b.Distance(p));
                    if (near > 7f)
                        empty.Add($"{near:0.0} m around {p}");
                }
            Assert.IsEmpty(empty, string.Join("\n", empty.Take(12)));
        }

        // Whoever opens a crate stands before it.
        [Test]
        public void NoCrateInAHouse_FacesAWall()
        {
            DepotCheck.Box[] solids = HarborCheck.Solids(0).Concat(HarborCheck.Blocks()).ToArray();
            var shut = new List<string>();
            foreach (Layout.ContainerSpot c in Layout.Containers.Where(c => c.Level == 0 && Layout.Indoors(c.Position)))
            {
                Vector2 before = new Vector2(c.X, c.Z) + Layout.Turn(new Vector2(0f, ForestDressing.Crate(c.Model).y * 0.5f + 0.4f), c.Yaw);
                foreach (DepotCheck.Box b in solids.Where(b => b.Distance(before) < 0.2f))
                    shut.Add($"{c.Model} at {c.X:0.0},{c.Z:0.0} faces {b.Name}");
            }
            Assert.IsEmpty(shut, string.Join("\n", shut));
        }

        [Test]
        public void EveryModel_IsThere_AndMeasured()
        {
            IEnumerable<string> pieces = Layout.Landmarks.Select(m => m.Model).Concat(Layout.Fences.Select(f => f.Piece))
                .Concat(Layout.Props.Concat(Layout.Barricades).Concat(Layout.Backdrop).Concat(Layout.Gangways).Concat(Layout.BoxStairs).Concat(Layout.BoxBridges).Concat(Layout.BoxWalks).Select(p => p.Piece)).Concat(HarborContent.Needed)
                .Concat(new[] { "Quay_Edge_4", "Quay_Corner", "Quay_Steps", "Quay_Ladder", "Dock_Plank_4", "Dock_Rail_4", "Dock_Post", "Town_BoxRail_2" });
            string[] missing = pieces.Distinct().Where(p => !File.Exists(HarborKit.PathOf(p)) || !HarborMeasures.Models.ContainsKey(p)).ToArray();
            Assert.IsEmpty(missing, "no model, or run tools/harbor_measures.py: " + string.Join(", ", missing));
        }
    }
}
