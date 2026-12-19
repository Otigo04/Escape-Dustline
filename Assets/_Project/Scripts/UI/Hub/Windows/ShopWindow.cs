using System;
using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Trading;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    public enum ShopTab
    {
        Buildings,
        Trading,
        Defense,
        Decorations,
        Crates
    }

    // The shop, as in Clash of Clans: first the categories as big tiles, then the things of the picked category.
    // Picking an object closes the shop and shows its preview on the plot; it is paid when the player confirms the spot.
    public class ShopWindow : HubWindow
    {
        readonly PlaceableCatalog catalog;
        readonly Action<PlaceableDefinition> place;
        readonly Action editCamp;
        readonly Action<CrateType> openCrate;
        readonly Action<string> openTrader;
        // null = the overview with the category tiles
        ShopTab? tab;

        public ShopWindow(PlaceableCatalog catalog, Action<PlaceableDefinition> place, Action editCamp, Action<CrateType> openCrate, Action<string> openTrader, ShopTab? tab = null)
        {
            this.catalog = catalog;
            this.place = place;
            this.editCamp = editCamp;
            this.openCrate = openCrate;
            this.openTrader = openTrader;
            this.tab = tab;
        }

        public override string Title => "Shop";
        public override bool FullScreen => true;

        public override void Build(VisualElement body)
        {
            if (tab == null)
                BuildOverview(body);
            else
                BuildCategory(body, tab.Value);
        }

        VisualElement Head(string heading, bool back)
        {
            var head = UiKit.Div("shop-head");
            if (back)
            {
                var button = UiKit.Btn("Shop", () => { tab = null; Ctx.Host.Rebuild(); }, "btn-small", "shop-back");
                button.name = "shop-back";
                head.Add(button);
            }

            head.Add(UiKit.Text(heading, "shop-heading"));

            var money = UiKit.Div("shop-money");
            money.Add(UiKit.Icon(UiKit.UiIcon("ui_coin"), "price-icon"));
            money.Add(UiKit.Text(Ctx.State.Wallet.Coins.ToString(), "price-value"));
            money.Add(UiKit.Icon(UiKit.UiIcon("ui_crystal"), "price-icon"));
            money.Add(UiKit.Text(Ctx.State.Wallet.Crystals.ToString(), "price-value", "crystals"));
            head.Add(money);
            return head;
        }

        // The categories, big and tappable.
        void BuildOverview(VisualElement body)
        {
            body.Add(Head("SHOP", false));

            var row = UiKit.Div("cat-row");
            foreach (ShopTab t in Enum.GetValues(typeof(ShopTab)))
            {
                ShopTab value = t;
                var tile = new Button(() => { tab = value; Ctx.Host.Rebuild(); }) { name = "cat-" + value };
                tile.AddToClassList("cat-tile");
                tile.Add(UiKit.Icon(TileArt(value), "cat-icon"));
                tile.Add(UiKit.Text(TileName(value), "cat-name"));
                tile.Add(UiKit.Text(TileAbout(value), "cat-about"));
                tile.Add(UiKit.Text(Count(value) + " things", "cat-count"));
                row.Add(tile);
            }

            body.Add(row);
        }

        static string TileName(ShopTab value) => value == ShopTab.Crates ? "Crates" : value.ToString();

        // the painted scene of the category (cat_*.png), or a building when there is none yet
        static Sprite TileArt(ShopTab value)
        {
            Sprite art = Resources.Load<Sprite>("Icons/cat_" + value.ToString().ToLowerInvariant());
            return art != null ? art : Resources.Load<Sprite>("Icons/" + TileIcon(value));
        }

        static string TileIcon(ShopTab value)
        {
            switch (value)
            {
                case ShopTab.Buildings: return "bld_weapon_forge";
                case ShopTab.Trading: return "bld_trader_post";
                case ShopTab.Defense: return "deco_sandbags";
                case ShopTab.Decorations: return "deco_campfire";
                default: return "crate_raider";
            }
        }

        static string TileAbout(ShopTab value)
        {
            switch (value)
            {
                case ShopTab.Buildings: return "Forges, storage and a locker for your camp";
                case ShopTab.Trading: return "Traders who buy your loot";
                case ShopTab.Defense: return "Walls and cover";
                case ShopTab.Decorations: return "Make the camp feel like home";
                default: return "Outfits and more, bought with crystals";
            }
        }

        int Count(ShopTab value)
        {
            int n = 0;
            switch (value)
            {
                case ShopTab.Buildings:
                case ShopTab.Trading:
                    foreach (BuildingDefinition b in catalog.Buildings)
                        n += b != null && Dealers.IsDealer(b.Id) == (value == ShopTab.Trading) ? 1 : 0;
                    break;
                case ShopTab.Defense:
                case ShopTab.Decorations:
                    foreach (DecorationDefinition d in catalog.Decorations)
                        n += d != null && d.Defense == (value == ShopTab.Defense) ? 1 : 0;
                    break;
                default:
                    n = Crates.All.Length;
                    break;
            }

            return n;
        }

        void BuildCategory(VisualElement body, ShopTab current)
        {
            body.Add(Head(TileName(current).ToUpperInvariant(), true));

            var grid = DragScroll.Carousel("shop-" + current + "-row");
            switch (current)
            {
                case ShopTab.Buildings:
                case ShopTab.Trading:
                    var buildings = new List<BuildingDefinition>();
                    foreach (BuildingDefinition building in catalog.Buildings)
                        if (building != null && Dealers.IsDealer(building.Id) == (current == ShopTab.Trading))
                            buildings.Add(building);
                    // cheapest first: the free Storage is where everybody starts
                    buildings.Sort((a, b) => a.CoinCost.CompareTo(b.CoinCost));
                    foreach (BuildingDefinition building in buildings)
                        grid.Add(Card(building, "bld_" + building.Id, building.Purpose));
                    break;

                case ShopTab.Defense:
                case ShopTab.Decorations:
                    foreach (DecorationDefinition d in catalog.Decorations)
                        if (d != null && d.Defense == (current == ShopTab.Defense))
                            grid.Add(Card(d, "deco_" + d.Id, $"{d.Width}x{d.Depth} cells"));
                    break;

                case ShopTab.Crates:
                    foreach (CrateType crate in Crates.All)
                        grid.Add(CrateCard(crate));
                    break;
            }

            body.Add(grid);

            if (current != ShopTab.Crates)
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
                // a built trader can be talked to right here, no walking over to his stall
                if (isBuilding && Dealers.IsDealer(definition.Id) && openTrader != null)
                {
                    card.RemoveFromClassList("done");
                    var trade = UiKit.Btn("Trade", () => openTrader(definition.Id), "btn-primary");
                    trade.name = "trade-" + definition.Id;
                    card.Add(trade);
                }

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
