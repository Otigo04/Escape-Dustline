using Dustline.Trading;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // A trader who only buys: sell your loot of his kind. Built by putting his stall up in the camp.
    public class DealerWindow : HubWindow
    {
        readonly Dealer dealer;

        public DealerWindow(Dealer dealer) => this.dealer = dealer;

        public override string Title => dealer != null ? dealer.Name : "Trader";
        public override string Speaker => dealer?.Name;
        public override string Speech => dealer?.Greeting;
        public override bool Wide => true;

        public override void Build(VisualElement body)
        {
            if (dealer == null)
            {
                body.Add(WindowParts.Hint("The stall is closed."));
                return;
            }

            SellPanel.Build(body, Ctx, dealer);
        }
    }
}
