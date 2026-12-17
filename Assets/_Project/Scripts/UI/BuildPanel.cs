using System;
using Dustline.BaseBuilding;
using Dustline.BaseBuilding.View;
using Dustline.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The list of decorations in the base screen: buy one, or place one you own.
    // Plain class, created and disposed by BaseScreen. Texts are English (in-game labels).
    public class BuildPanel
    {
        readonly ScrollView list;
        readonly GameState state;
        readonly PlaceableCatalog catalog;
        readonly BasePlacementController placement;
        readonly Action<string> toast;
        readonly Action closePanel;

        public BuildPanel(ScrollView list, GameState state, PlaceableCatalog catalog, BasePlacementController placement,
            Action<string> toast, Action closePanel)
        {
            this.list = list;
            this.state = state;
            this.catalog = catalog;
            this.placement = placement;
            this.toast = toast;
            this.closePanel = closePanel;

            state.Wallet.Changed += Refresh;
            state.Layout.Changed += Refresh;
            Refresh();
        }

        public void Dispose()
        {
            state.Wallet.Changed -= Refresh;
            state.Layout.Changed -= Refresh;
        }

        public void Refresh()
        {
            Vector2 scroll = list.scrollOffset;
            list.Clear();

            foreach (DecorationDefinition decoration in catalog.Decorations)
            {
                if (decoration != null)
                    list.Add(CreateRow(decoration));
            }

            list.scrollOffset = scroll;
        }

        VisualElement CreateRow(DecorationDefinition decoration)
        {
            int owned = state.Layout.OwnedCount(decoration.Id);
            int free = state.Layout.AvailableCount(decoration.Id);

            var row = new VisualElement();
            row.AddToClassList("item-row");

            var swatch = new VisualElement();
            swatch.AddToClassList("swatch");
            swatch.style.backgroundColor = decoration.Color;
            row.Add(swatch);

            var info = new VisualElement();
            info.AddToClassList("item-info");
            var name = new Label(decoration.DisplayName);
            name.AddToClassList("item-name");
            info.Add(name);
            var sub = new Label($"{decoration.Width} x {decoration.Depth} cells  |  owned {owned}");
            sub.AddToClassList("item-sub");
            info.Add(sub);
            row.Add(info);

            var price = new Label(PriceText(decoration));
            price.AddToClassList("item-price");
            if (decoration.CoinCost == 0 && decoration.CrystalCost > 0)
                price.AddToClassList("crystals");
            row.Add(price);

            var buy = new Button(() => Buy(decoration)) { text = "Buy" };
            buy.AddToClassList("button");
            row.Add(buy);

            var place = new Button(() => Place(decoration)) { text = free > 0 ? $"Place ({free})" : "Place" };
            place.AddToClassList("button");
            place.SetEnabled(free > 0);
            row.Add(place);

            return row;
        }

        static string PriceText(DecorationDefinition decoration)
        {
            if (decoration.CoinCost > 0 && decoration.CrystalCost > 0)
                return $"{decoration.CoinCost} c + {decoration.CrystalCost} cr";
            if (decoration.CrystalCost > 0)
                return $"{decoration.CrystalCost} cr";
            return decoration.CoinCost > 0 ? $"{decoration.CoinCost} c" : "Free";
        }

        void Buy(DecorationDefinition decoration)
        {
            PurchaseResult result = DecorationShop.TryBuy(state.Wallet, state.Layout, decoration);
            toast(result == PurchaseResult.Ok ? $"Bought {decoration.DisplayName}" : DecorationShop.Describe(result));
        }

        void Place(DecorationDefinition decoration)
        {
            if (placement.PlaceNew(decoration))
            {
                closePanel();
                toast("Drag it to move it. Use Rotate or Store below.");
            }
        }
    }
}
