using Dustline.BaseBuilding;
using NUnit.Framework;
using UnityEngine;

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
        public void CreateStartLayout_IsAnEmptyPlot()
        {
            BaseLayout layout = catalog.CreateStartLayout();

            Assert.AreEqual(PlaceableCatalog.DefaultPlotWidth, layout.Width);
            Assert.AreEqual(0, layout.Objects.Count);
            Assert.AreEqual(0, layout.OwnedCount("forge"));
            Assert.AreEqual(PlacementResult.NotOwned, layout.TryPlace("forge", 2, 2, 0, out _));
        }
    }
}
