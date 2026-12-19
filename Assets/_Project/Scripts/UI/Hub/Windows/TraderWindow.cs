using System.Collections.Generic;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Trading;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // A trader's stall: the post has a level, every level brings more and better goods.
    // On top what the next level takes, below the goods, sorted by kind and swiped sideways.
    public class TraderWindow : HubWindow
    {
        enum Kind { All, Weapons, Ammo, Supplies, Gear }

        readonly TraderStock stock;
        Kind kind = Kind.All;
        bool selling;

        public TraderWindow(TraderStock stock) => this.stock = stock;

        public override string Title => stock != null ? stock.TraderName : "Trader";
        public override bool Wide => true;

        public override void Build(VisualElement body)
        {
            if (stock == null)
            {
                body.Add(WindowParts.Hint("The stall is closed."));
                return;
            }

            var modes = UiKit.Div("tabs");
            foreach (bool sell in new[] { false, true })
            {
                bool value = sell;
                var tab = UiKit.Btn(value ? "Sell" : "Buy", () => { selling = value; Ctx.Host.Rebuild(); }, "tab", "plain");
                tab.name = value ? "mode-sell" : "mode-buy";
                tab.EnableInClassList("selected", value == selling);
                modes.Add(tab);
            }

            body.Add(modes);
            if (selling)
            {
                SellPanel.Build(body, Ctx, Dealers.For("trader_post"));
                return;
            }

            int level = Ctx.State.Trader(stock.Id).level;
            body.Add(CreatePost(level));

            var tabs = UiKit.Div("tabs");
            foreach (Kind value in System.Enum.GetValues(typeof(Kind)))
            {
                Kind wanted = value;
                var tab = UiKit.Btn(wanted.ToString(), () => { kind = wanted; Ctx.Host.Rebuild(); }, "tab", "plain");
                tab.EnableInClassList("selected", wanted == kind);
                tabs.Add(tab);
            }
            body.Add(tabs);

            var list = DragScroll.Carousel("trader-" + kind);
            foreach (ItemDefinition item in stock.Items)
            {
                if (item != null && (kind == Kind.All || KindOf(item) == kind))
                    list.Add(CreateCard(item, stock.LevelOf(item), level));
            }

            body.Add(list);
            UiKit.PopChildren(list);
        }

        static Kind KindOf(ItemDefinition item)
        {
            if (item.EquipSlot == EquipSlot.Weapon)
                return Kind.Weapons;
            if (item.Category == ItemCategory.Ammo)
                return Kind.Ammo;
            return item.EquipSlot != EquipSlot.None ? Kind.Gear : Kind.Supplies;
        }

        // Ammunition is sold by the box.
        static int Bundle(ItemDefinition item) => item.Category == ItemCategory.Ammo ? 20 : 1;

        VisualElement CreateCard(ItemDefinition item, int needed, int level)
        {
            if (needed > level)
            {
                var locked = WindowParts.ItemCard(item, WindowParts.StatsText(item), WindowParts.Tag($"Level {needed}", "tag-locked"));
                locked.AddToClassList("locked");
                return locked;
            }

            int bundle = Bundle(item);
            int price = item.BuyPrice * bundle;
            bool affordable = Ctx.State.Wallet.CanAfford(Currency.Coins, price);
            var buy = UiKit.Btn(bundle > 1 ? $"Buy {bundle}" : "Buy", () => Buy(item), "btn-primary");
            buy.name = "buy-" + item.Id;
            buy.SetEnabled(affordable);
            var deal = UiKit.Div("deal");
            deal.Add(WindowParts.Price(price, 0, affordable));
            deal.Add(UiKit.Text($"own {Ctx.State.Storage.CountOf(item)}", "row-count"));
            return WindowParts.ItemCard(item, WindowParts.StatsText(item), deal, buy);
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
            post.Add(needs);

            var side = UiKit.Div("post-side");
            side.Add(WindowParts.Price(next.coins, 0, Ctx.State.Wallet.Coins >= next.coins));
            var expand = UiKit.Btn($"Expand to {level + 1}", Expand, "btn-accent", "btn-small");
            expand.name = "expand-post";
            expand.SetEnabled(TraderService.CanExpand(Ctx.State, stock));
            side.Add(expand);
            post.Add(side);
            return post;
        }

        static VisualElement Need(ItemDefinition item, string text, bool met)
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

        void Buy(ItemDefinition item)
        {
            if (stock.LevelOf(item) > Ctx.State.Trader(stock.Id).level)
                return;

            TradeResult result = TradeService.Buy(Ctx.State, item, Bundle(item));
            Ctx.Toast(result == TradeResult.Ok ? $"Bought {item.DisplayName}" : TradeService.Describe(result));
        }
    }
}
