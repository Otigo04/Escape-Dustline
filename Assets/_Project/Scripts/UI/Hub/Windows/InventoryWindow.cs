using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Raid;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The inventory screen (Tarkov style): the own backpack grid on the left, a second grid on the right (container, body,
    // ground or stash). Tap an item, then tap the place it should go. Tap the chosen item again to send it to the other side.
    public class InventoryWindow : HubWindow
    {
        const float MaxCell = 190f;
        const float DefaultCell = 92f;
        // The smallest cell a big backpack may shrink the grids to (about 6 mm on a phone). Below that the backpack scrolls.
        public const float MinCell = 72f;
        public const float HeadHeight = 66f;
        // The title lines where "Take all" stands in them: it is a big button.
        public const float TallHead = 86f;
        // The panel right of the grids: hint, or the chosen item with its buttons. Always this wide and as tall as the
        // columns, whatever it shows, so picking an item never changes the size of the page and with it the size of the cells.
        // At least this wide; it takes the width the grids leave, up to the maximum.
        public const float DetailWidth = 340f;
        const float DetailMaxWidth = 460f;
        // its top edge, below the close button in the corner
        const float DetailTop = 84f;
        // Under the right grid instead, where that makes the cells bigger: at least this tall, never taller than the maximum.
        public const float DetailMinHeight = 206f;
        const float DetailMaxHeight = 260f;
        const float DetailGap = 12f;
        const float CloseButtonRoom = 92f;   // the close button floats over the end of the right title line
        const float GearMinWidth = 100f; // the worn gear is never narrower than its "Wearing" title
        const float GearFoot = 40f;      // the armor line under the worn gear
        const float SafeHead = 38f;      // the line above the safe container (with its margin)
        const float ColumnGaps = 24f;
        const float PerColumn = 22f;     // margins around each column
        // The storage at home: cells between these sizes, whatever fills the width best (a big backpack may force smaller ones).
        const float StorageCellMin = 84f, StorageCellMax = 92f;
        // The detail strip lies over the tabs of the storage if it gets at least this width, else it has a place below.
        const float StripMinWidth = 700f;
        // the backpack column is never narrower than its title line ("Hauler Pack  14 / 42  Sort")
        const float PackHeadWidth = 480f;

        readonly string title;
        readonly GridInventory mine;
        GridInventory other;
        readonly string otherTitle;

        // Raid: medical items can be used. Null at home.
        public Health Health;
        // Set for containers and bodies: items show up one by one.
        public ContainerLoot Loot;
        public bool Pauses = true;
        // The right side is the storage: wider than the screen, so it is folded into bands (StorageFold) and scrolls down.
        public bool OtherScrolls;
        public string TakeAllLabel = "Take all";
        // The right grid (ground, crate) only has the rows it needs and grows by a row when something does not fit, up to this many.
        public bool OtherGrows;
        public int OtherMaxHeight = 6;
        // The storage can be sorted: big things first, then by kind.
        public bool CanSortOther;
        // No pictures on the buttons above the right grid, where there are many of them.
        public bool PlainOtherButtons;
        // The word on the move button, by the side the item is on (drop in the raid, store at home).
        public string MoveToOtherLabel = "Move";
        public string MoveToMineLabel = "Move";
        public string PutAllLabel;
        // After something moved (the stash view writes itself back here).
        public Action Moved;
        public Action Closed;
        // Raid: the worn gear is shown left of the backpack and can be changed (null at home).
        public Equipment Gear;
        public Func<GridInventory.Entry, RaidGearResult> Equip;
        public Func<EquipSlot, RaidGearResult> TakeOff;
        // The safe container (T5): a strip under the backpack whose content survives death. Null where it has no place.
        public GridInventory Safe;

        // ----- For a window with several grids on the right side (the storage and its cases) -----

        // A row above the right grid that switches between them, its height with margin, and its texts after every change.
        protected virtual VisualElement OtherTabs() => null;
        protected virtual float OtherTabsHeight => 0f;
        protected virtual void PaintOtherTabs() { }
        // More buttons in the line above the right grid.
        protected virtual void AddOtherButtons(VisualElement head) { }
        // Shown instead of the right grid (a case that is not bought yet).
        protected virtual VisualElement OtherInstead() => null;
        // Puts one stack of the backpack away ("Store loot"). By default it goes into the right grid.
        protected virtual void PutAway(GridInventory.Entry entry) => mine.MoveTo(entry, other);
        // One more place the chosen item can go to, with the words on its button. Null: none.
        protected virtual GridInventory ExtraTarget(ItemDefinition item, out string label)
        {
            label = null;
            return null;
        }
        // First buttons of the chosen item for what only this window can do with it (learning a blueprint).
        protected virtual void AddItemButtons(VisualElement buttons, GridInventory grid, GridInventory.Entry entry) { }
        // A dot on the item: something can be done with it right now.
        protected virtual bool HasDot(ItemDefinition item) => false;
        // Why the right grid does not take an item (GridInventory.Filter).
        protected virtual string OtherRefuses => "This does not go in there";

        protected GridInventory Other => other;

        // Shows another grid on the right side and builds the page again.
        protected void ShowOther(GridInventory grid)
        {
            other = grid;
            selected = null;
            Ctx.Host.Rebuild();
        }

        static readonly EquipSlot[] GearSlots = { EquipSlot.Weapon, EquipSlot.Optic, EquipSlot.Muzzle, EquipSlot.Head, EquipSlot.Body, EquipSlot.Feet, EquipSlot.Backpack };

        GridInventory.Entry selected;
        EquipSlot selectedSlot;
        VisualElement gearColumn, leftColumn, rightColumn;
        // everything right of the backpack: the right column and the detail panel side by side, under them the safe container
        VisualElement rightBlock, rightRow;
        ScrollView backpackScroll;
        int backpackRows = 3;
        bool detailBelow, detailOver, safeRight;
        int stashColumns = 6;
        float stashHeight;
        List<StorageFold.Band> bands = new List<StorageFold.Band>();
        VisualElement tabRow, storageHint;
        float detailWidth = DetailWidth;
        VisualElement rightHeadLine, safeHead;
        float cell = DefaultCell;
        VisualElement viewport;
        ScrollView stashScroll, safeScroll;
        VisualElement mineGrid, otherGrid, safeGrid, detail, revealFill;
        Label mineTitle, mineInfo, otherInfo, safeInfo;

        float Head => TakeAllLabel != null ? TallHead : HeadHeight;

        public InventoryWindow(string title, GridInventory mine, GridInventory other, string otherTitle)
        {
            this.title = title;
            this.mine = mine;
            this.other = other;
            this.otherTitle = otherTitle;
        }

        public override string Title => title;
        public override bool Wide => true;
        public override bool FullScreen => true;
        public override bool RebuildOnChange => false;
        public override bool PausesGame => Pauses;

        public override void OnOpen()
        {
            selected = null;
            if (Loot != null)
                Loot.Revealed += OnRevealed;
        }

        public override void OnClose()
        {
            viewport?.UnregisterCallback<GeometryChangedEvent>(OnViewportResized);
            viewport = null;

            if (Loot != null)
                Loot.Revealed -= OnRevealed;
            Closed?.Invoke();
        }

        void OnRevealed(GridInventory.Entry entry) => Repaint();

        // Called every frame while a container is open: fills the block of the item that shows up next.
        public void Tick(float revealSeconds)
        {
            if (Loot == null || revealFill == null || Loot.Next == null)
                return;

            revealFill.style.height = Length.Percent(Mathf.Clamp01(Loot.Progress / Mathf.Max(0.05f, revealSeconds)) * 100f);
        }

        public override void Build(VisualElement body)
        {
            var root = UiKit.Div("gv-root");
            var columns = UiKit.Div("gv-columns");

            // what is worn: a column of its own, one slot under the other, as big as the cells
            gearColumn = null;
            if (Gear != null)
            {
                gearColumn = UiKit.Div("gv-gear");
                columns.Add(gearColumn);
            }

            var left = UiKit.Div("gv-column");
            leftColumn = left;
            var leftHead = UiKit.Div("gv-head");
            leftHead.Add(UiKit.Icon(UiKit.UiIcon("tab_backpack"), "gv-head-icon"));
            // which pack is worn and how full it is: "Hauler Pack  14 / 42"
            mineTitle = UiKit.Text("Backpack", "gv-title");
            leftHead.Add(mineTitle);
            mineInfo = UiKit.Text("", "gv-info");
            leftHead.Add(mineInfo);
            Button sortMine = UiKit.Btn("Sort", () => Sort(mine), "btn-small", "plain");
            sortMine.name = "sort-backpack";
            leftHead.Add(sortMine);
            leftHead.style.height = Head - 8f;
            left.Add(leftHead);
            mineGrid = CreateGrid(mine);
            // The whole backpack is on screen: Fit shrinks the cells for a big pack. Only if that would make them
            // smaller than MinCell does this view cut the pack and scroll.
            backpackScroll = GridScroll(ScrollViewMode.Vertical, "backpack", mineGrid);
            left.Add(backpackScroll);

            columns.Add(left);

            var right = UiKit.Div("gv-column");
            rightColumn = right;

            // the safe container: one row under the backpack or right of it (Pick), scrolls sideways when it is too wide
            safeHead = null;
            safeGrid = null;
            safeScroll = null;
            if (Safe != null)
            {
                safeHead = UiKit.Div("gv-safe-head");
                safeHead.Add(UiKit.Text("Safe container", "gv-safe-title"));
                safeInfo = UiKit.Text("", "gv-safe-info");
                safeHead.Add(safeInfo);
                safeGrid = CreateGrid(Safe);
                safeGrid.AddToClassList("gv-safe");
                safeScroll = GridScroll(ScrollViewMode.Horizontal, "safe", safeGrid);
            }

            // tabs already say what is shown and how full it is
            VisualElement tabs = tabRow = OtherTabs();
            if (tabs != null)
                right.Add(tabs);
            var rightHead = UiKit.Div("gv-head");
            rightHeadLine = rightHead;
            rightHead.style.height = Head - 8f;
            if (tabs == null)
                rightHead.Add(UiKit.Text(otherTitle, "gv-title"));
            otherInfo = UiKit.Text("", "gv-info");
            // the sort button follows the count and stays clear of the close button on the right
            otherInfo.style.flexGrow = 0f;
            // a container says here that things are still turning up
            if ((OtherScrolls || Loot != null) && tabs == null)
                rightHead.Add(otherInfo);
            if (PutAllLabel != null)
                rightHead.Add(UiKit.Btn(PutAllLabel, PutAll, "btn-small", "btn-accent", PlainOtherButtons ? "plain" : null));
            if (CanSortOther)
            {
                Button sort = UiKit.Btn("Sort", () => Sort(other), "btn-small", PlainOtherButtons ? "plain" : null);
                sort.name = "sort-other";
                rightHead.Add(sort);
            }

            if (TakeAllLabel != null)
            {
                Button takeAll = UiKit.Btn(TakeAllLabel, TakeAll, "btn-accent", "take-all");
                takeAll.name = "take-all";
                rightHead.Add(takeAll);
            }
            AddOtherButtons(rightHead);
            storageHint = null;
            if (OtherScrolls)
            {
                storageHint = UiKit.Text("Tap an item, then a place for it. Tap twice to move it across.", "gv-storage-hint");
                rightHead.Add(storageHint);
            }
            stashScroll = null;
            otherGrid = null;
            VisualElement instead = OtherInstead();
            if (instead != null)
            {
                right.Add(instead);
            }
            else if (OtherScrolls)
            {
                right.Add(rightHead);
                otherGrid = CreateGrid(other);
                // every grid keeps its own place when the page is rebuilt
                stashScroll = GridScroll(ScrollViewMode.Vertical, StashName, otherGrid);
                right.Add(stashScroll);
            }
            else
            {
                right.Add(rightHead);
                otherGrid = CreateGrid(other);
                right.Add(otherGrid);
            }

            rightBlock = UiKit.Div("gv-right");
            rightRow = UiKit.Div("gv-right-row");
            rightRow.Add(right);
            rightBlock.Add(rightRow);
            columns.Add(rightBlock);

            detail = UiKit.Div("gv-detail");
            PlaceDetail();
            root.Add(columns);
            body.Add(root);

            // the cells grow with the room the window really has
            viewport?.UnregisterCallback<GeometryChangedEvent>(OnViewportResized);
            viewport = body.parent;
            viewport.RegisterCallback<GeometryChangedEvent>(OnViewportResized);
            Fit();
            Repaint();
        }

        protected virtual string StashName => "stash";

        // The view a grid is scrolled in. Picking an item can rebuild the window: the name keeps its place.
        static ScrollView GridScroll(ScrollViewMode mode, string name, VisualElement grid)
        {
            var view = new ScrollView(mode);
            DragScroll.Keep(view, name);
            view.AddToClassList("gv-scroll");
            view.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            view.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            view.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            view.nestedInteractionKind = ScrollView.NestedInteractionKind.ForwardScrolling;
            DragScroll.Enable(view);
            view.Add(grid);
            return view;
        }

        void OnViewportResized(GeometryChangedEvent e)
        {
            if (Fit())
                Repaint();
        }

        // What decides the size of the cells: the room of the window body and the grids on it.
        public struct Layout
        {
            public float Width, Height;
            public bool Gear;
            public int PackColumns, PackRows;
            public int SafeRows;           // 0 without a safe container
            public float PackMinWidth;     // the title line of the backpack column, 0 if it is short
            public int OtherColumns, OtherRows;
            public float OtherTabs;        // height of the tabs above the right grid, 0 without
            public float Head;             // height of the title lines, 0 = HeadHeight
        }

        public struct Plan
        {
            public float Cell;
            public int VisibleRows;     // backpack rows on screen, the rest is scrolled
            public bool DetailBelow;    // the detail panel lies under the right grid instead of taking a column
            public bool SafeRight;      // the safe container lies right of the backpack, so the pack has the whole height
            public float DetailWidth;   // of the detail panel in its own column
            // only for the storage (PickStorage):
            public int OtherColumns;    // columns of the storage on screen
            public float OtherHeight;   // room for its grid, the rest is scrolled
            public bool DetailOver;     // the detail panel is a strip over the tabs, there only while something is chosen
        }

        // The biggest cell that shows every grid whole, the backpack included, without the page scrolling.
        // A big backpack shrinks the cells down to MinCell; rows that still do not fit are scrolled (VisibleRows < PackRows).
        // The detail panel and the safe container go where they cost the cells the least. The width that is left over goes to
        // a wider detail panel, so no part of the screen stays empty.
        public static Plan Pick(Layout l)
        {
            Plan best = Pick(l, false, false);
            for (int i = 1; i < 4; i++)
            {
                bool right = (i & 1) != 0;
                if (right && l.SafeRows <= 0)
                    continue;

                Plan plan = Pick(l, i >= 2, right);
                if (plan.Cell > best.Cell || (plan.Cell == best.Cell && plan.VisibleRows > best.VisibleRows))
                    best = plan;
            }

            return Widen(l, best);
        }

        static Plan Pick(Layout l, bool detailBelow, bool safeRight)
        {
            float room = l.Height - (l.Head > 0f ? l.Head : HeadHeight) - 14f;
            float safeHead = l.SafeRows > 0 ? SafeHead + 4f : 0f;
            int columns = (l.Gear ? 1 : 0) + l.PackColumns + l.OtherColumns;
            float free = FreeWidth(l, detailBelow);
            float byWidth = free / Mathf.Max(1, columns);
            // small cells: the worn gear stays as wide as its title
            if (l.Gear && byWidth < GearMinWidth - 8f)
            {
                free -= GearMinWidth - 8f;
                columns--;
                byWidth = free / Mathf.Max(1, columns);
            }

            // a narrow pack under a long title line: the column is as wide as the line, the other grids share the rest
            if (l.PackMinWidth > 0f && l.PackColumns * byWidth < l.PackMinWidth)
                byWidth = (free - l.PackMinWidth) / Mathf.Max(1, columns - l.PackColumns);
            float byGear = l.Gear ? (room - GearFoot) / 5f : MaxCell;

            // right of the backpack: the grid, maybe the safe container, maybe the detail panel
            float otherRoom = room - 4f - l.OtherTabs - (safeRight ? safeHead : 0f) - (detailBelow ? DetailGap + DetailMinHeight : 0f);
            float byOther = otherRoom / Mathf.Max(1, l.OtherRows + (safeRight ? l.SafeRows : 0));
            float rest = Mathf.Min(MaxCell, byGear, byOther, byWidth);

            // the backpack column: its rows, maybe the safe container with its title line
            int safeRows = safeRight ? 0 : l.SafeRows;
            float packRoom = room - 4f - (safeRight ? 0f : safeHead);
            float byPack = packRoom / Mathf.Max(1, l.PackRows + safeRows);
            float best = Mathf.Max(1f, Mathf.Floor(Mathf.Min(rest, Mathf.Max(MinCell, byPack))));

            return new Plan
            {
                Cell = best,
                VisibleRows = Mathf.Clamp(Mathf.FloorToInt((packRoom - safeRows * best) / best + 0.001f), 1, Mathf.Max(1, l.PackRows)),
                DetailBelow = detailBelow,
                SafeRight = safeRight,
                DetailWidth = DetailWidth
            };
        }

        // What the grids can share: the window without the gaps, the margins and a detail panel in its own column.
        static float FreeWidth(Layout l, bool detailBelow) =>
            l.Width - ColumnGaps - ((l.Gear ? 3 : 2) + (detailBelow ? 0 : 1)) * PerColumn - (detailBelow ? 0f : DetailWidth);

        // Gives the width that is left over to the detail panel.
        static Plan Widen(Layout l, Plan plan)
        {
            float left = FreeWidth(l, plan.DetailBelow) - Mathf.Max(l.PackMinWidth, l.PackColumns * plan.Cell) - l.OtherColumns * plan.Cell
                - (l.Gear ? Mathf.Max(plan.Cell, GearMinWidth - 8f) : 0f);
            if (!plan.DetailBelow)
                plan.DetailWidth = Mathf.Clamp(Mathf.Floor(DetailWidth + left), DetailWidth, DetailMaxWidth);
            return plan;
        }

        // The storage at home: its grid takes the whole width right of the backpack, with as many columns as fit. The details of
        // a chosen item get no column of their own, which would be empty most of the time.
        public static Plan PickStorage(Layout l)
        {
            Plan best = PickStorage(l, false);
            if (l.SafeRows <= 0)
                return best;

            Plan right = PickStorage(l, true);
            if (right.VisibleRows != best.VisibleRows)
                return right.VisibleRows > best.VisibleRows ? right : best;
            return Mathf.Min(right.Cell, StorageCellMin) > Mathf.Min(best.Cell, StorageCellMin) ? right : best;
        }

        static Plan PickStorage(Layout l, bool safeRight)
        {
            float head = l.Head > 0f ? l.Head : HeadHeight;
            float room = l.Height - 14f - head - 4f;
            float safeHead = l.SafeRows > 0 ? SafeHead + 4f : 0f;
            int safeRows = safeRight ? 0 : l.SafeRows;
            float packRoom = room - (safeRight ? 0f : safeHead);
            float free = FreeWidth(l, true) - (l.Gear ? GearMinWidth - 8f : 0f);

            // the cell that shows the most columns, and of those the biggest one
            float most = Mathf.Clamp(Mathf.Floor(packRoom / Mathf.Max(1, l.PackRows + safeRows)), MinCell, StorageCellMax);
            float cell = most;
            int columns = 0;
            for (float c = most; c >= Mathf.Min(most, StorageCellMin); c--)
            {
                int fit = Mathf.FloorToInt((free - Mathf.Max(l.PackMinWidth, l.PackColumns * c)) / c);
                if (fit <= columns)
                    continue;
                columns = fit;
                cell = c;
            }

            columns = Mathf.Max(1, columns);
            bool over = columns * cell + 4f - CloseButtonRoom >= StripMinWidth;
            return new Plan
            {
                Cell = cell,
                VisibleRows = Mathf.Clamp(Mathf.FloorToInt((packRoom - safeRows * cell) / cell + 0.001f), 1, Mathf.Max(1, l.PackRows)),
                SafeRight = safeRight,
                OtherColumns = columns,
                OtherHeight = room + 4f - l.OtherTabs - (safeRight ? safeHead + l.SafeRows * cell : 0f) - (over ? 0f : DetailGap + DetailMinHeight),
                DetailOver = over,
                DetailBelow = !over,
                DetailWidth = DetailWidth
            };
        }

        // Puts the safe container and the detail panel where they belong; a changed backpack can move both.
        void PlaceDetail()
        {
            VisualElement safeParent = safeRight ? rightBlock : leftColumn;
            if (safeHead != null && safeHead.parent != safeParent)
            {
                safeParent.Add(safeHead);
                safeParent.Add(safeScroll);
            }

            if (tabRow != null)
                tabRow.style.marginRight = CloseButtonRoom;
            if (storageHint != null)
                storageHint.style.display = detailOver ? DisplayStyle.Flex : DisplayStyle.None;
            VisualElement parent = detailOver ? rightColumn : detailBelow ? rightBlock : rightRow;
            if (detail.parent != parent)
                parent.Add(detail);
            if (detailBelow)
                detail.BringToFront();
            safeHead?.EnableInClassList("right", safeRight);
            safeScroll?.EnableInClassList("right", safeRight);

            detail.EnableInClassList("over", detailOver);
            detail.EnableInClassList("below", detailBelow);
            if (detailOver)
            {
                // exactly over the tabs and the title line: no cell of the grid is covered, and none moves
                detail.BringToFront();
                detail.style.width = OtherWidth - CloseButtonRoom;
                detail.style.height = OtherTabsHeight + Head - 6f;
                detail.style.marginTop = 0f;
                rightHeadLine.style.paddingRight = 0f;
                return;
            }

            // beside: from the top of the right grid, or from below the close button
            float top = OtherTabsHeight > 0f ? OtherTabsHeight + Head : Mathf.Max(DetailTop, Head);
            detail.style.width = detailBelow ? OtherWidth : detailWidth;
            detail.style.marginTop = detailBelow ? DetailGap : top;
            rightHeadLine.style.paddingRight = detailBelow && tabRow == null ? CloseButtonRoom : 0f;

            float height = viewport != null ? viewport.layout.height : float.NaN;
            if (!(height > 0f))
                return;

            // beside: down to the foot of the grids or to the safe container; below: what the right column leaves
            float safe = safeRight && Safe != null ? SafeHead + 4f + Safe.Height * cell : 0f;
            if (detailBelow && OtherScrolls)
                detail.style.height = DetailMinHeight;
            else if (detailBelow)
                detail.style.height = Mathf.Min(DetailMaxHeight, height - 14f - (Head + OtherTabsHeight + other.Height * cell + 4f + DetailGap + safe));
            else
                detail.style.height = height - 14f - top - safe;
        }

        // The width of the right grid on screen.
        float OtherWidth => (OtherScrolls ? stashColumns : other.Width) * cell + 4;

        // Picks the cell size for the room the window has. True if it changed.
        bool Fit()
        {
            float width = viewport != null ? viewport.layout.width : float.NaN;
            float height = viewport != null ? viewport.layout.height : float.NaN;
            var plan = new Plan
            {
                Cell = DefaultCell, VisibleRows = backpackRows, DetailBelow = detailBelow, SafeRight = safeRight, DetailWidth = detailWidth,
                OtherColumns = stashColumns, OtherHeight = stashHeight, DetailOver = detailOver
            };
            if (width > 0f && height > 0f)
            {
                var layout = new Layout
                {
                    Width = width,
                    Height = height,
                    Gear = Gear != null,
                    PackColumns = mine.Width,
                    PackRows = mine.Height,
                    SafeRows = Safe != null ? Safe.Height : 0,
                    PackMinWidth = PackHeadWidth,
                    OtherColumns = other.Width,
                    OtherRows = other.Height,
                    Head = Head,
                    OtherTabs = OtherTabsHeight,
                };
                plan = OtherScrolls ? PickStorage(layout) : Pick(layout);
            }

            bool changed = !Mathf.Approximately(plan.Cell, cell) || plan.DetailBelow != detailBelow || plan.VisibleRows != backpackRows
                || plan.SafeRight != safeRight || plan.OtherColumns != stashColumns || plan.DetailOver != detailOver
                || !Mathf.Approximately(plan.OtherHeight, stashHeight) || !Mathf.Approximately(plan.DetailWidth, detailWidth);
            cell = plan.Cell;
            backpackRows = plan.VisibleRows;
            detailBelow = plan.DetailBelow;
            safeRight = plan.SafeRight;
            stashColumns = plan.OtherColumns;
            stashHeight = plan.OtherHeight;
            detailOver = plan.DetailOver;
            detailWidth = plan.DetailWidth;
            if (detail != null)
                PlaceDetail();
            return changed;
        }

        // Gives the grid the rows its content needs plus one free one, never fewer than min or more than max.
        public static void FitRows(GridInventory grid, int min, int max)
        {
            int used = 0;
            foreach (GridInventory.Entry e in grid.Entries)
                used = Mathf.Max(used, e.Y + e.Height);

            int rows = Mathf.Clamp(used + 1, min, max);
            if (rows != grid.Height)
                grid.Resize(grid.Width, rows);
        }

        // One more row for the right grid. False if it is as tall as it may get.
        bool GrowOther()
        {
            if (!OtherGrows || other.Height >= OtherMaxHeight)
                return false;

            other.Resize(other.Width, other.Height + 1);
            Fit();
            return true;
        }

        // The grid element stays for the life of the window, so a repaint never swallows a click.
        VisualElement CreateGrid(GridInventory grid)
        {
            var element = UiKit.Div("gv-grid");
            element.RegisterCallback<ClickEvent>(e =>
            {
                Vector2 local = element.WorldToLocal(e.position);
                if (OtherScrolls && grid == other)
                {
                    if (StorageFold.CellAt(bands, grid.Height, cell, local, out int x, out int y))
                        OnCell(grid, x, y);
                    return;
                }
                OnCell(grid, Mathf.FloorToInt(local.x / cell), Mathf.FloorToInt(local.y / cell));
            });
            return element;
        }

        GridInventory GridOf(GridInventory.Entry entry) =>
            mine.Contains(entry) ? mine : other.Contains(entry) ? other : Safe != null && Safe.Contains(entry) ? Safe : null;

        void OnCell(GridInventory grid, int x, int y)
        {
            if (x < 0 || y < 0 || x >= grid.Width || y >= grid.Height)
                return;

            GridInventory.Entry clicked = grid.EntryAt(x, y);
            if (clicked != null && clicked.Hidden)
                return;

            selectedSlot = EquipSlot.None;
            GridInventory source = selected != null ? GridOf(selected) : null;
            if (source == null)
            {
                selected = clicked;
            }
            else if (clicked == selected)
            {
                Transfer(source);
                return;
            }
            else if (clicked != null && (clicked.Item != selected.Item || clicked.Count >= clicked.Item.MaxStack))
            {
                selected = clicked;
            }
            else if (grid == Safe && source != Safe && !SafeBox.Allows(selected.Item))
            {
                Ctx.Toast("Gear does not go into the safe container");
            }
            else if (grid == other && source != other && !other.Allows(selected.Item))
            {
                Ctx.Toast(OtherRefuses);
            }
            else if (source.MoveToCell(selected, grid, x, y))
            {
                selected = null;
                Moved?.Invoke();
            }
            else
            {
                Ctx.Toast("No room there");
            }

            Repaint();
        }

        void Transfer(GridInventory source)
        {
            GridInventory target = source == mine ? other : mine;
            if (!target.Allows(selected.Item))
            {
                Ctx.Toast(OtherRefuses);
                return;
            }

            Send(target, int.MaxValue, target == mine ? "Backpack is full" : "No room");
        }

        // Moves up to count pieces of the chosen stack to another grid. The ground or a crate gets another row if it has to.
        void Send(GridInventory target, int count, string fullMessage)
        {
            GridInventory source = selected != null ? GridOf(selected) : null;
            if (source == null || target == null)
                return;

            int wanted = Mathf.Min(selected.Count, count);
            int moved = source.MoveTo(selected, target, wanted);
            while (moved < wanted && target == other && GrowOther())
                moved += source.MoveTo(selected, target, wanted - moved);
            if (moved <= 0)
                Ctx.Toast(fullMessage);
            else if (moved < wanted)
                Ctx.Toast("Only part of it fits");

            selected = null;
            Moved?.Invoke();
            Repaint();
        }

        // ----- Splitting a stack -----

        // A pop-up with the number of pieces and where they go. "Split here" leaves the part chosen, so the next tap puts it
        // on any free place of any grid.
        void ShowSplit()
        {
            GridInventory.Entry entry = selected;
            if (entry == null || entry.Count < 2)
                return;

            int most = entry.Count - 1;
            int count = Mathf.Max(1, entry.Count / 2);
            var card = UiKit.Div("popup-card", "split-card");
            var head = UiKit.Div("split-head");
            head.Add(UiKit.ItemIcon(entry.Item, "gv-detail-icon"));
            var name = UiKit.Text("Split " + entry.Item.DisplayName, "gv-title", "split-title");
            name.style.color = RarityColors.Get(entry.Item.Rarity);
            head.Add(name);
            card.Add(head);

            Label amount = UiKit.Text("", "split-amount");
            var slider = new SliderInt(1, Mathf.Max(2, most)) { name = "split-slider" };
            slider.AddToClassList("setting-slider");
            slider.AddToClassList("split-slider");
            void Set(int value)
            {
                count = Mathf.Clamp(value, 1, most);
                slider.SetValueWithoutNotify(count);
                amount.text = $"{count} / {entry.Count}";
            }

            slider.RegisterValueChangedCallback(e => Set(e.newValue));
            card.Add(amount);

            var row = UiKit.Div("split-row");
            row.Add(UiKit.Btn("-", () => Set(count - 1), "split-step"));
            row.Add(slider);
            row.Add(UiKit.Btn("+", () => Set(count + 1), "split-step"));
            card.Add(row);

            var quick = UiKit.Div("split-row");
            quick.Add(UiKit.Btn("1", () => Set(1), "btn-small", "plain"));
            quick.Add(UiKit.Btn("Quarter", () => Set(entry.Count / 4), "btn-small", "plain"));
            quick.Add(UiKit.Btn("Half", () => Set(entry.Count / 2), "btn-small", "plain"));
            quick.Add(UiKit.Btn("Max", () => Set(most), "btn-small", "plain"));
            card.Add(quick);

            // the raid goes on behind a crate: the stack may have been used up in the meantime
            void Do(Action<GridInventory> work)
            {
                Ctx.Host.ShowPopup(null);
                GridInventory source = GridOf(entry);
                if (source == null || count >= entry.Count)
                {
                    Ctx.Toast("The stack has changed");
                    Repaint();
                    return;
                }

                selected = entry;
                work(source);
            }

            bool inMine = mine.Contains(entry);
            GridInventory across = inMine ? other : mine;
            var buttons = UiKit.Div("popup-buttons");
            Button here = UiKit.Btn("Split here", () => Do(SplitHere), "btn-small", "btn-primary", "plain");
            here.name = "split-here";
            buttons.Add(here);
            if (across.Allows(entry.Item))
            {
                Button move = UiKit.Btn(inMine ? MoveToOtherLabel : MoveToMineLabel,
                    () => Do(source => Send(across, count, inMine ? "No room" : "Backpack is full")), "btn-small", "btn-accent");
                move.name = "split-move";
                buttons.Add(move);
            }

            if (Safe != null && !Safe.Contains(entry) && SafeBox.Allows(entry.Item))
                buttons.Add(UiKit.Btn("To safe", () => Do(source => Send(Safe, count, "The safe container is full")), "btn-small"));
            buttons.Add(UiKit.Btn("Cancel", () => Ctx.Host.ShowPopup(null), "btn-small", "plain"));
            card.Add(buttons);

            void SplitHere(GridInventory source)
            {
                GridInventory.Entry part = source.Split(entry, count);
                while (part == null && source == other && GrowOther())
                    part = source.Split(entry, count);
                if (part == null)
                {
                    Ctx.Toast("No free place here");
                }
                else
                {
                    selected = part;
                    Moved?.Invoke();
                    Ctx.Toast($"Now tap where the {count} should go");
                }

                Repaint();
            }

            Set(count);
            Ctx.Host.ShowPopup(card);
        }

        void TakeAll()
        {
            bool full = false;
            foreach (GridInventory.Entry entry in new List<GridInventory.Entry>(other.Entries))
            {
                if (entry.Hidden)
                    continue;

                other.MoveTo(entry, mine);
                full |= other.Contains(entry);
            }

            if (full)
                Ctx.Toast("Backpack is full");
            selected = null;
            Moved?.Invoke();
            Repaint();
        }

        // At home: everything that is not a supply goes into the stash.
        void PutAll()
        {
            foreach (GridInventory.Entry entry in new List<GridInventory.Entry>(mine.Entries))
                if (!entry.Item.IsSupply)
                    PutAway(entry);

            selected = null;
            Moved?.Invoke();
            Repaint();
        }

        void Repaint()
        {
            if (mineGrid == null)
                return;

            if (selected != null && GridOf(selected) == null)
                selected = null;

            revealFill = null;
            // the whole backpack; the safe container scrolls sideways under it when it is wider
            float viewWidth = mine.Width * cell + 4;
            leftColumn.style.width = Mathf.Max(viewWidth, PackHeadWidth);
            // a pack too tall for the screen: the thumb stands in the gap beside the cells, not on them
            bool cut = backpackRows < mine.Height;
            backpackScroll.EnableInClassList("cut", cut);
            backpackScroll.style.width = viewWidth + (cut ? 10f : 0f);
            backpackScroll.style.height = Mathf.Min(mine.Height, backpackRows) * cell + 4;
            rightColumn.style.width = OtherWidth + (OtherScrolls ? 10f : 0f);
            PaintGear();
            Paint(mineGrid, mine, mine.Width);
            if (safeGrid != null)
            {
                // right of the backpack it may be as wide as the grid and the detail panel together
                float safeRoom = !safeRight ? Mathf.Max(viewWidth, PackHeadWidth) : OtherWidth + (detailBelow || detailOver ? 0f : 20f + detailWidth);
                safeScroll.style.width = Mathf.Min(Safe.Width * cell + 4, safeRoom);
                safeScroll.style.height = Safe.Height * cell + 4;
                Paint(safeGrid, Safe, Safe.Width);
                safeInfo.text = $"{Safe.UsedCells} / {Safe.Capacity}  |  kept if you die";
            }
            if (otherGrid != null && OtherScrolls)
                PaintFolded(otherGrid, other);
            else if (otherGrid != null)
                Paint(otherGrid, other, other.Width);
            PaintOtherTabs();
            mineTitle.text = PackName(Gear);
            mineInfo.text = $"{mine.UsedCells} / {mine.Capacity}";
            mineInfo.EnableInClassList("full", mine.UsedCells >= mine.Capacity);
            otherInfo.text = OtherScrolls ? $"{other.UsedCells} / {other.Capacity}" : Loot != null ? "Searching..." : "";
            // keeps its place when it is done, or "Take all" would jump away under the finger
            otherInfo.style.visibility = OtherScrolls || Loot != null && !Loot.FullyRevealed ? Visibility.Visible : Visibility.Hidden;
            PaintDetail();
        }

        // The name of the worn pack over the grid, "Pockets" without one. Plain "Backpack" where the gear is unknown.
        public static string PackName(Equipment gear)
        {
            if (gear == null)
                return "Backpack";

            ItemDefinition pack = gear.Get(EquipSlot.Backpack);
            return pack != null ? pack.DisplayName : "Pockets";
        }

        void Paint(VisualElement element, GridInventory grid, int columns)
        {
            element.Clear();
            element.style.width = columns * cell + 4;
            element.style.height = grid.Height * cell + 4;

            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    var back = UiKit.Div("gv-cell");
                    back.pickingMode = PickingMode.Ignore;
                    Place(back, x, y, 1, 1);
                    element.Add(back);
                }
            }

            foreach (GridInventory.Entry entry in grid.Entries)
                element.Add(CreateItem(entry));
        }

        const int FirstRows = 3;

        // The storage: band under band, as high as the window has room for.
        void PaintFolded(VisualElement element, GridInventory grid)
        {
            bands = StorageFold.Bands(grid, stashColumns);
            float all = StorageFold.Height(bands.Count, grid.Height, cell) + 4f;
            // The very first time the window does not know its size yet. All bands at once would be far too tall, and the
            // window (ModalHost.Fit) would shrink the page to fit and leave it that small.
            float room = Mathf.Min(all, stashHeight > 0f ? stashHeight : FirstRows * cell);
            // the thumb stands in the gap beside the cells, as with a backpack that is cut
            bool more = all > room + 0.5f;
            stashScroll.EnableInClassList("cut", more);
            stashScroll.style.width = OtherWidth + (more ? 10f : 0f);
            stashScroll.style.height = room;

            element.Clear();
            element.AddToClassList("folded");
            element.style.width = OtherWidth;
            element.style.height = all;
            for (int i = 0; i < bands.Count; i++)
            {
                StorageFold.Band band = bands[i];
                var strip = UiKit.Div("gv-band");
                strip.pickingMode = PickingMode.Ignore;
                strip.style.top = StorageFold.Top(i, grid.Height, cell);
                strip.style.width = band.Columns * cell;
                strip.style.height = grid.Height * cell;
                for (int y = 0; y < grid.Height; y++)
                {
                    for (int x = 0; x < band.Columns; x++)
                    {
                        var back = UiKit.Div("gv-cell");
                        back.pickingMode = PickingMode.Ignore;
                        Place(back, x, y, 1, 1);
                        strip.Add(back);
                    }
                }

                foreach (GridInventory.Entry entry in grid.Entries)
                {
                    if (!band.Shows(entry))
                        continue;
                    VisualElement box = CreateItem(entry);
                    box.style.left = (entry.X - band.From) * cell;
                    strip.Add(box);
                }

                element.Add(strip);
            }
        }

        void Place(VisualElement e, int x, int y, int w, int h)
        {
            e.style.left = x * cell;
            e.style.top = y * cell;
            e.style.width = w * cell;
            e.style.height = h * cell;
        }

        VisualElement CreateItem(GridInventory.Entry entry)
        {
            var box = UiKit.Div("gv-item");
            box.pickingMode = PickingMode.Ignore;
            Place(box, entry.X, entry.Y, entry.Width, entry.Height);

            if (entry.Hidden)
            {
                box.AddToClassList("hidden");
                if (Loot != null && Loot.Next == entry)
                {
                    box.AddToClassList("next");
                    revealFill = UiKit.Div("gv-reveal");
                    revealFill.style.height = Length.Percent(0f);
                    box.Add(revealFill);
                }

                box.Add(UiKit.Text("?", "gv-unknown"));
                return box;
            }

            UiKit.Frame(box, entry.Item.Rarity);
            box.EnableInClassList("selected", entry == selected);

            var icon = UiKit.ItemIcon(entry.Item, "gv-icon");
            // the icon keeps its shape and is turned with the item; what is painted fits the cells, frame included
            Rect art = UiKit.ArtRect(entry.Item.Icon);
            float w = entry.Item.Width * cell - 20, h = entry.Item.Height * cell - 20;
            float side = Mathf.Min(Mathf.Max(w, h) + 6, Mathf.Min(w / art.width, h / art.height));
            Vector2 off = (art.center - new Vector2(0.5f, 0.5f)) * side;
            if (entry.Rotated)
                off = new Vector2(-off.y, off.x);
            icon.style.width = side;
            icon.style.height = side;
            icon.style.left = (entry.Width * cell - side) * 0.5f - 3 - off.x;
            icon.style.top = (entry.Height * cell - side) * 0.5f - 3 - off.y;
            if (entry.Rotated)
                icon.style.rotate = new Rotate(90f);
            box.Add(icon);

            if (entry.Width > 1)
                box.Add(UiKit.Text(entry.Item.DisplayName, "gv-name"));
            if (entry.Item.MaxStack > 1)
                box.Add(UiKit.Text(entry.Count.ToString(), "gv-count"));
            AddWear(box, entry.Item, entry.Wear);
            // in a raid: this is one of the things the player looks for
            if (Health != null && Ctx.State != null && Ctx.State.IsTracked(entry.Item))
            {
                VisualElement mark = UiKit.Div("gv-tracked");
                mark.pickingMode = PickingMode.Ignore;
                mark.Add(UiKit.Icon(UiKit.UiIcon("ui_flag"), "gv-tracked-icon"));
                box.Add(mark);
            }
            if (HasDot(entry.Item))
            {
                VisualElement dot = UiKit.Div("dot-badge");
                dot.pickingMode = PickingMode.Ignore;
                box.Add(dot);
            }
            return box;
        }

        // One slim line at the bottom: a hint, or the chosen item with its buttons. The grids get all the room.
        void PaintDetail()
        {
            detail.Clear();
            detail.RemoveFromClassList("idle");
            // the strip is only there while something is chosen, the tabs and buttons below it come back afterwards
            detail.style.display = DisplayStyle.Flex;
            // it is wider than the strip on some screens
            ShowHint(!detailOver);
            ItemDefinition worn = Gear != null && selectedSlot != EquipSlot.None ? Gear.Get(selectedSlot) : null;
            if (worn != null)
            {
                PaintItemInfo(worn, 1, Gear.WearOf(selectedSlot));
                var gearButtons = UiKit.Div("gv-buttons");
                if (TakeOff != null && selectedSlot != EquipSlot.Weapon && selectedSlot != EquipSlot.Backpack)
                    gearButtons.Add(UiKit.Btn("Take off", TakeOffSelected, "btn-small", "btn-accent"));
                else
                    gearButtons.Add(UiKit.Text("Tap another one to swap it", "gv-detail-sub"));
                detail.Add(gearButtons);
                FinishStrip(gearButtons);
                return;
            }

            selectedSlot = EquipSlot.None;
            if (selected == null)
            {
                if (detailOver)
                {
                    detail.style.display = DisplayStyle.None;
                    ShowHint(true);
                    return;
                }

                detail.Add(UiKit.Text("Tap an item, then where it should go. Tap it twice to move it across.", "gv-hint"));
                detail.AddToClassList("idle");
                // the backpack is the pause of the raid, so the bug report has its button here
                if (Health != null && Ctx.ReportBug != null)
                    detail.Add(UiKit.Btn("Report a bug", () => Ctx.ReportBug(), "btn-small", "report-in-raid"));
                return;
            }

            ItemDefinition item = selected.Item;
            bool inMine = mine.Contains(selected);
            PaintItemInfo(item, selected.Count, selected.Wear);

            var buttons = UiKit.Div("gv-buttons");
            if (item.IsEquipment && Equip != null)
                buttons.Add(UiKit.Btn("Equip", EquipSelected, "btn-small", "btn-primary"));
            AddItemButtons(buttons, GridOf(selected), selected);
            if (item.HealAmount > 0 && Health != null && inMine)
            {
                var use = UiKit.Btn("Use", () => Use(item), "btn-small", "btn-primary");
                use.SetEnabled(Dustline.Player.PlayerHealer.Useful(Health, item));
                buttons.Add(use);
            }

            // the smaller ones stand two in a row
            if (selected.Count > 1)
            {
                Button split = UiKit.Btn("Split", ShowSplit, "btn-small", "half", "plain");
                split.name = "split";
                buttons.Add(split);
            }
            if (Safe != null && !Safe.Contains(selected) && SafeBox.Allows(item))
                buttons.Add(UiKit.Btn("To safe", () => Send(Safe, int.MaxValue, "The safe container is full"), "btn-small", "half", "plain"));
            if (item.Width != item.Height)
                buttons.Add(UiKit.Btn("Rotate", Rotate, "btn-small", "half", "plain"));
            GridInventory extra = ExtraTarget(item, out string extraLabel);
            if (extra != null && !extra.Contains(selected))
                buttons.Add(UiKit.Btn(extraLabel, () => Send(extra, int.MaxValue, "No room there"), "btn-small", "half", "plain"));
            if (!inMine || other.Allows(item))
                buttons.Add(UiKit.Btn(inMine ? MoveToOtherLabel : MoveToMineLabel, () =>
                {
                    GridInventory source = selected != null ? GridOf(selected) : null;
                    if (source != null)
                        Transfer(source);
                }, "btn-small", "btn-accent"));
            detail.Add(buttons);
            FinishStrip(buttons);
        }

        void ShowHint(bool show)
        {
            if (storageHint != null)
                storageHint.style.visibility = show ? Visibility.Visible : Visibility.Hidden;
        }

        const float StripButton = 146f;   // with its margin (.gv-detail.over .gv-buttons .btn)

        // The strip over the storage is flat: its buttons stand in two rows, and one more lets go of the item.
        void FinishStrip(VisualElement buttons)
        {
            if (!detailOver)
                return;

            int count = 0;
            bool note = false;
            foreach (VisualElement child in buttons.Children())
            {
                if (child is Button)
                    count++;
                else
                    note = true;
            }

            // a line of text above or below them takes the second row
            int columns = Mathf.Max(note ? 2 : 1, note ? count : (count + 1) / 2);
            // a little room: rounded to whole pixels the row can come out a hair too narrow and would break
            buttons.style.width = columns * StripButton + 3f;
            Button close = UiKit.Btn("X", () =>
            {
                selected = null;
                selectedSlot = EquipSlot.None;
                Repaint();
            }, "strip-close");
            close.name = "deselect";
            detail.Add(close);
        }

        // Icon and name, then the facts line by line. The description gets what is left and scrolls if it is longer,
        // the buttons below it always keep their place.
        void PaintItemInfo(ItemDefinition item, int count, float wear = 0f)
        {
            if (detailOver)
            {
                PaintStripInfo(item, count, wear);
                return;
            }

            var info = UiKit.Div("gv-detail-info");
            detail.Add(info);
            var head = UiKit.Div("gv-detail-head");
            head.Add(UiKit.ItemIcon(item, "gv-detail-icon"));
            var name = UiKit.Text(count > 1 ? $"{item.DisplayName}  x{count}" : item.DisplayName, "gv-detail-name");
            name.style.color = RarityColors.Get(item.Rarity);
            head.Add(name);
            info.Add(head);

            info.Add(UiKit.Text($"{item.Rarity}  |  worth {item.SellValue} c", "gv-detail-sub"));
            if (GearWear.Wears(item))
            {
                Label durability = UiKit.Text(GearWear.IsBroken(wear) ? "BROKEN, repair in the forge" : $"Durability {GearWear.Percent(wear)}%",
                    "gv-detail-sub");
                durability.EnableInClassList("broken", GearWear.IsBroken(wear));
                info.Add(durability);
            }
            if (Gear != null && selectedSlot != EquipSlot.None && Gear.Get(selectedSlot) == item && Gear.IsMisfit(selectedSlot))
            {
                Label misfit = UiKit.Text("Does not fit the weapon you carry", "gv-detail-sub");
                misfit.AddToClassList("broken");
                info.Add(misfit);
            }

            info.Add(WindowParts.About(item, "gv-detail-about", Ctx));
        }

        // The same in the flat strip: the picture, right of it the name, one line of facts and the description.
        void PaintStripInfo(ItemDefinition item, int count, float wear)
        {
            detail.Add(UiKit.ItemIcon(item, "gv-detail-icon"));
            var info = UiKit.Div("gv-detail-info");
            var name = UiKit.Text(count > 1 ? $"{item.DisplayName}  x{count}" : item.DisplayName, "gv-detail-name");
            name.style.color = RarityColors.Get(item.Rarity);
            info.Add(name);

            string facts = $"{item.Rarity}  |  worth {item.SellValue} c";
            bool bad = false;
            if (GearWear.Wears(item))
            {
                bad = GearWear.IsBroken(wear);
                facts = bad ? "BROKEN, repair in the forge" : $"{facts}  |  {GearWear.Percent(wear)}%";
            }
            if (!bad && Gear != null && selectedSlot != EquipSlot.None && Gear.Get(selectedSlot) == item && Gear.IsMisfit(selectedSlot))
            {
                bad = true;
                facts = "Does not fit the weapon you carry";
            }

            Label line = UiKit.Text(facts, "gv-detail-sub");
            line.EnableInClassList("broken", bad);
            info.Add(line);
            info.Add(WindowParts.About(item, "gv-detail-about", Ctx));
            detail.Add(info);
        }

        // ----- Worn gear (raid) -----

        // the space round each piece
        const float GearGap = 6f;
        public static int GearCount => GearSlots.Length;

        // Seven pieces above each other have to fit into the window, whatever the cells of the grids are.
        public static float GearSize(float cell, float height, float head)
        {
            float size = Mathf.Min(cell - 6f, 98f);
            return height > 0f ? Mathf.Clamp((height - 14f - head - GearFoot) / GearSlots.Length - GearGap, 56f, size) : size;
        }

        void PaintGear()
        {
            if (gearColumn == null)
                return;

            gearColumn.Clear();
            gearColumn.style.width = Mathf.Max(cell + 8f, GearMinWidth);
            var head = UiKit.Div("gv-head", "gv-gear-head");
            head.style.height = Head - 8f;
            head.Add(UiKit.Text("Wearing", "gv-gear-title"));
            gearColumn.Add(head);

            float size = GearSize(cell, viewport != null ? viewport.layout.height : float.NaN, Head);
            foreach (EquipSlot slotKind in GearSlots)
            {
                ItemDefinition item = Gear.Get(slotKind);
                var slot = UiKit.Div("inv-slot", "gear", "raid-gear");
                slot.style.width = size;
                slot.style.height = size;
                slot.EnableInClassList("selected", selectedSlot == slotKind && item != null);
                if (item == null)
                {
                    slot.AddToClassList("empty");
                    Sprite outline = UiKit.UiIcon(StorageWindow.SlotIconName(slotKind));
                    if (outline != null)
                        slot.Add(GearIcon(UiKit.Icon(outline, "inv-icon", "outline"), size));
                }
                else
                {
                    UiKit.Frame(slot, item.Rarity);
                    slot.Add(GearIcon(UiKit.ItemIcon(item, "inv-icon"), size));
                    AddWear(slot, item, Gear.WearOf(slotKind));
                    EquipSlot kind = slotKind;
                    slot.RegisterCallback<ClickEvent>(e =>
                    {
                        selected = null;
                        selectedSlot = kind;
                        Repaint();
                    });
                }

                gearColumn.Add(slot);
            }

            gearColumn.Add(UiKit.Text($"Armor {Mathf.RoundToInt(Gear.DamageReduction * 100f)}%", "gear-armor"));
        }

        // A worn piece shows a thin durability bar at its bottom edge, a broken one says so. Both lie on top: no size changes.
        static void AddWear(VisualElement box, ItemDefinition item, float wear)
        {
            if (wear <= 0f || !GearWear.Wears(item))
                return;

            box.Add(WindowParts.DurabilityBar(wear, overlay: true));
            if (GearWear.IsBroken(wear))
            {
                Label broken = UiKit.Text("BROKEN", "gv-broken");
                broken.pickingMode = PickingMode.Ignore;
                box.Add(broken);
            }
        }

        // the icon fills the slot
        static VisualElement GearIcon(VisualElement icon, float slotSize)
        {
            icon.style.width = slotSize - 12f;
            icon.style.height = slotSize - 12f;
            return icon;
        }

        void EquipSelected()
        {
            if (selected == null || Equip == null)
                return;

            // where the piece that was worn went is said out loud: it may lie on the other side, or far down in the storage
            ItemDefinition item = selected.Item, old = Gear != null ? Gear.Get(item.EquipSlot) : null;
            int before = old != null ? mine.CountOf(old) - (old == item && mine.Contains(selected) ? 1 : 0) : 0;
            RaidGearResult result = Equip(selected);
            while (result == RaidGearResult.NoRoom && GrowOther())
                result = Equip(selected);
            AfterGearChange(result);
            if (result != RaidGearResult.Ok || old == null)
                return;

            bool packed = mine.CountOf(old) > before;
            Ctx.Toast($"{old.DisplayName} is now {(packed ? "in your backpack" : OtherPlace)}");
            if (!packed)
                ScrollTo(old);
        }

        string OtherPlace => OtherScrolls ? "in your storage" : Loot != null ? $"in here: {otherTitle}" : "on the ground";

        // Scrolls the storage to the last piece of this kind.
        void ScrollTo(ItemDefinition item)
        {
            GridInventory.Entry found = null;
            foreach (GridInventory.Entry e in other.Entries)
                if (e.Item == item)
                    found = e;
            if (found == null || stashScroll == null)
                return;

            // once the grid has its new width
            ScrollView view = stashScroll;
            float middle = StorageFold.Top(StorageFold.BandOf(bands, found.X), other.Height, cell) + (found.Y + found.Height * 0.5f) * cell;
            float y = Mathf.Max(0f, middle - stashHeight * 0.5f);
            view.schedule.Execute(() => view.scrollOffset = new Vector2(0f, y)).StartingIn(50);
        }

        void TakeOffSelected()
        {
            if (TakeOff == null || selectedSlot == EquipSlot.None)
                return;

            RaidGearResult result = TakeOff(selectedSlot);
            while (result == RaidGearResult.NoRoom && GrowOther())
                result = TakeOff(selectedSlot);
            AfterGearChange(result);
        }

        void AfterGearChange(RaidGearResult result)
        {
            if (result != RaidGearResult.Ok)
            {
                Ctx.Toast(GearMessage(result));
                // the other side may have grown while looking for room
                Repaint();
                return;
            }

            selected = null;
            selectedSlot = EquipSlot.None;
            // a new backpack changes the size of the grid
            Fit();
            Moved?.Invoke();
            Repaint();
        }

        static string GearMessage(RaidGearResult result)
        {
            switch (result)
            {
                case RaidGearResult.NoRoom: return "No room for the old piece";
                case RaidGearResult.NotRemovable: return "Swap it for another one";
                case RaidGearResult.NothingWorn: return "Nothing worn there";
                case RaidGearResult.Broken: return "It is broken, repair it in the forge";
                default: return "This cannot be equipped";
            }
        }

        void Sort(GridInventory grid)
        {
            if (!grid.Sort())
            {
                Ctx.Toast("Too full to sort. Make some room first");
                return;
            }

            selected = null;
            Moved?.Invoke();
            Repaint();
        }

        void Rotate()
        {
            GridInventory source = selected != null ? GridOf(selected) : null;
            if (source == null)
                return;

            if (!source.Rotate(selected))
                Ctx.Toast("No room to turn it");
            else
                Moved?.Invoke();
            Repaint();
        }

        void Use(ItemDefinition item)
        {
            if (selected == null || Health == null || Health.IsDead)
                return;

            if (!Dustline.Player.PlayerHealer.Consume(Health, item, out float healed))
            {
                Ctx.Toast("Already at full health");
                return;
            }

            mine.TakeFrom(selected, 1);
            if (!mine.Contains(selected))
                selected = null;
            Ctx.Toast(healed > 0f ? $"+{Mathf.RoundToInt(healed)} HP" : item.EffectText);
            Moved?.Invoke();
            Repaint();
        }

        // The packing screen at home is the storage window: backpack, worn gear and storage on one screen.
        public static InventoryWindow Loadout(HubContext ctx) => new StorageWindow(ctx);
    }
}
