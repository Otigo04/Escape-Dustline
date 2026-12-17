using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The raid backpack: a grid of slots, details of the chosen item (use, drop) and the loot lying nearby (take).
    public class BackpackWindow : HubWindow
    {
        const float GroundRange = 4.5f;

        readonly PlayerInventory player;
        readonly Health health;
        int selected = -1;

        public BackpackWindow(PlayerInventory player, Health health)
        {
            this.player = player;
            this.health = health;
        }

        public override string Title => "Backpack";
        public override bool Wide => true;
        public override bool RebuildOnChange => false;

        public override void OnOpen()
        {
            player.Inventory.Changed += Refresh;
        }

        public override void OnClose()
        {
            player.Inventory.Changed -= Refresh;
        }

        void Refresh() => Ctx?.Host?.Rebuild();

        public override void Build(VisualElement body)
        {
            Inventory inventory = player.Inventory;
            if (selected >= inventory.Capacity || (selected >= 0 && inventory.GetSlot(selected).IsEmpty))
                selected = -1;

            var header = UiKit.Div("inv-header");
            header.Add(UiKit.Icon(UiKit.UiIcon("tab_backpack"), "inv-header-icon"));
            header.Add(UiKit.Text($"{inventory.UsedSlots} / {inventory.Capacity} slots", "inv-slots-label"));
            body.Add(header);

            var layout = UiKit.Div("inv-layout");
            var grid = UiKit.Div("inv-grid");
            for (int i = 0; i < inventory.Capacity; i++)
                grid.Add(CreateSlot(i, inventory.GetSlot(i)));
            layout.Add(grid);
            layout.Add(CreateDetail(inventory));
            body.Add(layout);

            BuildGround(body);
        }

        VisualElement CreateSlot(int index, ItemStack stack)
        {
            var slot = UiKit.Div("inv-slot");
            if (stack.IsEmpty)
            {
                slot.AddToClassList("empty");
                return slot;
            }

            slot.EnableInClassList("selected", index == selected);
            var rarity = UiKit.Div("inv-rarity");
            rarity.style.backgroundColor = RarityColors.Get(stack.Item.Rarity);
            slot.Add(rarity);
            slot.Add(UiKit.ItemIcon(stack.Item, "inv-icon"));
            if (stack.Count > 1)
                slot.Add(UiKit.Text("x" + stack.Count, "inv-count"));

            int captured = index;
            slot.RegisterCallback<ClickEvent>(e =>
            {
                selected = selected == captured ? -1 : captured;
                Ctx.Host.Rebuild();
            });
            return slot;
        }

        VisualElement CreateDetail(Inventory inventory)
        {
            var detail = UiKit.Div("inv-detail");
            if (selected < 0)
            {
                detail.Add(UiKit.Icon(UiKit.UiIcon("tab_backpack"), "inv-detail-art"));
                detail.Add(UiKit.Text("Tap an item", "inv-detail-hint"));
                detail.Add(UiKit.Text("Use medical items, drop what you do not need, or take loot from the ground below.", "inv-detail-sub"));
                return detail;
            }

            ItemStack stack = inventory.GetSlot(selected);
            ItemDefinition item = stack.Item;
            detail.Add(UiKit.ItemIcon(item, "inv-detail-icon"));
            var name = UiKit.Text(item.DisplayName, "inv-detail-name");
            name.style.color = RarityColors.Get(item.Rarity);
            detail.Add(name);
            detail.Add(UiKit.Text($"{item.Rarity}  |  {item.Category}  |  worth {item.SellValue} c", "inv-detail-sub"));
            string stats = WindowParts.StatsText(item);
            if (!string.IsNullOrEmpty(stats))
                detail.Add(UiKit.Text(stats, "inv-detail-sub"));
            if (!string.IsNullOrEmpty(item.Description) && item.Description != stats)
                detail.Add(UiKit.Text(item.Description, "inv-detail-text"));

            var buttons = UiKit.Div("inv-buttons");
            if (item.HealAmount > 0)
            {
                var use = UiKit.Btn("Use", () => Use(item), "btn-primary");
                use.SetEnabled(health != null && !health.IsDead && health.Current < health.Max - 0.5f);
                buttons.Add(use);
            }

            buttons.Add(UiKit.Btn("Drop 1", () => Drop(item, 1)));
            if (stack.Count > 1)
                buttons.Add(UiKit.Btn("Drop all", () => Drop(item, stack.Count)));
            detail.Add(buttons);
            return detail;
        }

        void BuildGround(VisualElement body)
        {
            body.Add(WindowParts.Section("On the ground"));
            var nearby = NearbyLoot();
            if (nearby.Count == 0)
            {
                body.Add(WindowParts.Hint("Nothing lying around here."));
                return;
            }

            var list = UiKit.Div("list");
            foreach (LootPickup pickup in nearby)
            {
                LootPickup captured = pickup;
                list.Add(WindowParts.ItemRow(pickup.Item, WindowParts.StatsText(pickup.Item),
                    UiKit.Text("x" + pickup.Count, "row-count"),
                    UiKit.Btn("Take", () => Take(captured), "btn-small", "btn-primary")));
            }

            body.Add(list);
            if (nearby.Count > 1)
            {
                var all = UiKit.Btn("Take all", TakeAll, "btn-accent");
                all.style.marginTop = 14;
                body.Add(all);
            }
        }

        List<LootPickup> NearbyLoot()
        {
            var result = new List<LootPickup>();
            foreach (LootPickup pickup in Object.FindObjectsByType<LootPickup>())
            {
                if (pickup == null || pickup.Item == null)
                    continue;

                Vector3 offset = pickup.transform.position - player.transform.position;
                offset.y = 0f;
                if (offset.sqrMagnitude <= GroundRange * GroundRange)
                    result.Add(pickup);
            }

            result.Sort((a, b) => ((int)b.Item.Rarity).CompareTo((int)a.Item.Rarity));
            return result;
        }

        public static int NearbyCount(PlayerInventory player)
        {
            if (player == null)
                return 0;

            int n = 0;
            foreach (LootPickup pickup in Object.FindObjectsByType<LootPickup>())
            {
                Vector3 offset = pickup.transform.position - player.transform.position;
                offset.y = 0f;
                if (offset.sqrMagnitude <= GroundRange * GroundRange)
                    n++;
            }

            return n;
        }

        void Take(LootPickup pickup)
        {
            if (pickup == null)
                return;

            string name = pickup.Item.DisplayName;
            if (!pickup.TakeInto(player))
                Ctx.Toast("Backpack is full");
            else
                Ctx.Toast("Took " + name);

            Refresh();
        }

        void TakeAll()
        {
            bool any = false, full = false;
            foreach (LootPickup pickup in NearbyLoot())
            {
                if (pickup.TakeInto(player))
                    any = true;
                else
                    full = true;
            }

            if (full)
                Ctx.Toast(any ? "Took what fits" : "Backpack is full");
            Refresh();
        }

        void Use(ItemDefinition item)
        {
            if (health == null || health.IsDead)
                return;

            float healed = health.Heal(item.HealAmount);
            if (healed <= 0f)
            {
                Ctx.Toast("Already at full health");
                return;
            }

            player.Inventory.Remove(item, 1);
            Ctx.Toast($"+{Mathf.RoundToInt(healed)} HP");
        }

        void Drop(ItemDefinition item, int count)
        {
            int removed = player.Inventory.Remove(item, count);
            if (removed <= 0)
                return;

            Vector3 forward = player.transform.forward;
            Vector3 position = player.transform.position + forward * 1.3f + Random.insideUnitSphere * 0.2f;
            position.y = player.transform.position.y;
            LootPickup.SpawnDropped(item, removed, position);
            Ctx.Toast($"Dropped {item.DisplayName}");
        }
    }
}
