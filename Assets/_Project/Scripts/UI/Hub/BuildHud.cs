using Dustline.BaseBuilding;
using Dustline.BaseBuilding.View;
using Dustline.Economy;
using Dustline.Hub;
using Dustline.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The UI while building: Done and Shop, the bar for the selected object (turn, put away) and the bar for something
    // new that is being placed (confirm, turn, cancel, with Mara's reason for the suggested spot), and Mara's tidying up
    // with Keep and Undo. What can be bought lives in the ShopWindow.
    public class BuildHud
    {
        readonly VisualElement root;
        readonly VisualElement selectionBar, placingBar;
        readonly VisualElement tidyBox, tidyBar, maraLine;
        readonly Label selectionName, selectionHint, placingName, placingPrice, maraText;
        readonly Button rotate, store, resetPlace, tidyButton, tidyUndo, shop;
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
            shop = UiKit.Btn("Shop", openShop, "btn-accent", "shop-toggle");
            root.Add(shop);

            // Mara puts all buildings into their quarters; the undo stays until the next change
            tidyBox = UiKit.Div("tidy-box");
            tidyBox.pickingMode = PickingMode.Ignore;
            tidyButton = UiKit.Btn("Mara tidies up", TidyUp, "btn-small", "plain");
            tidyButton.name = "tidy-up";
            tidyUndo = UiKit.Btn("Undo tidy up", UndoTidy, "btn-small", "plain");
            tidyUndo.name = "tidy-undo";
            tidyBox.Add(tidyButton);
            tidyBox.Add(tidyUndo);
            root.Add(tidyBox);

            selectionBar = UiKit.Div("selection-bar");
            selectionName = UiKit.Text("", "selection-name");
            var selectionText = UiKit.Div("selection-text");
            selectionText.Add(selectionName);
            selectionHint = UiKit.Text("", "selection-hint");
            selectionText.Add(selectionHint);
            selectionBar.Add(selectionText);
            rotate = UiKit.Btn("Rotate", placement.RotateSelected, "btn-small");
            store = UiKit.Btn("Store", placement.StoreSelected, "btn-small");
            resetPlace = UiKit.Btn("First place", placement.ResetQuarter, "btn-small");
            selectionBar.Add(rotate);
            selectionBar.Add(store);
            selectionBar.Add(resetPlace);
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

            maraLine = UiKit.Div("mara-line");
            maraLine.pickingMode = PickingMode.Ignore;
            maraLine.Add(UiKit.Text("Mara", "mara-name"));
            maraText = UiKit.Text("", "mara-text");
            maraLine.Add(maraText);
            root.Add(maraLine);

            tidyBar = UiKit.Div("placing-bar");
            var question = UiKit.Div("placing-text");
            question.Add(UiKit.Text("Mara: like this?", "selection-name"));
            tidyBar.Add(question);
            tidyBar.Add(UiKit.Btn("Undo", UndoTidy, "btn-big", "plain"));
            tidyBar.Add(UiKit.Btn("Keep", state.Tidy.Keep, "btn-primary", "btn-big", "plain"));
            root.Add(tidyBar);

            placement.SelectionChanged += RefreshSelection;
            placement.PendingChanged += RefreshPlacing;
            state.Wallet.Changed += RefreshPlacing;
            state.Tidy.Changed += RefreshTidy;
            state.Layout.Changed += RefreshTidy;
            RefreshSelection();
            RefreshPlacing();
        }

        public void Dispose()
        {
            placement.SelectionChanged -= RefreshSelection;
            placement.PendingChanged -= RefreshPlacing;
            state.Wallet.Changed -= RefreshPlacing;
            state.Tidy.Changed -= RefreshTidy;
            state.Layout.Changed -= RefreshTidy;
        }

        public void OnShow()
        {
            RefreshSelection();
            RefreshPlacing();
        }

        // ----- Tidy up -----

        // Says why nothing happened, or null.
        public event System.Action<string> Message;

        void TidyUp()
        {
            placement.CancelPending();
            placement.Deselect();
            switch (state.Tidy.Preview())
            {
                case CampTidy.Result.NothingToDo: Message?.Invoke("Mara: everything is in its place already"); break;
                case CampTidy.Result.NoRoom: Message?.Invoke("Mara: it is too full in here, make some room first"); break;
            }
        }

        void UndoTidy() => state.Tidy.Undo();

        void RefreshTidy()
        {
            bool preview = state.Tidy.InPreview;
            bool buildings = false;
            foreach (PlacedObject placed in state.Layout.Objects)
                buildings |= state.Layout.IsBuilding(placed.definitionId);
            Show(tidyBar, preview);
            Show(tidyBox, buildings && !preview && placement.Pending == null);
            Show(tidyUndo, state.Tidy.CanUndo);
            Show(shop, !preview);
        }

        static void Show(VisualElement element, bool visible) => element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        void RefreshSelection()
        {
            QuarterId? quarter = placement.SelectedQuarter;
            Show(rotate, !quarter.HasValue);
            Show(store, !quarter.HasValue);
            Show(resetPlace, quarter.HasValue && state.Quarters.IsMoved(quarter.Value));
            if (quarter.HasValue)
            {
                selectionBar.EnableInClassList("open", true);
                selectionName.text = CampQuarters.Of(quarter.Value).Name;
                selectionHint.text = "Drag its ground to move it";
                return;
            }

            PlaceableDefinition definition = placement.SelectedDefinition;
            bool selected = placement.SelectedUid != 0 && definition != null;
            selectionBar.EnableInClassList("open", selected);
            if (selected)
            {
                selectionName.text = definition.DisplayName;
                selectionHint.text = "Drag to move";
            }
        }

        void RefreshPlacing()
        {
            PlaceableDefinition definition = placement.Pending;
            placingBar.style.display = definition != null ? DisplayStyle.Flex : DisplayStyle.None;
            Show(maraLine, definition != null && !string.IsNullOrEmpty(placement.PendingHint));
            maraText.text = placement.PendingHint ?? string.Empty;
            RefreshTidy();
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
