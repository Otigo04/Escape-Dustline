using System.Collections.Generic;
using System.Threading.Tasks;
using Dustline.Online;
using Dustline.Profile;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The friends of the player (Character > Friends, only with a server): the own code to pass on, a field for the code of
    // somebody else, and the list with requests on top. Style in Resources/UI/Friends.uss.
    public sealed class FriendsWindow : HubWindow
    {
        // the list asks again while the window is open
        const long RefreshMs = 20000;

        VisualElement list;
        // the player whose Remove was tapped once
        string armed;
        bool busy;
        readonly CalmRebuild calm = new CalmRebuild();

        static Friends Friends => OnlineService.Current != null ? OnlineService.Current.Friends : null;

        // There is a server to have friends on.
        public static bool Available => Friends != null;

        // Somebody asks to be a friend (the red dot).
        public static bool Waiting() => Asking > 0;
        public static int Asking => Friends != null ? Friends.Requests : 0;

        public override string Title => "Friends";
        public override bool Wide => true;
        // the typed code must survive
        public override bool RebuildOnChange => false;

        public override void Build(VisualElement body)
        {
            var style = Resources.Load<StyleSheet>("UI/Friends");
            if (style != null && !body.styleSheets.Contains(style))
                body.styleSheets.Add(style);

            var page = UiKit.Div("friends-page");
            PageFit.Fill(body, page, 60f, 110f);
            body.Add(page);
            Head(page);

            var scroll = new ScrollView(ScrollViewMode.Vertical) { name = "friends-list" };
            scroll.AddToClassList("friends-list");
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(scroll);
            page.Add(scroll);
            list = scroll;

            if (Friends == null)
            {
                list.Add(WindowParts.Hint("Friends need a connection to the server."));
                return;
            }
            calm.Stop();
            Friends.Changed -= OnChanged;
            Friends.Changed += OnChanged;
            Fill();
            page.schedule.Execute(() => _ = Load()).Every(RefreshMs);
        }

        public override void OnClose()
        {
            if (Friends != null)
                Friends.Changed -= OnChanged;
        }

        void OnChanged() => calm.Run(list, Fill);

        void Head(VisualElement page)
        {
            var head = UiKit.Div("friends-head");
            string code = Ctx.State.PlayerCode;
            head.Add(UiKit.Text("Your code", "friends-label"));
            var copy = UiKit.Btn(code.Length > 0 ? code : "...", () =>
            {
                GUIUtility.systemCopyBuffer = code;
                Ctx.Toast($"{code} copied");
            }, "btn-small", "plain");
            copy.name = "friends-copy";
            copy.SetEnabled(code.Length > 0);
            head.Add(copy);

            head.Add(UiKit.Div("friends-gap"));
            var field = new TextField { name = "friends-code", maxLength = 16 };
            field.AddToClassList("name-field");
            field.textEdition.placeholder = "Code of a friend";
            field.autoCorrection = false;
            KeyboardFit.Attach(field);
            field.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode != KeyCode.Return && e.keyCode != KeyCode.KeypadEnter)
                    return;
                e.StopPropagation();
                _ = Add(field);
            }, TrickleDown.TrickleDown);
            head.Add(field);
            var add = UiKit.Btn("Add", () => _ = Add(field), "btn-small", "btn-primary");
            add.name = "friends-add";
            head.Add(add);
            page.Add(head);
        }

        async Task Load()
        {
            // a failed refresh stays quiet, the connection screen tells about a lost line
            if (Friends != null && !busy)
                await Friends.Load();
        }

        async Task Add(TextField field)
        {
            if (field.value.Trim().Length == 0)
                return;
            int before = Friends.List.outgoing.Count;
            if (!await Do(() => Friends.Add(field.value), null, OnlineText.Of))
                return;
            field.value = "";
            // who had asked first is a friend at once
            Ctx.Toast(Friends.List.outgoing.Count > before ? "Request sent" : "You are friends now");
        }

        // done: null says nothing when it worked
        async Task<bool> Do(System.Func<Task<string>> action, string done, System.Func<string, string> words = null)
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
                if (wrong != null || done != null)
                    Ctx.Toast(wrong == null ? done : (words ?? OnlineText.OfFriend)(wrong));
                return wrong == null;
            }
            finally
            {
                busy = false;
            }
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
                    Ctx.Toast(wrong == Codes.NotFound ? $"{Name(f)} has no camp to show yet" : OnlineText.Of(wrong == Codes.BadInput ? "" : wrong));
            }
            finally
            {
                busy = false;
            }
        }

        void Fill()
        {
            list.Clear();
            if (!Friends.Loaded)
            {
                list.Add(WindowParts.Hint("Asking the server..."));
                return;
            }

            FriendsOut all = Friends.List;
            Block("Requests", all.incoming, f => new[]
            {
                Knob("Accept", "accept", f, () => Do(() => Friends.Answer(f.userId, true), $"{Name(f)} is your friend now"), "btn-primary"),
                Knob("Decline", "decline", f, () => Do(() => Friends.Answer(f.userId, false), "Declined")),
                Knob("Block", "block", f, () => Do(() => Friends.Block(f.userId), $"{Name(f)} is blocked"))
            });
            Block($"Friends  {all.friends.Count} / {Friends.MaxFriends}", Friends.Sorted(), f => armed == f.userId
                ? new[]
                {
                    Knob("Remove", "remove", f, () => Do(() => Friends.Remove(f.userId), $"{Name(f)} removed"), "btn-primary"),
                    Knob("Block", "block", f, () => Do(() => Friends.Block(f.userId), $"{Name(f)} is blocked")),
                    Report(f),
                    Turn("Keep", null)
                }
                : new[] { Knob("Visit", "visit", f, () => Visit(f), "btn-primary"), Turn("More", f.userId) });
            if (all.friends.Count == 0)
                list.Add(WindowParts.Hint("No friends yet. Pass on your code, or type in the code of somebody you know."));
            Block("Asked", all.outgoing, f => new[] { Knob("Take back", "back", f, () => Do(() => Friends.Remove(f.userId), "Taken back")) });
            Block("Blocked", all.blocked, f => new[] { Knob("Unblock", "unblock", f, () => Do(() => Friends.Unblock(f.userId), $"{Name(f)} is no longer blocked")) });
        }

        static string Name(Friend f) => f.name.Length > 0 ? f.name : f.code;

        void Block(string title, List<Friend> people, System.Func<Friend, Button[]> buttons)
        {
            if (people.Count == 0)
                return;
            list.Add(WindowParts.Section(title));
            foreach (Friend f in people)
            {
                var row = UiKit.Div("friend-row");
                row.name = "friend-" + f.userId;
                row.EnableInClassList("online", f.online);
                // only friends show whether they are there
                bool known = f.online || f.lastSeen > 0;
                row.Add(known ? UiKit.Div("friend-light") : UiKit.Div("friend-light", "none"));
                var level = UiKit.Div("level-badge");
                level.Add(UiKit.Text(f.level.ToString(), "level-number"));
                row.Add(level);
                var text = UiKit.Div("friend-text");
                text.Add(UiKit.Text(Name(f), "friend-name"));
                string doing = OnlineText.Doing(f, OnlineService.Current.Now);
                text.Add(UiKit.Text(doing.Length > 0 ? $"{f.code}  ·  {doing}" : f.code, "friend-sub"));
                row.Add(text);
                foreach (Button b in buttons(f))
                    row.Add(b);
                list.Add(row);
            }
        }

        Button Knob(string text, string id, Friend f, System.Func<Task> action, string look = "plain")
        {
            Button button = UiKit.Btn(text, () =>
            {
                armed = null;
                _ = action();
            }, "btn-small", look);
            button.name = id + "-" + f.userId;
            return button;
        }

        Button Report(Friend f)
        {
            Button button = UiKit.Btn("Report", () => ReportPopup.Show(Ctx, ReportIn.OfPlayer, f.userId, Name(f)), "btn-small", "plain");
            button.name = "report-" + f.userId;
            return button;
        }

        Button Turn(string text, string userId) => UiKit.Btn(text, () =>
        {
            armed = userId;
            Fill();
        }, "btn-small", "plain");
    }
}
