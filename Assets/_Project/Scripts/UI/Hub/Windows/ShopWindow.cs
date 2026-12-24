using System;
using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Store;
using Dustline.Trading;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The big tiles of the overview, in this order.
    public enum ShopCategory
    {
        Build,
        Shop,
        Trading
    }

    // The pages. Each belongs to a category (ShopWindow.CategoryOf); a category with several shows them as tabs.
    public enum ShopTab
    {
        Buildings,
        Defense,
        Decorations,
        Bundles,
        Crystals,
        Crates,
        Trading
    }

    // The window behind the Shop button of the camp, as in Clash of Clans: first the categories as big tiles, then the
    // things of the picked one. Build and Trading sell for coins, SHOP holds crates, crystals and bundles
    // (ShopWindow.Store.cs). Picking an object closes the window and shows its preview on the plot; it is paid when the
    // player confirms the spot.
    public partial class ShopWindow : HubWindow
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

        // not just "Shop": one of its categories is called SHOP
        public override string Title => "Camp Shop";
        public override bool FullScreen => true;

        public override void OnOpen()
        {
            GameStore.Current.Changed += OnStoreChanged;
            if (SellsForMoney(tab))
                GameStore.Current.Connect();
        }

        public override void OnClose()
        {
            GameStore.Current.Changed -= OnStoreChanged;
            DisposePreview();
        }

        static bool SellsForMoney(ShopTab? value) => value == ShopTab.Bundles || value == ShopTab.Crystals;

        public static ShopCategory CategoryOf(ShopTab value)
        {
            switch (value)
            {
                case ShopTab.Bundles:
                case ShopTab.Crystals:
                case ShopTab.Crates: return ShopCategory.Shop;
                case ShopTab.Trading: return ShopCategory.Trading;
                default: return ShopCategory.Build;
            }
        }

        // The pages of a category, the first one opens with its tile.
        public static List<ShopTab> PagesOf(ShopCategory category)
        {
            var pages = new List<ShopTab>();
            foreach (ShopTab t in Enum.GetValues(typeof(ShopTab)))
                if (CategoryOf(t) == category)
                    pages.Add(t);
            return pages;
        }

        // The answer can come inside the click on a price, so the page is rebuilt a tick later.
        void OnStoreChanged()
        {
            if (SellsForMoney(tab) && page != null)
                page.schedule.Execute(() =>
                {
                    if (SellsForMoney(tab) && Ctx.Host.Current == this)
                        Ctx.Host.Rebuild();
                });
        }

        VisualElement page;

        public override void Build(VisualElement body)
        {
            page = body;
            if (tab == null)
                BuildOverview(body);
            else if (tab == ShopTab.Crystals)
                BuildCrystals(body);
            else if (tab == ShopTab.Bundles)
                BuildBundles(body);
            else
                BuildCategory(body, tab.Value);
        }

        // Overview: only the heading. Inside a category: back, its name and its pages as tabs.
        VisualElement Head(ShopTab? current)
        {
            var head = UiKit.Div("shop-head");
            if (current == null)
                head.Add(UiKit.Text("CAMP SHOP", "shop-heading"));
            else
            {
                var button = UiKit.Btn("Back", () => { tab = null; Ctx.Host.Rebuild(); }, "btn-small", "shop-back", "plain");
                button.name = "shop-back";
                head.Add(button);

                ShopCategory category = CategoryOf(current.Value);
                head.Add(UiKit.Text(TileName(category).ToUpperInvariant(), "shop-heading"));
                List<ShopTab> pages = PagesOf(category);
                if (pages.Count > 1)
                {
                    var tabs = UiKit.Div("tabs", "shop-tabs");
                    foreach (ShopTab t in pages)
                    {
                        ShopTab value = t;
                        var pick = UiKit.Btn(value.ToString(), () => OpenTab(value), "tab", "plain");
                        pick.name = "shop-tab-" + value;
                        pick.EnableInClassList("selected", value == current);
                        tabs.Add(pick);
                    }
                    head.Add(tabs);
                }
            }

            var money = UiKit.Div("shop-money");
            money.Add(UiKit.Icon(UiKit.UiIcon("ui_coin"), "price-icon"));
            money.Add(UiKit.Text(Ctx.State.Wallet.Coins.ToString(), "price-value"));
            money.Add(UiKit.Icon(UiKit.UiIcon("ui_crystal"), "price-icon"));
            money.Add(UiKit.Text(Ctx.State.Wallet.Crystals.ToString(), "price-value", "crystals"));
            head.Add(money);
            return head;
        }

        // The categories, big and tappable. SHOP in the middle is the big one.
        void BuildOverview(VisualElement body)
        {
            body.Add(Head(null));

            var row = UiKit.Div("cat-row");
            foreach (ShopCategory c in Enum.GetValues(typeof(ShopCategory)))
            {
                ShopCategory value = c;
                var tile = new Button(() => OpenTab(PagesOf(value)[0])) { name = "cat-" + value };
                tile.AddToClassList("cat-tile");
                tile.EnableInClassList("main", value == ShopCategory.Shop);
                tile.Add(UiKit.Icon(Resources.Load<Sprite>("Icons/" + TileArt(value)), "cat-icon"));
                tile.Add(UiKit.Text(TileName(value), "cat-name"));
                tile.Add(UiKit.Text(TileAbout(value), "cat-about"));
                row.Add(tile);
            }

            body.Add(row);
        }

        void OpenTab(ShopTab value)
        {
            tab = value;
            // the store may have been out of reach when the game started
            if (SellsForMoney(value))
                GameStore.Current.Connect();
            Ctx.Host.Rebuild();
        }

        static string TileName(ShopCategory value) => value == ShopCategory.Shop ? "SHOP" : value.ToString();

        // the painted scenes of the categories
        static string TileArt(ShopCategory value)
        {
            switch (value)
            {
                case ShopCategory.Build: return "cat_buildings";
                case ShopCategory.Shop: return "cat_crates";
                default: return "cat_trading";
            }
        }

        static string TileAbout(ShopCategory value)
        {
            switch (value)
            {
                case ShopCategory.Build: return "Buildings, defense and decorations for your camp";
                case ShopCategory.Shop: return "Bundles, crystals and crates";
                default: return "Traders who buy your loot";
            }
        }

        void BuildCategory(VisualElement body, ShopTab current)
        {
            body.Add(Head(current));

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
            else
                body.Add(UiKit.Text(Profile.GearLoss.ShopNote, "store-about"));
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
                WindowParts.ShowMissingCrystals(Ctx, definition.DisplayName, definition.CrystalCost);
            else
                place(definition);
        }
    }
}
