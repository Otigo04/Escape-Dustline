using System;
using Dustline.Achievements;
using Dustline.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The achievements on the Character screen: a tab for every group, "Claim all", and a card for every achievement with its
    // tiers, the way to the next one and the reward. Styled in Resources/UI/Achievements.uss. Remembers the group while the
    // window is rebuilt.
    public sealed class AchievementsView
    {
        static readonly string[] TierClasses = { "bronze", "silver", "gold" };

        AchievementGroup? selected;

        // The line on the raid result, if the raid reached something.
        public static void AddNews(VisualElement middle)
        {
            string news = AchievementTracker.TakeNews(GameSession.Current);
            if (news != null)
                middle.Add(UiKit.Text(news, "result-quests"));
        }

        public void Build(VisualElement body, HubContext ctx)
        {
            ProfileWindow.AddStyle(body, "UI/Achievements");
            var book = new AchievementBook(ctx.State);
            AchievementGroup group = selected ?? FirstWaiting(book);
            selected = group;

            var root = UiKit.Div("achievements");
            PageFit.Fill(body, root, 96f, 150f);
            root.Add(Tabs(ctx, book, group));

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            DragScroll.Keep(scroll, "achievements-" + group);
            scroll.AddToClassList("achievement-scroll");
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(scroll);
            // wrapping cards need their own element, a wrapping contentContainer does not scroll
            var grid = UiKit.Div("achievement-grid");
            foreach (Achievement a in AchievementList.In(group))
                grid.Add(Card(ctx, book, a));
            scroll.Add(grid);
            root.Add(scroll);
            body.Add(root);
        }

        static AchievementGroup FirstWaiting(AchievementBook book)
        {
            foreach (AchievementGroup group in Enum.GetValues(typeof(AchievementGroup)))
                if (book.Waiting(group) > 0)
                    return group;
            return AchievementGroup.Raids;
        }

        VisualElement Tabs(HubContext ctx, AchievementBook book, AchievementGroup shown)
        {
            var row = UiKit.Div("achievement-tabs");
            foreach (AchievementGroup g in Enum.GetValues(typeof(AchievementGroup)))
            {
                AchievementGroup value = g;
                int reached = 0, all = 0;
                foreach (Achievement a in AchievementList.In(value))
                {
                    reached += book.Reached(a);
                    all += a.Tiers;
                }
                var tab = UiKit.Btn("", () => { selected = value; ctx.Host.Rebuild(); }, "tab", "plain", "achievement-tab");
                tab.name = "achievement-group-" + value.ToString().ToLowerInvariant();
                tab.EnableInClassList("selected", value == shown);
                tab.Add(UiKit.Text(value.ToString(), "achievement-tab-name"));
                tab.Add(UiKit.Text($"{reached} / {all}", "achievement-tab-count"));
                if (book.Waiting(value) > 0)
                    UiKit.AddDot(tab, "achievement-dot");
                row.Add(tab);
            }

            var claimAll = UiKit.Btn("Claim all", () => Claim(ctx, AchievementList.All), "btn-small", "btn-primary", "achievement-claim-all");
            claimAll.name = "achievement-claim-all";
            claimAll.SetEnabled(book.Waiting() > 0);
            row.Add(claimAll);
            return row;
        }

        static VisualElement Card(HubContext ctx, AchievementBook book, Achievement a)
        {
            AchievementReward ready = book.Ready(a);
            int reached = book.Reached(a), open = book.Open(a), value = book.Value(a);
            bool finished = open >= a.Tiers;
            // paid tiers are over: the card shows the one to claim or to work on
            int tier = Mathf.Min(open, a.Tiers - 1);

            var card = UiKit.Div("achievement-card");
            card.name = "achievement-" + a.Id;
            card.EnableInClassList("ready", ready.Any);
            card.EnableInClassList("finished", finished);
            card.Add(UiKit.Icon(UiKit.UiIcon(a.Icon), "achievement-icon"));

            var info = UiKit.Div("achievement-info");
            var top = UiKit.Div("achievement-top");
            top.Add(UiKit.Text(a.Name, "achievement-name"));
            for (int i = 0; i < a.Tiers; i++)
            {
                var medal = UiKit.Div("achievement-medal");
                medal.EnableInClassList(TierClasses[i], i < reached);
                top.Add(medal);
            }
            info.Add(top);
            info.Add(UiKit.Text(a.Describe(tier), "achievement-text"));

            var way = UiKit.Div("achievement-way");
            var track = UiKit.Div("bar-track", "achievement-track");
            var fill = UiKit.Div("bar-fill");
            fill.EnableInClassList("xp", !ready.Any && !finished);
            fill.style.width = Length.Percent(100f * Mathf.Clamp01(value / (float)a.Goals[tier]));
            track.Add(fill);
            way.Add(track);
            way.Add(UiKit.Text($"{ProfileWindow.Short(Mathf.Min(value, a.Goals[tier]))} / {ProfileWindow.Short(a.Goals[tier])}", "achievement-count"));
            info.Add(way);
            card.Add(info);

            var side = UiKit.Div("achievement-side");
            if (finished)
                side.Add(UiKit.Icon(UiKit.UiIcon("ui_check"), "achievement-check"));
            else
            {
                int coins = ready.Any ? ready.Coins : a.Coins(tier), crystals = ready.Any ? ready.Crystals : a.CrystalsAt(tier);
                var reward = UiKit.Div("achievement-reward");
                reward.Add(UiKit.Icon(UiKit.UiIcon("ui_coin"), "achievement-reward-icon"));
                reward.Add(UiKit.Text(coins.ToString(), "achievement-reward-text"));
                if (crystals > 0)
                {
                    reward.Add(UiKit.Icon(UiKit.UiIcon("ui_crystal"), "achievement-reward-icon"));
                    reward.Add(UiKit.Text(crystals.ToString(), "achievement-reward-text"));
                }
                side.Add(reward);
                if (ready.Any)
                {
                    var claim = UiKit.Btn("Claim", () => Claim(ctx, a), "btn-small", "btn-primary", "plain", "achievement-claim");
                    claim.name = "achievement-claim-" + a.Id;
                    side.Add(claim);
                }
            }
            card.Add(side);
            return card;
        }

        static void Claim(HubContext ctx, params Achievement[] list)
        {
            AchievementReward reward = new AchievementBook(ctx.State).Claim(list);
            if (!reward.Any)
                return;
            // written right away, like everything that pays
            GameSession.SaveNow();
            ctx.CoinBurst?.Invoke(reward.Coins);
            ctx.Toast(reward.Crystals > 0 ? $"+{reward.Coins} coins, +{reward.Crystals} crystals" : $"+{reward.Coins} coins");
            ctx.Host.Rebuild();
        }
    }
}
