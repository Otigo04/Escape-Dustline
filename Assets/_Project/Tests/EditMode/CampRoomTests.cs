using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Hub;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Building in the camp never makes something disappear without a word: loose things move aside, the heart of a quarter
    // refuses the building.
    public class CampRoomTests
    {
        class Catalog : IPlaceableCatalog
        {
            public bool TryGet(string id, out PlaceableInfo info)
            {
                switch (id)
                {
                    case "storage":
                    case "weapon_forge": info = new PlaceableInfo(id, 4, 4, PlaceableKind.Building); return true;
                    case "trader_post": info = new PlaceableInfo(id, 4, 3, PlaceableKind.Building); return true;
                    case "crate": info = new PlaceableInfo(id, 1, 1, PlaceableKind.Decoration); return true;
                    case "block": info = new PlaceableInfo(id, 2, 2, PlaceableKind.Decoration); return true;
                    default: info = default; return false;
                }
            }
        }

        static BaseLayout Layout()
        {
            var layout = new BaseLayout(32, 32, new Catalog());
            layout.SetObstacles(HubLayout.Obstacles);
            foreach (string id in new[] { "storage", "weapon_forge", "trader_post" })
                layout.AddOwned(id, 1);
            layout.AddOwned("crate", 1000);
            layout.AddOwned("block", 1000);
            return layout;
        }

        static PlacedObject New(string id, int x, int z, int rotation = 0) => new PlacedObject { definitionId = id, x = x, z = z, rotation = rotation };

        static CampDressingPlan PlanOf(BaseLayout layout, CampQuarterPlaces places)
        {
            var plan = new CampDressingPlan(places);
            plan.Apply(CampRoom.Taken(layout));
            return plan;
        }

        static bool[] Walkable(BaseLayout layout, List<RectInt> solid)
        {
            foreach (HubLayout.Structure s in HubLayout.Structures)
                solid.Add(HubLayout.FootprintOf(s));
            foreach (PlacedObject placed in layout.Objects)
                solid.Add(layout.GetBounds(placed));
            return CampPaths.Reachable(32, 32, CampPaths.Rasterize(32, 32, solid), CampPaths.HomeDoor);
        }

        // The tester's case: the first storage on a lamp of the Workyard.
        [Test]
        public void ALampInTheWay_MovesAside_AndGoesBack()
        {
            BaseLayout layout = Layout();
            var places = new CampQuarterPlaces();
            int lamp = -1;
            IReadOnlyList<CampDressingPlan.Entry> before = PlanOf(layout, places).Entries;
            for (int i = 0; i < before.Count; i++)
                if (before[i].Quarter.Id == QuarterId.Workyard && before[i].Piece.Model == "Lamp")
                    lamp = i;
            RectInt at = before[lamp].Cells;

            // the lamp stands just inside the left side of the storage
            PlacedObject target = New("storage", at.x, at.y - 2);
            Assert.AreEqual(PlacementResult.Ok, layout.Check(target.definitionId, target.x, target.z, 0));
            CampRoom.Change change = CampRoom.Of(layout, places, target);
            Assert.IsFalse(change.IsBlocked, change.Blocked);
            Assert.Greater(change.Moved, 0);
            Assert.AreEqual(0, change.Gone);
            Assert.IsNotEmpty(change.Line);

            layout.TryPlace(target.definitionId, target.x, target.z, 0, out PlacedObject placed);
            CampDressingPlan.Entry moved = PlanOf(layout, places).Entries[lamp];
            Assert.IsTrue(moved.Visible);
            Assert.AreNotEqual(Vector2Int.zero, moved.Shift);
            Assert.IsFalse(layout.GetBounds(placed).Overlaps(moved.Cells));

            layout.TryStore(placed.uid);
            CampDressingPlan.Entry back = PlanOf(layout, places).Entries[lamp];
            Assert.IsTrue(back.Visible);
            Assert.AreEqual(at, back.Cells);
        }

        [TestCase("Fire")]
        [TestCase("Brazier")]
        [TestCase("WorkshopRoof")]
        [TestCase("MapTable")]
        public void TheHeartOfAQuarter_RefusesABuilding(string model)
        {
            BaseLayout layout = Layout();
            var places = new CampQuarterPlaces();
            foreach (CampDressingPlan.Entry e in new CampDressingPlan(places).Entries)
            {
                if (e.Piece.Model != model)
                    continue;
                CampRoom.Change change = CampRoom.Of(layout, places, New("crate", e.Cells.x, e.Cells.y));
                Assert.IsTrue(change.IsBlocked);
                Assert.IsTrue(change.Line.Contains(CampRoom.NameOf(model)));
            }
        }

        // A camp from before the rule: a building on the fire place stays, and can be moved on as the player likes.
        [Test]
        public void ACampWithABuildingOnTheFire_StaysValid()
        {
            BaseLayout layout = Layout();
            var places = new CampQuarterPlaces();
            var saved = new[] { new PlacedObject { uid = 4, definitionId = "trader_post", x = 16, z = 6 } };
            var problems = new List<string>();
            layout.Restore(saved, null, problems);
            Assert.IsEmpty(problems);
            Assert.AreEqual(1, layout.Objects.Count);
            Assert.IsFalse(PlanOf(layout, places).IsVisible(QuarterId.Market, "Fire"));

            Assert.IsFalse(CampRoom.Of(layout, places, new PlacedObject { uid = 4, definitionId = "trader_post", x = 17, z = 6 }).IsBlocked);
            layout.TryMove(4, 1, 1);
            Assert.IsTrue(PlanOf(layout, places).IsVisible(QuarterId.Market, "Fire"));
            Assert.IsTrue(CampRoom.Of(layout, places, new PlacedObject { uid = 4, definitionId = "trader_post", x = 16, z = 6 }).IsBlocked);
        }

        [Test]
        public void AQuarter_IsNotMovedWithItsHeartUnderABuilding()
        {
            BaseLayout layout = Layout();
            var places = new CampQuarterPlaces();
            Vector2Int fire = places.At(QuarterId.Market);
            Assert.AreEqual(PlacementResult.Ok, layout.TryPlace("block", fire.x - 5, fire.y - 1, 0, out _));
            Vector2Int to = fire + Vector2Int.left * 4;
            Assert.AreEqual(QuarterMoveResult.Ok, places.Check(QuarterId.Market, to));
            Assert.IsTrue(CampRoom.Of(layout, places, QuarterId.Market, to).IsBlocked);
            Assert.IsFalse(CampRoom.Of(layout, places, QuarterId.Market, fire).IsBlocked);
            Assert.AreEqual(fire, places.At(QuarterId.Market), "only asked, not moved");
        }

        // The first step of the camp: wherever the quarters stand, Mara finds a spot for the storage and it can be confirmed.
        [Test]
        public void TheFirstStorage_AlwaysHasASpot()
        {
            var random = new System.Random(5);
            for (int round = 0; round < 20; round++)
            {
                BaseLayout layout = Layout();
                var places = new CampQuarterPlaces();
                for (int i = 0; i < round; i++)
                {
                    QuarterId id = CampQuarters.All[random.Next(3)].Id;
                    places.TryMove(id, places.Clamp(id, new Vector2Int(random.Next(32), random.Next(32))));
                }
                CampPlanner.Suggestion s = CampPlanner.Suggest(layout, places, "storage");
                Assert.AreNotEqual(CampPlanner.Where.Nowhere, s.Where, "round " + round);
                Assert.AreEqual(PlacementResult.Ok, layout.Check("storage", s.X, s.Z, s.Rotation));
                Assert.IsFalse(CampRoom.Of(layout, places, New("storage", s.X, s.Z, s.Rotation)).IsBlocked, "round " + round);
            }
        }

        // Whatever is built: things that moved aside stand on free ground and close no way.
        [Test]
        public void MovedThings_StandFree_AndCloseNoWay()
        {
            var random = new System.Random(12);
            int moved = 0;
            for (int round = 0; round < 40; round++)
            {
                BaseLayout layout = Layout();
                var places = new CampQuarterPlaces();
                for (int i = 0; i < 40; i++)
                    layout.TryPlace(i < 3 ? new[] { "storage", "weapon_forge", "trader_post" }[i] : random.Next(2) == 0 ? "crate" : "block",
                        random.Next(32), random.Next(32), random.Next(4), out _);

                IReadOnlyList<CampDressingPlan.Entry> entries = PlanOf(layout, places).Entries;
                var atHome = new List<RectInt>();
                var all = new List<RectInt>();
                for (int i = 0; i < entries.Count; i++)
                {
                    CampDressingPlan.Entry e = entries[i];
                    if (!e.Visible || !e.Piece.Solid)
                        continue;
                    all.Add(e.Cells);
                    if (e.Shift == Vector2Int.zero)
                    {
                        atHome.Add(e.Cells);
                        continue;
                    }

                    moved++;
                    Assert.IsFalse(CampDressingPlan.IsHeart(e.Piece));
                    foreach (PlacedObject placed in layout.Objects)
                        Assert.IsFalse(e.Cells.Overlaps(layout.GetBounds(placed)), e.Piece.Model);
                    foreach (RectInt structure in HubLayout.Obstacles)
                        Assert.IsFalse(e.Cells.Overlaps(structure), e.Piece.Model);
                    for (int k = 0; k < entries.Count; k++)
                        Assert.IsTrue(k == i || !entries[k].Visible || !entries[k].Piece.Solid || !e.Cells.Overlaps(entries[k].Cells), e.Piece.Model);
                }

                // the same cells can be reached as without the moved things, except for the ones they stand on
                bool[] without = Walkable(layout, atHome), with = Walkable(layout, new List<RectInt>(all));
                for (int c = 0; c < with.Length; c++)
                    if (without[c] && !with[c])
                        Assert.IsTrue(all.Exists(r => r.Contains(new Vector2Int(c % 32, c / 32))), $"round {round}: {c % 32},{c / 32} is cut off");
            }
            Assert.Greater(moved, 20);
        }

        [Test]
        public void EveryPiece_HasAName()
        {
            foreach (string model in CampQuarters.Models)
                Assert.AreNotEqual(CampRoom.NameOf("?"), CampRoom.NameOf(model), model);
        }
    }
}
