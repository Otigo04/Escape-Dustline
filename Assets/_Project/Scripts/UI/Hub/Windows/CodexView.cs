using Dustline.Codex;
using Dustline.Enemies;
using Dustline.Loot;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The collection book on the Character screen: page tabs, the milestone bar with its Claim button and a tile for
    // every entry. Styled in Resources/UI/Codex.uss. Remembers the page while the window is rebuilt.
    public sealed class CodexView
    {
        string selected;

        public void Build(VisualElement body, HubContext ctx)
        {
            var style = Resources.Load<StyleSheet>("UI/Codex");
            if (style != null && !body.styleSheets.Contains(style))
                body.styleSheets.Add(style);

            CodexBook book = CodexTracker.Of(ctx.State);
            if (book == null || book.Catalog.Pages.Count == 0)
            {
                body.Add(WindowParts.Hint("The codex is empty."));
                return;
            }
            // what was bought or built since the last look
            book.Sweep(ctx.State);

            CodexPage page = book.Catalog.Page(selected) ?? FirstWaiting(book);
            selected = page.Id;

            var root = UiKit.Div("codex");
            PageFit.Fill(body, root, 96f, 150f);
            root.Add(Tabs(ctx, book, page));
            root.Add(Head(ctx, book, page));

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            DragScroll.Keep(scroll, "codex-" + page.Id);
            scroll.AddToClassList("codex-scroll");
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(scroll);
            // wrapping tiles need their own element, a wrapping contentContainer does not scroll
            var grid = UiKit.Div("codex-grid");
            foreach (CodexEntry entry in page.Entries)
                grid.Add(Tile(book, entry));
            scroll.Add(grid);
            root.Add(scroll);
            body.Add(root);
        }

        static CodexPage FirstWaiting(CodexBook book) => book.Catalog.Pages.Find(book.CanClaim) ?? book.Catalog.Pages[0];

        VisualElement Tabs(HubContext ctx, CodexBook book, CodexPage shown)
        {
            var row = UiKit.Div("codex-tabs");
            foreach (CodexPage p in book.Catalog.Pages)
            {
                CodexPage value = p;
                var tab = UiKit.Btn("", () => { selected = value.Id; ctx.Host.Rebuild(); }, "tab", "plain", "codex-tab");
                tab.name = "codex-page-" + value.Id;
                tab.EnableInClassList("selected", value == shown);
                tab.Add(UiKit.Text(value.Name, "codex-tab-name"));
                tab.Add(UiKit.Text($"{book.Count(value)} / {value.Entries.Count}", "codex-tab-count"));
                if (book.CanClaim(value))
                {
                    var dot = UiKit.Div("dot-badge", "codex-dot");
                    dot.pickingMode = PickingMode.Ignore;
                    tab.Add(dot);
                }
                row.Add(tab);
            }
            return row;
        }

        static VisualElement Head(HubContext ctx, CodexBook book, CodexPage page)
        {
            var head = UiKit.Div("codex-head");
            var progress = UiKit.Div("codex-progress");

            var track = UiKit.Div("bar-track", "codex-track");
            var fill = UiKit.Div("bar-fill", "xp");
            fill.style.width = Length.Percent(100f * book.Count(page) / page.Entries.Count);
            track.Add(fill);
            progress.Add(track);

            var marks = UiKit.Div("codex-marks");
            foreach (int percent in CodexBook.Milestones)
            {
                string reward = percent == 100 ? $"Title \"{page.Title}\"" : CodexBook.Coins(percent) + " coins";
                var mark = UiKit.Text($"{percent}%  {reward}", "codex-mark");
                mark.EnableInClassList("reached", book.Reached(page, percent));
                mark.EnableInClassList("claimed", book.Claimed(page, percent));
                marks.Add(mark);
            }
            progress.Add(marks);
            head.Add(progress);

            var claim = UiKit.Btn("Claim", () =>
            {
                CodexReward reward = book.Claim(page);
                if (!reward.Any)
                    return;
                if (reward.Coins > 0)
                    ctx.CoinBurst?.Invoke(reward.Coins);
                ctx.Toast(reward.Title != null ? $"New title: {reward.Title}" : $"+{reward.Coins} coins");
                ctx.Host.Rebuild();
            }, "btn-primary", "codex-claim");
            claim.name = "codex-claim";
            claim.SetEnabled(book.CanClaim(page));
            head.Add(claim);
            return head;
        }

        static VisualElement Tile(CodexBook book, CodexEntry entry)
        {
            bool found = book.Has(entry);
            var tile = UiKit.Div("codex-tile");
            tile.name = "codex-" + entry.Id;

            Sprite sprite = entry.Item != null ? entry.Item.Icon
                : UiKit.UiIcon(entry.Enemy.Rank == EnemyRank.Boss ? UiKit.BossIcon(entry.Enemy.name) : "raid_kills");
            var icon = UiKit.Icon(sprite, "codex-icon");
            tile.Add(icon);

            if (found)
                UiKit.Frame(tile, entry.Item != null ? entry.Item.Rarity : Rank(entry.Enemy.Rank));
            else
            {
                tile.AddToClassList("missing");
                // the shape alone, as a hint of what is out there
                icon.style.unityBackgroundImageTintColor = new Color(0.06f, 0.05f, 0.04f, 1f);
            }

            tile.Add(UiKit.Text(found ? entry.Name : "???", "codex-name"));
            return tile;
        }

        static Rarity Rank(EnemyRank rank) => rank == EnemyRank.Boss ? Rarity.Legendary : rank == EnemyRank.Raider ? Rarity.Rare : Rarity.Common;
    }
}
