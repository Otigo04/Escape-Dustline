using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Quests;
using Dustline.Trading;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Quests, two places, one view (questline masterplan). The Quests page of a trader: his quests on the
    // left (narrow), the picked quest as the main part of the page on the right with what he says, the objectives with their progress, the reward and the
    // buttons that move it on (accept, turn in, pick an option, deliver, a new crate, give up). The journal on the
    // Character screen: the open quests of every giver, the same right side. The list is grouped by map, what can be done now on
    // top, then the stories that start next and those on hold, the finished ones folded away. Every quest shows
    // the face of its giver, the story it belongs to (Storyline) and how far that is. Two filters: the map and the kind of work.
    // A chip switches to Mara's main story in both. Styled in Resources/UI/Quests.uss, every row has a fixed height so a
    // claim never moves the list. Remembers what is picked while the window is rebuilt.
    public sealed class QuestsView
    {
        string selected;
        bool story;
        // the journal (all givers) instead of one trader's page
        readonly bool journal;
        // the reply of the option just picked, shown until something else is picked
        string reply;
        // the quest whose Abandon button was tapped once
        string abandonArmed;
        // the list was moved to the picked quest once (opened at a quest further down); rebuilds keep the swiped place
        bool revealed;
        // quests that were new when this view first showed them: they keep their NEW while the window is open
        readonly HashSet<string> fresh = new HashSet<string>();

        public QuestsView(bool storyFirst = false) => story = storyFirst;

        QuestsView(bool story, bool journal, string questId)
        {
            this.story = story;
            this.journal = journal;
            selected = questId;
        }

        // The journal, at one quest (null: the one that needs the player most) or on the main story.
        public static QuestsView Journal(string questId = null, bool story = false) => new QuestsView(story, true, questId);

        public void Build(VisualElement body, HubContext ctx, TraderStock stock, QuestBook book)
        {
            var style = Resources.Load<StyleSheet>("UI/Quests");
            if (style != null && !body.styleSheets.Contains(style))
                body.styleSheets.Add(style);

            if (book == null)
            {
                body.Add(WindowParts.Hint("No quests right now."));
                return;
            }
            if (!journal && stock == null)
                story = true;

            string giver = story ? QuestKinds.Mara : journal ? null : stock.Id;
            // what can be done now, map by map; on one map what is ready first, then running, then new
            var quests = new List<QuestDef>();
            foreach (QuestStatus status in new[] { QuestStatus.Ready, QuestStatus.Active, QuestStatus.Available })
                quests.AddRange(book.Journal(status).FindAll(q => giver == null || q.giver == giver));
            List<QuestDef> done = book.Journal(QuestStatus.Done).FindAll(q => giver == null || q.giver == giver);
            // the journal: which stories start next. One person: what he has for you after the open quests
            List<QuestDef> next = giver == null ? book.Teaser() : new List<QuestDef>();
            QuestDef upcoming = giver != null ? book.Upcoming(giver) : null;
            if (upcoming != null)
                next.Add(upcoming);
            // stories that wait for a level, a rank or somebody else, one line each and only a few
            List<QuestDef> paused = book.Paused(giver).FindAll(q => !next.Contains(q));
            // the filter offers only maps there is something on; the rest of the page follows it
            var maps = Maps(quests, done);
            if (mapFilter != null && !maps.Contains(mapFilter))
                mapFilter = null;
            bool anyOpen = quests.Count > 0;
            quests = quests.FindAll(Passes);
            done = done.FindAll(Passes);
            next = next.FindAll(Passes);
            paused = paused.FindAll(Passes);
            if (paused.Count > MaxPaused)
                paused.RemoveRange(MaxPaused, paused.Count - MaxPaused);
            List<QuestDef> deliveries = story || journal ? new List<QuestDef>() : book.DeliveriesTo(stock.Id);
            foreach (QuestDef q in quests)
                if (book.IsNew(q))
                    fresh.Add(q.id);
            QuestDef pick = book.Def(selected);
            if (pick == null || (!quests.Contains(pick) && !deliveries.Contains(pick) && !done.Contains(pick) && !next.Contains(pick) && !paused.Contains(pick)))
                pick = FirstOpen(book, deliveries.Count > 0 ? deliveries : quests.Count > 0 ? quests : next);
            selected = pick?.id;

            var root = UiKit.Div("trade", "quests");
            FitHeight(body, root);
            var list = new ScrollView(ScrollViewMode.Vertical);
            // picking a quest rebuilds the window: the list stays where it was scrolled to (one place per page)
            DragScroll.Keep(list, "quest-list-" + (journal ? "journal" : stock.Id) + (story ? "-story" : ""));
            list.AddToClassList("trade-list");
            list.AddToClassList("quest-list");
            list.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            list.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            list.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(list);
            TradeView.ScrollBar(list);

            list.Add(Chips(ctx, stock, book));
            list.Add(Filters(ctx, maps));
            if (deliveries.Count > 0)
            {
                list.Add(UiKit.Text("Deliveries for you", "quest-chapter"));
                foreach (QuestDef q in deliveries)
                    list.Add(Card(ctx, book, q, true));
            }

            foreach (string map in Maps(quests))
            {
                list.Add(UiKit.Text(QuestLines.MapTitle(map), "quest-chapter"));
                foreach (QuestDef q in quests)
                    if (QuestLines.MapOf(q) == map)
                        list.Add(Card(ctx, book, q, false));
            }
            if (quests.Count == 0 && deliveries.Count == 0)
                list.Add(WindowParts.Hint(anyOpen ? "No open quest fits the filter." : story ? "Mara has nothing for you right now."
                    : journal ? "No open quests right now." : "Nothing for you right now. Work on your open quests first."));

            if (next.Count > 0)
            {
                list.Add(UiKit.Text(giver == null ? "When only one quest is left:" : "Comes next", "quest-chapter", "quest-next"));
                foreach (QuestDef q in next)
                    list.Add(Card(ctx, book, q, false));
            }
            if (paused.Count > 0)
            {
                list.Add(UiKit.Text("Stories on hold", "quest-chapter", "quest-next"));
                foreach (QuestDef q in paused)
                    list.Add(Card(ctx, book, q, false));
            }
            AddDone(list, ctx, book, done);
            root.Add(list);
            RevealPick(list, pick);

            var side = UiKit.Div("trade-side", "quest-side");
            if (pick == null)
                side.Add(UiKit.Text("Pick a quest.", "gv-hint"));
            else
                Details(side, ctx, stock, book, pick, deliveries.Contains(pick));
            root.Add(side);
            body.Add(root);

            // looked at: they stop counting as new on the HUD (the cards keep their NEW while this window is open)
            book.MarkSeen(quests);
        }

        // ----- filter and groups -----

        const int MaxPaused = 3;

        // null = every map; "" = work in the camp or on any map
        string mapFilter;
        QuestSort sortFilter = QuestSort.None;
        // the row of choices that is open below the two filter buttons
        enum Picking { Nothing, Map, Kind }
        Picking picking;
        // the finished quests: folded away, then one line per map, then the quests of that map
        bool doneOpen;
        string doneMap;

        bool Passes(QuestDef q) =>
            (mapFilter == null || QuestLines.MapOf(q) == mapFilter) && (sortFilter == QuestSort.None || (QuestLines.SortOf(q) & sortFilter) != 0);

        // The maps of these quests in the order they open, "" (any map) last.
        static List<string> Maps(params List<QuestDef>[] lists)
        {
            var maps = new List<string>();
            foreach (List<QuestDef> quests in lists)
                foreach (QuestDef q in quests)
                    if (!maps.Contains(QuestLines.MapOf(q)))
                        maps.Add(QuestLines.MapOf(q));
            maps.Sort((a, b) => QuestLines.MapIndex(a).CompareTo(QuestLines.MapIndex(b)));
            return maps;
        }

        // Two buttons, map and kind. A tap opens the choices below, a second one closes them.
        VisualElement Filters(HubContext ctx, List<string> maps)
        {
            var box = UiKit.Div("quest-filters");
            var row = UiKit.Div("quest-filter-row");
            row.Add(FilterButton(ctx, Picking.Map, mapFilter == null ? "All maps" : QuestLines.MapShort(mapFilter), mapFilter != null));
            row.Add(FilterButton(ctx, Picking.Kind, QuestLines.SortTitle(sortFilter), sortFilter != QuestSort.None));
            box.Add(row);
            if (picking == Picking.Nothing)
                return box;

            var choices = UiKit.Div("quest-filter-choices");
            if (picking == Picking.Map)
            {
                choices.Add(FilterChoice(ctx, "All maps", mapFilter == null, () => mapFilter = null));
                foreach (string map in maps)
                {
                    string value = map;
                    choices.Add(FilterChoice(ctx, QuestLines.MapShort(map), mapFilter == map, () => mapFilter = value));
                }
            }
            else
                foreach (QuestSort sort in new[] { QuestSort.None, QuestSort.Bring, QuestSort.Fight, QuestSort.Explore })
                {
                    QuestSort value = sort;
                    choices.Add(FilterChoice(ctx, QuestLines.SortTitle(sort), sortFilter == sort, () => sortFilter = value));
                }
            box.Add(choices);
            return box;
        }

        VisualElement FilterButton(HubContext ctx, Picking what, string text, bool active)
        {
            var button = UiKit.Btn(text, () =>
            {
                picking = picking == what ? Picking.Nothing : what;
                ctx.Host.Rebuild();
            }, "tab", "plain", "quest-filter");
            button.name = "quest-filter-" + what.ToString().ToLowerInvariant();
            button.EnableInClassList("selected", active || picking == what);
            return button;
        }

        VisualElement FilterChoice(HubContext ctx, string text, bool selected, System.Action choose)
        {
            var button = UiKit.Btn(text, () =>
            {
                choose();
                picking = Picking.Nothing;
                ctx.Host.Rebuild();
            }, "tab", "plain", "quest-filter-choice");
            button.EnableInClassList("selected", selected);
            return button;
        }

        void AddDone(ScrollView list, HubContext ctx, QuestBook book, List<QuestDef> done)
        {
            if (done.Count == 0)
                return;
            list.Add(Fold(ctx, "quest-done", $"Completed  ({done.Count})", doneOpen, () => doneOpen = !doneOpen));
            if (!doneOpen)
                return;
            foreach (string map in Maps(done))
            {
                string value = map;
                List<QuestDef> here = done.FindAll(q => QuestLines.MapOf(q) == value);
                VisualElement fold = Fold(ctx, "quest-done-" + map, $"{QuestLines.MapTitle(map)}  ({here.Count})", doneMap == map, () => doneMap = doneMap == value ? null : value);
                fold.AddToClassList("quest-fold-map");
                list.Add(fold);
                if (doneMap != map)
                    continue;
                foreach (QuestDef q in here)
                    list.Add(Card(ctx, book, q, false));
            }
        }

        // A line that opens and closes what is below it.
        static VisualElement Fold(HubContext ctx, string name, string text, bool open, System.Action toggle)
        {
            var fold = UiKit.Div("quest-fold");
            fold.name = name;
            fold.Add(UiKit.Text(open ? "-" : "+", "quest-fold-sign"));
            fold.Add(UiKit.Text(text, "quest-fold-text"));
            Audio.UiSounds.Taps(fold);
            fold.RegisterCallback<ClickEvent>(e =>
            {
                toggle();
                ctx.Host.Rebuild();
            });
            return fold;
        }

        // The page is as tall as the window has room for, so a long list scrolls instead of the window shrinking the
        // whole page (ModalHost scales content that is too tall). Above it: the trader's head or the Character tabs.
        void FitHeight(VisualElement body, VisualElement root)
        {
            PageFit.Fill(body, root, journal ? JournalTop : TraderTop, journal ? 150f : 60f);
        }

        // what sits above the page: the Character tabs, the trader's head (with margins)
        const float JournalTop = 96f;
        const float TraderTop = 128f;

        // The first time a page shows, the picked card is scrolled into view (the journal opened at a quest far down).
        // After that the list keeps the place the player scrolled to (ModalHost restores it on every rebuild).
        void RevealPick(ScrollView list, QuestDef pick)
        {
            if (revealed || pick == null)
                return;
            revealed = true;
            var card = list.Q("quest-" + pick.id);
            if (card == null)
                return;

            void Reveal(GeometryChangedEvent e)
            {
                list.contentContainer.UnregisterCallback<GeometryChangedEvent>(Reveal);
                // a frame later, once the page has its final height (FitHeight)
                list.schedule.Execute(() =>
                {
                    if (card.panel != null && !list.contentViewport.worldBound.Contains(card.worldBound.center))
                        list.ScrollTo(card);
                }).StartingIn(30);
            }

            list.contentContainer.RegisterCallback<GeometryChangedEvent>(Reveal);
        }

        // The quest that needs the player most: ready, then running, then new.
        static QuestDef FirstOpen(QuestBook book, List<QuestDef> quests)
        {
            foreach (QuestStatus want in new[] { QuestStatus.Ready, QuestStatus.Active, QuestStatus.Available })
                foreach (QuestDef q in quests)
                    if (book.Status(q) == want)
                        return q;
            return quests.Count > 0 ? quests[0] : null;
        }

        VisualElement Chips(HubContext ctx, TraderStock stock, QuestBook book)
        {
            var row = UiKit.Div("quest-chips");
            foreach (bool storyChip in new[] { false, true })
            {
                bool value = storyChip;
                int ready = value ? book.ReadyCount(QuestKinds.Mara) : journal ? book.ReadyCount() : book.ReadyCount(stock.Id);
                string label = value ? "Main story" : journal ? "Open quests" : stock.TraderName;
                var chip = UiKit.Btn(ready > 0 ? $"{label}  ({ready})" : label, () =>
                {
                    story = value;
                    selected = null;
                    reply = null;
                    revealed = false;
                    ctx.Host.Rebuild();
                }, "tab", "plain", "quest-chip");
                chip.name = value ? "quests-story" : journal ? "quests-open" : "quests-trader";
                chip.EnableInClassList("selected", value == story);
                row.Add(chip);
            }

            if (book.Save.titles.Count > 0)
                row.Add(UiKit.Text("Title: " + book.Save.titles[book.Save.titles.Count - 1], "quest-title-badge"));
            return row;
        }

        VisualElement Card(HubContext ctx, QuestBook book, QuestDef q, bool delivery)
        {
            QuestStatus status = book.Status(q);
            var card = UiKit.Div("quest-card", "status-" + status.ToString().ToLowerInvariant());
            card.name = "quest-" + q.id;
            card.EnableInClassList("selected", q.id == selected);
            // whose quest it is; the small sign on the picture says how it stands
            var who = UiKit.Div("quest-who");
            who.Add(Portraits.Round(q.giver, 84f));
            var mark = UiKit.Div("quest-mark");
            mark.Add(UiKit.Text(Mark(status), "quest-mark-text"));
            who.Add(mark);
            card.Add(who);

            var text = UiKit.Div("quest-card-text");
            text.Add(UiKit.Text(q.name, "quest-card-name"));
            text.Add(UiKit.Text(delivery ? $"From {From(q)}" : SubLine(book, q, status), "quest-card-sub"));
            // done ones are many and all alike
            if (status != QuestStatus.Done && LineRow(book, q) is VisualElement line)
                text.Add(line);
            card.Add(text);

            string badge = status == QuestStatus.Ready ? "READY" : status == QuestStatus.Available && fresh.Contains(q.id) ? "NEW" : book.IsTracked(q.id) ? "TRACKED" : null;
            if (badge != null)
                card.Add(UiKit.Text(badge, "quest-badge", "badge-" + badge.ToLowerInvariant()));

            Audio.UiSounds.Taps(card);
            card.RegisterCallback<ClickEvent>(e =>
            {
                selected = q.id;
                reply = null;
                abandonArmed = null;
                ctx.Host.Rebuild();
            });
            return card;
        }

        static string From(QuestDef q) => q.IsStory ? "Mara" : "the " + QuestKinds.GiverName(q.giver);

        // The name of the story and a dot per quest of it: done, this one, still to come. Null for a quest on its own.
        static VisualElement LineRow(QuestBook book, QuestDef q)
        {
            Storyline line = book.LineOf(q.id);
            if (line == null || line.quests.Count < 2)
                return null;
            var row = UiKit.Div("quest-line");
            row.Add(UiKit.Text(line.name, "quest-line-name"));
            var dots = UiKit.Div("quest-dots");
            foreach (string id in line.quests)
            {
                var dot = UiKit.Div("quest-dot");
                dot.EnableInClassList("done", book.IsDone(id));
                dot.EnableInClassList("here", id == q.id);
                dots.Add(dot);
            }
            row.Add(dots);
            return row;
        }

        static string Mark(QuestStatus status)
        {
            switch (status)
            {
                case QuestStatus.Done: return "+";
                case QuestStatus.Ready: return "!";
                case QuestStatus.Locked: return "-";
                case QuestStatus.Available: return "?";
                default: return ">";
            }
        }

        // the first open objective with its count, or why it is locked
        static string SubLine(QuestBook book, QuestDef q, QuestStatus status)
        {
            // what a story waits for, or the map a new one leads to
            if (status == QuestStatus.Locked)
                return book.LineOf(q.id) is Storyline line && book.IsStarted(line) ? book.PauseText(q) : book.WaitsFor(q) ?? QuestLines.MapShort(QuestLines.MapOf(q));
            if (status == QuestStatus.Done)
                return "Done";
            if (status == QuestStatus.Ready)
                return "Done: turn it in";
            if (status == QuestStatus.Available)
                return string.IsNullOrEmpty(q.type) ? "New" : Kind(q.type);
            SavedQuest saved = book.Save.Find(q.id);
            if (q.choices.Count > 0 && (saved == null || string.IsNullOrEmpty(saved.choice)))
                return "Make your choice";
            List<QuestObjective> list = book.Objectives(q);
            for (int i = 0; i < list.Count; i++)
            {
                int done = book.Progress(q, i);
                if (done < list[i].count)
                    return $"{QuestText.Objective(list[i], book.Pack, book.World.ItemName)}  {done}/{list[i].count}";
            }
            return "";
        }

        static string Kind(string type)
        {
            switch (type)
            {
                case "HANDIN": return "Hand in goods";
                case "FETCH": return "Find and bring back";
                case "KILL": return "Hunt";
                case "BOSS": return "Boss";
                case "VISIT": return "Scout";
                case "PLACE": return "Drop off";
                case "STREAK": return "Raids in a row";
                case "CHOICE": return "A decision";
                case "DIALOG": return "Talk";
                case "SEARCH": return "Search";
                default: return "Several tasks";
            }
        }

        // ----- the picked quest -----

        void Details(VisualElement side, HubContext ctx, TraderStock stock, QuestBook book, QuestDef q, bool delivery)
        {
            QuestStatus status = book.Status(q);
            var top = UiKit.Div("quest-head");
            top.Add(Portraits.Round(q.giver, 148f));
            var titles = UiKit.Div("quest-head-text");
            var head = UiKit.Text(q.name, "trade-title", "quest-name");
            head.name = "quest-name";
            titles.Add(head);
            string where = q.maps.Count > 0 ? "  ·  " + QuestText.MapName(q.maps[0]) : "";
            titles.Add(UiKit.Text((q.IsStory ? "Mara, main story" : QuestKinds.GiverName(q.giver)) + where, "trade-label", "quest-meta"));
            if (LineRow(book, q) is VisualElement line)
            {
                Storyline of = book.LineOf(q.id);
                line.Add(UiKit.Text($"{of.quests.IndexOf(q.id) + 1} of {of.quests.Count}", "quest-line-count"));
                titles.Add(line);
            }
            top.Add(titles);
            side.Add(top);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            // buttons like Track rebuild the window: the text stays where it was read, another quest starts at the top
            DragScroll.Keep(scroll, "quest-detail-" + q.id);
            scroll.AddToClassList("quest-detail");
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(scroll);
            TradeView.ScrollBar(scroll);

            string said = reply ?? (status == QuestStatus.Done || status == QuestStatus.Ready ? book.TurnInText(q) : q.offer);
            if (status == QuestStatus.Ready && string.IsNullOrEmpty(said))
                said = q.offer;
            if (!string.IsNullOrEmpty(said))
                scroll.Add(UiKit.Text("\"" + said + "\"", "quest-quote"));

            if (status == QuestStatus.Locked)
                scroll.Add(UiKit.Text("Locked: " + book.LockReason(q), "quest-locked"));

            List<QuestObjective> objectives = book.Objectives(q);
            for (int i = 0; i < objectives.Count; i++)
                scroll.Add(Objective(ctx, book, q, i, objectives[i], status));

            SavedQuest saved = book.Save.Find(q.id);
            QuestChoice picked = saved != null ? q.Choice(saved.choice) : null;
            string later = Later(q.reward, picked);
            if (later != null)
                scroll.Add(UiKit.Text(later, "quest-later"));
            AddNext(scroll, book, q);
            side.Add(scroll);
            // reward and buttons sit outside the scrolling text, side by side where there is room, always in sight
            var foot = UiKit.Div("quest-foot");
            foot.Add(RewardRow(ctx, book, q.reward, picked));

            var buttons = UiKit.Div("quest-buttons");
            AddButtons(buttons, ctx, stock, book, q, status, delivery, saved);
            foot.Add(buttons);
            side.Add(foot);
        }

        // What follows: the next quest of this story, and the people who come up with something because of this one.
        static void AddNext(VisualElement parent, QuestBook book, QuestDef q)
        {
            QuestDef next = book.NextStep(q);
            if (next != null && !book.IsDone(next.id))
                parent.Add(NextRow(next, book.Status(next) == QuestStatus.Locked && book.IsDone(q.id) ? book.PauseText(next) : "Then: " + next.name));
            else if (next == null && book.LineOf(q.id) is Storyline line && line.quests.Count > 1)
                parent.Add(NextRow(null, $"The last quest of \"{line.name}\""));
            foreach (Storyline opens in book.Opens(q))
                parent.Add(NextRow(book.Def(opens.quests[0]), $"Opens: {opens.name}  ({QuestKinds.GiverName(opens.giver)})"));
        }

        static VisualElement NextRow(QuestDef next, string text)
        {
            var row = UiKit.Div("quest-then");
            if (next != null)
                row.Add(Portraits.Round(next.giver, 48f));
            row.Add(UiKit.Text(text, "quest-then-text"));
            return row;
        }

        // "REWARD" and one chip per part: XP, coins and crystals with their icons, items with theirs, titles as text.
        static VisualElement RewardRow(HubContext ctx, QuestBook book, QuestReward reward, QuestChoice picked)
        {
            var row = UiKit.Div("quest-reward-row");
            row.Add(UiKit.Text("Reward", "trade-label", "quest-reward-label"));
            var chips = UiKit.Div("quest-reward-chips");
            foreach (QuestReward r in new[] { reward, picked?.reward })
            {
                if (r == null)
                    continue;
                if (r.Xp > 0) chips.Add(RewardChip(UiKit.UiIcon("ui_xp"), "+" + r.Xp));
                if (r.coins > 0) chips.Add(RewardChip(UiKit.UiIcon("ui_coin"), r.coins.ToString()));
                if (r.crystals > 0) chips.Add(RewardChip(UiKit.UiIcon("ui_crystal"), r.crystals.ToString()));
                foreach (QuestItemCount item in r.items)
                {
                    ItemDefinition def = null;
                    if (ctx.Items != null)
                        ctx.Items.TryGet(item.item, out def);
                    string count = item.count > 1 ? "x" + item.count : book.World.ItemName(item.item);
                    VisualElement chip = def != null ? RewardChip(def.Icon, count) : RewardText((item.count > 1 ? item.count + "x " : "") + book.World.ItemName(item.item));
                    chips.Add(chip);
                }
                if (!string.IsNullOrEmpty(r.title)) chips.Add(RewardText($"Title \"{r.title}\""));
                if (!string.IsNullOrEmpty(r.cosmetic)) chips.Add(RewardText(QuestText.CosmeticName(r.cosmetic)));
                foreach (QuestDeal deal in r.deals)
                    chips.Add(RewardText("Early deal: " + book.World.ItemName(deal.item)));
            }
            if (chips.childCount == 0)
                chips.Add(RewardText("The story goes on"));
            row.Add(chips);
            return row;
        }

        static VisualElement RewardChip(Sprite icon, string text)
        {
            var chip = UiKit.Div("quest-reward-chip");
            chip.Add(UiKit.Icon(icon, "quest-reward-icon"));
            chip.Add(UiKit.Text(text, "quest-reward-value"));
            return chip;
        }

        static VisualElement RewardText(string text) => UiKit.Text(text, "quest-reward-chip", "quest-reward-value", "quest-reward-plain");

        // reward items the game does not have yet: they wait in the book until they exist
        static string Later(QuestReward reward, QuestChoice picked)
        {
            var names = new List<string>();
            foreach (QuestReward r in new[] { reward, picked?.reward })
                if (r != null)
                    foreach (QuestItemCount item in r.items)
                    {
                        var planned = QuestRuntime.Planned(item.item);
                        if (planned.HasValue && Resources.Load<ItemCatalog>("ItemCatalog") is ItemCatalog c && !c.TryGet(item.item, out _))
                            names.Add(planned.Value.name);
                    }
            return names.Count > 0 ? $"Kept for you until it exists in the camp: {string.Join(", ", names)}" : null;
        }

        VisualElement Objective(HubContext ctx, QuestBook book, QuestDef q, int index, QuestObjective o, QuestStatus status)
        {
            int done = status == QuestStatus.Available || status == QuestStatus.Locked ? 0 : book.Progress(q, index);
            if (status == QuestStatus.Done)
                done = o.count;
            bool met = done >= o.count && status != QuestStatus.Available && status != QuestStatus.Locked;
            var row = UiKit.Div("need", "quest", "quest-objective");
            row.EnableInClassList("met", met);
            ItemDefinition item = null;
            if (!string.IsNullOrEmpty(o.item) && ctx.Items != null)
                ctx.Items.TryGet(o.item, out item);
            if (item != null && o.kind != QuestKinds.State)
                row.Add(UiKit.ItemIcon(item, "need-icon"));
            else
                row.Add(UiKit.Icon(UiKit.UiIcon(o.kind == QuestKinds.Boss ? UiKit.BossIcon(o.target) : Icon(o.kind)), "need-icon"));
            string text = QuestText.Objective(o, book.Pack, book.World.ItemName);
            row.Add(UiKit.Text(o.count > 1 || status == QuestStatus.Active || status == QuestStatus.Ready ? $"{text}  {done}/{o.count}" : text, "need-text", "quest-objective-text"));
            return row;
        }

        public static string Icon(string kind)
        {
            switch (kind)
            {
                case QuestKinds.Kill: return "quest_kill";
                case QuestKinds.Boss: return "quest_boss";
                case QuestKinds.Search: return "quest_search";
                case QuestKinds.HandIn:
                case QuestKinds.Deliver: return "quest_handin";
                case QuestKinds.Fetch: return "quest_fetch";
                case QuestKinds.Visit: return "quest_visit";
                case QuestKinds.Place: return "quest_place";
                case QuestKinds.Streak: return "quest_streak";
                case QuestKinds.Raids: return "quest_raids";
                case QuestKinds.Heal: return "quest_heal";
                case QuestKinds.Use: return "quest_use";
                case QuestKinds.State: return "quest_state";
                default: return "quest_extract";
            }
        }

        void AddButtons(VisualElement row, HubContext ctx, TraderStock stock, QuestBook book, QuestDef q, QuestStatus status, bool delivery, SavedQuest saved)
        {
            if (delivery)
            {
                List<QuestObjective> list = book.Objectives(q);
                for (int i = 0; i < list.Count; i++)
                {
                    int index = i;
                    if (list[i].kind != QuestKinds.Deliver || book.DeliverTo(q, list[i]) != stock.Id || book.Progress(q, i) >= list[i].count)
                        continue;
                    bool have = book.World.Stored(list[i].item) > 0;
                    var give = UiKit.Btn(have ? "Hand over" : "Not in storage", () =>
                    {
                        QuestResult r = book.Deliver(q.id, index);
                        ctx.Toast(r == QuestResult.Ok ? $"Delivered. Back to {From(q)} for the reward" : "It has to be in your storage");
                        ctx.Host.Rebuild();
                    }, "btn-primary", "btn-big");
                    give.name = "quest-deliver";
                    give.SetEnabled(have);
                    row.Add(give);
                }
                return;
            }

            switch (status)
            {
                case QuestStatus.Available:
                {
                    bool talk = q.objectives.Count == 0 && q.choices.Count == 0;
                    var accept = UiKit.Btn(talk ? "Listen" : "Accept", () =>
                    {
                        QuestResult r = book.Accept(q.id);
                        if (r == QuestResult.StorageFull)
                            ctx.Toast("Make room in your storage first");
                        else if (talk)
                            Claim(ctx, book, q);
                        else
                            ctx.Toast(q.issue.Count > 0 ? $"Accepted. {book.World.ItemName(q.issue[0].item)} is in your storage" : "Accepted");
                        ctx.Host.Rebuild();
                    }, "btn-primary", "btn-big");
                    accept.name = "quest-accept";
                    row.Add(accept);
                    break;
                }
                case QuestStatus.Active when q.choices.Count > 0 && (saved == null || string.IsNullOrEmpty(saved.choice)):
                {
                    var options = UiKit.Div("quest-choices");
                    foreach (QuestChoice c in q.choices)
                    {
                        QuestChoice choice = c;
                        var option = UiKit.Btn(choice.label, () =>
                        {
                            QuestResult r = book.Choose(q.id, choice.id);
                            reply = choice.reply;
                            if (r == QuestResult.Ok && book.IsDone(q.id))
                                Paid(ctx, q);
                            ctx.Host.Rebuild();
                        }, "btn-small", "quest-choice");
                        option.name = "quest-choice-" + choice.id;
                        options.Add(option);
                    }
                    row.Add(options);
                    break;
                }
                case QuestStatus.Active:
                {
                    int missing = book.MissingIssued(q, out string itemId);
                    if (missing > 0)
                    {
                        var again = UiKit.Btn($"New {book.World.ItemName(itemId)}", () =>
                        {
                            ctx.Toast(book.Reissue(q.id) == QuestResult.Ok ? "A new one is in your storage" : "Make room in your storage first");
                            ctx.Host.Rebuild();
                        }, "btn-accent", "btn-small");
                        again.name = "quest-reissue";
                        row.Add(again);
                    }
                    bool tracked = book.IsTracked(q.id);
                    var track = UiKit.Btn(tracked ? "Tracked in raids" : "Track in raids", () =>
                    {
                        book.Track(q.id, !tracked);
                        ctx.Host.Rebuild();
                    }, tracked ? "btn-accent" : "btn-primary", "btn-small");
                    track.name = "quest-track";
                    row.Add(track);
                    AddGoTo(row, ctx, book, q);
                    if (book.CanAbandon(q))
                    {
                        bool armed = abandonArmed == q.id;
                        var abandon = UiKit.Btn(armed ? "Tap again to give up" : "Abandon", () =>
                        {
                            if (abandonArmed != q.id)
                            {
                                abandonArmed = q.id;
                                ctx.Host.Rebuild();
                                return;
                            }
                            abandonArmed = null;
                            if (book.Abandon(q.id) == QuestResult.Ok)
                                ctx.Toast($"Abandoned: {q.name}. You can take it again later");
                            ctx.Host.Rebuild();
                        }, "btn-small", "plain", "quest-abandon");
                        abandon.name = "quest-abandon";
                        abandon.EnableInClassList("armed", armed);
                        row.Add(abandon);
                    }
                    break;
                }
                // just turned in: the same person goes on
                case QuestStatus.Done when book.NextStep(q) is QuestDef next && book.Status(next) == QuestStatus.Available:
                {
                    var on = UiKit.Btn("Next: " + next.name, () =>
                    {
                        selected = next.id;
                        reply = null;
                        revealed = false;
                        ctx.Host.Rebuild();
                    }, "btn-primary", "btn-big");
                    on.name = "quest-next-step";
                    row.Add(on);
                    break;
                }
                case QuestStatus.Ready:
                {
                    var claim = UiKit.Btn("Turn in", () =>
                    {
                        Claim(ctx, book, q);
                        ctx.Host.Rebuild();
                    }, "btn-primary", "btn-big");
                    claim.name = "quest-claim";
                    row.Add(claim);
                    break;
                }
            }
        }

        // An item to deliver to another trader: the journal leads to his Quests page, where it is handed over.
        void AddGoTo(VisualElement row, HubContext ctx, QuestBook book, QuestDef q)
        {
            if (!journal || ctx.OpenTraderQuests == null)
                return;
            List<QuestObjective> list = book.Objectives(q);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].kind != QuestKinds.Deliver || book.Progress(q, i) >= list[i].count)
                    continue;
                string to = book.DeliverTo(q, list[i]);
                if (to == QuestKinds.Mara)
                    continue;
                var go = UiKit.Btn($"Go to the {QuestKinds.GiverName(to)}", () => ctx.OpenTraderQuests(to), "btn-accent", "btn-small");
                go.name = "quest-goto";
                row.Add(go);
                return;
            }
        }

        void Claim(HubContext ctx, QuestBook book, QuestDef q)
        {
            QuestResult r = book.Claim(q.id);
            if (r == QuestResult.Ok)
            {
                reply = null;
                Paid(ctx, q);
            }
            else if (r == QuestResult.MissingItems)
                ctx.Toast("The goods have to be in your storage");
        }

        static void Paid(HubContext ctx, QuestDef q)
        {
            string text = $"Quest done: {q.name}";
            if (ctx.ToastFrom != null)
                ctx.ToastFrom(q.giver, text);
            else
                ctx.Toast(text);
            if (q.reward.coins > 0)
                ctx.CoinBurst?.Invoke(q.reward.coins);
        }
    }
}
