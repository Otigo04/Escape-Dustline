using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Profile;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The inventory at home: a grid of everything the player owns, the worn gear on the side.
    // Tap an item for a small pop-up (details, equip, sell). The grid is swiped sideways.
    public class StorageWindow : HubWindow
    {
        const int Rows = 3;
        const int MinColumns = 8;

        enum Filter { All, Materials, Valuables, Gear, Supplies }

        Filter filter = Filter.All;
        ItemDefinition selected;
        EquipSlot selectedSlot = EquipSlot.None;

        public override string Title => "Inventory";
        public override bool Wide => true;

        public override void OnOpen()
        {
            selected = null;
            selectedSlot = EquipSlot.None;
        }

        public override void Build(VisualElement body)
        {
            Ctx.Host.OnPopupDismissed(() => { selected = null; selectedSlot = EquipSlot.None; });
            Inventory storage = Ctx.State.Storage;
            List<ItemStack> all = Group(storage.Snapshot());

            // top line: capacity and the quick sell
            var top = UiKit.Div("inv-top");
            top.Add(UiKit.Icon(UiKit.UiIcon("ui_storage"), "inv-header-icon"));
            var capBox = UiKit.Div("inv-cap");
            capBox.Add(UiKit.Text($"{storage.UsedSlots} / {storage.Capacity} slots", "inv-slots-label"));
            var track = UiKit.Div("bar-track");
            var fill = UiKit.Div("bar-fill");
            fill.style.width = Length.Percent(100f * storage.UsedSlots / Mathf.Max(1, storage.Capacity));
            if (storage.UsedSlots >= storage.Capacity * 0.9f)
                fill.AddToClassList("danger");
            track.Add(fill);
            capBox.Add(track);
            top.Add(capBox);
            top.Add(UiKit.Div("spacer"));

            int valuableCoins = 0;
            foreach (ItemStack s in all)
                if (s.Item.Category == ItemCategory.Valuable)
                    valuableCoins += s.Count * s.Item.SellValue;
            if (valuableCoins > 0)
                top.Add(UiKit.Btn($"Sell valuables  ({valuableCoins} c)", SellValuables, "btn-accent", "btn-small"));
            var pack = UiKit.Btn("Backpack", () => Ctx.Host.Open(InventoryWindow.Loadout(Ctx)), "btn-primary", "btn-small");
            top.Add(pack);
            body.Add(top);

            // filters and page switch
            var bar = UiKit.Div("inv-bar");
            var tabs = UiKit.Div("tabs");
            foreach (Filter f in System.Enum.GetValues(typeof(Filter)))
            {
                Filter value = f;
                var tab = UiKit.Btn(value == Filter.All ? "All" : value.ToString(), () => { filter = value; selected = null; Ctx.Host.Rebuild(); }, "tab");
                tab.EnableInClassList("selected", value == filter);
                tabs.Add(tab);
            }
            bar.Add(tabs);
            bar.Add(UiKit.Div("spacer"));

            var shown = new List<ItemStack>();
            foreach (ItemStack s in all)
                if (Matches(s.Item))
                    shown.Add(s);
            body.Add(bar);

            // grid on the left, worn gear on the right
            var layout = UiKit.Div("inv-layout");
            var grid = DragScroll.Carousel("storage-" + filter);
            grid.AddToClassList("inv-carousel");
            int columns = Mathf.Max(MinColumns, Mathf.CeilToInt(shown.Count / (float)Rows));
            for (int x = 0; x < columns; x++)
            {
                var column = UiKit.Div("inv-column");
                for (int y = 0; y < Rows; y++)
                {
                    int index = x * Rows + y;
                    column.Add(index < shown.Count ? CreateSlot(shown[index]) : EmptySlot());
                }
                grid.Add(column);
            }

            layout.Add(grid);
            layout.Add(CreateGear());
            body.Add(layout);

            if (all.Count == 0)
                body.Add(WindowParts.Hint("Empty. Extract loot from a raid to fill it."));

            Ctx.Host.ShowPopup(BuildPopup(all));
        }

        VisualElement EmptySlot()
        {
            var slot = UiKit.Div("inv-slot", "empty");
            slot.pickingMode = PickingMode.Ignore;
            return slot;
        }

        VisualElement CreateSlot(ItemStack stack)
        {
            var slot = UiKit.Div("inv-slot");
            ItemDefinition item = stack.Item;
            slot.EnableInClassList("selected", item == selected);
            var rarity = UiKit.Div("inv-rarity");
            rarity.style.backgroundColor = RarityColors.Get(item.Rarity);
            slot.Add(rarity);
            slot.Add(UiKit.ItemIcon(item, "inv-icon"));
            if (stack.Count > 1)
                slot.Add(UiKit.Text("x" + stack.Count, "inv-count"));

            slot.RegisterCallback<ClickEvent>(e =>
            {
                selected = item;
                selectedSlot = EquipSlot.None;
                Ctx.Host.Rebuild();
            });
            return slot;
        }

        VisualElement CreateGear()
        {
            var panel = UiKit.Div("gear-panel");
            panel.Add(UiKit.Text("WEARING", "slot-title"));
            var grid = UiKit.Div("gear-grid");
            AddGearSlot(grid, EquipSlot.Weapon, Ctx.State.Equipment.WeaponItem);
            AddGearSlot(grid, EquipSlot.Head, Ctx.State.Equipment.Get(EquipSlot.Head));
            AddGearSlot(grid, EquipSlot.Body, Ctx.State.Equipment.Get(EquipSlot.Body));
            AddGearSlot(grid, EquipSlot.Feet, Ctx.State.Equipment.Get(EquipSlot.Feet));
            AddGearSlot(grid, EquipSlot.Backpack, Ctx.State.Equipment.Get(EquipSlot.Backpack));
            panel.Add(grid);
            panel.Add(UiKit.Text($"Armor {Mathf.RoundToInt(Ctx.State.Equipment.DamageReduction * 100f)}%", "gear-armor"));

            // and what is packed for the next raid
            panel.Add(UiKit.Text("IN YOUR BACKPACK", "slot-title"));
            var packed = UiKit.Div("gear-grid");
            var carried = new Dictionary<ItemDefinition, int>();
            foreach (GridInventory.Entry e in Ctx.State.Backpack.Entries)
                carried[e.Item] = (carried.TryGetValue(e.Item, out int n) ? n : 0) + e.Count;
            foreach (var pair in carried)
            {
                var slot = UiKit.Div("inv-slot", "packed");
                slot.pickingMode = PickingMode.Ignore;
                slot.Add(UiKit.ItemIcon(pair.Key, "inv-icon"));
                if (pair.Value > 1)
                    slot.Add(UiKit.Text("x" + pair.Value, "inv-count"));
                packed.Add(slot);
            }
            panel.Add(packed);
            if (carried.Count == 0)
                panel.Add(UiKit.Text("Nothing packed", "item-card-sub"));
            return panel;
        }

        void AddGearSlot(VisualElement grid, EquipSlot slotKind, ItemDefinition item)
        {
            var slot = UiKit.Div("inv-slot", "gear");
            slot.EnableInClassList("selected", selectedSlot == slotKind);
            if (item == null)
            {
                slot.AddToClassList("empty");
                Sprite outline = UiKit.UiIcon(SlotIconName(slotKind));
                if (outline != null)
                    slot.Add(UiKit.Icon(outline, "inv-icon", "outline"));
            }
            else
            {
                var rarity = UiKit.Div("inv-rarity");
                rarity.style.backgroundColor = RarityColors.Get(item.Rarity);
                slot.Add(rarity);
                slot.Add(UiKit.ItemIcon(item, "inv-icon"));
                slot.RegisterCallback<ClickEvent>(e =>
                {
                    selectedSlot = slotKind;
                    selected = item;
                    Ctx.Host.Rebuild();
                });
            }

            grid.Add(slot);
        }

        static string SlotIconName(EquipSlot slot)
        {
            switch (slot)
            {
                case EquipSlot.Weapon: return "slot_weapon";
                case EquipSlot.Head: return "slot_head";
                case EquipSlot.Body: return "slot_body";
                case EquipSlot.Backpack: return "tab_backpack";
                default: return "slot_feet";
            }
        }

        // The pop-up for the chosen item (or null when nothing is chosen).
        VisualElement BuildPopup(List<ItemStack> all)
        {
            if (selected == null)
                return null;

            ItemDefinition item = selected;
            int owned = 0;
            foreach (ItemStack s in all)
                if (s.Item == item)
                    owned = s.Count;

            bool worn = selectedSlot != EquipSlot.None;
            if (!worn && owned == 0)
            {
                selected = null;
                return null;
            }

            var box = UiKit.Div("popup-card");
            box.Add(UiKit.ItemIcon(item, "popup-icon"));
            var name = UiKit.Text(item.DisplayName, "popup-name");
            name.style.color = RarityColors.Get(item.Rarity);
            box.Add(name);
            box.Add(UiKit.Text($"{item.Rarity}  |  {item.Category}", "popup-sub"));
            string stats = WindowParts.StatsText(item);
            if (!string.IsNullOrEmpty(stats))
                box.Add(UiKit.Text(stats, "popup-sub"));
            if (!string.IsNullOrEmpty(item.Description) && item.Description != stats)
                box.Add(UiKit.Text(item.Description, "popup-text"));

            var info = UiKit.Div("popup-info");
            if (!worn)
                info.Add(UiKit.Text($"Owned x{owned}", "popup-owned"));
            info.Add(WindowParts.Price(item.SellValue));
            box.Add(info);

            var buttons = UiKit.Div("popup-buttons");
            if (worn)
            {
                EquipSlot slotKind = selectedSlot;
                buttons.Add(UiKit.Btn("Take off", () => { Unequip(slotKind); Close(); }, "btn-primary"));
            }
            else
            {
                if (item.IsEquipment)
                    buttons.Add(UiKit.Btn("Equip", () => { Equip(item); Close(); }, "btn-primary"));
                buttons.Add(UiKit.Btn("Sell 1", () => { Sell(item, 1); Refresh(); }));
                if (owned > 1)
                    buttons.Add(UiKit.Btn("Sell all", () => { Sell(item, owned); Close(); }));
            }

            buttons.Add(UiKit.Btn("Close", Close, "btn-quiet"));
            box.Add(buttons);
            return box;
        }

        void Close()
        {
            selected = null;
            selectedSlot = EquipSlot.None;
            Ctx.Host.Rebuild();
        }

        void Refresh() => Ctx.Host.Rebuild();

        bool Matches(ItemDefinition item)
        {
            switch (filter)
            {
                case Filter.Materials: return item.Category == ItemCategory.Material;
                case Filter.Valuables: return item.Category == ItemCategory.Valuable;
                case Filter.Gear: return item.IsEquipment;
                case Filter.Supplies: return item.IsSupply;
                default: return true;
            }
        }

        void Sell(ItemDefinition item, int count)
        {
            int paid = Ctx.State.SellFromStorage(item, count);
            if (paid > 0)
                Ctx.CoinBurst?.Invoke(paid);
        }

        void SellValuables()
        {
            int total = 0;
            foreach (ItemStack s in Ctx.State.Storage.Snapshot())
                if (s.Item.Category == ItemCategory.Valuable)
                    total += Ctx.State.SellFromStorage(s.Item, s.Count);

            if (total > 0)
                Ctx.CoinBurst?.Invoke(total);
        }

        void Equip(ItemDefinition item)
        {
            if (item.EquipSlot == EquipSlot.Backpack && !Ctx.State.CanSwitchBackpack(item))
            {
                Ctx.Toast("Empty your backpack first");
                return;
            }

            var result = Ctx.State.Equipment.Equip(item, Ctx.State.Storage);
            Ctx.Toast(result == EquipResult.Ok ? $"Equipped {item.DisplayName}" : Equipment.Describe(result));
        }

        void Unequip(EquipSlot slot)
        {
            if (slot == EquipSlot.Backpack && !Ctx.State.CanSwitchBackpack(null))
            {
                Ctx.Toast("Empty your backpack first");
                return;
            }

            var result = Ctx.State.Equipment.Unequip(slot, Ctx.State.Storage);
            if (result != EquipResult.Ok)
                Ctx.Toast(Equipment.Describe(result));
        }

        // Several stacks of one item become one row.
        public static List<ItemStack> Group(List<ItemStack> stacks)
        {
            var rows = new List<ItemStack>();
            var indexOf = new Dictionary<ItemDefinition, int>();
            foreach (ItemStack stack in stacks)
            {
                if (indexOf.TryGetValue(stack.Item, out int index))
                {
                    ItemStack e = rows[index];
                    e.Count += stack.Count;
                    rows[index] = e;
                }
                else
                {
                    indexOf[stack.Item] = rows.Count;
                    rows.Add(new ItemStack(stack.Item, stack.Count));
                }
            }

            return rows;
        }
    }
}
