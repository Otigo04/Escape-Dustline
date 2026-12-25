using System.Collections.Generic;
using Dustline.Loot;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The storage grid folded into bands: everything is shown, every cell can be hit, and the grid itself never changes.
    public class StorageFoldTests
    {
        const float Cell = 88f;

        static ItemDefinition Item(int width, int height) =>
            ItemDefinition.CreateRuntime($"Thing {width}x{height}", ItemCategory.Material, Rarity.Common, 1, size: new Vector2Int(width, height));

        [Test]
        public void EmptyGrid_BreaksAtTheFullWidth()
        {
            List<StorageFold.Band> bands = StorageFold.Bands(new GridInventory(28, 6), 12);

            Assert.AreEqual(3, bands.Count);
            Assert.AreEqual(12, bands[0].Columns);
            Assert.AreEqual(12, bands[1].Columns);
            Assert.AreEqual(4, bands[2].Columns);
        }

        [Test]
        public void Band_BreaksBeforeAnItemThatWouldBeCut()
        {
            var grid = new GridInventory(28, 6);
            Assert.IsNotNull(grid.Place(Item(3, 2), 1, 10, 0, false));

            List<StorageFold.Band> bands = StorageFold.Bands(grid, 12);

            Assert.AreEqual(10, bands[0].To);
            Assert.AreEqual(10, bands[1].From);
        }

        [Test]
        public void ItemsAcrossEveryBreak_AreShownInBothBands_NotLost()
        {
            var grid = new GridInventory(28, 6);
            // a staircase of wide things: no clean break near the edge
            for (int row = 0; row < 6; row++)
                Assert.IsNotNull(grid.Place(Item(4, 1), 1, 7 + row % 3 * 2, row, false));

            List<StorageFold.Band> bands = StorageFold.Bands(grid, 12);

            foreach (GridInventory.Entry e in grid.Entries)
                Assert.IsTrue(bands.Exists(b => b.Shows(e)));
            Assert.GreaterOrEqual(bands[0].Columns, 8, "a band never gets shorter than two thirds");
        }

        [TestCase(28, 12)]
        [TestCase(64, 10)]
        [TestCase(4, 12)]
        [TestCase(22, 1)]
        public void EveryCell_IsShownOnce_AndHitWhereItIsDrawn(int width, int perBand)
        {
            var grid = new GridInventory(width, 6);
            grid.Place(Item(2, 2), 1, Mathf.Min(width - 2, perBand), 1, false);
            List<StorageFold.Band> bands = StorageFold.Bands(grid, perBand);

            int next = 0;
            for (int i = 0; i < bands.Count; i++)
            {
                Assert.AreEqual(next, bands[i].From);
                Assert.LessOrEqual(bands[i].Columns, perBand);
                next = bands[i].To;
                for (int x = bands[i].From; x < bands[i].To; x++)
                {
                    for (int y = 0; y < 6; y++)
                    {
                        var middle = new Vector2((x - bands[i].From + 0.5f) * Cell, StorageFold.Top(i, 6, Cell) + (y + 0.5f) * Cell);
                        Assert.IsTrue(StorageFold.CellAt(bands, 6, Cell, middle, out int hitX, out int hitY));
                        Assert.AreEqual((x, y), (hitX, hitY));
                        Assert.AreEqual(i, StorageFold.BandOf(bands, x));
                    }
                }
            }

            Assert.AreEqual(width, next);
        }

        [Test]
        public void GapsAndTheEndOfAShortBand_HitNothing()
        {
            List<StorageFold.Band> bands = StorageFold.Bands(new GridInventory(16, 6), 12);

            Assert.IsFalse(StorageFold.CellAt(bands, 6, Cell, new Vector2(10f, 6f * Cell + 5f), out _, out _), "between two bands");
            Assert.IsFalse(StorageFold.CellAt(bands, 6, Cell, new Vector2(4.5f * Cell, StorageFold.Top(1, 6, Cell) + 5f), out _, out _), "right of the last cells");
            Assert.IsFalse(StorageFold.CellAt(bands, 6, Cell, new Vector2(10f, StorageFold.Height(2, 6, Cell) + 20f), out _, out _), "below everything");
        }

        [Test]
        public void Folding_MovesNoItem()
        {
            var grid = new GridInventory(28, 6);
            GridInventory.Entry e = grid.Place(Item(3, 2), 1, 11, 4, false);

            StorageFold.Bands(grid, 12);

            Assert.AreEqual((11, 4, 28, 6), (e.X, e.Y, grid.Width, grid.Height));
        }
    }
}
