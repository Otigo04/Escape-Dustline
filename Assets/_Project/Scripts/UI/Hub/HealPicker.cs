using System;
using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Player;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The heal button with its choice. A tap heals with the item on the small chip. Holding the button, or tapping the chip,
    // opens a fly-out with every healing item in the backpack: tap one, or slide onto it and let go. Nothing pauses, the
    // sticks keep working, and the fly-out closes by itself.
    public class HealPicker
    {
        const float OpenSeconds = 3f;

        sealed class Row
        {
            public VisualElement Root, Icon;
            public Label Amount, Count;
            public ItemDefinition Item;
            public int Shown;
        }

        readonly PlayerHealer healer;
        readonly Action heal;
        readonly Action<string> toast;
        readonly HudButton button;
        readonly VisualElement chip, chipIcon, flyout;
        readonly Label chipCount;
        readonly HoldPress press = new HoldPress();
        readonly List<HealSelection.Kind> kinds = new List<HealSelection.Kind>();
        readonly List<Row> rows = new List<Row>();

        int pointer = -1;
        float closeAt;
        // what is on screen, so labels change only when the backpack does
        ItemDefinition shownItem;
        int shownCount = -1;
        int hovered = -1;
        int laidOut = -1;

        public HudButton Button => button;
        public VisualElement Flyout => flyout;
        public bool IsOpen { get; private set; }

        public HealPicker(VisualElement parent, PlayerHealer playerHealer, Action onHeal, Action<string> showToast)
        {
            healer = playerHealer;
            heal = onHeal;
            toast = showToast;

            button = new HudButton(HudIcon.Heal, RaidHudLayout.HealSize, new Color(0.45f, 0.95f, 0.55f), null) { name = "heal-button" };
            button.style.left = RaidHudLayout.HealLeft;
            button.style.bottom = RaidHudLayout.HealBottom;
            button.RegisterCallback<PointerDownEvent>(OnDown);
            button.RegisterCallback<PointerMoveEvent>(OnMove);
            button.RegisterCallback<PointerUpEvent>(OnUp);
            button.RegisterCallback<PointerCancelEvent>(e => Release(e.pointerId));
            button.RegisterCallback<PointerCaptureOutEvent>(e => Release(e.pointerId));
            parent.Add(button);

            // the touch area of the chip is larger than its picture
            chip = UiKit.Div("heal-chip");
            chip.name = "heal-chip";
            chip.style.width = chip.style.height = RaidHudLayout.ChipSize;
            chip.style.right = -RaidHudLayout.ChipOut;
            chip.style.bottom = -RaidHudLayout.ChipDown;
            var face = UiKit.Div("heal-chip-face");
            face.pickingMode = PickingMode.Ignore;
            chipIcon = UiKit.Icon(null, "heal-chip-icon");
            face.Add(chipIcon);
            chip.Add(face);
            var arrow = UiKit.Div("heal-chip-arrow");
            arrow.pickingMode = PickingMode.Ignore;
            chip.Add(arrow);
            chipCount = UiKit.Text("", "heal-chip-count");
            chip.Add(chipCount);
            chip.RegisterCallback<PointerDownEvent>(e =>
            {
                if (IsOpen)
                    Close();
                else
                    Open();
                e.StopPropagation();
            });
            button.Add(chip);

            // it takes the touches in its gaps too: a near miss must not move the stick below it
            flyout = UiKit.Div("heal-flyout");
            flyout.name = "heal-flyout";
            flyout.style.left = RaidHudLayout.HealLeft;
            flyout.style.bottom = RaidHudLayout.HealBottom + RaidHudLayout.HealSize + RaidHudLayout.FlyoutGap;
            flyout.style.display = DisplayStyle.None;
            flyout.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            parent.Add(flyout);
            Refresh();
        }

        public void Tick(bool blocked)
        {
            if (blocked)
            {
                Cancel();
                return;
            }

            float now = Time.unscaledTime;
            if (press.Tick(now))
                Open();
            // a finger that is still sliding keeps it open
            if (IsOpen && pointer < 0 && now >= closeAt)
                Close();
            Refresh();
        }

        // Shut everything, for a window, the end of the raid or a hidden button.
        public void Cancel()
        {
            if (pointer >= 0)
                Release(pointer);
            Close();
        }

        void Open()
        {
            if (healer.Count == 0)
            {
                toast("No healing items left");
                return;
            }

            IsOpen = true;
            closeAt = Time.unscaledTime + OpenSeconds;
            flyout.style.display = DisplayStyle.Flex;
            Refresh();
        }

        void Close()
        {
            if (!IsOpen)
                return;

            IsOpen = false;
            Hover(-1);
            flyout.style.display = DisplayStyle.None;
        }

        void Choose(ItemDefinition item)
        {
            healer.Selection.Choose(item);
            Close();
            Refresh();
            UiKit.Bump(chip);
        }

        // ----- Touch -----

        void OnDown(PointerDownEvent e)
        {
            if (pointer >= 0)
                return;

            pointer = e.pointerId;
            button.CapturePointer(pointer);
            press.Begin(Time.unscaledTime);
        }

        void OnMove(PointerMoveEvent e)
        {
            if (e.pointerId == pointer && press.Held && IsOpen)
                Hover(RowAt(e.position));
        }

        void OnUp(PointerUpEvent e)
        {
            if (e.pointerId != pointer)
                return;

            int row = press.Held && IsOpen ? RowAt(e.position) : -1;
            bool tap = press.End();
            Release(e.pointerId);
            e.StopPropagation();
            if (row >= 0)
                Choose(rows[row].Item);
            else if (tap)
            {
                Close();
                heal();
            }
        }

        void Release(int id)
        {
            if (id != pointer || pointer < 0)
                return;

            pointer = -1;
            press.Cancel();
            Hover(-1);
            // let go beside the entries: it stays for a tap
            closeAt = Time.unscaledTime + OpenSeconds;
            if (button.HasPointerCapture(id))
                button.ReleasePointer(id);
        }

        int RowAt(Vector2 panelPosition)
        {
            for (int i = 0; i < kinds.Count && i < rows.Count; i++)
                if (rows[i].Root.worldBound.Contains(panelPosition))
                    return i;
            return -1;
        }

        void Hover(int row)
        {
            if (row == hovered)
                return;

            if (hovered >= 0 && hovered < rows.Count)
                rows[hovered].Root.RemoveFromClassList("hover");
            hovered = row;
            if (row >= 0)
                rows[row].Root.AddToClassList("hover");
        }

        // ----- Display -----

        void Refresh()
        {
            ItemDefinition item = healer.CurrentItem;
            int count = item != null ? healer.CountOf(item) : 0;
            bool newItem = item != shownItem || shownCount < 0;
            if (newItem)
            {
                shownItem = item;
                // nothing to heal with: greyed out, no item on it
                button.style.opacity = item != null ? 1f : 0.45f;
                chip.style.display = item != null ? DisplayStyle.Flex : DisplayStyle.None;
                chipIcon.style.backgroundImage = item != null && item.Icon != null
                    ? new StyleBackground(item.Icon)
                    : new StyleBackground(StyleKeyword.None);
            }

            if (newItem || count != shownCount)
            {
                shownCount = count;
                chipCount.text = count.ToString();
            }

            if (!IsOpen)
                return;

            healer.ListKinds(kinds);
            if (kinds.Count == 0)
            {
                Close();
                return;
            }

            if (kinds.Count != laidOut)
                Arrange(kinds.Count);
            for (int i = 0; i < kinds.Count; i++)
                Show(i);
        }

        void Arrange(int count)
        {
            laidOut = count;
            Vector2 size = RaidHudLayout.FlyoutSize(count);
            flyout.style.width = size.x;
            flyout.style.height = size.y;
            while (rows.Count < count)
                rows.Add(CreateRow());
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].Root.style.display = i < count ? DisplayStyle.Flex : DisplayStyle.None;
                Rect place = RaidHudLayout.Entry(i, count);
                rows[i].Root.style.left = place.x;
                rows[i].Root.style.top = place.y;
            }
        }

        void Show(int index)
        {
            Row row = rows[index];
            HealSelection.Kind kind = kinds[index];
            if (row.Item != kind.Item)
            {
                row.Item = kind.Item;
                row.Root.name = "heal-entry-" + kind.Item.Id;
                row.Icon.style.backgroundImage = kind.Item.Icon != null
                    ? new StyleBackground(kind.Item.Icon)
                    : new StyleBackground(StyleKeyword.None);
                row.Amount.text = "+" + Mathf.RoundToInt(PlayerHealer.HealAmountOf(kind.Item));
                row.Shown = -1;
            }

            if (row.Shown != kind.Count)
            {
                row.Shown = kind.Count;
                row.Count.text = "x" + kind.Count;
            }

            row.Root.EnableInClassList("chosen", kind.Item == shownItem);
        }

        Row CreateRow()
        {
            var row = new Row { Root = UiKit.Div("heal-entry") };
            row.Root.style.width = RaidHudLayout.EntryWidth;
            row.Root.style.height = RaidHudLayout.EntryHeight;
            row.Icon = UiKit.Icon(null, "heal-entry-icon");
            row.Root.Add(row.Icon);
            var text = UiKit.Div("heal-entry-text");
            text.pickingMode = PickingMode.Ignore;
            row.Amount = UiKit.Text("", "heal-entry-amount");
            row.Count = UiKit.Text("", "heal-entry-count");
            text.Add(row.Amount);
            text.Add(row.Count);
            row.Root.Add(text);
            row.Root.RegisterCallback<PointerDownEvent>(e =>
            {
                e.StopPropagation();
                if (row.Item != null)
                    Choose(row.Item);
            });
            flyout.Add(row.Root);
            return row;
        }
    }
}
