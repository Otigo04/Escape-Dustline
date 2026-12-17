using Dustline.BaseBuilding;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Dustline.Tests
{
    public class PlaceableCatalogTests
    {
        BuildingDefinition forge;
        BuildingDefinition container;
        DecorationDefinition crate;
        PlaceableCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            forge = BuildingDefinition.CreateRuntime("forge", "Forge", 4, 4, 2, 2);
            container = BuildingDefinition.CreateRuntime("container", "Container", 2, 2, 10, 2);
            crate = DecorationDefinition.CreateRuntime("crate", "Crate", 1, 1);
            catalog = PlaceableCatalog.CreateRuntime(new[] { forge, container }, new[] { crate });
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(forge);
            Object.DestroyImmediate(container);
            Object.DestroyImmediate(crate);
        }

        [Test]
        public void TryGet_ReturnsSizeAndKind()
        {
            Assert.IsTrue(catalog.TryGet("forge", out PlaceableInfo info));
            Assert.AreEqual(4, info.Width);
            Assert.AreEqual(PlaceableKind.Building, info.Kind);

            Assert.IsTrue(catalog.TryGet("crate", out info));
            Assert.AreEqual(PlaceableKind.Decoration, info.Kind);

            Assert.IsFalse(catalog.TryGet("ghost", out _));
            Assert.IsFalse(catalog.TryGet(null, out _));
        }

        [Test]
        public void CreateStartLayout_PlacesEveryBuildingOnItsDefaultCell_AndNoDecorations()
        {
            BaseLayout layout = catalog.CreateStartLayout();

            Assert.AreEqual(PlaceableCatalog.DefaultPlotWidth, layout.Width);
            Assert.AreEqual(2, layout.Objects.Count);
            Assert.AreEqual(1, layout.PlacedCount("forge"));
            Assert.AreEqual(2, layout.Objects[0].x);
            Assert.AreEqual(10, layout.Objects[1].x);
            Assert.AreEqual(0, layout.OwnedCount("crate"));
        }

        [Test]
        public void CreateStartLayout_OverlappingDefaults_MovesTheSecondBuildingToTheNearestFreeSpot()
        {
            var clash = BuildingDefinition.CreateRuntime("clash", "Clash", 2, 2, 3, 3);   // inside the forge
            PlaceableCatalog bad = PlaceableCatalog.CreateRuntime(new[] { forge, clash }, null);

            BaseLayout layout = bad.CreateStartLayout();

            Assert.AreEqual(2, layout.Objects.Count);
            Assert.AreEqual(1, layout.PlacedCount("clash"));
            Object.DestroyImmediate(bad);
            Object.DestroyImmediate(clash);
        }

        [Test]
        public void EnsureBuildings_NoRoomAnywhere_WarnsInsteadOfThrowing()
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("no room"));
            var layout = new BaseLayout(4, 4, catalog);   // the 4 x 4 forge fills it

            catalog.EnsureBuildings(layout);

            Assert.AreEqual(1, layout.Objects.Count);
            Assert.AreEqual("forge", layout.Objects[0].definitionId);
        }

        [Test]
        public void EnsureBuildings_LeavesPlacedBuildingsWhereTheyAre()
        {
            BaseLayout layout = catalog.CreateStartLayout();
            PlacedObject movedForge = layout.Objects[0];
            layout.TryMove(movedForge.uid, 0, 12);

            catalog.EnsureBuildings(layout);

            Assert.AreEqual(2, layout.Objects.Count);
            Assert.AreEqual(12, movedForge.z);
        }

        [Test]
        public void StartLayout_FitsTheDefaultPlot()
        {
            BaseLayout layout = catalog.CreateStartLayout();

            foreach (PlacedObject placed in layout.Objects)
            {
                RectInt bounds = layout.GetBounds(placed);
                Assert.GreaterOrEqual(bounds.xMin, 0);
                Assert.LessOrEqual(bounds.xMax, layout.Width);
                Assert.LessOrEqual(bounds.yMax, layout.Depth);
            }
        }
    }
}
