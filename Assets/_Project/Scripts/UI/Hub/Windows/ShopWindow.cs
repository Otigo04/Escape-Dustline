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
    public enum ShopTab
    {
        Buildings,
        Trading,
        Defense,
        Decorations,
        Crates,
        Crystals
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

        public override void OnOpen()
        {
            CrystalShop.Current.Changed += OnStoreChanged;
            if (tab == ShopTab.Crystals)
                CrystalShop.Current.Connect();
        }

        public override void OnClose() => CrystalShop.Current.Changed -= OnStoreChanged;

        // The answer can come inside the click on a price, so the page is rebuilt a tick later.
        void OnStoreChanged()
        {
            if (tab == ShopTab.Crystals && page != null)
                page.schedule.Execute(() =>
                {
                    if (tab == ShopTab.Crystals && Ctx.Host.Current == this)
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
                var tile = new Button(() => OpenTab(value)) { name = "cat-" + value };
                tile.AddToClassList("cat-tile");
                tile.Add(UiKit.Icon(TileArt(value), "cat-icon"));
                tile.Add(UiKit.Text(TileName(value), "cat-name"));
                tile.Add(UiKit.Text(TileAbout(value), "cat-about"));
                tile.Add(UiKit.Text(Count(value) + (value == ShopTab.Crystals ? " packs" : " things"), "cat-count"));
                row.Add(tile);
            }

            body.Add(row);
        }

        void OpenTab(ShopTab value)
        {
            tab = value;
            // the store may have been out of reach when the game started
            if (value == ShopTab.Crystals)
                CrystalShop.Current.Connect();
            Ctx.Host.Rebuild();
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
                case ShopTab.Crystals: return "ui_crystal";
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
                case ShopTab.Crystals: return "Packs for real money";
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
                case ShopTab.Crystals:
                    n = CrystalPacks.All.Length;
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
                WindowParts.ShowMissingCrystals(Ctx, definition.DisplayName, definition.CrystalCost);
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
            var open = UiKit.Btn("Open!", () =>
            {
                if (Ctx.State.Wallet.CanAfford(Currency.Crystals, crate.Price))
                    openCrate(crate);
                else
                    WindowParts.ShowMissingCrystals(Ctx, crate.Name, crate.Price);
            }, "btn-accent");
            open.name = "crate-" + crate.Id;
            buttons.Add(open);
            card.Add(buttons);
            return card;
        }

        void ShowOdds(CrateType crate)
        {
            var panel = UiKit.Div("odds");
            panel.Add(UiKit.Text(crate.Name, "gv-title"));

            // everything that can come out with its chance, for both kinds of draw
            var columns = UiKit.Div("odds-columns");
            columns.Add(OddsColumn(crate, crate.Guaranteed, $"1 reward, {crate.Guaranteed} or better"));
            columns.Add(OddsColumn(crate, Rarity.Common, $"{CrateType.RewardsPerCrate - 1} more rewards, each"));
            panel.Add(columns);

            panel.Add(UiKit.Text("Outfits you already own and things that do not fit turn into coins.", "store-about"));
            panel.Add(UiKit.Btn("OK", Ctx.Host.HidePopup, "btn-small", "btn-primary"));
            Ctx.Host.ShowPopup(panel);
        }

        VisualElement OddsColumn(CrateType crate, Rarity atLeast, string title)
        {
            var column = UiKit.Div("odds-column");
            column.Add(UiKit.Text(title, "odds-title"));
            var list = new ScrollView(ScrollViewMode.Vertical);
            list.AddToClassList("odds-list");
            foreach (var (drop, chance) in CrateOdds.PerReward(crate, atLeast))
            {
                var row = UiKit.Div("odds-row");
                string count = drop.Min == drop.Max ? drop.Max > 1 ? $" x{drop.Max}" : "" : $" x{drop.Min}-{drop.Max}";
                var name = UiKit.Text(DropName(drop) + count, "odds-name");
                name.style.color = RarityColors.Get(drop.Rarity);
                row.Add(name);
                row.Add(UiKit.Text(CrateOdds.Percent(chance), "odds-chance"));
                list.Add(row);
            }
            column.Add(list);
            return column;
        }

        string DropName(CrateDrop drop)
        {
            switch (drop.Kind)
            {
                case CrateRewardKind.Coins:
                    return "Coins";
                case CrateRewardKind.Cosmetic:
                    return Ctx.Cosmetics != null && Ctx.Cosmetics.TryGet(drop.Id, out Profile.CosmeticDefinition cosmetic) ? cosmetic.DisplayName : drop.Id;
                case CrateRewardKind.Decoration:
                    foreach (DecorationDefinition d in catalog.Decorations)
                        if (d != null && d.Id == drop.Id)
                            return d.DisplayName;
                    return drop.Id;
                default:
                    return Ctx.Items != null && Ctx.Items.TryGet(drop.Id, out ItemDefinition item) ? item.DisplayName : drop.Id;
            }
        }

        // ----- Crystals for real money -----

        // Amount, bonus, sum and the price of the store on every card, all cards alike: nothing is pushed.
        void BuildCrystals(VisualElement body)
        {
            CrystalStore store = CrystalShop.Current;
            body.Add(Head("CRYSTALS", true));

            var status = UiKit.Div("crystal-status");
            status.Add(UiKit.Text(StatusText(store), "crystal-status-text"));
            if (store.State == StoreState.Unavailable)
            {
                var again = UiKit.Btn("Try again", store.Connect, "btn-small", "plain");
                again.name = "crystals-retry";
                status.Add(again);
            }
            body.Add(status);

            var row = DragScroll.Carousel("shop-crystals-row");
            foreach (CrystalPack pack in CrystalPacks.All)
                row.Add(PackCard(store, pack));
            body.Add(row);

            body.Add(UiKit.Text("One-time purchase, paid through the store of your phone. Crystals buy crates, the season pass, decorations and waiting time. "
                + "You also earn them by playing. They are kept in the save on this device.", "crystal-note"));
        }

        static string StatusText(CrystalStore store)
        {
            if (store.WaitingCount > 0)
                return "A purchase is being booked...";
            if (store.Buying != null)
                return "Waiting for the store...";
            switch (store.State)
            {
                case StoreState.Ready: return store.IsTest ? "TEST STORE: no real money, development build only" : "";
                case StoreState.Connecting: return "Connecting to the store...";
                case StoreState.Unavailable: return "The store cannot be reached. Nothing can be bought right now.";
                default: return "Crystals are not on sale in this version.";
            }
        }

        VisualElement PackCard(CrystalStore store, CrystalPack pack)
        {
            var card = UiKit.Div("store-card", "crystal-card");
            card.Add(UiKit.Icon(UiKit.UiIcon("ui_crystal"), "crystal-icon"));
            card.Add(UiKit.Text(Number(pack.Amount), "crystal-amount"));
            card.Add(UiKit.Text(pack.Bonus > 0 ? $"+{Number(pack.Bonus)} bonus" : "", "crystal-bonus"));
            card.Add(UiKit.Text($"{Number(pack.Total)} crystals in total", "store-about"));

            string price = store.Price(pack);
            var buy = UiKit.Btn(price ?? "Not available", () => BuyPack(store, pack), "btn-accent", "crystal-buy", "plain");
            buy.name = "crystals-" + pack.Amount;
            buy.SetEnabled(price != null && store.Buying == null);
            card.Add(buy);
            card.Add(UiKit.Text(store.IsDeferred(pack) ? "Waiting for approval" : "", "crystal-wait"));
            return card;
        }

        static string Number(int n) => n.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);

        void BuyPack(CrystalStore store, CrystalPack pack)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (store.IsTest)
            {
                AskTestStore(store, pack);
                return;
            }
#endif
            StartPurchase(store, pack);
        }

        void StartPurchase(CrystalStore store, CrystalPack pack)
        {
            BuyResult result = store.Buy(pack);
            if (result == BuyResult.Busy)
                Ctx.Toast("Another purchase is still open");
            else if (result == BuyResult.Unavailable)
                Ctx.Toast(CrystalStore.Describe(StoreFailure.Unavailable));
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // stands in for the payment sheet of the phone
        void AskTestStore(CrystalStore store, CrystalPack pack)
        {
            var panel = UiKit.Div("popup-card", "pass-popup");
            panel.Add(UiKit.Text("Test store", "popup-name"));
            panel.Add(UiKit.Text($"{pack.Sku}\n{store.Price(pack)}, no real money. What should the store answer?", "popup-text"));
            var buttons = UiKit.Div("popup-buttons");
            foreach (TestStore.Answer answer in Enum.GetValues(typeof(TestStore.Answer)))
            {
                TestStore.Answer value = answer;
                var button = UiKit.Btn(value.ToString(), () =>
                {
                    TestStore.Next = value;
                    Ctx.Host.HidePopup();
                    StartPurchase(store, pack);
                }, "btn-small", "plain");
                button.name = "test-store-" + value.ToString().ToLowerInvariant();
                buttons.Add(button);
            }
            panel.Add(buttons);
            Ctx.Host.ShowPopup(panel);
        }
#endif
    }
}
