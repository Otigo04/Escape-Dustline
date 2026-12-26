using System.Collections.Generic;
using System.Threading.Tasks;
using Dustline.Coop;
using Dustline.Online;
using Dustline.Raid;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The group for a co-op raid: who is in, whom one can ask, and for the host day or night and the start.
    // Style in Resources/UI/Coop.uss, the rows of people from Friends.uss.
    public sealed class CoopWindow : HubWindow
    {
        const long RefreshMs = 5000, FriendsMs = 8000;
        static RaidTime time = RaidTime.Day;

        VisualElement page;
        // Leave was tapped once
        bool leaving;
        bool busy;
        readonly CalmRebuild calm = new CalmRebuild();

        static OnlineService Service => OnlineService.Current;

        public static bool Available => Service != null && CoopSession.CanPlay(Map);
        static RaidMap Map => System.Array.Find(RaidMaps.All, m => m.Id == CoopSession.FirstMap);

        public override string Title => "Raid together";
        public override bool Wide => true;
        public override bool RebuildOnChange => false;

        public override void Build(VisualElement body)
        {
            foreach (string sheet in new[] { "UI/Friends", "UI/Coop" })
            {
                var style = Resources.Load<StyleSheet>(sheet);
                if (style != null && !body.styleSheets.Contains(style))
                    body.styleSheets.Add(style);
            }
            page = UiKit.Div("friends-page");
            PageFit.Fill(body, page, 60f, 110f);
            body.Add(page);
            if (Service == null)
            {
                page.Add(WindowParts.Hint("Raids with friends need a connection to the server."));
                return;
            }
            calm.Stop();
            Listen(false);
            Listen(true);
            Fill();
            // who is online changes, and invitations run out
            page.schedule.Execute(OnChanged).Every(RefreshMs);
            // after a raid the friends come home a little later: "In a raid" must not stand there for long
            page.schedule.Execute(() => _ = Service?.Friends.Load()).Every(FriendsMs);
        }

        public override void OnClose()
        {
            if (Service != null)
                Listen(false);
        }

        void Listen(bool on)
        {
            CoopLobby lobby = Service.Coop;
            lobby.Changed -= OnChanged;
            Service.Friends.Changed -= OnChanged;
            Service.Clans.Changed -= OnChanged;
            if (!on)
                return;
            lobby.Changed += OnChanged;
            Service.Friends.Changed += OnChanged;
            Service.Clans.Changed += OnChanged;
        }

        void OnChanged() => calm.Run(page, Fill);

        void Fill()
        {
            if (Service == null)
                return;
            Vector2 at = page.Q<ScrollView>("coop-people")?.scrollOffset ?? Vector2.zero;
            page.Clear();
            bool group = CoopSession.InGroup && CoopSession.Roster != null, host = !group || CoopSession.IsHost;
            Seats(group);

            var list = new ScrollView(ScrollViewMode.Vertical) { name = "coop-people" };
            list.AddToClassList("friends-list");
            list.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            list.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            list.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            DragScroll.Enable(list);
            page.Add(list);
            if (CoopLobby.Free)
                Invitations(list);
            if (host)
                People(list);
            else
            {
                list.Add(WindowParts.Hint($"{CoopSession.Roster.Seat(0)?.Shown} starts the raid on {Map.Name}. Get your gear ready: you can close this window meanwhile."));
                list.Add(WindowParts.Hint("What you find is yours. When you are down, a friend can get you back up. The raid ends when the host goes home."));
            }
            Foot(group, host);
            list.schedule.Execute(() => list.scrollOffset = at);
        }

        void Seats(bool group)
        {
            var row = UiKit.Div("coop-seats");
            for (int i = 0; i < CoopLobby.Seats; i++)
            {
                CoopSeat seat = group ? CoopSession.Roster.Seat(i) : null;
                bool me = group ? i == CoopSession.Me : i == 0;
                var card = UiKit.Div("coop-seat");
                card.name = "coop-seat-" + i;
                if (seat == null && !me)
                {
                    card.AddToClassList("free");
                    card.Add(UiKit.Text("Free seat", "coop-seat-sub"));
                    row.Add(card);
                    continue;
                }
                var level = UiKit.Div("level-badge");
                level.Add(UiKit.Text((seat?.level ?? Ctx.State.Profile.Level).ToString(), "level-number"));
                card.Add(level);
                var text = UiKit.Div("coop-seat-text");
                Label name = UiKit.Text(seat?.Shown ?? Ctx.State.Profile.Name, "coop-seat-name");
                name.enableRichText = false;
                text.Add(name);
                text.Add(UiKit.Text(seat != null && !seat.here ? "Line lost..." : (i == 0 ? "Host" : "Guest") + (me ? "  ·  you" : ""), "coop-seat-sub"));
                card.Add(text);
                row.Add(card);
            }
            page.Add(row);
        }

        // Friends and clan members who are there, everybody once.
        List<Friend> Reachable()
        {
            var all = Service.Friends.Sorted().FindAll(f => f.online);
            foreach (ClanMember m in Service.Clans.State.members)
                if (m.online && m.userId != Service.Session.UserId && !all.Exists(f => f.userId == m.userId))
                    all.Add(m.AsFriend());
            return all;
        }

        void Invitations(VisualElement list)
        {
            if (Service.Coop.Invites.Count == 0)
                return;
            list.Add(WindowParts.Section("They want you with them"));
            foreach (CoopInvite i in Service.Coop.Invites)
            {
                CoopInvite invite = i;
                VisualElement row = Row(invite.host, $"{OnlineText.Place(invite.map)}  ·  {invite.players} / {CoopLobby.Seats} players");
                Button join = UiKit.Btn("Join", () => _ = Do(() => Service.Coop.Join(invite.id), null), "btn-small", "btn-primary");
                join.name = "join-" + invite.host.userId;
                row.Add(join);
                list.Add(row);
            }
        }

        static VisualElement Row(Friend f, string sub)
        {
            var row = UiKit.Div("friend-row", "online");
            row.Add(UiKit.Div("friend-light"));
            var level = UiKit.Div("level-badge");
            level.Add(UiKit.Text(f.level.ToString(), "level-number"));
            row.Add(level);
            var text = UiKit.Div("friend-text");
            Label name = UiKit.Text(OnlineText.Name(f), "friend-name");
            name.enableRichText = false;
            text.Add(name);
            text.Add(UiKit.Text(sub, "friend-sub"));
            row.Add(text);
            return row;
        }

        void People(VisualElement list)
        {
            CoopRoster seats = CoopSession.Roster;
            List<Friend> people = Reachable().FindAll(f => seats == null || !seats.players.Exists(p => p.userId == f.userId));
            bool full = seats != null && seats.players.Count >= CoopLobby.Seats;
            if (people.Count == 0)
            {
                list.Add(WindowParts.Hint(full ? "Your group is full. Let's go." : "None of your other friends or clan members is online right now. Invite them here as soon as they are."));
                return;
            }
            list.Add(WindowParts.Section("Online now"));
            foreach (Friend f in people)
            {
                VisualElement row = Row(f, $"{f.code}  ·  {OnlineText.Doing(f, Service.Now)}");
                row.name = "coop-" + f.userId;
                bool asked = Service.Coop.Asked(f.userId), raiding = f.presence.state == Presence.Raid;
                Button invite = UiKit.Btn(asked ? "Invited" : raiding ? "In a raid" : "Invite", () => _ = Do(() => Service.Coop.Invite(f.userId), $"{OnlineText.Name(f)} is invited"), "btn-small", asked || raiding ? "plain" : "btn-primary");
                invite.name = "invite-" + f.userId;
                invite.SetEnabled(!asked && !raiding && !full);
                row.Add(invite);
                list.Add(row);
            }
        }

        void Foot(bool group, bool host)
        {
            var foot = UiKit.Div("coop-foot");
            if (host)
            {
                var times = UiKit.Div("segments");
                foreach (RaidTime option in new[] { RaidTime.Day, RaidTime.Night })
                {
                    RaidTime value = option;
                    Button b = UiKit.Btn(option.ToString(), () => { time = value; Fill(); }, "segment");
                    b.name = "coop-" + option.ToString().ToLowerInvariant();
                    b.EnableInClassList("selected", option == time);
                    times.Add(b);
                }
                foot.Add(times);
                foot.Add(UiKit.Text(Map.Name + (time == RaidTime.Night ? ", tougher enemies" : ""), "coop-where"));
            }
            foot.Add(UiKit.Div("friends-gap"));
            if (group)
            {
                bool sure = leaving;
                Button leave = UiKit.Btn(sure ? "Really leave?" : "Leave", () =>
                {
                    if (!sure)
                    {
                        leaving = true;
                        Fill();
                        return;
                    }
                    leaving = false;
                    CoopSession.Leave();
                }, "btn-small", "plain");
                leave.name = "coop-leave";
                foot.Add(leave);
            }
            if (host)
            {
                Button start = UiKit.Btn("Start raid", Start, "btn-small", "btn-primary");
                start.name = "coop-start";
                start.SetEnabled(group && CoopSession.Roster.players.FindAll(p => p.here).Count > 1);
                foot.Add(start);
            }
            page.Add(foot);
        }

        // done: null says nothing when it worked
        async Task Do(System.Func<Task<string>> action, string done)
        {
            if (!Ready())
                return;
            if (busy)
            {
                Ctx.Toast(OnlineText.StillBusy);
                return;
            }
            busy = true;
            try
            {
                string wrong = await action();
                if (wrong != null || done != null)
                    Ctx.Toast(wrong == null ? done : OnlineText.OfCoop(wrong));
            }
            finally
            {
                busy = false;
            }
        }

        bool Ready()
        {
            if (Ctx.State.Equipment.Weapon != null)
                return true;
            Ctx.Toast(OnlineText.OfCoop(CoopSession.NoWeapon));
            return false;
        }

        void Start()
        {
            if (Ready() && !CoopSession.Begin(Map, time, Ctx.State))
                Ctx.Toast("The group is not ready");
        }
    }
}
