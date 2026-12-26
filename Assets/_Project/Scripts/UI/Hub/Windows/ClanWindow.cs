using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dustline.Online;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The clan of the player (Character > Clan, only with a server). Without one: invitations, clans to join and founding.
    // With one: the members, who wants in, inviting and the settings. Style in Resources/UI/Clans.uss, the rows are those
    // of the friends window. Rules in Online.Clans and on the server (plan 6).
    public sealed partial class ClanWindow : HubWindow
    {
        enum Page { Home, Look, Form, Invite, Chat }

        const long RefreshMs = 20000, LookMs = 500;
        // Not tied to the page: every answer may build it anew, and a page that asks as soon as it stands would never stop.
        float refreshAt;
        bool wasInClan;
        readonly CalmRebuild calm = new CalmRebuild(), calmChat = new CalmRebuild(), calmFound = new CalmRebuild();
        static readonly int[] Levels = { 1, 5, 10, 15, 20, 30, 40, 50 };
        static readonly string[] Joins = { Clan.Open, Clan.Request, Clan.Invite }, Languages = { "en", "de", "tr" };

        Page page = Page.Home;
        ScrollView list;
        bool busy;
        // what the search found, null before the first answer
        List<Clan> found;
        string searched = "";
        ClanShowOut looked;
        // what is typed into the form; survives a rebuild of the window
        ClanIn draft;

        static Clans Clans => OnlineService.Current != null ? OnlineService.Current.Clans : null;
        static ClanOut Mine => Clans.State;

        // Somebody waits for an answer (the red dot).
        public static bool Waiting() => Clans != null && (Clans.Waiting > 0 || News);
        static bool News => OnlineService.ChatOn && Chat.Unread > 0;

        // Opens on the chat, or on the clans to join when the player is in none.
        public static ClanWindow ForChat() => new ClanWindow { page = Page.Chat };
        public static bool InClan => Clans != null && Clans.InClan;
        public static int Asking => Clans != null ? Clans.Waiting : 0;
        public static int Unread => Clans != null && OnlineService.ChatOn ? Chat.Unread : 0;

        public override string Title => "Clan";
        public override bool Wide => true;
        // typed words must survive
        public override bool RebuildOnChange => false;
        public override bool ClosesOutside => page != Page.Form;

        public override void Build(VisualElement body)
        {
            foreach (string sheet in new[] { "UI/Friends", "UI/Clans" })
            {
                var style = Resources.Load<StyleSheet>(sheet);
                if (style != null && !body.styleSheets.Contains(style))
                    body.styleSheets.Add(style);
            }

            var root = UiKit.Div("friends-page", "clan-page");
            PageFit.Fill(body, root, 60f, 110f);
            body.Add(root);
            if (Clans == null)
            {
                root.Add(WindowParts.Hint("Clans need a connection to the server."));
                return;
            }

            if (page == Page.Look && looked == null || (page == Page.Invite || page == Page.Chat) && !Clans.InClan)
                page = Page.Home;
            Head(root);
            list = new ScrollView(ScrollViewMode.Vertical) { name = "clan-list" };
            list.AddToClassList("friends-list");
            list.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            list.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            list.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(list);
            root.Add(list);

            calm.Stop();
            calmChat.Stop();
            calmFound.Stop();
            Clans.Changed -= OnChanged;
            Clans.Changed += OnChanged;
            Chat.Changed -= OnChat;
            Chat.Changed += OnChat;
            Fill();
            root.schedule.Execute(Refresh).Every(LookMs);
            if (page == Page.Chat)
                root.schedule.Execute(() => _ = LoadChat()).Every(ChatMs);
        }

        public override void OnClose()
        {
            if (Clans == null)
                return;
            Clans.Changed -= OnChanged;
            Chat.Changed -= OnChat;
        }

        // The head shows the clan too. A form somebody types in stays as it is.
        void OnChanged()
        {
            // joined or left: the other page needs its own list
            if (wasInClan != Clans.InClan)
                refreshAt = 0f;
            wasInClan = Clans.InClan;
            calm.Run(list, Renew);
        }

        void Renew()
        {
            if (page == Page.Home || (page == Page.Invite || page == Page.Chat) && !Clans.InClan)
                Ctx.Host.Rebuild();
            else if (page == Page.Invite)
                Fill();
        }

        void Go(Page to)
        {
            page = to;
            refreshAt = 0f;
            Ctx.Host.Rebuild();
        }

        void Refresh()
        {
            if (busy || Time.realtimeSinceStartup < refreshAt)
                return;
            refreshAt = Time.realtimeSinceStartup + RefreshMs / 1000f;
            _ = Load();
        }

        async Task Load()
        {
            // a failed refresh stays quiet, the connection screen tells about a lost line
            if (Clans == null || busy)
                return;
            // a rebuild would throw away what is being typed
            if (page == Page.Home && !Clans.InClan && Clans.Loaded && list.panel?.focusController?.focusedElement is TextElement)
                return;
            await Clans.Load();
            if (page == Page.Home && !Clans.InClan && found == null)
                await Search("");
        }

        async Task Search(string text)
        {
            RpcResult<ClansOut> answer = await Clans.Find(text, Language());
            if (!answer.Ok)
            {
                if (text.Length > 0)
                    Ctx.Toast(OnlineText.OfClan(answer.Code));
                return;
            }
            searched = text;
            found = answer.Data.clans;
            if (page == Page.Home && !Clans.InClan)
                calmFound.Run(list, () =>
                {
                    if (page == Page.Home && !Clans.InClan)
                        Fill();
                });
        }

        static string Language() => Application.systemLanguage == SystemLanguage.German ? "de" : Application.systemLanguage == SystemLanguage.Turkish ? "tr" : "en";

        async Task<bool> Do(Func<Task<string>> action, string done, Func<string, string> words = null)
        {
            if (busy)
            {
                Ctx.Toast(OnlineText.StillBusy);
                return false;
            }
            busy = true;
            try
            {
                string wrong = await action();
                if (wrong != null || done.Length > 0)
                    Ctx.Toast(wrong == null ? done : (words ?? OnlineText.OfClan)(wrong));
                return wrong == null;
            }
            finally
            {
                busy = false;
            }
        }

        // ----- The line on top -----

        void Head(VisualElement root)
        {
            var head = UiKit.Div("friends-head", "clan-head");
            root.Add(head);
            if (page != Page.Home)
                head.Add(Named("clan-back", UiKit.Btn("Back", () => Go(Page.Home), "btn-small", "plain", "clan-back")));

            switch (page)
            {
                case Page.Look:
                    Clan c = looked.clan;
                    Card(head, c);
                    head.Add(Named("clan-report", UiKit.Btn("Report", () => ReportPopup.Show(Ctx, ReportIn.OfClan, c.id, $"{c.name} [{c.tag}]"), "btn-small", "plain")));
                    if (!Clans.InClan)
                        head.Add(JoinButton(c));
                    break;
                case Page.Form:
                    head.Add(UiKit.Text(Clans.InClan ? "Clan settings" : "Found a clan", "friends-label"));
                    head.Add(UiKit.Div("friends-gap"));
                    head.Add(Named("clan-save", UiKit.Btn(Clans.InClan ? "Save" : $"Found for {Clans.FoundingCost} coins", () => _ = Save(), "btn-small", "btn-primary", "plain")));
                    break;
                case Page.Chat: ChatHead(head); break;
                case Page.Invite:
                    head.Add(UiKit.Text("Invite", "friends-label"));
                    head.Add(UiKit.Div("friends-gap"));
                    TextField code = Field("clan-code", "Player code", 16, "", null);
                    head.Add(code);
                    head.Add(Named("clan-send", UiKit.Btn("Send", () => _ = SendTo(code), "btn-small", "btn-primary", "plain")));
                    break;
                default:
                    if (Clans.InClan)
                    {
                        Card(head, Mine.clan);
                        if (OnlineService.ChatOn)
                        {
                            Button chat = Named("clan-chat", UiKit.Btn("Chat", () => Go(Page.Chat), "btn-small", "btn-primary", "plain"));
                            if (News)
                                UiKit.AddDot(chat, "tab-dot");
                            head.Add(chat);
                        }
                        head.Add(Named("clan-invite", UiKit.Btn("Invite", () => Go(Page.Invite), "btn-small", "plain")));
                        if (Clans.Runs)
                            head.Add(Named("clan-edit", UiKit.Btn("Settings", OpenForm, "btn-small", "plain")));
                        head.Add(Named("clan-leave", UiKit.Btn("Leave", AskLeave, "btn-small", "plain")));
                        break;
                    }
                    TextField search = Field("clan-search", "Name or tag", Clans.MaxName, searched, null);
                    head.Add(search);
                    head.Add(Named("clan-find", UiKit.Btn("Search", () => _ = Search(search.value.Trim()), "btn-small", "plain")));
                    head.Add(UiKit.Div("friends-gap"));
                    head.Add(Named("clan-found", UiKit.Btn("Found a clan", OpenForm, "btn-small", "btn-primary", "plain")));
                    break;
            }
        }

        static Button Named(string name, Button button)
        {
            button.name = name;
            return button;
        }

        static TextField Field(string name, string placeholder, int most, string value, Action<string> typed)
        {
            var field = new TextField { name = name, maxLength = most, value = value };
            field.AddToClassList("name-field");
            field.textEdition.placeholder = placeholder;
            field.autoCorrection = false;
            KeyboardFit.Attach(field);
            if (typed != null)
                field.RegisterValueChangedCallback(e => typed(e.newValue));
            return field;
        }

        static void Card(VisualElement to, Clan c)
        {
            to.Add(new ClanBadge(c.badge));
            var text = UiKit.Div("friend-text");
            text.Add(UiKit.Text($"{c.name}  [{c.tag}]", "friend-name"));
            text.Add(UiKit.Text(OnlineText.About(c), "friend-sub"));
            to.Add(text);
        }

        // ----- The list -----

        void Fill()
        {
            list.Clear();
            if (!Clans.Loaded)
            {
                list.Add(WindowParts.Hint("Asking the server..."));
                return;
            }
            switch (page)
            {
                case Page.Look: FillLook(); break;
                case Page.Form: FillForm(); break;
                case Page.Invite: FillInvite(); break;
                case Page.Chat: FillChat(); break;
                default:
                    if (Clans.InClan)
                        FillMine();
                    else
                        FillSearch();
                    break;
            }
        }

        void FillSearch()
        {
            long wait = Mine.waitUntil - OnlineService.Current.Now;
            if (wait > 0)
                list.Add(WindowParts.Hint($"You just left a clan. The next one is possible in {Math.Max(1, wait / 60)} min."));

            if (Mine.invites.Count > 0)
                list.Add(WindowParts.Section("Invitations"));
            foreach (ClanInvite i in Mine.invites)
                Row(i.clan, "Invited by " + i.by, Named("clan-accept-" + i.clan.id, UiKit.Btn("Join", () => _ = Join(i.clan), "btn-small", "btn-primary", "plain")),
                    Cancel(i.clan, "Decline", "Declined"));

            if (Mine.asked.Count > 0)
                list.Add(WindowParts.Section("Asked"));
            foreach (Clan c in Mine.asked)
                Row(c, null, Cancel(c, "Take back", "Taken back"));

            list.Add(WindowParts.Section(searched.Length > 0 ? "Found" : "Clans for you"));
            if (found == null)
                list.Add(WindowParts.Hint("Asking the server..."));
            else if (found.Count == 0)
                list.Add(WindowParts.Hint(searched.Length > 0 ? "No clan with this name or tag." : "No clan is looking for people right now. Found your own."));
            else
                foreach (Clan c in found)
                    Row(c, null, Look(c));
        }

        void Row(Clan c, string sub, params Button[] buttons)
        {
            var row = UiKit.Div("friend-row");
            row.name = "clan-" + c.id;
            row.Add(new ClanBadge(c.badge));
            var text = UiKit.Div("friend-text");
            text.Add(UiKit.Text($"{c.name}  [{c.tag}]", "friend-name"));
            text.Add(UiKit.Text(sub ?? OnlineText.About(c), "friend-sub"));
            row.Add(text);
            foreach (Button b in buttons)
                row.Add(b);
            list.Add(row);
        }

        Button Look(Clan c) => Named("clan-look-" + c.id, UiKit.Btn("Look", () => _ = Show(c), "btn-small", "btn-primary", "plain"));

        Button Cancel(Clan c, string text, string done) =>
            Named("clan-cancel-" + c.id, UiKit.Btn(text, () => _ = Do(() => Clans.Cancel(c.id), done), "btn-small", "plain"));

        Button JoinButton(Clan c)
        {
            bool asks = c.join == Clan.Request, invited = Mine.invites.Exists(i => i.clan.id == c.id), asked = Mine.asked.Exists(a => a.id == c.id);
            Button b = UiKit.Btn(asked ? "Asked" : asks && !invited ? "Ask to join" : "Join", () => _ = Join(c), "btn-small", "btn-primary", "plain");
            b.SetEnabled(!asked && (invited || c.join != Clan.Invite && Ctx.State.Profile.Level >= c.minLevel));
            return Named("clan-join", b);
        }

        async Task Show(Clan c)
        {
            if (busy)
            {
                Ctx.Toast(OnlineText.StillBusy);
                return;
            }
            RpcResult<ClanShowOut> answer = await Clans.Show(c.id);
            if (!answer.Ok)
            {
                Ctx.Toast(OnlineText.OfClan(answer.Code));
                return;
            }
            looked = answer.Data;
            Go(Page.Look);
        }

        async Task Join(Clan c)
        {
            if (!await Do(() => Clans.Join(c.id), ""))
                return;
            Ctx.Toast(Clans.InClan ? $"Welcome to {c.name}" : $"You asked {c.name}");
            Go(Page.Home);
        }

        void FillLook()
        {
            Description(looked.clan);
            list.Add(WindowParts.Section("Members"));
            foreach (ClanMember m in looked.members)
                Person(m.AsFriend(), OnlineText.Role(m.role));
        }

        void Description(Clan c)
        {
            if (c.description.Length > 0)
                list.Add(UiKit.Text(c.description, "clan-description"));
        }

        void FillMine()
        {
            Description(Mine.clan);
            if (Mine.requests.Count > 0)
                list.Add(WindowParts.Section("Want to join"));
            foreach (Friend f in Mine.requests)
                Person(f, f.code,
                    Named("clan-yes-" + f.userId, UiKit.Btn("Accept", () => _ = Do(() => Clans.Answer(f.userId, true), "Accepted"), "btn-small", "btn-primary", "plain")),
                    Named("clan-no-" + f.userId, UiKit.Btn("Decline", () => _ = Do(() => Clans.Answer(f.userId, false), "Declined"), "btn-small", "plain")));

            list.Add(WindowParts.Section($"Members  {Mine.clan.members} / {Mine.clan.maxMembers}"));
            string me = OnlineService.Current.Session.UserId;
            foreach (ClanMember m in Clans.Sorted())
            {
                Friend f = m.AsFriend();
                string doing = OnlineText.Doing(f, OnlineService.Current.Now), role = OnlineText.Role(m.role);
                if (m.userId == me)
                    Person(f, role + "  ·  you");
                else
                    Person(f, doing.Length > 0 ? $"{role}  ·  {doing}" : role,
                        Named("clan-visit-" + m.userId, UiKit.Btn("Visit", () => _ = Visit(f), "btn-small", "btn-primary", "plain")),
                        Named("clan-more-" + m.userId, UiKit.Btn("More", () => More(m), "btn-small", "plain")));
            }
        }

        void Person(Friend f, string sub, params Button[] buttons)
        {
            var row = UiKit.Div("friend-row");
            row.name = "member-" + f.userId;
            row.EnableInClassList("online", f.online);
            row.Add(f.online || f.lastSeen > 0 ? UiKit.Div("friend-light") : UiKit.Div("friend-light", "none"));
            var level = UiKit.Div("level-badge");
            level.Add(UiKit.Text(f.level.ToString(), "level-number"));
            row.Add(level);
            var text = UiKit.Div("friend-text");
            text.Add(UiKit.Text(OnlineText.Name(f), "friend-name"));
            text.Add(UiKit.Text(sub, "friend-sub"));
            row.Add(text);
            foreach (Button b in buttons)
                row.Add(b);
            list.Add(row);
        }

        async Task Visit(Friend f)
        {
            if (busy)
            {
                Ctx.Toast(OnlineText.StillBusy);
                return;
            }
            busy = true;
            try
            {
                string wrong = await VisitSession.Go(OnlineService.Current.Session, f.userId);
                if (wrong != null)
                    Ctx.Toast(wrong == Codes.NotFound ? $"{OnlineText.Name(f)} has no camp to show yet" : OnlineText.OfClan(wrong == Codes.BadInput ? "" : wrong));
            }
            finally
            {
                busy = false;
            }
        }

        void FillInvite()
        {
            var here = new HashSet<string>();
            foreach (ClanMember m in Mine.members)
                here.Add(m.userId);
            List<Friend> friends = OnlineService.Current.Friends.Sorted().FindAll(f => !here.Contains(f.userId));
            list.Add(WindowParts.Section("Friends"));
            if (friends.Count == 0)
                list.Add(WindowParts.Hint("No friends to invite. Type in the code of a player above."));
            foreach (Friend f in friends)
                Person(f, f.code, Named("clan-ask-" + f.userId, UiKit.Btn("Invite", () => _ = Do(() => Clans.InviteFriend(f.userId), "Invitation sent"), "btn-small", "btn-primary", "plain")));
        }

        async Task SendTo(TextField code)
        {
            if (code.value.Trim().Length > 0 && await Do(() => Clans.InviteCode(code.value), "Invitation sent"))
                code.value = "";
        }

        // ----- Pop-ups -----

        // What one can do with a member, by the rank of both.
        void More(ClanMember m)
        {
            string name = OnlineText.Name(m.AsFriend());
            VisualElement panel = ReportPopup.Panel();
            panel.Add(UiKit.Text(name, "popup-name"));
            panel.Add(UiKit.Text($"{OnlineText.Role(m.role)}  ·  {m.code}", "popup-text"));
            var buttons = UiKit.Div("clan-popup-buttons");
            void Choice(string id, string text, Action action) => buttons.Add(Named(id, UiKit.Btn(text, action, "btn-small", "plain")));
            void Run(Func<Task<string>> action, string done, Func<string, string> words = null)
            {
                Ctx.Host.HidePopup();
                _ = Do(action, done, words);
            }

            if (!OnlineService.Current.Friends.List.friends.Exists(f => f.userId == m.userId))
                Choice("member-friend", "Add friend", () => Run(() => OnlineService.Current.Friends.Add(m.code), "Request sent", OnlineText.Of));
            if (Clans.Leads)
            {
                bool co = m.role == ClanMember.CoLeader;
                Choice("member-role", co ? "Make member" : "Make co-leader",
                    () => Run(() => Clans.Role(m.userId, co ? ClanMember.Member : ClanMember.CoLeader), co ? $"{name} is a member now" : $"{name} is a co-leader now"));
                Choice("member-lead", "Hand over clan", () => Sure($"Make {name} the leader?", "You become a co-leader.", "Hand over", () => Clans.Role(m.userId, ClanMember.Leader), $"{name} leads the clan now"));
            }
            if (m.role == ClanMember.Leader && Clans.Runs && OnlineService.Current.Now - m.lastSeen > Clans.LeaderAway)
                Choice("member-claim", "Take over clan", () => Sure("Take over the clan?", $"{name} has not been here for a month.", "Take over", () => Clans.Claim(), "You lead the clan now"));
            if (Clans.MayKick(m))
                Choice("member-kick", "Remove", () => Sure($"Remove {name}?", "They can ask to join again.", "Remove", () => Clans.Kick(m.userId), $"{name} is no longer in the clan"));
            Choice("member-report", "Report", () => ReportPopup.Show(Ctx, ReportIn.OfPlayer, m.userId, name));
            Choice("member-close", "Close", Ctx.Host.HidePopup);
            panel.Add(buttons);
            Ctx.Host.ShowPopup(panel);
        }

        void Sure(string title, string text, string yes, Func<Task<string>> action, string done)
        {
            VisualElement panel = ReportPopup.Panel();
            panel.Add(UiKit.Text(title, "popup-name"));
            panel.Add(UiKit.Text(text, "popup-text"));
            var buttons = UiKit.Div("clan-popup-buttons");
            buttons.Add(Named("sure-no", UiKit.Btn("Cancel", Ctx.Host.HidePopup, "btn-small", "plain")));
            buttons.Add(Named("sure-yes", UiKit.Btn(yes, () =>
            {
                Ctx.Host.HidePopup();
                _ = Do(action, done);
            }, "btn-small", "btn-primary", "plain")));
            panel.Add(buttons);
            Ctx.Host.ShowPopup(panel);
        }

        void AskLeave()
        {
            string after = "The next clan is possible an hour later.";
            Sure($"Leave {Mine.clan.name}?", Mine.members.Count <= 1 ? "You are the last one, the clan ends with you. " + after
                : Clans.Leads ? "Somebody else becomes the leader. " + after : after, "Leave", () => Clans.Leave(), "You left the clan");
        }

        // ----- The form -----

        void OpenForm()
        {
            if (!Clans.InClan && Ctx.State.Profile.Level < Clans.CreateLevel)
            {
                Ctx.Toast($"You can found a clan from level {Clans.CreateLevel} on");
                return;
            }
            Clan c = Mine.clan;
            draft = Clans.InClan
                ? new ClanIn { name = c.name, tag = c.tag, description = c.description, badge = ClanBadge.Write(ClanBadge.Read(c.badge)), join = c.join, language = c.language, minLevel = c.minLevel }
                : new ClanIn { badge = ClanBadge.Write(ClanBadge.Read("")), language = Language() };
            Go(Page.Form);
        }

        void FillForm()
        {
            var columns = UiKit.Div("clan-form");
            VisualElement left = UiKit.Div("clan-form-left"), right = UiKit.Div("clan-form-right");
            columns.Add(left);
            columns.Add(right);
            list.Add(columns);

            int[] parts = ClanBadge.Read(draft.badge);
            var badge = new ClanBadge(draft.badge) { name = "clan-draft-badge" };
            left.Add(badge);
            string[] names = { "Shape", "Symbol", "Color", "Mark" };
            int[] most = { ClanBadge.Shapes, ClanBadge.Symbols, ClanBadge.Colors.Length, ClanBadge.Colors.Length };
            for (int i = 0; i < parts.Length; i++)
            {
                int at = i;
                void Turn(int by)
                {
                    parts[at] = (parts[at] + by + most[at]) % most[at];
                    // field and mark in one color show nothing
                    if (at >= 2 && parts[2] == parts[3])
                        parts[at] = (parts[at] + by + most[at]) % most[at];
                    draft.badge = ClanBadge.Write(parts);
                    badge.Set(draft.badge);
                }
                var row = UiKit.Div("clan-turn");
                row.Add(Named("clan-badge-less-" + i, UiKit.Btn("<", () => Turn(-1), "btn-small", "plain")));
                row.Add(UiKit.Text(names[i], "clan-turn-name"));
                row.Add(Named("clan-badge-more-" + i, UiKit.Btn(">", () => Turn(1), "btn-small", "plain")));
                left.Add(row);
            }

            if (!Clans.InClan)
            {
                var line = UiKit.Div("clan-line");
                line.Add(Field("clan-name", "Name of the clan", Clans.MaxName, draft.name, v => draft.name = v));
                TextField tag = Field("clan-tag", "Tag", Clans.MaxTag, draft.tag, null);
                tag.RegisterValueChangedCallback(e =>
                {
                    draft.tag = Clans.CleanTag(e.newValue);
                    if (draft.tag != e.newValue)
                        tag.SetValueWithoutNotify(draft.tag);
                });
                line.Add(tag);
                right.Add(line);
            }
            right.Add(Field("clan-about", "Description", Clans.MaxDescription, draft.description, v => draft.description = v));
            Choices(right, "Who may join", new[] { "Everybody", "On request", "Invited" }, Array.IndexOf(Joins, draft.join), i => draft.join = Joins[i]);
            Choices(right, "From level", Array.ConvertAll(Levels, l => l.ToString()), Array.IndexOf(Levels, draft.minLevel), i => draft.minLevel = Levels[i]);
            Choices(right, "Language", new[] { "English", "German", "Turkish" }, Array.IndexOf(Languages, draft.language), i => draft.language = Languages[i]);
            if (Clans.Leads)
                right.Add(Named("clan-dissolve", UiKit.Btn("Dissolve the clan", () => Sure($"Dissolve {Mine.clan.name}?", "All members lose the clan. This cannot be undone.", "Dissolve",
                    async () =>
                    {
                        string wrong = await Clans.Dissolve();
                        if (wrong == null)
                            Go(Page.Home);
                        return wrong;
                    }, "The clan is gone"), "btn-small", "plain", "clan-dissolve")));
        }

        static void Choices(VisualElement to, string label, string[] options, int selected, Action<int> set)
        {
            var group = UiKit.Div("segments", "clan-choices");
            group.Add(UiKit.Text(label, "clan-choice-name"));
            var buttons = new Button[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                buttons[i] = UiKit.Btn(options[i], () =>
                {
                    for (int k = 0; k < buttons.Length; k++)
                        buttons[k].EnableInClassList("selected", k == index);
                    set(index);
                }, "segment", "plain");
                buttons[i].EnableInClassList("selected", i == selected);
                group.Add(buttons[i]);
            }
            to.Add(group);
        }

        async Task Save()
        {
            draft.name = draft.name.Trim();
            draft.description = draft.description.Trim();
            if (Clans.InClan ? await Do(() => Clans.Edit(draft), "Saved") : await Do(() => Clans.Found(draft, Ctx.State.Wallet), $"{draft.name} is founded"))
                Go(Page.Home);
        }
    }

    // Tells the server about a player, a clan or a message. The stores ask for it wherever players see what others wrote.
    public static class ReportPopup
    {
        static readonly (string reason, string text)[] Reasons =
        {
            ("insult", "Insult"), ("hate", "Hate"), ("threat", "Threat"), ("sexual", "Sexual"), ("contact", "Contact data"), ("cheating", "Cheating"), ("spam", "Spam"), ("other", "Other")
        };

        // Pop-ups lie outside the page of the window, so they bring their style along.
        internal static VisualElement Panel()
        {
            var panel = UiKit.Div("popup-card", "clan-popup");
            var style = Resources.Load<StyleSheet>("UI/Clans");
            if (style != null)
                panel.styleSheets.Add(style);
            return panel;
        }

        public static void Show(HubContext ctx, string kind, string id, string name)
        {
            VisualElement panel = ReportPopup.Panel();
            panel.Add(UiKit.Text("Report", "popup-name"));
            panel.Add(UiKit.Text($"What is wrong with {name}? Tap a reason to send it.", "popup-text"));
            var note = new TextField { name = "report-note", maxLength = ReportIn.MaxNote };
            note.AddToClassList("name-field");
            note.textEdition.placeholder = "Say more, if you like";
            KeyboardFit.Attach(note);
            panel.Add(note);
            var buttons = UiKit.Div("clan-popup-buttons");
            foreach ((string reason, string text) in Reasons)
            {
                Button b = UiKit.Btn(text, () =>
                {
                    string words = note.value.Trim();
                    ctx.Host.HidePopup();
                    _ = Send(ctx, new ReportIn { kind = kind, id = id, reason = reason, note = words });
                }, "btn-small", "plain");
                b.name = "report-" + reason;
                buttons.Add(b);
            }
            panel.Add(buttons);
            panel.Add(UiKit.Btn("Cancel", ctx.Host.HidePopup, "btn-small", "btn-primary", "plain"));
            ctx.Host.ShowPopup(panel);
        }

        static async Task Send(HubContext ctx, ReportIn report)
        {
            RpcResult<Nothing> answer = await OnlineService.Current.Session.Send<ReportIn, Nothing>(Rpc.Report, report);
            ctx.Toast(answer.Ok ? "Thank you. We will look at it" : OnlineText.OfClan(answer.Code));
        }
    }
}
