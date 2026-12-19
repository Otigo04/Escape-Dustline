using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Trading;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // What a trader buys: the goods in storage that he takes, one card each, with Sell 1 and Sell all.
    // Used by the dealers' windows and by the Sell page of the Quartermaster.
    public static class SellPanel
    {
        public static void Build(VisualElement body, HubContext ctx, Dealer dealer)
        {
            int worth = Dealers.ValueOfAll(ctx.State, dealer);
            var top = UiKit.Div("sell-top");
            top.Add(UiKit.Text($"Buys {Dealers.Describe(dealer.Buys)}", "sell-title"));
            top.Add(UiKit.Div("spacer"));
            if (worth > 0)
            {
                var all = UiKit.Btn($"Sell everything  ({worth} c)", () =>
                {
                    int paid = Dealers.SellAll(ctx.State, dealer);
                    Paid(ctx, paid);
                }, "btn-accent", "btn-small");
                all.name = "sell-everything";
                top.Add(all);
            }

            body.Add(top);

            // one card per kind of item, however many stacks it lies in
            var counts = new Dictionary<ItemDefinition, int>();
            var order = new List<ItemDefinition>();
            foreach (ItemStack stack in ctx.State.Storage.Snapshot())
            {
                if (!Dealers.Accepts(dealer, stack.Item))
                    continue;

                if (!counts.ContainsKey(stack.Item))
                {
                    counts[stack.Item] = 0;
                    order.Add(stack.Item);
                }

                counts[stack.Item] += stack.Count;
            }

            if (order.Count == 0)
            {
                body.Add(WindowParts.Hint($"Nothing in your storage that I buy. Bring me {Dealers.Describe(dealer.Buys)}."));
                return;
            }

            order.Sort((a, b) => (b.SellValue * counts[b]).CompareTo(a.SellValue * counts[a]));
            var list = DragScroll.Carousel("sell-" + dealer.BuildingId);
            foreach (ItemDefinition item in order)
                list.Add(Card(ctx, dealer, item, counts[item]));
            body.Add(list);
            UiKit.PopChildren(list);
        }

        static VisualElement Card(HubContext ctx, Dealer dealer, ItemDefinition item, int owned)
        {
            var deal = UiKit.Div("deal");
            deal.Add(WindowParts.Price(item.SellValue));
            deal.Add(UiKit.Text($"own {owned}", "row-count"));

            var buttons = UiKit.Div("crate-buttons");
            var one = UiKit.Btn("Sell 1", () => Paid(ctx, Dealers.Sell(ctx.State, dealer, item, 1)), "btn-small", "btn-primary");
            one.name = "sell-" + item.Id;
            buttons.Add(one);
            if (owned > 1)
            {
                var all = UiKit.Btn($"All {owned}", () => Paid(ctx, Dealers.Sell(ctx.State, dealer, item, owned)), "btn-small", "btn-accent");
                all.name = "sell-all-" + item.Id;
                buttons.Add(all);
            }

            return WindowParts.ItemCard(item, WindowParts.StatsText(item), deal, buttons);
        }

        static void Paid(HubContext ctx, int coins)
        {
            if (coins > 0)
                ctx.CoinBurst?.Invoke(coins);
        }
    }
}
