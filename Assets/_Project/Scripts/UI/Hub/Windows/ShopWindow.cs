using System;
using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Economy;
using Dustline.Loot;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    public enum ShopTab
    {
        Buildings,
        Defense,
        Decorations,
        Crates
    }

    // The shop: everything that can be built, sorted by kind, and the crates that are bought with crystals.
    // Picking an object closes the shop and shows its preview on the plot; it is paid when the player confirms the spot.
    public class ShopWindow : HubWindow
    {
        readonly PlaceableCatalog catalog;
        readonly Action<PlaceableDefinition> place;
        readonly Action editCamp;
        readonly Action<CrateType> openCrate;
        ShopTab tab;

        public ShopWindow(PlaceableCatalog catalog, Action<PlaceableDefinition> place, Action editCamp, Action<CrateType> openCrate, ShopTab tab = ShopTab.Buildings)
        {
            this.catalog = catalog;
            this.place = place;
            this.editCamp = editCamp;
            this.openCrate = openCrate;
            this.tab = tab;
        }

        public override string Title => "Shop";
        public override bool FullScreen => true;

        public override void Build(VisualElement body)
        {
            var head = UiKit.Div("shop-head");
            head.Add(UiKit.Text("SHOP", "shop-heading"));
            foreach (ShopTab t in Enum.GetValues(typeof(ShopTab)))
            {
                ShopTab value = t;
                var button = UiKit.Btn(value.ToString(), () => { tab = value; Ctx.Host.Rebuild(); }, "tab");
                button.EnableInClassList("selected", value == tab);
                head.Add(button);
            }

            var money = UiKit.Div("shop-money");
            money.Add(UiKit.Icon(UiKit.UiIcon("ui_coin"), "price-icon"));
            money.Add(UiKit.Text(Ctx.State.Wallet.Coins.ToString(), "price-value"));
            money.Add(UiKit.Icon(UiKit.UiIcon("ui_crystal"), "price-icon"));
            money.Add(UiKit.Text(Ctx.State.Wallet.Crystals.ToString(), "price-value", "crystals"));
            head.Add(money);
            body.Add(head);

            var grid = DragScroll.Carousel("shop-" + tab + "-row");
            switch (tab)
            {
                case ShopTab.Buildings:
                    var buildings = new List<BuildingDefinition>();
                    foreach (BuildingDefinition building in catalog.Buildings)
                        if (building != null)
                            buildings.Add(building);
                    // cheapest first: the free Storage is where everybody starts
                    buildings.Sort((a, b) => a.CoinCost.CompareTo(b.CoinCost));
                    foreach (BuildingDefinition building in buildings)
                        grid.Add(Card(building, "bld_" + building.Id, building.Purpose));
                    break;

                case ShopTab.Defense:
                case ShopTab.Decorations:
                    foreach (DecorationDefinition d in catalog.Decorations)
                        if (d != null && d.Defense == (tab == ShopTab.Defense))
                            grid.Add(Card(d, "deco_" + d.Id, $"{d.Width}x{d.Depth} cells"));
                    break;

                case ShopTab.Crates:
                    foreach (CrateType crate in Crates.All)
                        grid.Add(CrateCard(crate));
                    break;
            }

            body.Add(grid);

            if (tab != ShopTab.Crates)
            {
                var row = UiKit.Div("story-row");
                row.Add(UiKit.Btn("Move things around", editCamp, "btn-small"));
                body.Add(row);
            }
        }

        VisualElement Card(PlaceableDefinition definition, string icon, string about)
        {
            BaseLayout layout = Ctx.State.Layout;
            bool isBuilding = definition.Kind == PlaceableKind.Building;
            int stored = layout.AvailableCount(definition.Id);
            bool done = isBuilding && layout.PlacedCount(definition.Id) > 0;

            var card = UiKit.Div("store-card");
            card.Add(UiKit.Icon(Resources.Load<Sprite>("Icons/" + icon), "store-icon"));
            card.Add(UiKit.Text(definition.DisplayName, "store-name"));
            card.Add(UiKit.Text(about, "store-about"));

            if (done)
            {
                card.AddToClassList("done");
                card.Add(UiKit.Text("BUILT", "store-state"));
                return card;
            }

            if (stored > 0)
                card.Add(UiKit.Text(isBuilding ? "In storage" : $"In storage: {stored}", "store-state"));
            else if (definition.CoinCost <= 0 && definition.CrystalCost <= 0)
                card.Add(UiKit.Text("FREE", "store-state"));
            else
                card.Add(WindowParts.Price(definition.CoinCost, definition.CrystalCost,
                    Ctx.State.Wallet.CanAfford(Currency.Coins, definition.CoinCost) && Ctx.State.Wallet.CanAfford(Currency.Crystals, definition.CrystalCost)));

            var button = UiKit.Btn(stored > 0 ? "Put down" : isBuilding ? "Build" : "Buy", () => Pick(definition), "btn-primary");
            button.name = "shop-" + definition.Id;
            card.Add(button);
            return card;
        }

        void Pick(PlaceableDefinition definition)
        {
            bool stored = Ctx.State.Layout.AvailableCount(definition.Id) > 0;
            if (!stored && !Ctx.State.Wallet.CanAfford(Currency.Coins, definition.CoinCost))
                Ctx.Toast("Not enough coins. Go on a raid!");
            else if (!stored && !Ctx.State.Wallet.CanAfford(Currency.Crystals, definition.CrystalCost))
                Ctx.Toast("Not enough crystals");
            else
                place(definition);
        }

        VisualElement CrateCard(CrateType crate)
        {
            var card = UiKit.Div("store-card", "crate-card");
            card.style.borderTopColor = card.style.borderBottomColor = card.style.borderLeftColor = card.style.borderRightColor = crate.Color;
            card.Add(UiKit.Icon(Resources.Load<Sprite>("Icons/crate_" + crate.Id), "crate-icon"));
            var name = UiKit.Text(crate.Name, "store-name");
            name.style.color = crate.Color;
            card.Add(name);
            card.Add(UiKit.Text(crate.Blurb, "store-about"));
            card.Add(UiKit.Text($"{CrateType.RewardsPerCrate} rewards", "store-state"));
            card.Add(WindowParts.Price(0, crate.Price, Ctx.State.Wallet.CanAfford(Currency.Crystals, crate.Price)));

            var buttons = UiKit.Div("crate-buttons");
            buttons.Add(UiKit.Btn("Odds", () => ShowOdds(crate), "btn-small"));
            var open = UiKit.Btn("Open!", () => openCrate(crate), "btn-accent");
            open.name = "crate-" + crate.Id;
            buttons.Add(open);
            card.Add(buttons);
            return card;
        }

        void ShowOdds(CrateType crate)
        {
            var panel = UiKit.Div("odds");
            panel.Add(UiKit.Text(crate.Name + " - main reward", "gv-title"));
            foreach (var (rarity, chance) in Crates.Odds(crate))
            {
                var line = UiKit.Text($"{rarity}: {chance * 100f:0.#}%", "odds-line");
                line.style.color = RarityColors.Get(rarity);
                panel.Add(line);
            }

            panel.Add(UiKit.Text("Outfits you already own turn into coins.", "store-about"));
            panel.Add(UiKit.Btn("OK", Ctx.Host.HidePopup, "btn-small", "btn-primary"));
            Ctx.Host.ShowPopup(panel);
        }
    }
}
