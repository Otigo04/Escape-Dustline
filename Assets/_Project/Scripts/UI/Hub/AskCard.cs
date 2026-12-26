using System;
using System.Threading.Tasks;
using Dustline.Online;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The pop-up in the camp when somebody waits for an answer: a friend request, an invitation to a clan, or somebody who
    // wants into the clan. One at a time. Style in Resources/UI/Social.uss.
    public sealed class AskCard
    {
        // A thumb that was on its way to something else must not answer.
        const long GuardMs = 500;
        // the message about the last answer is read before the next question lies under it
        const float Pause = 3f;

        readonly VisualElement layer, holder;
        readonly Action<string> toast;
        Ask shown;
        bool busy;
        float nextAt;

        // the player is in a group for a raid now
        public Action OpenGroup;

        public bool IsOpen => shown != null;

        // The camp screen shows the card now; the line of the studio makes room.
        public static bool Showing { get; private set; }

        public AskCard(VisualElement root, Action<string> toast)
        {
            this.toast = toast;
            layer = UiKit.Div("ask-layer");
            layer.name = "ask-layer";
            foreach (string sheet in new[] { "UI/Clans", "UI/Social" })
            {
                var style = Resources.Load<StyleSheet>(sheet);
                if (style != null)
                    layer.styleSheets.Add(style);
            }
            layer.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            holder = UiKit.Div("ask-holder");
            layer.Add(holder);
            layer.style.display = DisplayStyle.None;
            root.Add(layer);
        }

        // Every frame. free: the player stands in the camp and nothing else is open.
        public void Tick(OnlineService service, bool free)
        {
            if (busy)
                return;
            Ask next = service == null || !free && shown == null ? null : service.News.Next();
            if (next != null && next.Key != shown?.Key && Time.unscaledTime < nextAt)
                next = null;
            if (next?.Key != shown?.Key)
                Show(service, next);
        }

        public void Hide()
        {
            shown = null;
            Showing = false;
            layer.style.display = DisplayStyle.None;
        }

        void Show(OnlineService service, Ask ask)
        {
            holder.Clear();
            if (ask == null)
            {
                Hide();
                return;
            }
            shown = ask;
            Showing = true;

            VisualElement panel = ReportPopup.Panel();
            panel.AddToClassList("ask-card");
            panel.Add(UiKit.Text(ask.Kind == AskKind.Friend ? "Friend request" : ask.Kind == AskKind.ClanInvite ? "Clan invitation" : ask.Kind == AskKind.Coop ? "Raid together?" : "Wants to join your clan", "ask-title"));

            var who = UiKit.Div("ask-who");
            if (ask.Kind == AskKind.ClanInvite)
                who.Add(new ClanBadge(ask.Badge));
            else
            {
                var level = UiKit.Div("level-badge");
                level.Add(UiKit.Text(ask.Level.ToString(), "level-number"));
                who.Add(level);
            }
            var text = UiKit.Div("ask-text");
            Label name = UiKit.Text(ask.Name, "ask-name"), sub = UiKit.Text(ask.Sub, "ask-sub");
            name.enableRichText = sub.enableRichText = false;
            text.Add(name);
            text.Add(sub);
            who.Add(text);
            panel.Add(who);

            var buttons = UiKit.Div("ask-buttons");
            Button Knob(string id, string words, Action action, string look = null)
            {
                Button b = UiKit.Btn(words, action, "btn-small", "plain", look);
                b.name = id;
                b.focusable = false;
                buttons.Add(b);
                return b;
            }
            Knob("ask-later", "Later", () => service.News.Later(ask));
            Knob("ask-no", "Decline", () => _ = Answer(service, ask, false));
            Knob("ask-yes", ask.Kind == AskKind.ClanInvite || ask.Kind == AskKind.Coop ? "Join" : "Accept", () => _ = Answer(service, ask, true), "btn-primary");
            buttons.pickingMode = PickingMode.Ignore;
            buttons.SetEnabled(false);
            buttons.schedule.Execute(() => buttons.SetEnabled(!busy)).StartingIn(GuardMs);
            panel.Add(buttons);
            holder.Add(panel);
            layer.style.display = DisplayStyle.Flex;
            UiKit.PopIn(panel);
        }

        async Task Answer(OnlineService service, Ask ask, bool yes)
        {
            if (busy)
                return;
            busy = true;
            holder.Q(className: "ask-buttons")?.SetEnabled(false);
            bool armed = Save.GameSession.Current.Equipment.Weapon != null;
            string wrong;
            try
            {
                switch (ask.Kind)
                {
                    case AskKind.Friend: wrong = await service.Friends.Answer(ask.Id, yes); break;
                    case AskKind.Coop:
                        wrong = !yes ? await service.Coop.Decline(ask.Id) : armed ? await service.Coop.Join(ask.Id) : Dustline.Coop.CoopSession.NoWeapon;
                        break;
                    case AskKind.ClanInvite: wrong = await (yes ? service.Clans.Join(ask.Id) : service.Clans.Cancel(ask.Id)); break;
                    default: wrong = await service.Clans.Answer(ask.Id, yes); break;
                }
            }
            finally
            {
                busy = false;
                nextAt = Time.unscaledTime + Pause;
            }
            if (wrong != null)
            {
                toast(ask.Kind == AskKind.Coop ? OnlineText.OfCoop(wrong) : ask.Kind == AskKind.Friend ? OnlineText.OfFriend(wrong) : OnlineText.OfClan(wrong));
                // it waits in the window, the pop-up does not ask in circles
                service.News.Later(ask);
            }
            else if (yes && ask.Kind == AskKind.Coop)
                OpenGroup?.Invoke();
            else if (yes)
                toast(ask.Kind == AskKind.Friend ? $"{ask.Name} is your friend now" : ask.Kind == AskKind.ClanInvite ? $"Welcome to {ask.Name}" : $"{ask.Name} is in your clan now");
        }

        // Fast enter play mode keeps statics.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() => Showing = false;
    }
}
