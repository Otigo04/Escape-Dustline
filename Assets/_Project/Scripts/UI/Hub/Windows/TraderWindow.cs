using Dustline.Economy;
using Dustline.Loot;
using Dustline.Trading;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The quartermaster's stall: buy supplies with coins.
    public class TraderWindow : HubWindow
    {
        readonly TraderStock stock;

        public TraderWindow(TraderStock stock) => this.stock = stock;

        public override string Title => stock != null ? stock.TraderName : "Trader";
        public override string Speaker => "Quartermaster";
        public override string Speech => "Fresh supplies, friend. Patch yourself up before you go out there. Coins first, always.";

        public override void Build(VisualElement body)
        {
            if (stock == null)
            {
                body.Add(WindowParts.Hint("The stall is closed."));
                return;
            }

            var list = DragScroll.Carousel("trader-row");
            foreach (ItemDefinition item in stock.Items)
            {
                if (item == null)
                    continue;

                int bundle = Bundle(item);
                bool affordable = Ctx.State.Wallet.CanAfford(Currency.Coins, item.BuyPrice * bundle);
                int owned = Ctx.State.Storage.CountOf(item);
                var buy = UiKit.Btn(bundle > 1 ? $"Buy {bundle}" : "Buy", () => Buy(item), "btn-small", "btn-primary");
                buy.SetEnabled(affordable);

                list.Add(WindowParts.ItemCard(item, WindowParts.StatsText(item),
                    UiKit.Text($"owned {owned}", "row-count"),
                    WindowParts.Price(item.BuyPrice * bundle, 0, affordable),
                    buy));
            }

            body.Add(list);
            UiKit.PopChildren(list);
        }

        // Ammunition is sold by the box.
        static int Bundle(ItemDefinition item) => item.Category == ItemCategory.Ammo ? 20 : 1;

        void Buy(ItemDefinition item)
        {
            TradeResult result = TradeService.Buy(Ctx.State, item, Bundle(item));
            Ctx.Toast(result == TradeResult.Ok ? $"Bought {item.DisplayName}" : TradeService.Describe(result));
        }
    }
}
