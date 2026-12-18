using System.Collections.Generic;
using Dustline.BaseBuilding;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class BaseLayoutTests
    {
        // Dictionary-backed catalog, so the layout is tested without any asset.
        class TestCatalog : IPlaceableCatalog
        {
            readonly Dictionary<string, PlaceableInfo> infos = new Dictionary<string, PlaceableInfo>();

            public TestCatalog Add(string id, int width, int depth, PlaceableKind kind)
            {
                infos[id] = new PlaceableInfo(id, width, depth, kind);
                return this;
            }

            public bool TryGet(string id, out PlaceableInfo info) => infos.TryGetValue(id ?? string.Empty, out info);
        }

        BaseLayout layout;

        [SetUp]
        public void SetUp()
        {
            var catalog = new TestCatalog()
                .Add("forge", 4, 4, PlaceableKind.Building)
                .Add("container", 2, 2, PlaceableKind.Building)
                .Add("crate", 1, 1, PlaceableKind.Decoration)
                .Add("fence", 1, 3, PlaceableKind.Decoration);

            layout = new BaseLayout(10, 8, catalog);
            // buildings have to be paid for before they can be placed
            layout.AddOwned("forge", 1);
            layout.AddOwned("container", 1);
        }

        PlacedObject Place(string id, int x, int z, int rotation = 0)
        {
            PlacementResult result = layout.TryPlace(id, x, z, rotation, out PlacedObject placed);
            Assert.AreEqual(PlacementResult.Ok, result, $"placing {id} at {x},{z}");
            return placed;
        }

        // ----- Bounds -----

        [Test]
        public void Place_InsideThePlot_Works_AndCoversItsFootprint()
        {
            PlacedObject forge = Place("forge", 2, 1);

            Assert.AreEqual(new RectInt(2, 1, 4, 4), layout.GetBounds(forge));
            Assert.AreEqual(1, layout.Objects.Count);
        }

        [Test]
        public void Place_TouchingAllFourEdges_IsAllowed()
        {
            layout.AddOwned("crate", 4);
            Place("crate", 0, 0);
            Place("crate", 9, 0);
            Place("crate", 0, 7);
            Place("crate", 9, 7);
            Assert.AreEqual(4, layout.Objects.Count);
        }

        [Test]
        public void Place_UnknownDefinition_IsRejected()
        {
            Assert.AreEqual(PlacementResult.UnknownDefinition, layout.TryPlace("ghost", 0, 0, 0, out PlacedObject placed));
            Assert.IsNull(placed);
        }

        [Test]
        public void Place_PartlyOutside_IsRejectedOnEverySide()
        {
            Assert.AreEqual(PlacementResult.OutOfBounds, layout.Check("forge", -1, 0, 0));
            Assert.AreEqual(PlacementResult.OutOfBounds, layout.Check("forge", 0, -1, 0));
            Assert.AreEqual(PlacementResult.OutOfBounds, layout.Check("forge", 7, 0, 0));   // 7 + 4 > 10
            Assert.AreEqual(PlacementResult.OutOfBounds, layout.Check("forge", 0, 5, 0));   // 5 + 4 > 8
            Assert.AreEqual(PlacementResult.Ok, layout.Check("forge", 6, 4, 0));            // exactly the corner
        }

        [Test]
        public void Rotation_SwapsWidthAndDepth_ForBoundsCheck()
        {
            // 1x3 fence is 3 deep at rotation 0 and 3 wide when turned.
            Assert.AreEqual(PlacementResult.Ok, layout.Check("fence", 9, 0, 0));
            Assert.AreEqual(PlacementResult.OutOfBounds, layout.Check("fence", 9, 0, 1));
            Assert.AreEqual(PlacementResult.Ok, layout.Check("fence", 7, 0, 1));
            Assert.AreEqual(PlacementResult.Ok, layout.Check("fence", 7, 0, 3));
            Assert.AreEqual(PlacementResult.Ok, layout.Check("fence", 9, 0, 2));
        }

        [Test]
        public void Rotation_IsNormalized_AlsoForNegativeAndLargeValues()
        {
            Assert.AreEqual(0, BaseLayout.NormalizeRotation(4));
            Assert.AreEqual(3, BaseLayout.NormalizeRotation(-1));
            Assert.AreEqual(1, BaseLayout.NormalizeRotation(9));

            layout.AddOwned("fence", 1);
            PlacedObject placed = Place("fence", 0, 0, -1);
            Assert.AreEqual(3, placed.rotation);
        }

        // ----- Overlap -----

        [Test]
        public void Place_OverlappingAnotherObject_IsRejected()
        {
            Place("forge", 0, 0);

            Assert.AreEqual(PlacementResult.Overlap, layout.Check("container", 3, 3, 0));   // shares the cell (3,3)
            Assert.AreEqual(PlacementResult.Overlap, layout.Check("container", 1, 1, 0));   // fully inside
        }

        [Test]
        public void Place_ExactlyNextToAnotherObject_IsAllowed()
        {
            Place("forge", 0, 0);

            Assert.AreEqual(PlacementResult.Ok, layout.Check("container", 4, 0, 0));   // right
            Assert.AreEqual(PlacementResult.Ok, layout.Check("container", 0, 4, 0));   // above
        }

        [Test]
        public void Place_FailedAttempt_ChangesNothing()
        {
            Place("forge", 0, 0);
            int changed = 0;
            layout.Changed += () => changed++;

            layout.TryPlace("container", 2, 2, 0, out _);

            Assert.AreEqual(1, layout.Objects.Count);
            Assert.AreEqual(0, changed);
        }

        // ----- Ownership -----

        [Test]
        public void Decoration_CannotBePlacedWithoutOwningIt()
        {
            Assert.AreEqual(PlacementResult.NotOwned, layout.TryPlace("crate", 0, 0, 0, out _));
        }

        [Test]
        public void Decoration_CannotBePlacedMoreOftenThanOwned()
        {
            layout.AddOwned("crate", 2);
            Place("crate", 0, 0);
            Place("crate", 1, 0);

            Assert.AreEqual(PlacementResult.NotOwned, layout.TryPlace("crate", 2, 0, 0, out _));
            Assert.AreEqual(2, layout.OwnedCount("crate"));
            Assert.AreEqual(2, layout.PlacedCount("crate"));
            Assert.AreEqual(0, layout.AvailableCount("crate"));
        }

        [Test]
        public void AddOwned_RejectsASecondBuildingUnknownIdsAndNonPositiveCounts()
        {
            Assert.IsFalse(layout.AddOwned("forge", 1));
            Assert.AreEqual(1, layout.OwnedCount("forge"));
            Assert.IsFalse(layout.AddOwned("ghost", 1));
            Assert.IsFalse(layout.AddOwned("crate", 0));
            Assert.IsFalse(layout.AddOwned("crate", -3));
            Assert.AreEqual(0, layout.OwnedCount("crate"));
        }

        [Test]
        public void Building_ExistsOnlyOnce()
        {
            Place("container", 0, 0);

            Assert.AreEqual(PlacementResult.AlreadyPlaced, layout.TryPlace("container", 5, 5, 0, out _));
        }

        // ----- Move -----

        [Test]
        public void Move_ToFreeCell_Works()
        {
            PlacedObject forge = Place("forge", 0, 0);

            Assert.AreEqual(PlacementResult.Ok, layout.TryMove(forge.uid, 5, 3));
            Assert.AreEqual(5, forge.x);
            Assert.AreEqual(3, forge.z);
        }

        [Test]
        public void Move_ByOneCellOverItself_IsNotAnOverlap()
        {
            PlacedObject forge = Place("forge", 0, 0);

            Assert.AreEqual(PlacementResult.Ok, layout.TryMove(forge.uid, 1, 0));
        }

        [Test]
        public void Move_IntoAnotherObjectOrOutside_IsRejectedAndKeepsPosition()
        {
            PlacedObject forge = Place("forge", 0, 0);
            Place("container", 6, 0);

            Assert.AreEqual(PlacementResult.Overlap, layout.TryMove(forge.uid, 4, 0));
            Assert.AreEqual(PlacementResult.OutOfBounds, layout.TryMove(forge.uid, 8, 0));
            Assert.AreEqual(0, forge.x);
            Assert.AreEqual(0, forge.z);
        }

        [Test]
        public void Move_UnknownUid_IsNotFound()
        {
            Assert.AreEqual(PlacementResult.NotFound, layout.TryMove(99, 0, 0));
        }

        [Test]
        public void Move_ToTheSameCell_FiresNoChange()
        {
            PlacedObject forge = Place("forge", 2, 2);
            int changed = 0;
            layout.Changed += () => changed++;

            layout.TryMove(forge.uid, 2, 2);

            Assert.AreEqual(0, changed);
        }

        // ----- Rotate -----

        [Test]
        public void Rotate_TurnsAQuarterAndSwapsTheFootprint()
        {
            layout.AddOwned("fence", 1);
            PlacedObject fence = Place("fence", 2, 2);

            Assert.AreEqual(PlacementResult.Ok, layout.TryRotate(fence.uid));

            Assert.AreEqual(1, fence.rotation);
            Assert.AreEqual(new RectInt(2, 2, 3, 1), layout.GetBounds(fence));
        }

        [Test]
        public void Rotate_FourTimes_IsBackAtStart()
        {
            layout.AddOwned("fence", 1);
            PlacedObject fence = Place("fence", 2, 2);

            for (int i = 0; i < 4; i++)
                layout.TryRotate(fence.uid);

            Assert.AreEqual(0, fence.rotation);
        }

        [Test]
        public void Rotate_IntoWall_IsRejectedAndKeepsRotation()
        {
            layout.AddOwned("fence", 1);
            PlacedObject atWall = Place("fence", 9, 0);   // x 9, z 0..2; turned it would reach x 11

            Assert.AreEqual(PlacementResult.OutOfBounds, layout.TryRotate(atWall.uid));
            Assert.AreEqual(0, atWall.rotation);
        }

        [Test]
        public void Rotate_IntoNeighbor_IsRejectedAndKeepsRotation()
        {
            layout.AddOwned("fence", 1);
            layout.AddOwned("crate", 1);
            PlacedObject fence = Place("fence", 0, 2);   // x 0, z 2..4; turned: x 0..2, z 2
            Place("crate", 1, 2);                        // sits in the way

            Assert.AreEqual(PlacementResult.Overlap, layout.TryRotate(fence.uid));
            Assert.AreEqual(0, fence.rotation);
        }

        [Test]
        public void Rotate_UnknownUid_IsNotFound()
        {
            Assert.AreEqual(PlacementResult.NotFound, layout.TryRotate(5));
        }

        // ----- Store -----

        [Test]
        public void Store_Decoration_FreesTheCellAndKeepsOwnership()
        {
            layout.AddOwned("crate", 1);
            PlacedObject crate = Place("crate", 3, 3);

            Assert.AreEqual(PlacementResult.Ok, layout.TryStore(crate.uid));

            Assert.AreEqual(0, layout.Objects.Count);
            Assert.AreEqual(1, layout.OwnedCount("crate"));
            Assert.AreEqual(1, layout.AvailableCount("crate"));
            Assert.AreEqual(PlacementResult.Ok, layout.Check("crate", 3, 3, 0));
        }

        [Test]
        public void Store_Decoration_ThenPlaceAgain_NeedsNoNewPurchase()
        {
            layout.AddOwned("crate", 1);
            PlacedObject crate = Place("crate", 3, 3);
            layout.TryStore(crate.uid);

            Assert.AreEqual(PlacementResult.Ok, layout.TryPlace("crate", 0, 0, 0, out _));
        }

        [Test]
        public void Store_Building_KeepsItOwned_SoItCanBePlacedAgain()
        {
            PlacedObject forge = Place("forge", 0, 0);

            Assert.AreEqual(PlacementResult.Ok, layout.TryStore(forge.uid));
            Assert.AreEqual(0, layout.Objects.Count);
            Assert.AreEqual(1, layout.AvailableCount("forge"));
            Assert.AreEqual(PlacementResult.Ok, layout.TryPlace("forge", 4, 2, 1, out _));
        }

        [Test]
        public void Store_UnknownUid_IsNotFound()
        {
            Assert.AreEqual(PlacementResult.NotFound, layout.TryStore(1));
        }

        // ----- Uids and events -----

        [Test]
        public void Uids_AreUniqueAndNeverReused()
        {
            layout.AddOwned("crate", 3);
            PlacedObject first = Place("crate", 0, 0);
            PlacedObject second = Place("crate", 1, 0);
            layout.TryStore(first.uid);
            PlacedObject third = Place("crate", 2, 0);

            Assert.AreNotEqual(first.uid, second.uid);
            Assert.AreNotEqual(second.uid, third.uid);
            Assert.AreNotEqual(first.uid, third.uid);
        }

        [Test]
        public void Changed_FiresOncePerSuccessfulChange()
        {
            int changed = 0;
            layout.Changed += () => changed++;

            layout.AddOwned("crate", 1);
            PlacedObject crate = Place("crate", 0, 0);
            layout.TryMove(crate.uid, 4, 4);
            layout.TryRotate(crate.uid);
            layout.TryStore(crate.uid);

            Assert.AreEqual(5, changed);
        }

        // ----- Free spot -----

        [Test]
        public void FindFreeSpot_PicksTheCellClosestToThePreferredOne()
        {
            Place("forge", 0, 0);

            bool found = layout.TryFindFreeSpot("container", 0, 1, 1, out int x, out int z);

            Assert.IsTrue(found);
            Assert.AreEqual(PlacementResult.Ok, layout.Check("container", x, z, 0));
            // Closest free lower-left cells to (1,1) are (4,1) and (1,4), both at squared distance 9.
            Assert.AreEqual(9, (x - 1) * (x - 1) + (z - 1) * (z - 1));
        }

        [Test]
        public void FindFreeSpot_WhenNothingFits_ReturnsFalse()
        {
            // The forge fills the whole 4 x 4 plot, so even a single cell has no room left.
            var small = new BaseLayout(4, 4, new TestCatalog().Add("forge", 4, 4, PlaceableKind.Building).Add("crate", 1, 1, PlaceableKind.Decoration));
            small.AddOwned("forge", 1);
            small.TryPlace("forge", 0, 0, 0, out _);
            small.AddOwned("crate", 1);

            Assert.IsFalse(small.TryFindFreeSpot("crate", 0, 0, 0, out _, out _));
        }

        // ----- Restore -----

        [Test]
        public void Restore_RoundTrip_KeepsObjectsUidsAndOwnership()
        {
            layout.AddOwned("crate", 2);
            layout.AddOwned("fence", 1);
            Place("forge", 0, 0);
            Place("crate", 5, 5);
            PlacedObject fence = Place("fence", 7, 1, 1);

            var copy = new BaseLayout(10, 8, new TestCatalog()
                .Add("forge", 4, 4, PlaceableKind.Building).Add("container", 2, 2, PlaceableKind.Building)
                .Add("crate", 1, 1, PlaceableKind.Decoration).Add("fence", 1, 3, PlaceableKind.Decoration));
            var problems = new List<string>();
            copy.Restore(layout.Objects, layout.OwnedCounts, problems);

            Assert.AreEqual(0, problems.Count);
            Assert.AreEqual(3, copy.Objects.Count);
            Assert.AreEqual(2, copy.OwnedCount("crate"));
            PlacedObject restoredFence = copy.Find(fence.uid);
            Assert.IsNotNull(restoredFence);
            Assert.AreEqual(1, restoredFence.rotation);
            Assert.AreEqual(7, restoredFence.x);
        }

        [Test]
        public void Restore_DropsUnknownOverlappingOutsideAndUnownedEntries()
        {
            var saved = new List<PlacedObject>
            {
                new PlacedObject { uid = 1, definitionId = "forge", x = 0, z = 0 },
                new PlacedObject { uid = 2, definitionId = "ghost", x = 5, z = 5 },        // unknown
                new PlacedObject { uid = 3, definitionId = "container", x = 20, z = 0 },   // outside
                new PlacedObject { uid = 4, definitionId = "crate", x = 1, z = 1 },        // overlaps forge, also owned
                new PlacedObject { uid = 5, definitionId = "crate", x = 8, z = 7 },        // fine
                new PlacedObject { uid = 6, definitionId = "crate", x = 9, z = 7 },        // fine, second owned crate
                new PlacedObject { uid = 7, definitionId = "crate", x = 0, z = 7 },        // not owned (only 2 owned)
                null
            };
            var owned = new Dictionary<string, int> { { "crate", 2 }, { "forge", 5 }, { "ghost", 1 } };
            var problems = new List<string>();

            layout.Restore(saved, owned, problems);

            Assert.AreEqual(3, layout.Objects.Count);   // forge and the two crates at 8,7 and 9,7
            Assert.IsNotNull(layout.Find(1));
            Assert.IsNotNull(layout.Find(5));
            Assert.IsNotNull(layout.Find(6));
            Assert.IsNull(layout.Find(7));
            Assert.AreEqual(2, layout.OwnedCount("crate"));
            Assert.AreEqual(1, layout.OwnedCount("forge"));   // there is only ever one of a building
            Assert.AreEqual(0, layout.OwnedCount("ghost"));
            Assert.GreaterOrEqual(problems.Count, 5);
        }

        [Test]
        public void Restore_BuildingWinsOverDecorationInAnOverlap_EvenIfListedLater()
        {
            var saved = new List<PlacedObject>
            {
                new PlacedObject { uid = 1, definitionId = "crate", x = 1, z = 1 },
                new PlacedObject { uid = 2, definitionId = "forge", x = 0, z = 0 }
            };

            layout.Restore(saved, new Dictionary<string, int> { { "crate", 1 } });

            Assert.AreEqual(1, layout.Objects.Count);
            Assert.AreEqual("forge", layout.Objects[0].definitionId);
        }

        [Test]
        public void Restore_DuplicateUidsAndBuildings_AreHandled()
        {
            var saved = new List<PlacedObject>
            {
                new PlacedObject { uid = 7, definitionId = "container", x = 0, z = 0 },
                new PlacedObject { uid = 7, definitionId = "forge", x = 4, z = 0 },       // same uid
                new PlacedObject { uid = 8, definitionId = "container", x = 8, z = 6 }    // second container
            };

            layout.Restore(saved, null);

            Assert.AreEqual(2, layout.Objects.Count);
            Assert.AreNotEqual(layout.Objects[0].uid, layout.Objects[1].uid);

            // New objects get a uid above everything restored.
            layout.AddOwned("crate", 1);
            PlacedObject added = Place("crate", 0, 7);
            foreach (PlacedObject existing in layout.Objects)
                if (existing != added)
                    Assert.AreNotEqual(existing.uid, added.uid);
        }

        [Test]
        public void Restore_ReplacesWhateverWasThereBefore()
        {
            Place("forge", 0, 0);

            layout.Restore(new List<PlacedObject>(), null);

            Assert.AreEqual(0, layout.Objects.Count);
        }

        [Test]
        public void Restore_NormalizesBadRotation()
        {
            layout.Restore(new List<PlacedObject> { new PlacedObject { uid = 1, definitionId = "container", x = 0, z = 0, rotation = 6 } }, null);

            Assert.AreEqual(2, layout.Objects[0].rotation);
        }
    }
}
