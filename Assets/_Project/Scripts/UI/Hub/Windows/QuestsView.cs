using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Quests;
using Dustline.Trading;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Quests, two places, one view (questline masterplan). The Quests page of a trader: his questline by chapter on the
    // left, the picked quest on the right with what he says, the objectives with their progress, the reward and the
    // buttons that move it on (accept, turn in, pick an option, deliver, a new crate, give up). The journal on the
    // Character screen: every open quest of every giver, grouped into ready / active / available, the same right side.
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

            List<QuestDef> quests;
            var sections = new List<(string title, List<QuestDef> quests)>();
            if (journal && !story)
            {
                quests = new List<QuestDef>();
                foreach (var (status, title) in new[] { (QuestStatus.Ready, "Ready to turn in"), (QuestStatus.Active, "Active"), (QuestStatus.Available, "Available") })
                {
                    List<QuestDef> part = book.Journal(status);
                    if (part.Count == 0)
                        continue;
                    sections.Add((title, part));
                    quests.AddRange(part);
                }
            }
            else
                quests = book.Visible(story ? QuestKinds.Mara : stock.Id);
            List<QuestDef> deliveries = story || journal ? new List<QuestDef>() : book.DeliveriesTo(stock.Id);
            foreach (QuestDef q in quests)
                if (book.IsNew(q))
                    fresh.Add(q.id);
            QuestDef pick = book.Def(selected);
            if (pick == null || (!quests.Contains(pick) && !deliveries.Contains(pick)))
                pick = FirstOpen(book, deliveries.Count > 0 ? deliveries : quests);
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

            list.Add(Chips(ctx, stock, book));
            if (journal && !story)
            {
                foreach (var (title, part) in sections)
                {
                    list.Add(UiKit.Text(title, "quest-chapter"));
                    foreach (QuestDef q in part)
                        list.Add(Card(ctx, book, q, false));
                }
                if (sections.Count == 0)
                    list.Add(WindowParts.Hint("No open quests. The traders give new ones as their rank grows, Mara's story is under Main story."));
            }
            else if (deliveries.Count > 0)
            {
                list.Add(UiKit.Text("Deliveries for you", "quest-chapter"));
                foreach (QuestDef q in deliveries)
                    list.Add(Card(ctx, book, q, true));
            }

            int shownChapter = -1;
            int rank = story || journal ? 0 : book.World.TraderRank(stock.Id);
            foreach (QuestDef q in journal && !story ? new List<QuestDef>() : quests)
            {
                QuestStatus status = book.Status(q);
                // locked quests only of the next chapter, so the list shows what comes without spoiling all of it
                if (status == QuestStatus.Locked && !story && q.Rank > rank + 1)
                    continue;
                int chapter = story ? q.act : q.chapter;
                if (chapter != shownChapter)
                {
                    shownChapter = chapter;
                    list.Add(UiKit.Text(ChapterTitle(stock, q), "quest-chapter"));
                }
                list.Add(Card(ctx, book, q, false));
            }
            if (quests.Count == 0 && deliveries.Count == 0 && !(journal && !story))
                list.Add(WindowParts.Hint(story ? "Mara has nothing for you yet." : "Nothing for you yet. Come back with a higher rank."));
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

        // The page is as tall as the window has room for, so a long list scrolls instead of the window shrinking the
        // whole page (ModalHost scales content that is too tall). Above it: the trader's head or the Character tabs.
        void FitHeight(VisualElement body, VisualElement root)
        {
            VisualElement window = body;
            while (window != null && !window.ClassListContains("window-body"))
                window = window.parent;
            float room = window != null ? window.layout.height : float.NaN;
            if (float.IsNaN(room) || room <= 0f)
            {
                float panel = body.panel != null ? body.panel.visualTree.layout.height : float.NaN;
                room = float.IsNaN(panel) || panel <= 0f ? 0f : panel * 0.97f - (journal ? 150f : 60f);
            }
            if (room <= 0f)
                return;
            float above = journal ? JournalTop : TraderTop;
            root.style.height = Mathf.Max(300f, room - above);
            root.style.flexGrow = 0f;
            root.style.flexShrink = 0f;
            // once laid out: exactly the room below where the page really starts (the guess above stays on the safe side)
            root.RegisterCallback<GeometryChangedEvent>(e =>
            {
                if (window == null || root.parent == null)
                    return;
                float exact = window.layout.height - root.layout.y - 6f;
                if (!float.IsNaN(exact) && exact > 300f && Mathf.Abs(exact - root.layout.height) > 2f)
                    root.style.height = exact;
            });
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

        static string ChapterTitle(TraderStock stock, QuestDef q)
        {
            if (q.IsStory)
                return $"Act {q.act}";
            string title = stock != null && q.chapter >= 1 && q.chapter <= stock.Ranks.Length ? stock.Ranks[q.chapter - 1].title : "";
            return string.IsNullOrEmpty(title) ? $"Chapter {q.chapter}" : $"Chapter {q.chapter}  ·  {title}";
        }

        VisualElement Card(HubContext ctx, QuestBook book, QuestDef q, bool delivery)
        {
            QuestStatus status = book.Status(q);
            var card = UiKit.Div("quest-card", "status-" + status.ToString().ToLowerInvariant());
            card.name = "quest-" + q.id;
            card.EnableInClassList("selected", q.id == selected);
            var mark = UiKit.Div("quest-mark");
            mark.Add(UiKit.Text(Mark(status), "quest-mark-text"));
            card.Add(mark);

            var text = UiKit.Div("quest-card-text");
            text.Add(UiKit.Text(q.name, "quest-card-name"));
            string sub = delivery ? $"From the {QuestKinds.GiverName(q.giver)}" : SubLine(book, q, status);
            if (journal && !story && !delivery)
                sub = (q.IsStory ? "Mara, main story" : QuestKinds.GiverName(q.giver)) + "  ·  " + sub;
            text.Add(UiKit.Text(sub, "quest-card-sub"));
            card.Add(text);

            string badge = status == QuestStatus.Ready ? "READY" : status == QuestStatus.Available && fresh.Contains(q.id) ? "NEW" : book.IsTracked(q.id) ? "TRACKED" : null;
            if (badge != null)
                card.Add(UiKit.Text(badge, "quest-badge", "badge-" + badge.ToLowerInvariant()));

            card.RegisterCallback<ClickEvent>(e =>
            {
                selected = q.id;
                reply = null;
                abandonArmed = null;
                ctx.Host.Rebuild();
            });
            return card;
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
            if (status == QuestStatus.Locked)
                return book.LockReason(q);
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
            var head = UiKit.Text(q.name, "trade-title", "quest-name");
            head.name = "quest-name";
            side.Add(head);
            string where = q.maps.Count > 0 ? "  ·  " + QuestText.MapName(q.maps[0]) : "";
            string chapter = q.IsStory ? $"From Mara, main story act {q.act}" : $"From the {QuestKinds.GiverName(q.giver)}, chapter {q.chapter}";
            side.Add(UiKit.Text(chapter + where, "trade-label", "quest-meta"));

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            // buttons like Track rebuild the window: the text stays where it was read, another quest starts at the top
            DragScroll.Keep(scroll, "quest-detail-" + q.id);
            scroll.AddToClassList("quest-detail");
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(scroll);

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
            side.Add(scroll);
            // the reward sits outside the scrolling text, so it is always in sight
            side.Add(RewardRow(ctx, book, q.reward, picked));

            var buttons = UiKit.Div("quest-buttons");
            AddButtons(buttons, ctx, stock, book, q, status, delivery, saved);
            side.Add(buttons);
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
                if (!string.IsNullOrEmpty(r.cosmetic)) chips.Add(RewardText(r.cosmetic));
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
                row.Add(UiKit.Icon(UiKit.UiIcon(Icon(o.kind)), "need-icon"));
            string text = QuestText.Objective(o, book.Pack, book.World.ItemName);
            row.Add(UiKit.Text(o.count > 1 || status == QuestStatus.Active || status == QuestStatus.Ready ? $"{text}  {done}/{o.count}" : text, "need-text", "quest-objective-text"));
            return row;
        }

        static string Icon(string kind)
        {
            switch (kind)
            {
                case QuestKinds.Kill: return "quest_kill";
                case QuestKinds.Boss: return "quest_boss";
                case QuestKinds.Search: return "quest_search";
                case QuestKinds.HandIn:
                case QuestKinds.Deliver: return "quest_handin";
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
                        ctx.Toast(r == QuestResult.Ok ? $"Delivered. Back to the {QuestKinds.GiverName(q.giver)} for the reward" : "It has to be in your storage");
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
                                ctx.Toast($"Abandoned: {q.name}. You can take it again any time");
                            ctx.Host.Rebuild();
                        }, "btn-small", "plain", "quest-abandon");
                        abandon.name = "quest-abandon";
                        abandon.EnableInClassList("armed", armed);
                        row.Add(abandon);
                    }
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
            ctx.Toast($"Quest done: {q.name}");
            if (q.reward.coins > 0)
                ctx.CoinBurst?.Invoke(q.reward.coins);
        }
    }
}
