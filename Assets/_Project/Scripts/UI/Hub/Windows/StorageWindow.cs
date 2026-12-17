using System.Collections.Generic;
using Dustline.Loot;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The storage building: see everything the player owns, sell it, or put gear on.
    public class StorageWindow : HubWindow
    {
        enum Filter { All, Materials, Valuables, Gear, Supplies }

        Filter filter = Filter.All;

        public override string Title => "Storage";
        public override string Speaker => null;

        public override void Build(VisualElement body)
        {
            Inventory storage = Ctx.State.Storage;

            // capacity
            var cap = UiKit.Div("capacity");
            cap.Add(UiKit.Text($"{storage.UsedSlots} / {storage.Capacity} slots", "capacity-text"));
            var track = UiKit.Div("bar-track");
            var fill = UiKit.Div("bar-fill");
            fill.style.width = Length.Percent(100f * storage.UsedSlots / System.Math.Max(1, storage.Capacity));
            if (storage.UsedSlots >= storage.Capacity * 0.9f)
                fill.AddToClassList("danger");
            track.Add(fill);
            cap.Add(track);
            body.Add(cap);

            // filters
            var tabs = UiKit.Div("tabs");
            foreach (Filter f in System.Enum.GetValues(typeof(Filter)))
            {
                Filter value = f;
                var tab = UiKit.Btn(value == Filter.All ? "All" : value.ToString(), () => { filter = value; Ctx.Host.Rebuild(); }, "tab");
                tab.EnableInClassList("selected", value == filter);
                tabs.Add(tab);
            }
            body.Add(tabs);

            List<ItemStack> rows = Group(storage.Snapshot());
            int valuables = 0;
            int valuableCoins = 0;
            foreach (ItemStack s in rows)
            {
                if (s.Item.Category == ItemCategory.Valuable)
                {
                    valuables += s.Count;
                    valuableCoins += s.Count * s.Item.SellValue;
                }
            }

            if (valuables > 0)
            {
                var sellAll = UiKit.Btn($"Sell all valuables  ({valuableCoins} c)", SellValuables, "btn-accent");
                sellAll.style.marginBottom = 14;
                body.Add(sellAll);
            }

            int shown = 0;
            var list = UiKit.Div("list");
            foreach (ItemStack stack in rows)
            {
                if (!Matches(stack.Item))
                    continue;

                list.Add(CreateRow(stack));
                shown++;
            }

            body.Add(list);
            if (shown == 0)
                body.Add(WindowParts.Hint(storage.UsedSlots == 0 ? "Storage is empty. Extract loot from a raid to fill it." : "Nothing in this tab."));
            else
                UiKit.PopChildren(list);
        }

        bool Matches(ItemDefinition item)
        {
            switch (filter)
            {
                case Filter.Materials: return item.Category == ItemCategory.Material;
                case Filter.Valuables: return item.Category == ItemCategory.Valuable;
                case Filter.Gear: return item.IsEquipment;
                case Filter.Supplies: return item.Category == ItemCategory.Consumable;
                default: return true;
            }
        }

        VisualElement CreateRow(ItemStack stack)
        {
            ItemDefinition item = stack.Item;
            var buttons = new List<VisualElement>();

            var count = UiKit.Text($"x{stack.Count}", "row-count");
            buttons.Add(count);
            buttons.Add(WindowParts.Price(item.SellValue));
            if (item.IsEquipment)
                buttons.Add(UiKit.Btn("Equip", () => Equip(item), "btn-small", "btn-primary"));

            buttons.Add(UiKit.Btn("Sell 1", () => Sell(item, 1), "btn-small"));
            if (stack.Count > 1)
                buttons.Add(UiKit.Btn("Sell all", () => Sell(item, stack.Count), "btn-small"));

            return WindowParts.ItemRow(item, WindowParts.StatsText(item), buttons.ToArray());
        }

        void Sell(ItemDefinition item, int count)
        {
            int paid = Ctx.State.SellFromStorage(item, count);
            if (paid > 0)
                Ctx.Toast($"Sold {item.DisplayName} for {paid} coins");
        }

        void SellValuables()
        {
            int total = 0;
            foreach (ItemStack s in Ctx.State.Storage.Snapshot())
                if (s.Item.Category == ItemCategory.Valuable)
                    total += Ctx.State.SellFromStorage(s.Item, s.Count);

            if (total > 0)
                Ctx.Toast($"Sold valuables for {total} coins");
        }

        void Equip(ItemDefinition item)
        {
            var result = Ctx.State.Equipment.Equip(item, Ctx.State.Storage);
            Ctx.Toast(result == Dustline.Profile.EquipResult.Ok ? $"Equipped {item.DisplayName}" : Dustline.Profile.Equipment.Describe(result));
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
