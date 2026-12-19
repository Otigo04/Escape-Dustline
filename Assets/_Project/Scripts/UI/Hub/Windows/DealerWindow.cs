using Dustline.Trading;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // A trader who only buys for now: sell your loot of his kind. Built by putting his stall up in the camp.
    // Same screen as the Quartermaster, so goods and barter deals can be added to him later without a new window.
    public class DealerWindow : HubWindow
    {
        readonly Dealer dealer;
        readonly TradeView view = new TradeView();

        public DealerWindow(Dealer dealer) => this.dealer = dealer;

        public override string Title => dealer != null ? dealer.Name : "Trader";
        public override bool FullScreen => true;

        public override void Build(VisualElement body)
        {
            if (dealer == null)
            {
                body.Add(WindowParts.Hint("The stall is closed."));
                return;
            }

            var head = UiKit.Div("trade-head");
            head.Add(UiKit.Text(dealer.Name, "trade-name-big"));
            head.Add(UiKit.Text(dealer.Greeting, "trade-greeting"));
            head.Add(UiKit.Div("spacer"));
            var money = UiKit.Div("shop-money");
            money.Add(UiKit.Icon(UiKit.UiIcon("ui_coin"), "price-icon"));
            money.Add(UiKit.Text(Ctx.State.Wallet.Coins.ToString(), "price-value"));
            head.Add(money);
            body.Add(head);

            view.BuildSell(body, Ctx, dealer);
        }
    }
}
