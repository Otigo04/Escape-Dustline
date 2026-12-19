using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The inventory screen (Tarkov style): the own backpack grid on the left, a second grid on the right (container, body,
    // ground or stash). Tap an item, then tap the place it should go. Tap the chosen item again to send it to the other side.
    public class InventoryWindow : HubWindow
    {
        const float MaxCell = 128f;
        const float DefaultCell = 92f;
        const float HeadHeight = 66f;
        const float SideWidth = 340f;
        const float ColumnGaps = 80f;
        const int StashRows = 6;       // the stash grows sideways, so all of its height is on screen
        const int StashColumns = 8;    // stash columns on screen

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
        public string PutAllLabel;
        // After something moved (the stash view writes itself back here).
        public Action Moved;
        public Action Closed;

        GridInventory.Entry selected;
        float cell = DefaultCell;
        VisualElement viewport;
        ScrollView stashScroll;
        VisualElement mineGrid, otherGrid, detail, revealFill;
        Label mineInfo;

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

            var left = UiKit.Div("gv-column");
            var leftHead = UiKit.Div("gv-head");
            leftHead.Add(UiKit.Icon(UiKit.UiIcon("tab_backpack"), "gv-head-icon"));
            leftHead.Add(UiKit.Text("Backpack", "gv-title"));
            mineInfo = UiKit.Text("", "gv-info");
            leftHead.Add(mineInfo);
            if (PutAllLabel != null)
                leftHead.Add(UiKit.Btn(PutAllLabel, PutAll, "btn-small"));
            left.Add(leftHead);
            mineGrid = CreateGrid(mine);
            left.Add(mineGrid);
            columns.Add(left);

            var right = UiKit.Div("gv-column");
            var rightHead = UiKit.Div("gv-head");
            rightHead.Add(UiKit.Text(otherTitle, "gv-title"));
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

            detail = UiKit.Div("gv-detail");
            root.Add(detail);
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

        // Picks the biggest cell that shows both grids without scrolling. True if it changed.
        bool Fit()
        {
            float width = viewport != null ? viewport.layout.width : float.NaN;
            float height = viewport != null ? viewport.layout.height : float.NaN;
            float best = DefaultCell;
            if (width > 0f && height > 0f)
            {
                int rows = Mathf.Max(mine.Height, other.Height);
                int columns = mine.Width + (OtherScrolls ? StashColumns : other.Width);
                best = Mathf.Floor(Mathf.Min(MaxCell, (height - HeadHeight - 8f) / rows, (width - SideWidth - ColumnGaps) / columns));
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

        GridInventory GridOf(GridInventory.Entry entry) => mine.Contains(entry) ? mine : other.Contains(entry) ? other : null;

        void OnCell(GridInventory grid, int x, int y)
        {
            if (x < 0 || y < 0 || x >= grid.Width || y >= grid.Height)
                return;

            GridInventory.Entry clicked = grid.EntryAt(x, y);
            if (clicked != null && clicked.Hidden)
                return;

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
            if (moved <= 0)
                Ctx.Toast(target == mine ? "Backpack is full" : "No room");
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
            Paint(mineGrid, mine, mine.Width);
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

            Color rarity = RarityColors.Get(entry.Item.Rarity);
            box.style.backgroundColor = new Color(rarity.r * 0.28f, rarity.g * 0.28f, rarity.b * 0.28f, 0.95f);
            box.style.borderTopColor = box.style.borderBottomColor = box.style.borderLeftColor = box.style.borderRightColor = rarity;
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
            return box;
        }

        void PaintDetail()
        {
            detail.Clear();
            if (selected == null)
            {
                detail.Add(UiKit.Text(Loot != null && !Loot.FullyRevealed
                    ? "Searching the contents..."
                    : "Tap an item, then tap where it should go. Tap it twice to move it across.", "gv-hint"));
                return;
            }

            ItemDefinition item = selected.Item;
            bool inMine = mine.Contains(selected);
            detail.Add(UiKit.ItemIcon(item, "gv-detail-icon"));

            var text = UiKit.Div("gv-detail-text");
            var name = UiKit.Text(selected.Count > 1 ? $"{item.DisplayName}  x{selected.Count}" : item.DisplayName, "gv-detail-name");
            name.style.color = RarityColors.Get(item.Rarity);
            text.Add(name);
            text.Add(UiKit.Text($"{item.Rarity}  |  {item.Category}  |  {item.Width}x{item.Height}  |  worth {item.SellValue} c", "gv-detail-sub"));
            string stats = WindowParts.StatsText(item);
            string about = string.IsNullOrEmpty(stats) || stats == item.Description ? item.Description : stats;
            if (!string.IsNullOrEmpty(about))
                text.Add(UiKit.Text(about, "gv-detail-sub"));
            detail.Add(text);

            var buttons = UiKit.Div("gv-buttons");
            if (item.HealAmount > 0 && Health != null && inMine)
            {
                var use = UiKit.Btn("Use", () => Use(item), "btn-small", "btn-primary");
                use.SetEnabled(!Health.IsDead && Health.Current < Health.Max - 0.5f);
                buttons.Add(use);
            }

            if (item.Width != item.Height)
                buttons.Add(UiKit.Btn("Rotate", Rotate, "btn-small"));
            buttons.Add(UiKit.Btn("Move", () =>
            {
                GridInventory source = selected != null ? GridOf(selected) : null;
                if (source != null)
                    Transfer(source);
            }, "btn-small", "btn-accent"));
            detail.Add(buttons);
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

            float healed = Health.Heal(item.HealAmount);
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

        // The packing screen at home: backpack left, stash right. Changes are written back to the storage at once.
        public static InventoryWindow Loadout(HubContext ctx)
        {
            var state = ctx.State;
            var stash = new GridInventory(174, StashRows) { FillColumns = true };
            foreach (ItemStack stack in state.Storage.Snapshot())
                stash.Add(stack.Item, stack.Count);

            var window = new InventoryWindow("Pack your backpack", state.Backpack, stash, "Stash")
            {
                Pauses = false,
                OtherScrolls = true,
                TakeAllLabel = null,
                PutAllLabel = "Store loot",
            };
            window.Moved = () =>
            {
                foreach (ItemStack left in state.Storage.ReplaceAll(stash.Snapshot()))
                {
                    // the stash is full: it comes back into the backpack
                    stash.Remove(left.Item, left.Count);
                    state.Backpack.Add(left.Item, left.Count);
                    ctx.Toast("Stash is full");
                }
            };
            return window;
        }
    }
}
