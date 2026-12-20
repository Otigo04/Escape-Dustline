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
        const float HeadHeight = 66f;
        // The box under the backpack: hint, or the chosen item with its buttons. Always this tall (with its 10 px margin),
        // whatever it shows, so picking an item never changes the height of the page and with it the size of the cells.
        const float DetailMin = 160f;
        const float GearFoot = 40f;      // the armor line under the worn gear
        const float SafeHead = 38f;      // the line above the safe container (with its margin)
        const float ColumnGaps = 24f;
        const float PerColumn = 22f;     // margins around each column
        const int StashRows = 6;       // the stash grows sideways, so all of its height is on screen
        const int StashColumns = 7;    // stash columns on screen
        // The backpack always shows this many columns, whatever its size: a bigger one scrolls instead of shrinking everything.
        const int BackpackViewColumns = 5;

        readonly string title;
        readonly GridInventory mine;
        readonly GridInventory other;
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

        static readonly EquipSlot[] GearSlots = { EquipSlot.Weapon, EquipSlot.Head, EquipSlot.Body, EquipSlot.Feet, EquipSlot.Backpack };

        GridInventory.Entry selected;
        EquipSlot selectedSlot;
        VisualElement gearColumn, leftColumn, rightColumn;
        ScrollView backpackScroll;
        int backpackRows = 3;
        float cell = DefaultCell;
        VisualElement viewport;
        ScrollView stashScroll, safeScroll;
        VisualElement mineGrid, otherGrid, safeGrid, detail, revealFill;
        Label mineInfo, otherInfo, safeInfo;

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
            leftHead.Add(UiKit.Text("Backpack", "gv-title"));
            mineInfo = UiKit.Text("", "gv-info");
            leftHead.Add(mineInfo);
            if (PutAllLabel != null)
                leftHead.Add(UiKit.Btn(PutAllLabel, PutAll, "btn-small"));
            left.Add(leftHead);
            mineGrid = CreateGrid(mine);
            // the backpack has a fixed view and scrolls: a big one must not make the whole screen smaller
            backpackScroll = new ScrollView(ScrollViewMode.VerticalAndHorizontal) { name = "backpack" };
            backpackScroll.AddToClassList("gv-scroll");
            backpackScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            backpackScroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            backpackScroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            backpackScroll.nestedInteractionKind = ScrollView.NestedInteractionKind.ForwardScrolling;
            DragScroll.Enable(backpackScroll);
            backpackScroll.Add(mineGrid);
            left.Add(backpackScroll);

            // the safe container: one row under the backpack, scrolls sideways when it is wider than the backpack view
            safeGrid = null;
            safeScroll = null;
            if (Safe != null)
            {
                var safeHead = UiKit.Div("gv-safe-head");
                safeHead.Add(UiKit.Text("Safe container", "gv-safe-title"));
                safeInfo = UiKit.Text("", "gv-safe-info");
                safeHead.Add(safeInfo);
                left.Add(safeHead);
                safeGrid = CreateGrid(Safe);
                safeGrid.AddToClassList("gv-safe");
                safeScroll = new ScrollView(ScrollViewMode.Horizontal) { name = "safe" };
                safeScroll.AddToClassList("gv-scroll");
                safeScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
                safeScroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
                safeScroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
                safeScroll.nestedInteractionKind = ScrollView.NestedInteractionKind.ForwardScrolling;
                DragScroll.Enable(safeScroll);
                safeScroll.Add(safeGrid);
                left.Add(safeScroll);
            }

            detail = UiKit.Div("gv-detail");
            detail.style.height = DetailMin - 10f;
            left.Add(detail);
            columns.Add(left);

            var right = UiKit.Div("gv-column");
            rightColumn = right;
            var rightHead = UiKit.Div("gv-head");
            rightHead.Add(UiKit.Text(otherTitle, "gv-title"));
            otherInfo = UiKit.Text("", "gv-info");
            // the sort button follows the count and stays clear of the close button on the right
            otherInfo.style.flexGrow = 0f;
            if (OtherScrolls)
                rightHead.Add(otherInfo);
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
            right.Add(rightHead);
            otherGrid = CreateGrid(other);
            stashScroll = null;
            if (OtherScrolls)
            {
                stashScroll = DragScroll.Carousel("stash");
                stashScroll.AddToClassList("gv-scroll");
                stashScroll.Add(otherGrid);
                right.Add(stashScroll);
            }
            else
            {
                right.Add(otherGrid);
            }

            columns.Add(right);
            root.Add(columns);
            body.Add(root);

            // the cells grow with the room the window really has
            viewport?.UnregisterCallback<GeometryChangedEvent>(OnViewportResized);
            viewport = body.parent;
            viewport.RegisterCallback<GeometryChangedEvent>(OnViewportResized);
            Fit();
            Repaint();
        }

        void OnViewportResized(GeometryChangedEvent e)
        {
            if (Fit())
                Repaint();
        }

        // Picks the biggest cell that shows everything without the window scrolling. True if it changed.
        // The size of the backpack does not count: it is a window onto the backpack that scrolls when the pack is bigger.
        bool Fit()
        {
            float width = viewport != null ? viewport.layout.width : float.NaN;
            float height = viewport != null ? viewport.layout.height : float.NaN;
            float best = DefaultCell;
            if (width > 0f && height > 0f)
            {
                float room = height - HeadHeight - 14f;
                int otherColumns = OtherScrolls ? StashColumns : other.Width;
                int columns = (Gear != null ? 1 : 0) + BackpackViewColumns + otherColumns;
                int panels = Gear != null ? 3 : 2;
                float byGear = Gear != null ? (room - GearFoot) / 5f : MaxCell;
                best = Mathf.Floor(Mathf.Min(MaxCell, byGear, room / other.Height, (width - ColumnGaps - panels * PerColumn) / columns));

                // the rows of the backpack that fit above the box with the chosen item
                float safeRoom = Safe != null ? SafeHead + best + 4f : 0f;
                backpackRows = Mathf.Clamp(Mathf.FloorToInt((room - DetailMin - safeRoom) / Mathf.Max(1f, best)), 2, Mathf.Max(2, mine.Height));
            }

            bool changed = !Mathf.Approximately(best, cell);
            cell = best;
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

        void ToSafe()
        {
            GridInventory source = selected != null ? GridOf(selected) : null;
            if (source == null || Safe == null)
                return;

            int before = selected.Count;
            int moved = source.MoveTo(selected, Safe);
            if (moved <= 0)
                Ctx.Toast("The safe container is full");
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
                    mine.MoveTo(entry, other);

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
            // fixed view onto the backpack; the box under it takes the rest of the column
            float viewWidth = BackpackViewColumns * cell + 4;
            leftColumn.style.width = viewWidth;
            backpackScroll.style.width = viewWidth;
            backpackScroll.style.height = Mathf.Min(mine.Height, backpackRows) * cell + 4;
            if (!OtherScrolls)
                rightColumn.style.width = other.Width * cell + 4;
            PaintGear();
            Paint(mineGrid, mine, mine.Width);
            if (safeGrid != null)
            {
                safeScroll.style.width = viewWidth;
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

            Paint(otherGrid, other, columns);
            mineInfo.text = $"{mine.UsedCells} / {mine.Capacity}";
            otherInfo.text = $"{other.UsedCells} / {other.Capacity}";
            PaintDetail();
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
            // the icon keeps its shape and is turned with the item
            float w = entry.Item.Width * cell - 14, h = entry.Item.Height * cell - 14;
            float side = Mathf.Max(w, h);
            icon.style.width = side;
            icon.style.height = side;
            icon.style.left = (entry.Width * cell - side) * 0.5f - 3;
            icon.style.top = (entry.Height * cell - side) * 0.5f - 3;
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
                detail.Add(UiKit.Text(Loot != null && !Loot.FullyRevealed
                    ? "Searching the contents..."
                    : "Tap an item, then where it should go. Tap it twice to move it across.", "gv-hint"));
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
                use.SetEnabled(!Health.IsDead && Health.Current < Health.Max - 0.5f);
                buttons.Add(use);
            }

            if (Safe != null && !Safe.Contains(selected) && SafeBox.Allows(item))
                buttons.Add(UiKit.Btn("To safe", ToSafe, "btn-small"));
            if (item.Width != item.Height)
                buttons.Add(UiKit.Btn("Rotate", Rotate, "btn-small"));
            buttons.Add(UiKit.Btn(inMine ? MoveToOtherLabel : MoveToMineLabel, () =>
            {
                GridInventory source = selected != null ? GridOf(selected) : null;
                if (source != null)
                    Transfer(source);
            }, "btn-small", "btn-accent"));
            detail.Add(buttons);
        }

        void PaintItemInfo(ItemDefinition item, int count, float wear = 0f)
        {
            var head = UiKit.Div("gv-detail-head");
            head.Add(UiKit.ItemIcon(item, "gv-detail-icon"));

            var text = UiKit.Div("gv-detail-text");
            var name = UiKit.Text(count > 1 ? $"{item.DisplayName}  x{count}" : item.DisplayName, "gv-detail-name");
            name.style.color = RarityColors.Get(item.Rarity);
            text.Add(name);
            string stats = WindowParts.StatsText(item);
            string about = string.IsNullOrEmpty(stats) || stats == item.Description ? item.Description : stats;
            // durability first, so the one line cuts the description and not the state of the piece
            string durability = !GearWear.Wears(item) ? ""
                : GearWear.IsBroken(wear) ? "  |  BROKEN, repair in the forge"
                : $"  |  durability {GearWear.Percent(wear)}%";
            text.Add(UiKit.Text(string.IsNullOrEmpty(about)
                ? $"{item.Rarity}  |  worth {item.SellValue} c{durability}"
                : $"{item.Rarity}  |  worth {item.SellValue} c{durability}  |  {about}", "gv-detail-sub"));
            head.Add(text);
            detail.Add(head);
        }

        // ----- Worn gear (raid) -----

        void PaintGear()
        {
            if (gearColumn == null)
                return;

            gearColumn.Clear();
            gearColumn.style.width = cell + 8f;
            var head = UiKit.Div("gv-head", "gv-gear-head");
            head.Add(UiKit.Text("Wearing", "gv-gear-title"));
            gearColumn.Add(head);

            float size = cell - 6f;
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
        void SortOther()
        {
            List<ItemStack> stacks = other.TakeAll();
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

            foreach (ItemStack stack in stacks)
                other.Add(stack);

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

            float healed = Health.Heal(Dustline.Player.PlayerHealer.HealAmountOf(item));
            if (healed <= 0f)
            {
                Ctx.Toast("Already at full health");
                return;
            }

            mine.TakeFrom(selected, 1);
            if (!mine.Contains(selected))
                selected = null;
            Ctx.Toast($"+{Mathf.RoundToInt(healed)} HP");
            Moved?.Invoke();
            Repaint();
        }

        // The packing screen at home is the storage window: backpack, worn gear and storage on one screen.
        public static InventoryWindow Loadout(HubContext ctx) => new StorageWindow(ctx);
    }
}
