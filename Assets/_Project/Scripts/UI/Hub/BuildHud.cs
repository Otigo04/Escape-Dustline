using Dustline.BaseBuilding;
using Dustline.BaseBuilding.View;
using Dustline.Economy;
using Dustline.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The UI while building: Done and Shop, the bar for the selected object (turn, put away) and the bar for something
    // new that is being placed (confirm, turn, cancel). What can be bought lives in the ShopWindow.
    public class BuildHud
    {
        readonly VisualElement root;
        readonly VisualElement selectionBar, placingBar;
        readonly Label selectionName, placingName, placingPrice;
        readonly Button confirm;
        readonly GameState state;
        readonly BasePlacementController placement;

        public VisualElement Root => root;

        // The tick, for guidance.
        public VisualElement ConfirmButton => confirm;
        public VisualElement DoneButton => root.Q(className: "build-done");

        public BuildHud(GameState state, BasePlacementController placement, System.Action openShop, System.Action done)
        {
            this.state = state;
            this.placement = placement;

            root = UiKit.Div("build-hud");
            root.pickingMode = PickingMode.Ignore;

            var banner = UiKit.Div("build-banner");
            banner.Add(UiKit.Icon(UiKit.UiIcon("ui_build"), "banner-icon"));
            banner.Add(UiKit.Text("EDIT CAMP", "banner-text"));
            banner.pickingMode = PickingMode.Ignore;
            root.Add(banner);

            root.Add(UiKit.Btn("Done", done, "btn-primary", "btn-big", "build-done"));
            root.Add(UiKit.Btn("Shop", openShop, "btn-accent", "shop-toggle"));

            selectionBar = UiKit.Div("selection-bar");
            selectionName = UiKit.Text("", "selection-name");
            selectionBar.Add(selectionName);
            selectionBar.Add(UiKit.Btn("Rotate", placement.RotateSelected, "btn-small"));
            selectionBar.Add(UiKit.Btn("Store", placement.StoreSelected, "btn-small"));
            selectionBar.Add(UiKit.Btn("Deselect", placement.Deselect, "btn-small"));
            root.Add(selectionBar);

            placingBar = UiKit.Div("placing-bar");
            var text = UiKit.Div("placing-text");
            placingName = UiKit.Text("", "selection-name");
            placingPrice = UiKit.Text("", "placing-price");
            text.Add(placingName);
            text.Add(placingPrice);
            placingBar.Add(text);
            var cancel = new Button(placement.CancelPending) { text = "X" };
            cancel.AddToClassList("round-action");
            cancel.AddToClassList("no");
            var turn = new Button(placement.RotatePending) { text = "TURN" };
            turn.AddToClassList("round-action");
            turn.AddToClassList("turn");
            confirm = new Button(placement.ConfirmPending) { text = "OK" };
            confirm.AddToClassList("round-action");
            confirm.AddToClassList("yes");
            placingBar.Add(cancel);
            placingBar.Add(turn);
            placingBar.Add(confirm);
            root.Add(placingBar);

            placement.SelectionChanged += RefreshSelection;
            placement.PendingChanged += RefreshPlacing;
            state.Wallet.Changed += RefreshPlacing;
            RefreshSelection();
            RefreshPlacing();
        }

        public void Dispose()
        {
            placement.SelectionChanged -= RefreshSelection;
            placement.PendingChanged -= RefreshPlacing;
            state.Wallet.Changed -= RefreshPlacing;
        }

        public void OnShow()
        {
            RefreshSelection();
            RefreshPlacing();
        }

        void RefreshSelection()
        {
            PlaceableDefinition definition = placement.SelectedDefinition;
            bool selected = placement.SelectedUid != 0 && definition != null;
            selectionBar.EnableInClassList("open", selected);
            if (selected)
                selectionName.text = definition.DisplayName + "  -  drag to move";
        }

        void RefreshPlacing()
        {
            PlaceableDefinition definition = placement.Pending;
            placingBar.style.display = definition != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (definition == null)
                return;

            bool stored = state.Layout.AvailableCount(definition.Id) > 0;
            bool affordable = stored || (state.Wallet.CanAfford(Currency.Coins, definition.CoinCost)
                && state.Wallet.CanAfford(Currency.Crystals, definition.CrystalCost));
            placingName.text = definition.DisplayName;
            placingPrice.text = stored ? "from storage" : PriceText(definition);
            placingPrice.EnableInClassList("short", !affordable);
            confirm.SetEnabled(affordable && placement.CanConfirm);
        }

        public static string PriceText(PlaceableDefinition definition)
        {
            if (definition.CoinCost <= 0 && definition.CrystalCost <= 0)
                return "free";

            string text = definition.CoinCost > 0 ? $"{definition.CoinCost} coins" : "";
            if (definition.CrystalCost > 0)
                text += (text.Length > 0 ? " + " : "") + $"{definition.CrystalCost} crystals";
            return text;
        }
    }
}
