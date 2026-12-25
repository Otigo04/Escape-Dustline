using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Hub;
using Dustline.Loot;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The quarters of the camp: their data, moving them, Mara's suggestions and tidying up.
    public class CampQuartersTests
    {
        static readonly string[] Buildings = { "trader_post", "weapon_dealer", "scrap_dealer", "armor_dealer", "tailor_tent", "storage", "weapon_forge", "armor_forge", "container", "clan_post" };

        PlaceableCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            catalog = Resources.Load<PlaceableCatalog>("PlaceableCatalog");
            Assert.IsNotNull(catalog);
        }

        BaseLayout Layout()
        {
            BaseLayout layout = catalog.CreateStartLayout();
            foreach (string id in Buildings)
                Assert.IsTrue(layout.AddOwned(id, 1), id);
            return layout;
        }

        BaseLayout DefaultCamp()
        {
            BaseLayout layout = Layout();
            foreach (BuildingDefinition b in catalog.Buildings)
                Assert.AreEqual(PlacementResult.Ok, layout.TryPlace(b.Id, b.DefaultX, b.DefaultZ, b.DefaultRotation, out _), b.Id);
            return layout;
        }

        // Buildings anywhere in any direction, and decorations all over the plot.
        BaseLayout RandomCamp(System.Random random, int decorations)
        {
            BaseLayout layout = Layout();
            foreach (DecorationDefinition d in catalog.Decorations)
                layout.AddOwned(d.Id, 200);
            foreach (string id in Buildings)
                for (int attempt = 0; attempt < 15 && random.Next(4) > 0; attempt++)
                    if (layout.TryPlace(id, random.Next(32), random.Next(32), random.Next(4), out _) == PlacementResult.Ok)
                        break;
            for (int i = 0; i < decorations; i++)
                layout.TryPlace(catalog.Decorations[random.Next(catalog.Decorations.Count)].Id, random.Next(32), random.Next(32), random.Next(4), out _);
            return layout;
        }

        static List<string> Snapshot(BaseLayout layout)
        {
            var list = new List<string>();
            foreach (PlacedObject p in layout.Objects)
                list.Add($"{p.uid} {p.definitionId} {p.x},{p.z} r{p.rotation}");
            list.Sort(string.CompareOrdinal);
            return list;
        }

        static void AssertNoOverlap(BaseLayout layout)
        {
            foreach (PlacedObject p in layout.Objects)
                Assert.AreEqual(PlacementResult.Ok, layout.Check(p.definitionId, p.x, p.z, p.rotation, p.uid), p.definitionId);
        }

        // ----- Data -----

        [Test]
        public void EveryBuilding_HasASlot_ThatIsItsDefaultPlace()
        {
            foreach (BuildingDefinition b in catalog.Buildings)
            {
                Assert.IsTrue(CampQuarters.TryGetSlot(b.Id, out CampQuarters.Quarter quarter, out CampQuarters.Slot slot), b.Id);
                Assert.AreEqual(quarter.Anchor + slot.Cell, new Vector2Int(b.DefaultX, b.DefaultZ), b.Id);
                Assert.AreEqual(slot.Rotation, b.DefaultRotation, b.Id);
            }
        }

        [Test]
        public void Quarters_AreInOrder_AndTheirDefaultPlacesAreValid()
        {
            var places = new CampQuarterPlaces();
            for (int i = 0; i < CampQuarters.All.Length; i++)
            {
                Assert.AreEqual(i, (int)CampQuarters.All[i].Id);
                Assert.AreEqual(QuarterMoveResult.Ok, places.Check(CampQuarters.All[i].Id, CampQuarters.All[i].Anchor), CampQuarters.All[i].Name);
            }
        }

        [Test]
        public void EmptyCamp_ShowsEveryPiece_OffTheTentAndTheSpawn()
        {
            var known = new List<string>(CampQuarters.Models);
            foreach (CampDressingPlan.Entry e in new CampDressingPlan(new CampQuarterPlaces()).Entries)
            {
                Assert.Contains(e.Piece.Model, known);
                // the story brings those later
                Assert.AreEqual(e.Piece.Flag == null, e.Visible, e.Piece.Model);
                foreach (RectInt keep in HubLayout.Obstacles)
                    Assert.IsFalse(e.Cells.Overlaps(keep), e.Piece.Model);
            }
        }

        [Test]
        public void DefaultCamp_KeepsItsDressing_AndEveryDoorIsReachable()
        {
            BaseLayout layout = DefaultCamp();
            var places = new CampQuarterPlaces();
            var taken = new List<Rect>();
            foreach (PlacedObject p in layout.Objects)
                taken.Add(CampDressingPlan.KeepClear(layout.GetBounds(p), p.rotation, true));
            var plan = new CampDressingPlan(places);
            plan.Apply(taken);
            foreach (CampDressingPlan.Entry e in plan.Entries)
                Assert.AreEqual(e.Piece.Flag == null, e.Visible, e.Piece.Model);
            Assert.IsTrue(CampPlanner.AllDoorsReachable(layout, places));
        }

        [Test]
        public void MainWays_JoinFireQuartersHomeAndGate()
        {
            BaseLayout layout = DefaultCamp();
            var hubs = new List<Vector2>();
            foreach (CampQuarters.Quarter quarter in CampQuarters.All)
                hubs.Add(quarter.Anchor + quarter.Hub);
            CampPathShape.Input plan = CampPaths.Plan(32, 32, CampPathView.Things(layout), null, null, hubs);
            // the market is the root, the other two quarters, the gate and the tent are joined to it
            Assert.AreEqual(4, plan.MainBranches);
            Assert.IsEmpty(plan.Network.Unreached);
            foreach (Vector2 hub in hubs)
                Assert.IsTrue(plan.Network.IsPath(Vector2Int.FloorToInt(hub)), hub.ToString());
        }

        // ----- Moving quarters -----

        [Test]
        public void MovedQuarter_StaysOnThePlot_WhateverIsTried()
        {
            var random = new System.Random(3);
            var places = new CampQuarterPlaces();
            for (int i = 0; i < 2000; i++)
            {
                CampQuarters.Quarter quarter = CampQuarters.All[random.Next(3)];
                var wish = new Vector2Int(random.Next(-10, 42), random.Next(-10, 42));
                places.TryMove(quarter.Id, i % 2 == 0 ? places.Clamp(quarter.Id, wish) : wish);
                Rect extent = CampQuarterPlaces.ExtentOf(quarter, places.At(quarter.Id));
                Assert.GreaterOrEqual(extent.xMin, 0f);
                Assert.GreaterOrEqual(extent.yMin, 0f);
                Assert.LessOrEqual(extent.xMax, 32f);
                Assert.LessOrEqual(extent.yMax, 32f);
                foreach (CampQuarters.Quarter q in CampQuarters.All)
                    Assert.AreEqual(QuarterMoveResult.Ok, places.Check(q.Id, places.At(q.Id)));
            }
        }

        [Test]
        public void MovingAQuarter_MovesNoBuilding_AndCanBeReset()
        {
            GameState state = GameState.CreateNew(catalog);
            state.Layout.AddOwned("storage", 1);
            state.Layout.TryPlace("storage", 3, 3, 0, out _);
            List<string> before = Snapshot(state.Layout);
            Vector2Int to = CampQuarters.Of(QuarterId.Market).Anchor + Vector2Int.left * 2;
            Assert.AreEqual(QuarterMoveResult.Ok, state.Quarters.TryMove(QuarterId.Market, to));
            CollectionAssert.AreEqual(before, Snapshot(state.Layout));
            Assert.IsTrue(state.Quarters.IsMoved(QuarterId.Market));
            Assert.AreEqual(QuarterMoveResult.Ok, state.Quarters.TryReset(QuarterId.Market));
            Assert.IsFalse(state.Quarters.IsMoved(QuarterId.Market));
        }

        // ----- Suggestions -----

        [Test]
        public void Suggest_InAnEmptyCamp_IsTheSlot_WithALine()
        {
            var places = new CampQuarterPlaces();
            BaseLayout layout = Layout();
            foreach (string id in Buildings)
            {
                CampPlanner.Suggestion s = CampPlanner.Suggest(layout, places, id);
                CampQuarters.TryGetSlot(id, out CampQuarters.Quarter quarter, out CampQuarters.Slot slot);
                Assert.AreEqual(CampPlanner.Where.Quarter, s.Where, id);
                Assert.AreEqual(quarter.Anchor + slot.Cell, new Vector2Int(s.X, s.Z), id);
                Assert.IsNotEmpty(CampPlanner.Line(s, id));
                Assert.AreEqual(PlacementResult.Ok, layout.TryPlace(id, s.X, s.Z, s.Rotation, out _), id);
            }
            Assert.IsTrue(CampPlanner.AllDoorsReachable(layout, places));
        }

        [Test]
        public void Suggest_FollowsAMovedQuarter()
        {
            var places = new CampQuarterPlaces();
            Vector2Int to = CampQuarters.Of(QuarterId.Market).Anchor + Vector2Int.left * 3;
            Assert.AreEqual(QuarterMoveResult.Ok, places.TryMove(QuarterId.Market, to));
            CampPlanner.Suggestion s = CampPlanner.Suggest(Layout(), places, "scrap_dealer");
            CampQuarters.TryGetSlot("scrap_dealer", out _, out CampQuarters.Slot slot);
            Assert.AreEqual(to + slot.Cell, new Vector2Int(s.X, s.Z));
        }

        [Test]
        public void Suggest_InCrowdedCamps_IsAlwaysValid()
        {
            var random = new System.Random(21);
            var places = new CampQuarterPlaces();
            for (int round = 0; round < 25; round++)
            {
                BaseLayout layout = RandomCamp(random, round * 12);
                foreach (string id in Buildings)
                {
                    if (layout.PlacedCount(id) > 0)
                        continue;
                    CampPlanner.Suggestion s = CampPlanner.Suggest(layout, places, id);
                    if (s.Where != CampPlanner.Where.Nowhere)
                        Assert.AreEqual(PlacementResult.Ok, layout.Check(id, s.X, s.Z, s.Rotation), id);
                }
            }
        }

        [Test]
        public void Suggest_OnAFullPlot_SaysNowhere()
        {
            DecorationDefinition block = DecorationDefinition.CreateRuntime("block", "Block", 2, 2);
            BuildingDefinition storage = BuildingDefinition.CreateRuntime("storage", "Storage", 4, 4, 0, 0);
            PlaceableCatalog small = PlaceableCatalog.CreateRuntime(new[] { storage }, new[] { block });
            BaseLayout layout = small.CreateStartLayout();
            layout.AddOwned("block", 256);
            for (int x = 0; x < 32; x += 2)
                for (int z = 0; z < 32; z += 2)
                    layout.TryPlace("block", x, z, 0, out _);
            Assert.AreEqual(CampPlanner.Where.Nowhere, CampPlanner.Suggest(layout, new CampQuarterPlaces(), "storage").Where);
            Object.DestroyImmediate(small);
            Object.DestroyImmediate(storage);
            Object.DestroyImmediate(block);
        }

        // ----- Tidy up -----

        [Test]
        public void TidyUp_RandomCamps_KeepsEverything_AndUndoIsExact()
        {
            var random = new System.Random(8);
            int tidied = 0;
            for (int round = 0; round < 25; round++)
            {
                BaseLayout layout = RandomCamp(random, random.Next(40));
                List<string> before = Snapshot(layout);
                var tidy = new CampTidy(layout, new CampQuarterPlaces());
                CampTidy.Result result = tidy.Preview();
                Assert.AreEqual(before.Count, layout.Objects.Count);
                AssertNoOverlap(layout);
                if (result != CampTidy.Result.Ok)
                {
                    CollectionAssert.AreEqual(before, Snapshot(layout));
                    continue;
                }

                tidied++;
                if (round % 2 == 0)
                    tidy.Keep();
                Assert.IsTrue(tidy.Undo());
                CollectionAssert.AreEqual(before, Snapshot(layout));
                Assert.IsFalse(tidy.CanUndo);
            }
            Assert.Greater(tidied, 10);
        }

        [Test]
        public void TidyUp_BringsAScatteredCampToTheSlots()
        {
            BaseLayout layout = Layout();
            Assert.AreEqual(PlacementResult.Ok, layout.TryPlace("storage", 1, 1, 2, out _));
            Assert.AreEqual(PlacementResult.Ok, layout.TryPlace("trader_post", 26, 24, 3, out _));
            var places = new CampQuarterPlaces();
            var tidy = new CampTidy(layout, places);
            Assert.AreEqual(CampTidy.Result.Ok, tidy.Preview());
            tidy.Keep();
            foreach (PlacedObject p in layout.Objects)
            {
                CampQuarters.TryGetSlot(p.definitionId, out CampQuarters.Quarter quarter, out CampQuarters.Slot slot);
                Assert.AreEqual(quarter.Anchor + slot.Cell, new Vector2Int(p.x, p.z), p.definitionId);
            }
            Assert.IsTrue(CampPlanner.AllDoorsReachable(layout, places));
            Assert.AreEqual(CampTidy.Result.NothingToDo, tidy.Preview());
        }

        [Test]
        public void Undo_EndsWithTheNextChange_ButNotWithAPurchase()
        {
            BaseLayout layout = Layout();
            layout.TryPlace("storage", 1, 1, 0, out PlacedObject storage);
            var places = new CampQuarterPlaces();
            var tidy = new CampTidy(layout, places);
            tidy.Preview();
            tidy.Keep();
            layout.AddOwned(catalog.Decorations[0].Id, 1);
            Assert.IsTrue(tidy.CanUndo);
            Assert.AreEqual(PlacementResult.Ok, layout.TryMove(storage.uid, 1, 1));
            Assert.IsFalse(tidy.CanUndo);

            tidy.Preview();
            tidy.Keep();
            Assert.IsTrue(tidy.CanUndo);
            Assert.AreEqual(QuarterMoveResult.Ok, places.TryMove(QuarterId.Market, places.At(QuarterId.Market) + Vector2Int.left));
            Assert.IsFalse(tidy.CanUndo);
        }

        // ----- Save -----

        GameState Reload(GameState state)
        {
            var data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(state.ToSaveData()));
            ItemCatalog items = ItemCatalog.CreateRuntime();
            GameState copy = GameState.FromSaveData(data, items, catalog);
            Object.DestroyImmediate(items);
            return copy;
        }

        [Test]
        public void Save_KeepsMovedQuarters_AndTheUndo()
        {
            GameState state = GameState.CreateNew(catalog);
            Vector2Int to = CampQuarters.Of(QuarterId.Market).Anchor + Vector2Int.left * 2;
            Assert.AreEqual(QuarterMoveResult.Ok, state.Quarters.TryMove(QuarterId.Market, to));
            state.Layout.AddOwned("storage", 1);
            state.Layout.TryPlace("storage", 1, 1, 1, out _);
            List<string> before = Snapshot(state.Layout);
            Assert.AreEqual(CampTidy.Result.Ok, state.Tidy.Preview());

            // not said yes yet: the file has the old order
            GameState during = Reload(state);
            CollectionAssert.AreEqual(before, Snapshot(during.Layout));
            Assert.IsFalse(during.Tidy.CanUndo);

            state.Tidy.Keep();
            GameState after = Reload(state);
            Assert.AreEqual(to, after.Quarters.At(QuarterId.Market));
            Assert.IsFalse(after.Quarters.IsMoved(QuarterId.Workyard));
            CollectionAssert.AreEqual(Snapshot(state.Layout), Snapshot(after.Layout));
            Assert.IsTrue(after.Tidy.Undo());
            CollectionAssert.AreEqual(before, Snapshot(after.Layout));
        }

        [Test]
        public void OldSave_HasTheDefaultQuarters_AndNoBuildingMoves()
        {
            // the places the buildings had by default before there were quarters
            const string old = "{\"version\":1,\"coins\":5,\"placed\":[" +
                "{\"uid\":1,\"definitionId\":\"weapon_forge\",\"x\":2,\"z\":2,\"rotation\":0},{\"uid\":2,\"definitionId\":\"armor_forge\",\"x\":11,\"z\":2,\"rotation\":0}," +
                "{\"uid\":3,\"definitionId\":\"storage\",\"x\":20,\"z\":2,\"rotation\":0},{\"uid\":4,\"definitionId\":\"container\",\"x\":2,\"z\":11,\"rotation\":0}," +
                "{\"uid\":5,\"definitionId\":\"trader_post\",\"x\":4,\"z\":20,\"rotation\":0},{\"uid\":6,\"definitionId\":\"tailor_tent\",\"x\":24,\"z\":20,\"rotation\":0}]}";
            var problems = new List<string>();
            ItemCatalog items = ItemCatalog.CreateRuntime();
            GameState state = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(old), items, catalog, problems);
            Object.DestroyImmediate(items);
            Assert.IsEmpty(problems);
            Assert.AreEqual(6, state.Layout.Objects.Count);
            Assert.AreEqual("2 armor_forge 11,2 r0", Snapshot(state.Layout)[1]);
            foreach (CampQuarters.Quarter quarter in CampQuarters.All)
                Assert.AreEqual(quarter.Anchor, state.Quarters.At(quarter.Id));
            Assert.IsFalse(state.Tidy.CanUndo);
        }

        [Test]
        public void DamagedQuarters_FallBackToTheDefaultPlaces()
        {
            var places = new CampQuarterPlaces();
            places.Restore(new List<SavedQuarter> { new SavedQuarter { id = "market", x = 90, z = -4 }, new SavedQuarter { id = "zoo", x = 1, z = 1 }, null });
            foreach (CampQuarters.Quarter quarter in CampQuarters.All)
                Assert.AreEqual(quarter.Anchor, places.At(quarter.Id));
        }

        // ----- Signs -----

        [Test]
        public void EveryUsablePlace_HasItsOwnSign()
        {
            foreach (HubPlace place in System.Enum.GetValues(typeof(HubPlace)))
                // the trophy wall needs none, it is one
                Assert.AreEqual(place != HubPlace.None && place != HubPlace.Trophies, CampSigns.HasSign(place), place.ToString());
        }

        [Test]
        public void SignMark_ShowsOnlyTheMostImportant()
        {
            Assert.AreEqual(CampSigns.Mark.Quest, CampSigns.Pick(true, true, true));
            Assert.AreEqual(CampSigns.Mark.Goods, CampSigns.Pick(false, true, true));
            Assert.AreEqual(CampSigns.Mark.Upgrade, CampSigns.Pick(false, false, true));
            Assert.AreEqual(CampSigns.Mark.None, CampSigns.Pick(false, false, false));
        }
    }
}
