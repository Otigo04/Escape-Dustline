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
            float cell = InventoryWindow.Pick(Raid(columns, rows)).Cell;
            int visible = InventoryWindow.Pick(Raid(columns, rows)).VisibleRows;

            Assert.That(visible, Is.EqualTo(rows), "rows hidden behind a scroll");
            Assert.That(cell, Is.GreaterThanOrEqualTo(InventoryWindow.MinCell));
        }

        [Test]
        public void BiggerPack_NeverGetsBiggerCells()
        {
            float pockets = InventoryWindow.Pick(Raid(5, 3)).Cell;
            float scout = InventoryWindow.Pick(Raid(6, 5)).Cell;
            float hauler = InventoryWindow.Pick(Raid(6, 7)).Cell;

            Assert.That(scout, Is.LessThanOrEqualTo(pockets));
            Assert.That(hauler, Is.LessThanOrEqualTo(scout));
        }

        [Test]
        public void CellAndRows_FitTheColumnHeight()
        {
            InventoryWindow.Layout layout = Raid(6, 7);
            float cell = InventoryWindow.Pick(layout).Cell;
            int visible = InventoryWindow.Pick(layout).VisibleRows;

            // head 66, pack, safe title 38 + its grid, borders: nothing below the edge of the window body
            float used = 66f + visible * cell + 4f + 38f + cell + 4f;
            Assert.That(used, Is.LessThanOrEqualTo(layout.Height - 14f + 0.5f));
        }

        [Test]
        public void TooLittleRoom_KeepsMinimumCell_AndScrollsThePack()
        {
            InventoryWindow.Layout layout = Raid(6, 7);
            layout.Height = 520f;

            float cell = InventoryWindow.Pick(layout).Cell;
            int visible = InventoryWindow.Pick(layout).VisibleRows;

            Assert.That(cell, Is.EqualTo(InventoryWindow.MinCell));
            Assert.That(visible, Is.LessThan(7));
            Assert.That(visible, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void StorageView_LeavesRoomForTheTitleLineOfANarrowPack()
        {
            // at home: pockets, the stash columns on screen
            var layout = new InventoryWindow.Layout
            {
                Width = 1748f, Height = PhoneHeight, Gear = true,
                PackColumns = 5, PackRows = 3, SafeRows = 1,
                OtherColumns = 6, OtherRows = 6, PackMinWidth = 400f,
            };

            float cell = InventoryWindow.Pick(layout).Cell;

            // gear, pack column, stash and the detail panel with their margins stay inside the window
            float total = 24f + 4 * 22f + InventoryWindow.DetailWidth + cell + UnityEngine.Mathf.Max(5 * cell, 400f) + 6 * cell;
            Assert.That(total, Is.LessThanOrEqualTo(layout.Width + 0.5f));
            Assert.That(cell, Is.GreaterThanOrEqualTo(InventoryWindow.MinCell));
        }

        // the window body on an iPhone 17 Pro Max (2868 x 1320, the notch kept free on one side only)
        static InventoryWindow.Layout Phone(int packColumns, int packRows, int otherRows) => new InventoryWindow.Layout
        {
            Width = 1610f, Height = 775f, Gear = true,
            PackColumns = packColumns, PackRows = packRows, SafeRows = 1, SafeRight = packRows >= InventoryWindow.TallPack,
            OtherColumns = 6, OtherRows = otherRows,
        };

        [TestCase(5, 3, 3, 105f)]   // pockets and a small crate: was 86
        [TestCase(6, 5, 4, 100f)]   // was 79
        [TestCase(6, 7, 3, 95f)]    // the biggest pack: was 72
        [TestCase(6, 7, 6, 90f)]
        public void Raid_FillsTheScreen(int columns, int rows, int otherRows, float atLeast)
        {
            Assert.That(InventoryWindow.Pick(Phone(columns, rows, otherRows)).Cell, Is.GreaterThanOrEqualTo(atLeast));
        }

        [Test]
        public void EveryGrid_StaysInsideTheWindow(
            [Values(5, 6)] int columns, [Values(3, 5, 7)] int rows, [Values(3, 4, 5, 6)] int otherRows)
        {
            InventoryWindow.Layout l = Phone(columns, rows, otherRows);
            InventoryWindow.Plan plan = InventoryWindow.Pick(l);

            float width = 24f + 3 * 22f + (1 + columns + 6) * plan.Cell + (plan.DetailBelow ? 0f : 22f + InventoryWindow.DetailWidth);
            Assert.That(width, Is.LessThanOrEqualTo(l.Width + 0.5f));

            float right = 66f + otherRows * plan.Cell + 4f + (l.SafeRight ? 42f + plan.Cell : 0f) + (plan.DetailBelow ? 12f + InventoryWindow.DetailMinHeight : 0f);
            Assert.That(right, Is.LessThanOrEqualTo(l.Height - 14f + 0.5f));
            Assert.That(66f + plan.VisibleRows * plan.Cell + 4f + (l.SafeRight ? 0f : 42f + plan.Cell), Is.LessThanOrEqualTo(l.Height - 14f + 0.5f));
        }

        [Test]
        public void Windows_KeepClearOfTheNotch_OnItsSideOnly()
        {
            var safe = new UnityEngine.Rect(186f, 63f, 2868f - 372f, 1320f - 63f);
            ScreenInsets left = ScreenInsets.ForWindows(safe, 2868f, 1320f, UnityEngine.ScreenOrientation.LandscapeLeft);
            Assert.That(left.Left, Is.EqualTo(186f));
            Assert.That(left.Right, Is.EqualTo(93f));
            ScreenInsets right = ScreenInsets.ForWindows(safe, 2868f, 1320f, UnityEngine.ScreenOrientation.LandscapeRight);
            Assert.That(right.Left, Is.EqualTo(93f));
            Assert.That(right.Right, Is.EqualTo(186f));

            // Android: only the side with the camera has an inset, it stays whole
            ScreenInsets android = ScreenInsets.ForWindows(new UnityEngine.Rect(100f, 0f, 2300f, 1080f), 2400f, 1080f, UnityEngine.ScreenOrientation.LandscapeLeft);
            Assert.That(android.Left, Is.EqualTo(100f));
            Assert.That(android.Right, Is.EqualTo(0f));
        }

        [Test]
        public void PackName_ShowsTheWornPack()
        {
            Assert.That(InventoryWindow.PackName(null), Is.EqualTo("Backpack"));
            Assert.That(InventoryWindow.PackName(new Profile.Equipment()), Is.EqualTo("Pockets"));
        }
    }
}
