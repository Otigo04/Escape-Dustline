using System;
using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The storage cases in the storage window: the tabs "Storage | Junk | Ammo | Medical" with their fill level, and the page
    // that sells a case or its next size.
    public sealed class StorageCaseView
    {
        // the tabs with the margin below them (.case-tabs in HubScreen.uss)
        public const float TabsHeight = 84f;

        sealed class Tab
        {
            public StorageCase Case;   // null = the storage
            public Button Button;
            public Label Fill;
        }

        readonly HubContext ctx;
        readonly GameState state;
        readonly ItemCatalog items;
        readonly List<Tab> tabs = new List<Tab>();

        public StorageCaseView(HubContext ctx)
        {
            this.ctx = ctx;
            state = ctx.State;
            items = ctx.Items;
        }

        public VisualElement Tabs(Action<StorageCase> open)
        {
            tabs.Clear();
            var row = UiKit.Div("case-tabs");
            row.Add(CreateTab("Storage", "tab-storage", null, open));
            foreach (StorageCase box in state.Cases)
                row.Add(CreateTab(box.Definition.Tab, "tab-" + box.Definition.Id, box, open));
            return row;
        }

        VisualElement CreateTab(string text, string name, StorageCase box, Action<StorageCase> open)
        {
            var button = new Button(() => open(box)) { name = name };
            button.AddToClassList("btn");
            button.AddToClassList("tab");
            button.AddToClassList("case-tab");
            button.Add(UiKit.Text(text, "btn-label", "case-tab-name"));

            var line = UiKit.Div("case-tab-line");
            line.pickingMode = PickingMode.Ignore;
            if (box != null && !box.Owned)
            {
                button.AddToClassList("locked");
                line.Add(UiKit.Icon(UiKit.UiIcon("ui_lock"), "case-tab-lock"));
            }

            Label fill = UiKit.Text("", "case-tab-fill");
            line.Add(fill);
            button.Add(line);
            tabs.Add(new Tab { Case = box, Button = button, Fill = fill });
            return button;
        }

        // The numbers and the open tab, after every move.
        public void Paint(StorageCase shown)
        {
            foreach (Tab tab in tabs)
            {
                tab.Button.EnableInClassList("selected", tab.Case == shown);
                if (tab.Case != null && !tab.Case.Owned)
                {
                    tab.Fill.text = $"{tab.Case.Next.Coins} c";
                    continue;
                }

                GridInventory grid = tab.Case != null ? tab.Case.Grid : state.Storage;
                int used = grid.UsedCells;
                tab.Fill.text = $"{used} / {grid.Capacity}";
                tab.Fill.EnableInClassList("full", used >= grid.Capacity);
            }
        }

        // The next size of a case with its price. back is null for a case that is not bought yet.
        public VisualElement Offer(StorageCase box, Action buy, Action back)
        {
            StorageCaseDefinition definition = box.Definition;
            StorageCaseLevel next = box.Next;
            CaseResult check = state.CheckCase(definition.Id);

            var page = UiKit.Div("case-offer");
            page.Add(UiKit.Icon(UiKit.UiIcon(definition.Icon), "case-offer-icon"));
            page.Add(UiKit.Text(definition.Name, "gv-title", "case-offer-name"));
            page.Add(UiKit.Text(box.Owned
                ? $"{box.Grid.Capacity} cells now, {next.Cells} after the upgrade"
                : $"{next.Cells} extra cells for {definition.Goods}. Loot goes in by itself after a raid.", "case-offer-text"));

            var needs = UiKit.Div("needs", "case-offer-needs");
            needs.Add(Need(UiKit.UiIcon("ui_coin"), next.Coins.ToString(), state.Wallet.CanAfford(Currency.Coins, next.Coins)));
            foreach (var (itemId, count) in next.Materials)
            {
                int have = BuildingService.CountOf(state, itemId);
                ItemDefinition material = items != null && items.TryGet(itemId, out ItemDefinition item) ? item : null;
                VisualElement chip = Need(material != null ? material.Icon : null, $"{Mathf.Min(have, 999)}/{count}", have >= count);
                ItemInfoCard.Opens(chip, ctx, material, count);
                needs.Add(chip);
            }

            page.Add(needs);

            var buttons = UiKit.Div("case-offer-buttons");
            if (back != null)
                buttons.Add(UiKit.Btn("Back", back, "plain"));
            Button pay = UiKit.Btn(box.Owned ? "Upgrade" : "Buy", buy, "btn-primary");
            pay.name = "buy-case";
            pay.SetEnabled(check == CaseResult.Ok);
            buttons.Add(pay);
            page.Add(buttons);

            // always there, so the page does not jump
            page.Add(UiKit.Text(GameState.Describe(check), "row-warn", "case-offer-warn"));
            return page;
        }

        static VisualElement Need(Sprite icon, string text, bool enough)
        {
            var chip = UiKit.Div("need");
            chip.EnableInClassList("missing", !enough);
            chip.Add(UiKit.Icon(icon, "need-icon"));
            chip.Add(UiKit.Text(text, "need-text"));
            return chip;
        }
    }
}
