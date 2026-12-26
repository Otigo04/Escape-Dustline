using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Trading;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // A trader as in Tarkov: his goods and barter deals as a grid you pick from, a Sell page for your loot and his Quests
    // (questline and main story, QuestsView). Buying puts the goods straight into the storage. The post has a level, every
    // level brings more and better goods.
    public class TraderWindow : HubWindow
    {
        public enum Mode { Buy, Sell, Quests }

        readonly TraderStock stock;
        readonly Dealer dealer;
        readonly TradeView view = new TradeView();
        readonly QuestsView quests;
        readonly CalmRebuild calm = new CalmRebuild();
        VisualElement page;
        Mode mode;

        public TraderWindow(TraderStock stock, Dealer dealer = null, Mode first = Mode.Buy, bool storyFirst = false)
        {
            this.stock = stock;
            this.dealer = dealer ?? Dealers.For("trader_post");
            mode = first;
            quests = new QuestsView(storyFirst);
        }

        public override string Title => stock != null ? stock.TraderName : "Trader";
        public override bool FullScreen => true;

        public override void OnOpen() => TraderShelves.Changed += OnGoods;

        public override void OnClose()
        {
            TraderShelves.Changed -= OnGoods;
            calm.Stop();
        }

        // The owner of the server has changed the goods while the player looks at them.
        void OnGoods()
        {
            if (page != null)
                calm.Run(page, () => Ctx.Host.Rebuild());
        }

        public override void Build(VisualElement body)
        {
            if (stock == null)
            {
                body.Add(WindowParts.Hint("The stall is closed."));
                return;
            }

            calm.Stop();
            page = body;
            var head = UiKit.Div("trade-head");
            var face = UiKit.Div("trade-face");
            face.style.display = Portraits.Apply(face, stock.TraderName) ? DisplayStyle.Flex : DisplayStyle.None;
            head.Add(face);
            head.Add(UiKit.Text(stock.TraderName, "trade-name-big"));
            Quests.QuestBook book = Quests.QuestRuntime.Current;
            foreach (Mode m in new[] { Mode.Buy, Mode.Sell, Mode.Quests })
            {
                Mode value = m;
                if (value == Mode.Quests && book == null)
                    continue;
                // the quests tab counts what waits: finished quests and deliveries here
                int waiting = value == Mode.Quests ? book.ReadyCount(stock.Id) + book.ReadyCount(Quests.QuestKinds.Mara) + book.DeliveriesTo(stock.Id).Count : 0;
                var tab = UiKit.Btn(waiting > 0 ? $"{value}  ({waiting})" : value.ToString(), () => { mode = value; Ctx.Host.Rebuild(); }, "tab", "plain");
                tab.name = "mode-" + value.ToString().ToLowerInvariant();
                tab.EnableInClassList("selected", value == mode);
                head.Add(tab);
            }

            head.Add(UiKit.Div("spacer"));
            if (mode == Mode.Buy)
            {
                // back to the trader's level and what he wants for the next one (the side panel while nothing is picked)
                var rank = UiKit.Btn("Level " + Ctx.State.Trader(stock.Id).level, () => { view.ClearChoice(); Ctx.Host.Rebuild(); }, "tab", "plain", "trade-rank");
                rank.name = "trade-rank";
                rank.EnableInClassList("selected", !view.HasChoice);
                head.Add(rank);
                head.Add(RestockClock());
            }
            var money = UiKit.Div("shop-money");
            money.Add(UiKit.Icon(UiKit.UiIcon("ui_coin"), "price-icon"));
            money.Add(UiKit.Text(Ctx.State.Wallet.Coins.ToString(), "price-value"));
            head.Add(money);
            body.Add(head);

            if (mode == Mode.Sell)
            {
                view.BuildSell(body, Ctx, dealer);
                return;
            }

            if (mode == Mode.Quests)
            {
                quests.Build(body, Ctx, stock, book);
                return;
            }

            int level = Ctx.State.Trader(stock.Id).level;
            view.BuildBuy(body, Ctx, stock, level, CreatePost(level));
        }

        // Counts down to the moment the shelves are full again, then shows them.
        VisualElement RestockClock()
        {
            var clock = UiKit.Text("Restock in " + TraderRestock.Countdown(stock.Id), "trade-restock");
            clock.name = "trade-restock";
            long before = TraderRestock.SecondsLeft(stock.Id);
            clock.schedule.Execute(() =>
            {
                long left = TraderRestock.SecondsLeft(stock.Id);
                clock.text = "Restock in " + TraderRestock.Countdown(stock.Id);
                bool full = left > before;
                before = left;
                if (full)
                    Ctx.Host.Rebuild();
            }).Every(1000);
            return clock;
        }

        // The level of the post, what the next one asks for and what the trader says about it: fills the side panel while
        // nothing is picked, so the goods have the whole height of the window.
        VisualElement CreatePost(int level)
        {
            var post = UiKit.Div("post-page");
            TraderRank next = TraderService.Next(Ctx.State, stock);
            if (next == null)
            {
                post.Add(UiKit.Text($"Level {level}", "trade-title"));
                post.Add(UiKit.Text("The post is as big as it gets. Everything is on the shelves.", "post-story"));
                return post;
            }

            post.Add(UiKit.Text(string.IsNullOrEmpty(next.title) ? $"Level {level + 1}" : $"Level {level + 1}: {next.title}", "trade-title"));
            if (!string.IsNullOrEmpty(next.story))
                post.Add(UiKit.Text("\"" + next.story + "\"", "post-story"));

            var needs = UiKit.Div("post-list");
            int minLevel = TraderService.RequiredLevel(Ctx.State, stock);
            if (minLevel > 1)
                needs.Add(Need(null, "ui_lock", $"Requires level {minLevel}", TraderService.LevelMet(Ctx.State, stock)));
            foreach (Quest quest in next.quests)
            {
                int done = TraderService.Done(Ctx.State, stock, quest);
                needs.Add(Need(quest.kind == QuestKind.HandIn ? quest.item : null, QuestIcon(quest), $"{TraderService.Describe(quest)}  {done}/{quest.count}", done >= quest.count, quest.count));
            }
            foreach (Ingredient material in next.materials)
            {
                int have = Ctx.State.CountOwned(material.item);
                needs.Add(Need(material.item, null, $"{material.item.DisplayName}  {System.Math.Min(have, material.count)}/{material.count}", have >= material.count, material.count));
            }
            post.Add(needs);

            var pay = UiKit.Div("post-pay");
            pay.Add(WindowParts.Price(next.coins, 0, Ctx.State.Wallet.Coins >= next.coins));
            var expand = UiKit.Btn($"Expand to {level + 1}", Expand, "btn-accent", "btn-small");
            expand.name = "expand-post";
            expand.SetEnabled(TraderService.CanExpand(Ctx.State, stock));
            pay.Add(expand);
            post.Add(pay);
            return post;
        }

        // the picture of a job: the goods to hand in, else a symbol for the kind of job
        static string QuestIcon(Quest quest)
        {
            switch (quest.kind)
            {
                case QuestKind.Extract: return "quest_extract";
                case QuestKind.SearchCrates:
                case QuestKind.SearchBodies: return "quest_search";
                case QuestKind.DefeatEnemies:
                case QuestKind.DefeatRaiders: return "quest_kill";
                case QuestKind.DefeatBoss: return "quest_boss";
                case QuestKind.LootValue: return "ui_coin";
                case QuestKind.ThrowGrenades: return "act_deploy";
                default: return "quest_handin";
            }
        }

        VisualElement Need(Dustline.Loot.ItemDefinition item, string questIcon, string text, bool met, int count = 0)
        {
            var chip = UiKit.Div("need", "quest");
            chip.EnableInClassList("met", met);
            if (item != null)
                chip.Add(UiKit.ItemIcon(item, "need-icon"));
            else if (questIcon != null)
                chip.Add(UiKit.Icon(UiKit.UiIcon(questIcon), "need-icon"));
            chip.Add(UiKit.Text(text, "need-text"));
            ItemInfoCard.Opens(chip, Ctx, item, count);
            return chip;
        }

        void Expand()
        {
            if (TraderService.Expand(Ctx.State, stock))
                Ctx.Toast($"Trader Post is now level {Ctx.State.Trader(stock.Id).level}. New goods!");
        }
    }
}
