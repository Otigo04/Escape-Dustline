using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Trading;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // A trader as in Tarkov: his goods and barter deals as a grid you pick from, and a Sell page for your loot. Buying puts
    // the goods straight into the storage. The post has a level, every level brings more and better goods.
    public class TraderWindow : HubWindow
    {
        readonly TraderStock stock;
        readonly Dealer dealer;
        readonly TradeView view = new TradeView();
        bool selling;

        public TraderWindow(TraderStock stock, Dealer dealer = null)
        {
            this.stock = stock;
            this.dealer = dealer ?? Dealers.For("trader_post");
        }

        public override string Title => stock != null ? stock.TraderName : "Trader";
        public override bool FullScreen => true;

        public override void Build(VisualElement body)
        {
            if (stock == null)
            {
                body.Add(WindowParts.Hint("The stall is closed."));
                return;
            }

            var head = UiKit.Div("trade-head");
            head.Add(UiKit.Text(stock.TraderName, "trade-name-big"));
            foreach (bool sell in new[] { false, true })
            {
                bool value = sell;
                var tab = UiKit.Btn(value ? "Sell" : "Buy", () => { selling = value; Ctx.Host.Rebuild(); }, "tab", "plain");
                tab.name = value ? "mode-sell" : "mode-buy";
                tab.EnableInClassList("selected", value == selling);
                head.Add(tab);
            }

            head.Add(UiKit.Div("spacer"));
            var money = UiKit.Div("shop-money");
            money.Add(UiKit.Icon(UiKit.UiIcon("ui_coin"), "price-icon"));
            money.Add(UiKit.Text(Ctx.State.Wallet.Coins.ToString(), "price-value"));
            head.Add(money);
            body.Add(head);

            if (selling)
            {
                view.BuildSell(body, Ctx, dealer);
                return;
            }

            int level = Ctx.State.Trader(stock.Id).level;
            body.Add(CreatePost(level));
            view.BuildBuy(body, Ctx, stock, level);
        }

        // Level of the post and the list of what the next one asks for.
        VisualElement CreatePost(int level)
        {
            var post = UiKit.Div("post");
            var badge = UiKit.Div("post-level");
            badge.Add(UiKit.Text(level.ToString(), "post-number"));
            badge.Add(UiKit.Text("LEVEL", "post-label"));
            post.Add(badge);

            TraderRank next = TraderService.Next(Ctx.State, stock);
            if (next == null)
            {
                post.Add(UiKit.Text("The post is as big as it gets. Everything is on the shelves.", "item-card-sub"));
                return post;
            }

            // the next job of the quest line: its name, what the trader says, and what he wants done
            var jobs = UiKit.Div("post-jobs");
            string title = string.IsNullOrEmpty(next.title) ? $"Level {level + 1}" : $"Level {level + 1}: {next.title}";
            jobs.Add(UiKit.Text(title, "post-title"));
            if (!string.IsNullOrEmpty(next.story))
                jobs.Add(UiKit.Text("\"" + next.story + "\"", "post-story"));
            var needs = UiKit.Div("post-needs");
            foreach (Quest quest in next.quests)
            {
                int done = TraderService.Done(Ctx.State, stock, quest);
                needs.Add(Need(quest.kind == QuestKind.HandIn ? quest.item : null, $"{TraderService.Describe(quest)}  {done}/{quest.count}", done >= quest.count));
            }
            foreach (Ingredient material in next.materials)
            {
                int have = Ctx.State.Storage.CountOf(material.item);
                needs.Add(Need(material.item, $"{System.Math.Min(have, material.count)}/{material.count}", have >= material.count));
            }
            jobs.Add(needs);
            post.Add(jobs);

            var side = UiKit.Div("post-side");
            side.Add(WindowParts.Price(next.coins, 0, Ctx.State.Wallet.Coins >= next.coins));
            var expand = UiKit.Btn($"Expand to {level + 1}", Expand, "btn-accent", "btn-small");
            expand.name = "expand-post";
            expand.SetEnabled(TraderService.CanExpand(Ctx.State, stock));
            side.Add(expand);
            post.Add(side);
            return post;
        }

        static VisualElement Need(Dustline.Loot.ItemDefinition item, string text, bool met)
        {
            var chip = UiKit.Div("need", "quest");
            chip.EnableInClassList("met", met);
            if (item != null)
                chip.Add(UiKit.ItemIcon(item, "need-icon"));
            chip.Add(UiKit.Text(text, "need-text"));
            return chip;
        }

        void Expand()
        {
            if (TraderService.Expand(Ctx.State, stock))
                Ctx.Toast($"Trader Post is now level {Ctx.State.Trader(stock.Id).level}. New goods!");
        }
    }
}
