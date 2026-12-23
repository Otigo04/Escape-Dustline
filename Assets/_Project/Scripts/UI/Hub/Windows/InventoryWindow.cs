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
        const float HeadHeight = 66f;
        // The panel right of the grids: hint, or the chosen item with its buttons. Always this wide and as tall as the
        // columns, whatever it shows, so picking an item never changes the size of the page and with it the size of the cells.
        public const float DetailWidth = 290f;
        // its top edge, below the close button in the corner
        const float DetailTop = 84f;
        // Under the right grid instead, where that makes the cells bigger: at least this tall, never taller than the maximum.
        public const float DetailMinHeight = 206f;
        const float DetailMaxHeight = 260f;
        const float DetailGap = 12f;
        const float CloseButtonRoom = 92f;   // the close button floats over the end of the right title line
        const float GearFoot = 40f;      // the armor line under the worn gear
        const float SafeHead = 38f;      // the line above the safe container (with its margin)
        const float ColumnGaps = 24f;
        const float PerColumn = 22f;     // margins around each column
        const int StashColumns = 6;    // stash columns on screen, the others are swiped in
        // the backpack column is never narrower than its title line ("Hauler Pack  14 / 42")
        const float PackHeadWidth = 400f;

        readonly string title;
        readonly GridInventory mine;
        GridInventory other;
        readonly string otherTitle;

        // Raid: medical items can be used. Null at home.
        public Health Health;
        // Set for containers and bodies: items show up one by one.
        public ContainerLoot Loot;
        public bool Pauses = true;
        // Right side is swiped sideways and grows (the stash).
        public bool OtherScrolls;
        public string TakeAllLabel = "Take all";
        // The right grid (ground, crate) only has the rows it needs and grows by a row when something does not fit, up to this many.
        public bool OtherGrows;
        public int OtherMaxHeight = 6;
        // The storage can be sorted: big things first, then by kind.
        public bool CanSortOther;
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

        static readonly EquipSlot[] GearSlots = { EquipSlot.Weapon, EquipSlot.Optic, EquipSlot.Head, EquipSlot.Body, EquipSlot.Feet, EquipSlot.Backpack };

        GridInventory.Entry selected;
        EquipSlot selectedSlot;
        VisualElement gearColumn, leftColumn, rightColumn;
        ScrollView backpackScroll;
        int backpackRows = 3;
        bool detailBelow;
        VisualElement columnsRow, rightHeadLine, safeHead;
        float cell = DefaultCell;
        VisualElement viewport;
        ScrollView stashScroll, safeScroll;
        VisualElement mineGrid, otherGrid, safeGrid, detail, revealFill;
        Label mineTitle, mineInfo, otherInfo, safeInfo;

        // In the raid the safe container of a big backpack lies under the crate, so the pack has the whole height.
        // Smaller packs have room for it below them, and the storage is tall itself.
        public const int TallPack = 6;
        bool SafeRight => Safe != null && !OtherScrolls && mine.Height >= TallPack;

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
            columnsRow = columns;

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
            left.Add(leftHead);
            mineGrid = CreateGrid(mine);
            // The whole backpack is on screen: Fit shrinks the cells for a big pack. Only if that would make them
            // smaller than MinCell does this view cut the pack and scroll.
            backpackScroll = new ScrollView(ScrollViewMode.Vertical);
            // picking an item rebuilds the window: a backpack too tall for the screen keeps its place
            DragScroll.Keep(backpackScroll, "backpack");
            backpackScroll.AddToClassList("gv-scroll");
            backpackScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            backpackScroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            backpackScroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            backpackScroll.nestedInteractionKind = ScrollView.NestedInteractionKind.ForwardScrolling;
            DragScroll.Enable(backpackScroll);
            backpackScroll.Add(mineGrid);
            left.Add(backpackScroll);

            columns.Add(left);

            var right = UiKit.Div("gv-column");
            rightColumn = right;

            // the safe container: one row under the backpack (in the raid: under the crate), scrolls sideways when it is too wide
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
                safeScroll = new ScrollView(ScrollViewMode.Horizontal);
                DragScroll.Keep(safeScroll, "safe");
                safeScroll.AddToClassList("gv-scroll");
                safeScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
                safeScroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
                safeScroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
                safeScroll.nestedInteractionKind = ScrollView.NestedInteractionKind.ForwardScrolling;
                DragScroll.Enable(safeScroll);
                safeScroll.Add(safeGrid);
            }

            // tabs already say what is shown and how full it is
            VisualElement tabs = OtherTabs();
            if (tabs != null)
                right.Add(tabs);
            var rightHead = UiKit.Div("gv-head");
            rightHeadLine = rightHead;
            if (tabs == null)
                rightHead.Add(UiKit.Text(otherTitle, "gv-title"));
            otherInfo = UiKit.Text("", "gv-info");
            // the sort button follows the count and stays clear of the close button on the right
            otherInfo.style.flexGrow = 0f;
            // a container says here that things are still turning up
            if ((OtherScrolls || Loot != null) && tabs == null)
                rightHead.Add(otherInfo);
            if (PutAllLabel != null)
                rightHead.Add(UiKit.Btn(PutAllLabel, PutAll, "btn-small", "btn-accent"));
            if (CanSortOther)
            {
                Button sort = UiKit.Btn("Sort", SortOther, "btn-small");
                sort.name = "sort-other";
                rightHead.Add(sort);
            }

            if (TakeAllLabel != null)
            {
                Button takeAll = UiKit.Btn(TakeAllLabel, TakeAll, "btn-small", "btn-accent");
                takeAll.name = "take-all";
                rightHead.Add(takeAll);
            }
            AddOtherButtons(rightHead);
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
                stashScroll = DragScroll.Carousel(StashName);
                stashScroll.AddToClassList("gv-scroll");
                stashScroll.Add(otherGrid);
                right.Add(stashScroll);
            }
            else
            {
                right.Add(rightHead);
                otherGrid = CreateGrid(other);
                right.Add(otherGrid);
            }

            columns.Add(right);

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
            public bool SafeRight;         // the safe container lies under the right grid, not under the backpack
            public float PackMinWidth;     // the title line of the backpack column, 0 if it is short
            public int OtherColumns, OtherRows;
            public float OtherTabs;        // height of the tabs above the right grid, 0 without
        }

        public struct Plan
        {
            public float Cell;
            public int VisibleRows;     // backpack rows on screen, the rest is scrolled
            public bool DetailBelow;    // the detail panel lies under the right grid instead of taking a column
        }

        // The biggest cell that shows every grid whole, the backpack included, without the page scrolling.
        // A big backpack shrinks the cells down to MinCell; rows that still do not fit are scrolled (VisibleRows < PackRows).
        // The detail panel goes where it costs the cells the least.
        public static Plan Pick(Layout l)
        {
            Plan beside = Pick(l, false), below = Pick(l, true);
            return below.Cell > beside.Cell ? below : beside;
        }

        static Plan Pick(Layout l, bool detailBelow)
        {
            float room = l.Height - HeadHeight - 14f;
            float safeHead = l.SafeRows > 0 ? SafeHead + 4f : 0f;
            int columns = (l.Gear ? 1 : 0) + l.PackColumns + l.OtherColumns;
            int panels = (l.Gear ? 3 : 2) + (detailBelow ? 0 : 1);
            float free = l.Width - ColumnGaps - panels * PerColumn - (detailBelow ? 0f : DetailWidth);
            float byWidth = free / Mathf.Max(1, columns);
            // a narrow pack under a long title line: the column is as wide as the line, the other grids share the rest
            if (l.PackMinWidth > 0f && l.PackColumns * byWidth < l.PackMinWidth)
                byWidth = (free - l.PackMinWidth) / Mathf.Max(1, columns - l.PackColumns);
            float byGear = l.Gear ? (room - GearFoot) / 5f : MaxCell;

            // the right column: its grid, in the raid the safe container, maybe the detail panel
            float otherRoom = room - 4f - l.OtherTabs - (l.SafeRight ? safeHead : 0f) - (detailBelow ? DetailGap + DetailMinHeight : 0f);
            float byOther = otherRoom / Mathf.Max(1, l.OtherRows + (l.SafeRight ? l.SafeRows : 0));
            float rest = Mathf.Min(MaxCell, byGear, byOther, byWidth);

            // the backpack column: its rows, at home the safe container with its title line
            int safeRows = l.SafeRight ? 0 : l.SafeRows;
            float packRoom = room - 4f - (l.SafeRight ? 0f : safeHead);
            float byPack = packRoom / Mathf.Max(1, l.PackRows + safeRows);
            float best = Mathf.Max(1f, Mathf.Floor(Mathf.Min(rest, Mathf.Max(MinCell, byPack))));

            return new Plan
            {
                Cell = best,
                VisibleRows = Mathf.Clamp(Mathf.FloorToInt((packRoom - safeRows * best) / best + 0.001f), 1, Mathf.Max(1, l.PackRows)),
                DetailBelow = detailBelow
            };
        }

        // Puts the safe container and the detail panel where they belong; a changed backpack can move both.
        void PlaceDetail()
        {
            VisualElement safeParent = SafeRight ? rightColumn : leftColumn;
            if (safeHead != null && safeHead.parent != safeParent)
            {
                safeParent.Add(safeHead);
                safeParent.Add(safeScroll);
                if (detail.parent == rightColumn)
                    detail.BringToFront();
            }

            VisualElement parent = detailBelow ? rightColumn : columnsRow;
            if (detail.parent != parent)
                parent.Add(detail);
            detail.EnableInClassList("below", detailBelow);
            detail.style.width = detailBelow ? StyleKeyword.Auto : new StyleLength(DetailWidth);
            detail.style.marginTop = detailBelow ? DetailGap : DetailTop;
            rightHeadLine.style.paddingRight = detailBelow ? CloseButtonRoom : 0f;

            float height = viewport != null ? viewport.layout.height : float.NaN;
            if (!(height > 0f))
                return;

            // beside: from below the close button down to the foot of the grids; below: what the right column leaves
            if (detailBelow)
            {
                float used = HeadHeight + OtherTabsHeight + other.Height * cell + 4f + DetailGap;
                if (SafeRight)
                    used += SafeHead + 4f + Safe.Height * cell;
                detail.style.height = Mathf.Min(DetailMaxHeight, height - 14f - used);
            }
            else
            {
                detail.style.height = height - 14f - DetailTop;
            }
        }

        float PackMinWidth => PutAllLabel != null ? PackHeadWidth : 0f;

        // Picks the cell size for the room the window has. True if it changed.
        bool Fit()
        {
            float width = viewport != null ? viewport.layout.width : float.NaN;
            float height = viewport != null ? viewport.layout.height : float.NaN;
            var plan = new Plan { Cell = DefaultCell, VisibleRows = backpackRows, DetailBelow = detailBelow };
            if (width > 0f && height > 0f)
            {
                plan = Pick(new Layout
                {
                    Width = width,
                    Height = height,
                    Gear = Gear != null,
                    PackColumns = mine.Width,
                    PackRows = mine.Height,
                    SafeRows = Safe != null ? Safe.Height : 0,
                    SafeRight = SafeRight,
                    PackMinWidth = PackMinWidth,
                    OtherColumns = OtherScrolls ? StashColumns : other.Width,
                    OtherRows = other.Height,
                    OtherTabs = OtherTabsHeight,
                });
            }

            bool changed = !Mathf.Approximately(plan.Cell, cell) || plan.DetailBelow != detailBelow || plan.VisibleRows != backpackRows;
            cell = plan.Cell;
            backpackRows = plan.VisibleRows;
            detailBelow = plan.DetailBelow;
            if (detail != null)
                PlaceDetail();
            if (stashScroll != null)
            {
                stashScroll.style.width = cell * StashColumns + 4;
                stashScroll.style.height = cell * other.Height + 4;
            }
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

            int before = selected.Count;
            int moved = source.MoveTo(selected, target);
            while (moved <= 0 && target == other && GrowOther())
                moved = source.MoveTo(selected, target);
            if (moved <= 0)
                Ctx.Toast(target == mine ? "Backpack is full" : "No room");
            else if (moved < before)
                Ctx.Toast("Only part of it fits");

            selected = null;
            Moved?.Invoke();
            Repaint();
        }

        void SendTo(GridInventory target, string fullMessage)
        {
            GridInventory source = selected != null ? GridOf(selected) : null;
            if (source == null || target == null)
                return;

            int before = selected.Count;
            int moved = source.MoveTo(selected, target);
            if (moved <= 0)
                Ctx.Toast(fullMessage);
            else if (moved < before)
                Ctx.Toast("Only part of it fits");

            selected = null;
            Moved?.Invoke();
            Repaint();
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
            leftColumn.style.width = Mathf.Max(viewWidth, PackMinWidth);
            backpackScroll.style.width = viewWidth;
            backpackScroll.style.height = Mathf.Min(mine.Height, backpackRows) * cell + 4;
            rightColumn.style.width = (OtherScrolls ? StashColumns : other.Width) * cell + 4;
            PaintGear();
            Paint(mineGrid, mine, mine.Width);
            if (safeGrid != null)
            {
                safeScroll.style.width = SafeRight ? other.Width * cell + 4 : viewWidth;
                safeScroll.style.height = Safe.Height * cell + 4;
                Paint(safeGrid, Safe, Safe.Width);
                safeInfo.text = $"{Safe.UsedCells} / {Safe.Capacity}  |  kept if you die";
            }
            int columns = other.Width;
            if (OtherScrolls)
            {
                // the stash shows its content and a few free columns
                int used = 0;
                foreach (GridInventory.Entry e in other.Entries)
                    used = Mathf.Max(used, e.X + e.Width);
                columns = Mathf.Min(other.Width, Mathf.Max(StashColumns, used + 3));
            }

            if (otherGrid != null)
                Paint(otherGrid, other, columns);
            PaintOtherTabs();
            mineTitle.text = PackName(Gear);
            mineInfo.text = $"{mine.UsedCells} / {mine.Capacity}";
            mineInfo.EnableInClassList("full", mine.UsedCells >= mine.Capacity);
            otherInfo.text = OtherScrolls ? $"{other.UsedCells} / {other.Capacity}" : Loot != null && !Loot.FullyRevealed ? "Searching..." : "";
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
            return box;
        }

        // One slim line at the bottom: a hint, or the chosen item with its buttons. The grids get all the room.
        void PaintDetail()
        {
            detail.Clear();
            detail.RemoveFromClassList("idle");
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
                return;
            }

            selectedSlot = EquipSlot.None;
            if (selected == null)
            {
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
            if (item.HealAmount > 0 && Health != null && inMine)
            {
                var use = UiKit.Btn("Use", () => Use(item), "btn-small", "btn-primary");
                use.SetEnabled(Dustline.Player.PlayerHealer.Useful(Health, item));
                buttons.Add(use);
            }

            if (Safe != null && !Safe.Contains(selected) && SafeBox.Allows(item))
                buttons.Add(UiKit.Btn("To safe", () => SendTo(Safe, "The safe container is full"), "btn-small"));
            if (item.Width != item.Height)
                buttons.Add(UiKit.Btn("Rotate", Rotate, "btn-small"));
            GridInventory extra = ExtraTarget(item, out string extraLabel);
            if (extra != null && !extra.Contains(selected))
                buttons.Add(UiKit.Btn(extraLabel, () => SendTo(extra, "No room there"), "btn-small"));
            if (!inMine || other.Allows(item))
                buttons.Add(UiKit.Btn(inMine ? MoveToOtherLabel : MoveToMineLabel, () =>
                {
                    GridInventory source = selected != null ? GridOf(selected) : null;
                    if (source != null)
                        Transfer(source);
                }, "btn-small", "btn-accent"));
            detail.Add(buttons);
        }

        // Icon and name, then the facts line by line. The description gets what is left and is cut at the bottom,
        // the buttons below it always keep their place.
        void PaintItemInfo(ItemDefinition item, int count, float wear = 0f)
        {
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

            string stats = WindowParts.StatsText(item);
            string about = string.IsNullOrEmpty(stats) || stats == item.Description ? item.Description : stats;
            if (!string.IsNullOrEmpty(about))
                info.Add(UiKit.Text(about, "gv-detail-about"));
        }

        // ----- Worn gear (raid) -----

        void PaintGear()
        {
            if (gearColumn == null)
                return;

            gearColumn.Clear();
            gearColumn.style.width = Mathf.Max(cell + 8f, 100f);   // never narrower than its "Wearing" title
            var head = UiKit.Div("gv-head", "gv-gear-head");
            head.Add(UiKit.Text("Wearing", "gv-gear-title"));
            gearColumn.Add(head);

            // six pieces above each other have to fit into the window
            float size = Mathf.Min(cell - 6f, 98f);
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

            RaidGearResult result = Equip(selected);
            AfterGearChange(result);
        }

        void TakeOffSelected()
        {
            if (TakeOff == null || selectedSlot == EquipSlot.None)
                return;

            RaidGearResult result = TakeOff(selectedSlot);
            AfterGearChange(result);
        }

        void AfterGearChange(RaidGearResult result)
        {
            if (result != RaidGearResult.Ok)
            {
                Ctx.Toast(GearMessage(result));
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

        // Packs the right side again: big things first, then by kind, rarity and name. Stacks that fit together merge.
        // Tried on a copy first: a nearly full grid may not pack again in the new order, and nothing may get lost.
        void SortOther()
        {
            GridInventory sorted = other.Clone();
            List<ItemStack> stacks = sorted.TakeAll();
            stacks.Sort((a, b) =>
            {
                int byArea = (b.Item.Width * b.Item.Height).CompareTo(a.Item.Width * a.Item.Height);
                if (byArea != 0)
                    return byArea;
                int byKind = a.Item.Category.CompareTo(b.Item.Category);
                if (byKind != 0)
                    return byKind;
                int byRarity = b.Item.Rarity.CompareTo(a.Item.Rarity);
                return byRarity != 0 ? byRarity : string.Compare(a.Item.DisplayName, b.Item.DisplayName, System.StringComparison.Ordinal);
            });

            bool fits = true;
            foreach (ItemStack stack in stacks)
                fits &= sorted.Add(stack) == 0;
            if (!fits)
            {
                Ctx.Toast("Too full to sort. Make some room first");
                return;
            }

            other.CopyFrom(sorted);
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
