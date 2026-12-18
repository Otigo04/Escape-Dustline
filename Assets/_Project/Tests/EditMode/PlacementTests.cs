using Dustline.BaseBuilding;
using Dustline.Economy;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dustline.Tests
{
    public class PlacementTests
    {
        BuildingDefinition forge;
        DecorationDefinition crate;
        DecorationDefinition banner;
        PlaceableCatalog catalog;
        BaseLayout layout;

        [SetUp]
        public void SetUp()
        {
            forge = BuildingDefinition.CreateRuntime("forge", "Forge", 4, 4, 2, 2);
            crate = DecorationDefinition.CreateRuntime("crate", "Crate", 1, 1, coinCost: 30);
            banner = DecorationDefinition.CreateRuntime("banner", "Banner", 1, 1, coinCost: 10, crystalCost: 5);
            catalog = PlaceableCatalog.CreateRuntime(new[] { forge }, new[] { crate, banner });
            layout = catalog.CreateStartLayout();
            layout.AddOwned("forge", 1);
            layout.TryPlace("forge", 2, 2, 0, out _);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(forge);
            Object.DestroyImmediate(crate);
            Object.DestroyImmediate(banner);
        }

        // ----- Shop -----

        [Test]
        public void Buy_TakesThePriceAndAddsOneOwnedCopy()
        {
            var wallet = new Wallet(100, 0);

            PurchaseResult result = DecorationShop.TryBuy(wallet, layout, crate);

            Assert.AreEqual(PurchaseResult.Ok, result);
            Assert.AreEqual(70, wallet.Coins);
            Assert.AreEqual(1, layout.OwnedCount("crate"));
        }

        [Test]
        public void Buy_WithTooFewCoins_ChangesNothing()
        {
            var wallet = new Wallet(29, 0);

            Assert.AreEqual(PurchaseResult.NotEnoughCoins, DecorationShop.TryBuy(wallet, layout, crate));
            Assert.AreEqual(29, wallet.Coins);
            Assert.AreEqual(0, layout.OwnedCount("crate"));
        }

        [Test]
        public void Buy_NeedingCoinsAndCrystals_TakesNothingIfOneIsMissing()
        {
            var wallet = new Wallet(100, 4);

            Assert.AreEqual(PurchaseResult.NotEnoughCrystals, DecorationShop.TryBuy(wallet, layout, banner));
            Assert.AreEqual(100, wallet.Coins);
            Assert.AreEqual(4, wallet.Crystals);
            Assert.AreEqual(0, layout.OwnedCount("banner"));
        }

        [Test]
        public void Buy_NeedingCoinsAndCrystals_TakesBoth()
        {
            var wallet = new Wallet(100, 5);

            Assert.AreEqual(PurchaseResult.Ok, DecorationShop.TryBuy(wallet, layout, banner));
            Assert.AreEqual(90, wallet.Coins);
            Assert.AreEqual(0, wallet.Crystals);
        }

        [Test]
        public void Buy_SameItemTwice_OwnsTwo()
        {
            var wallet = new Wallet(100, 0);

            DecorationShop.TryBuy(wallet, layout, crate);
            DecorationShop.TryBuy(wallet, layout, crate);

            Assert.AreEqual(2, layout.OwnedCount("crate"));
            Assert.AreEqual(40, wallet.Coins);
        }

        [Test]
        public void Buy_NullOrDecorationTheLayoutDoesNotKnow_PaysNothing()
        {
            var wallet = new Wallet(100, 10);
            var stranger = DecorationDefinition.CreateRuntime("stranger", "Stranger", 1, 1, 5, 1);

            Assert.AreEqual(PurchaseResult.UnknownDecoration, DecorationShop.TryBuy(wallet, layout, null));
            Assert.AreEqual(PurchaseResult.UnknownDecoration, DecorationShop.TryBuy(wallet, layout, stranger));
            Assert.AreEqual(100, wallet.Coins);
            Assert.AreEqual(10, wallet.Crystals);
            Object.DestroyImmediate(stranger);
        }

        [Test]
        public void Buy_Failure_DescribesTheReason()
        {
            StringAssert.Contains("coins", DecorationShop.Describe(PurchaseResult.NotEnoughCoins));
            StringAssert.Contains("crystals", DecorationShop.Describe(PurchaseResult.NotEnoughCrystals));
            Assert.AreEqual(string.Empty, DecorationShop.Describe(PurchaseResult.Ok));
        }

        // ----- Snapping -----

        [Test]
        public void SnapToCell_CenterOfA1x1_IsItsOwnCell()
        {
            Assert.AreEqual(new Vector2Int(3, 4), PlacementMath.SnapToCell(3.5f, 4.5f, 1, 1));
        }

        [Test]
        public void SnapToCell_EvenFootprint_SnapsToWholeCornerAroundTheCenter()
        {
            // A 4x4 with its center at (6, 6) covers cells 4..7.
            Assert.AreEqual(new Vector2Int(4, 4), PlacementMath.SnapToCell(6f, 6f, 4, 4));
            Assert.AreEqual(new Vector2Int(4, 4), PlacementMath.SnapToCell(6.3f, 5.8f, 4, 4));
        }

        [Test]
        public void SnapToCell_RotatedFootprint_UsesWidthAndDepthAsGiven()
        {
            // 1 wide, 3 deep: center (2.5, 6.5) covers x 2, z 5..7.
            Assert.AreEqual(new Vector2Int(2, 5), PlacementMath.SnapToCell(2.5f, 6.5f, 1, 3));
            // Turned 3 wide, 1 deep: center (4.5, 2.5) covers x 3..5, z 2.
            Assert.AreEqual(new Vector2Int(3, 2), PlacementMath.SnapToCell(4.5f, 2.5f, 3, 1));
        }

        [Test]
        public void SnapToCell_MatchesTheCenterOfTheLayoutBounds()
        {
            layout.AddOwned("crate", 1);
            layout.TryPlace("crate", 7, 9, 0, out PlacedObject placed);
            RectInt bounds = layout.GetBounds(placed);
            Vector2 center = PlacementMath.CenterOf(bounds);

            Vector2Int cell = PlacementMath.SnapToCell(center.x, center.y, bounds.width, bounds.height);

            Assert.AreEqual(new Vector2Int(7, 9), cell);
        }

        // ----- Messages -----

        [Test]
        public void Describe_GivesTextForEveryFailureAndNothingForOk()
        {
            foreach (PlacementResult result in System.Enum.GetValues(typeof(PlacementResult)))
            {
                if (result == PlacementResult.Ok)
                    Assert.AreEqual(string.Empty, PlacementMath.Describe(result));
                else
                    Assert.IsNotEmpty(PlacementMath.Describe(result), result.ToString());
            }
        }
    }
}
