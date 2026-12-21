using Dustline.UI;
using NUnit.Framework;

namespace Dustline.Tests
{
    // The inventory window shows the whole backpack: a big pack shrinks the cells instead of hiding rows behind a scroll.
    public class InventoryLayoutTests
    {
        // the window body on a 2400 x 1080 phone (reference 1660 x 934, match 0.5), measured in Play Mode
        const float PhoneWidth = 1736f;
        const float PhoneHeight = 760f;

        static InventoryWindow.Layout Raid(int packColumns, int packRows, int otherRows = 6) => new InventoryWindow.Layout
        {
            Width = PhoneWidth,
            Height = PhoneHeight,
            Gear = true,
            PackColumns = packColumns,
            PackRows = packRows,
            SafeRows = 1,
            OtherColumns = 6,
            OtherRows = otherRows,
        };

        [TestCase(5, 3)]   // pockets
        [TestCase(5, 4)]   // Small Pack
        [TestCase(6, 5)]   // Scout Pack
        [TestCase(6, 7)]   // Hauler Pack, the biggest
        public void EveryPack_IsShownWhole_WithCellsYouCanStillTap(int columns, int rows)
        {
            float cell = InventoryWindow.PickCell(Raid(columns, rows), out int visible);

            Assert.That(visible, Is.EqualTo(rows), "rows hidden behind a scroll");
            Assert.That(cell, Is.GreaterThanOrEqualTo(InventoryWindow.MinCell));
        }

        [Test]
        public void BiggerPack_NeverGetsBiggerCells()
        {
            float pockets = InventoryWindow.PickCell(Raid(5, 3), out _);
            float scout = InventoryWindow.PickCell(Raid(6, 5), out _);
            float hauler = InventoryWindow.PickCell(Raid(6, 7), out _);

            Assert.That(scout, Is.LessThanOrEqualTo(pockets));
            Assert.That(hauler, Is.LessThanOrEqualTo(scout));
        }

        [Test]
        public void CellAndRows_FitTheColumnHeight()
        {
            InventoryWindow.Layout layout = Raid(6, 7);
            float cell = InventoryWindow.PickCell(layout, out int visible);

            // head 66, pack, safe title 38 + its grid, borders: nothing below the edge of the window body
            float used = 66f + visible * cell + 4f + 38f + cell + 4f;
            Assert.That(used, Is.LessThanOrEqualTo(layout.Height - 14f + 0.5f));
        }

        [Test]
        public void TooLittleRoom_KeepsMinimumCell_AndScrollsThePack()
        {
            InventoryWindow.Layout layout = Raid(6, 7);
            layout.Height = 520f;

            float cell = InventoryWindow.PickCell(layout, out int visible);

            Assert.That(cell, Is.EqualTo(InventoryWindow.MinCell));
            Assert.That(visible, Is.LessThan(7));
            Assert.That(visible, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void StorageView_LeavesRoomForTheTitleLineOfANarrowPack()
        {
            // at home: pockets, the 7 stash columns on screen, the "Store loot" button in the backpack title line
            var layout = new InventoryWindow.Layout
            {
                Width = 1748f, Height = PhoneHeight, Gear = true,
                PackColumns = 5, PackRows = 3, SafeRows = 1,
                OtherColumns = 7, OtherRows = 6, PackMinWidth = 560f,
            };

            float cell = InventoryWindow.PickCell(layout, out _);

            // gear, pack column, stash and the detail panel with their margins stay inside the window
            float total = 24f + 4 * 22f + InventoryWindow.DetailWidth + cell + UnityEngine.Mathf.Max(5 * cell, 560f) + 7 * cell;
            Assert.That(total, Is.LessThanOrEqualTo(layout.Width + 0.5f));
            Assert.That(cell, Is.GreaterThanOrEqualTo(InventoryWindow.MinCell));
        }

        [Test]
        public void PackName_ShowsTheWornPack()
        {
            Assert.That(InventoryWindow.PackName(null), Is.EqualTo("Backpack"));
            Assert.That(InventoryWindow.PackName(new Profile.Equipment()), Is.EqualTo("Pockets"));
        }
    }
}
