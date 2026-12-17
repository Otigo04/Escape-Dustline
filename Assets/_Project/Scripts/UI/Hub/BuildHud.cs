using Dustline.BaseBuilding;
using Dustline.BaseBuilding.View;
using Dustline.Economy;
using Dustline.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The UI of the build mode: the decoration shop strip at the bottom (like a city builder's build menu),
    // the bar for the selected object, and the Done button that goes back to walking.
    public class BuildHud
    {
        readonly VisualElement root;
        readonly VisualElement shop;
        readonly ScrollView strip;
        readonly VisualElement selectionBar;
        readonly Label selectionName;
        readonly Button rotate;
        readonly Button store;
        readonly GameState state;
        readonly PlaceableCatalog catalog;
        readonly BasePlacementController placement;
        readonly System.Action<string> toast;

        bool shopOpen = true;

        public VisualElement Root => root;

        public BuildHud(GameState state, PlaceableCatalog catalog, BasePlacementController placement, System.Action<string> toast, System.Action done)
        {
            this.state = state;
            this.catalog = catalog;
            this.placement = placement;
            this.toast = toast;

            root = UiKit.Div("build-hud");
            root.pickingMode = PickingMode.Ignore;

            var banner = UiKit.Div("build-banner");
            banner.Add(UiKit.Icon(UiKit.UiIcon("ui_build"), "banner-icon"));
            banner.Add(UiKit.Text("BUILD MODE", "banner-text"));
            banner.pickingMode = PickingMode.Ignore;
            root.Add(banner);

            var doneButton = UiKit.Btn("Done", done, "btn-primary", "btn-big", "build-done");
            root.Add(doneButton);

            var toggleShop = UiKit.Btn("Shop", ToggleShop, "btn-accent", "shop-toggle");
            root.Add(toggleShop);

            selectionBar = UiKit.Div("selection-bar");
            selectionName = UiKit.Text("", "selection-name");
            selectionBar.Add(selectionName);
            rotate = UiKit.Btn("Rotate", placement.RotateSelected, "btn-small");
            store = UiKit.Btn("Store", placement.StoreSelected, "btn-small");
            selectionBar.Add(rotate);
            selectionBar.Add(store);
            selectionBar.Add(UiKit.Btn("Deselect", placement.Deselect, "btn-small"));
            root.Add(selectionBar);

            shop = UiKit.Div("shop", "open");
            shop.Add(UiKit.Text("Decorations", "shop-title"));
            strip = new ScrollView(ScrollViewMode.Horizontal);
            strip.AddToClassList("shop-strip");
            strip.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            strip.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(strip);
            shop.Add(strip);
            root.Add(shop);

            state.Wallet.Changed += RefreshShop;
            state.Layout.Changed += RefreshShop;
            placement.SelectionChanged += RefreshSelection;
            RefreshShop();
            RefreshSelection();
        }

        public void Dispose()
        {
            state.Wallet.Changed -= RefreshShop;
            state.Layout.Changed -= RefreshShop;
            placement.SelectionChanged -= RefreshSelection;
        }

        // Opens the shop again when the mode starts.
        public void OnShow()
        {
            shopOpen = true;
            shop.EnableInClassList("open", true);
            root.EnableInClassList("shop-closed", false);
            RefreshShop();
            RefreshSelection();
        }

        void ToggleShop()
        {
            shopOpen = !shopOpen;
            shop.EnableInClassList("open", shopOpen);
            root.EnableInClassList("shop-closed", !shopOpen);
        }

        void RefreshSelection()
        {
            PlaceableDefinition definition = placement.SelectedDefinition;
            bool selected = placement.SelectedUid != 0 && definition != null;
            selectionBar.EnableInClassList("open", selected);
            if (!selected)
                return;

            selectionName.text = definition.DisplayName;
            bool decoration = definition.Kind == PlaceableKind.Decoration;
            store.style.display = decoration ? DisplayStyle.Flex : DisplayStyle.None;
            // buildings are rooms with an open side facing the camera, so they keep their direction
            rotate.style.display = decoration ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void RefreshShop()
        {
            Vector2 scroll = strip.scrollOffset;
            strip.Clear();
            foreach (DecorationDefinition decoration in catalog.Decorations)
                if (decoration != null)
                    strip.Add(CreateCard(decoration));

            strip.schedule.Execute(() => strip.scrollOffset = scroll).StartingIn(1);
        }

        VisualElement CreateCard(DecorationDefinition d)
        {
            int free = state.Layout.AvailableCount(d.Id);
            int owned = state.Layout.OwnedCount(d.Id);

            var card = UiKit.Div("shop-card");
            card.Add(UiKit.Icon(Resources.Load<Sprite>("Icons/deco_" + d.Id), "shop-icon"));
            card.Add(UiKit.Text(d.DisplayName, "shop-name"));
            card.Add(UiKit.Text($"{d.Width}x{d.Depth}  |  owned {owned}", "shop-sub"));

            bool affordable = state.Wallet.CanAfford(Currency.Coins, d.CoinCost) && state.Wallet.CanAfford(Currency.Crystals, d.CrystalCost);
            card.Add(WindowParts.Price(d.CoinCost, d.CrystalCost, affordable));

            var row = UiKit.Div("shop-buttons");
            var buy = UiKit.Btn("Buy", () => Buy(d), "btn-small", "btn-primary");
            buy.SetEnabled(affordable);
            row.Add(buy);
            var place = UiKit.Btn(free > 0 ? $"Place ({free})" : "Place", () => Place(d), "btn-small");
            place.SetEnabled(free > 0);
            row.Add(place);
            card.Add(row);
            return card;
        }

        void Buy(DecorationDefinition d)
        {
            PurchaseResult result = DecorationShop.TryBuy(state.Wallet, state.Layout, d);
            toast(result == PurchaseResult.Ok ? $"Bought {d.DisplayName}" : DecorationShop.Describe(result));
        }

        void Place(DecorationDefinition d)
        {
            if (placement.PlaceNew(d))
                toast("Drag it to move it.");
        }
    }
}
