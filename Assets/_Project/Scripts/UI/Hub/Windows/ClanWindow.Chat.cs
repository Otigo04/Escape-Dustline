using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dustline.Online;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The chat page of the clan. The field stands on top and the newest message right below it, because the keyboard of a
    // phone covers the lower half. A tap on a message of somebody else offers to report or block.
    public sealed partial class ClanWindow
    {
        const long ChatMs = 3000;

        string typed = "";
        bool asking;
        Button older;

        static Chat Chat => OnlineService.Current.Chat;

        void ChatHead(VisualElement head)
        {
            if (!Chat.Rules)
            {
                head.Add(UiKit.Text("Clan chat", "friends-label"));
                return;
            }
            TextField field = Field("chat-field", "Write to the clan", Chat.MaxLength, typed, v => typed = v);
            field.AddToClassList("chat-field");
            field.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode != UnityEngine.KeyCode.Return && e.keyCode != UnityEngine.KeyCode.KeypadEnter)
                    return;
                e.StopPropagation();
                _ = Say(field);
            }, TrickleDown.TrickleDown);
            head.Add(field);
            Button send = Named("chat-send", UiKit.Btn("Send", () => _ = Say(field), "btn-small", "btn-primary", "plain"));
            bool muted = Chat.MutedUntil > OnlineService.Current.Now;
            field.SetEnabled(!muted);
            send.SetEnabled(!muted);
            head.Add(send);
        }

        async Task LoadChat()
        {
            if (page != Page.Chat || asking)
                return;
            asking = true;
            string wrong = await Chat.Load();
            asking = false;
            // a lost line shows on its own screen
            if (wrong != null && wrong != Codes.NoConnection && page == Page.Chat && !Chat.Loaded)
            {
                list.Clear();
                list.Add(WindowParts.Hint(OnlineText.OfChat(wrong)));
            }
        }

        async Task Say(TextField field)
        {
            string text = field.value.Trim();
            if (text.Length == 0 || busy)
                return;
            busy = true;
            string wrong;
            try
            {
                wrong = await Chat.Send(text);
            }
            finally
            {
                busy = false;
            }
            // what was refused stays in the field, to change it
            if (wrong != null)
                Ctx.Toast(OnlineText.OfChat(wrong));
            else if (field.value.Trim() == text)
                field.value = typed = "";
        }

        // the state the head was built for
        bool headRules;
        long headMuted;

        void OnChat()
        {
            if (page != Page.Chat)
                return;
            calmChat.Run(list, () =>
            {
                if (headRules != Chat.Rules || headMuted != Chat.MutedUntil)
                    Ctx.Host.Rebuild();
                else
                    Fill();
            });
        }

        void FillChat()
        {
            headRules = Chat.Rules;
            headMuted = Chat.MutedUntil;
            if (!Chat.Loaded)
            {
                list.Add(WindowParts.Hint("Asking the server..."));
                return;
            }
            if (!Chat.Rules)
            {
                list.Add(WindowParts.Section("Before you write"));
                foreach (string rule in new[]
                {
                    "Be decent. No insults, no hate, no threats, nothing sexual.",
                    "No links, phone numbers or addresses, neither yours nor those of others.",
                    "Tap a message to report it or to block who wrote it.",
                    "We read what is reported. Who breaks the rules is muted or banned."
                })
                    list.Add(UiKit.Text(rule, "clan-description"));
                list.Add(Named("chat-agree", UiKit.Btn("I agree", () => _ = Agree(), "btn-small", "btn-primary", "plain", "chat-agree")));
                return;
            }
            if (Chat.MutedUntil > OnlineService.Current.Now)
            {
                long left = Chat.MutedUntil - OnlineService.Current.Now;
                string time = left >= 172800 ? $"{left / 86400} days" : left >= 7200 ? $"{left / 3600} hours" : $"{Math.Max(1, left / 60)} min";
                list.Add(Plain($"You cannot write for {time}. {Chat.MuteText}", "hint", "chat-muted"));
            }
            if (Chat.Messages.Count == 0)
                list.Add(WindowParts.Hint("Nobody wrote anything yet."));
            foreach (ChatMessage m in Chat.Messages)
                list.Add(Line(m));
            if (Chat.More)
            {
                older = Named("chat-older", UiKit.Btn("Older messages", () =>
                {
                    older.SetEnabled(false);
                    _ = LoadOlder(older);
                }, "btn-small", "plain", "chat-older"));
                list.Add(older);
            }
            Chat.MarkRead();
        }

        static async Task LoadOlder(Button button)
        {
            // the page is only built again when there is something new
            await Chat.Older();
            button.SetEnabled(true);
        }

        async Task Agree()
        {
            string wrong = await Chat.AcceptRules();
            if (wrong != null)
                Ctx.Toast(OnlineText.OfChat(wrong));
        }

        // Text somebody else wrote: signs like < stay signs.
        static Label Plain(string text, params string[] classes)
        {
            Label l = UiKit.Text("", classes);
            l.enableRichText = false;
            l.parseEscapeSequences = false;
            l.text = text;
            return l;
        }

        VisualElement Line(ChatMessage m)
        {
            string ago = OnlineText.Ago(m.at, OnlineService.Current.Now), name = m.name.Length > 0 ? m.name : m.code;
            if (m.kind != ChatMessage.Text)
                return Plain($"{OnlineText.Happened(m, name)}  ·  {ago}", "chat-event");
            bool mine = m.userId == OnlineService.Current.Session.UserId;
            var row = UiKit.Div("chat-line");
            row.name = "chat-" + m.id;
            row.EnableInClassList("mine", mine);
            var top = UiKit.Div("chat-top");
            top.pickingMode = PickingMode.Ignore;
            top.Add(Plain(name, "chat-name"));
            top.Add(UiKit.Text($"level {m.level}  ·  {ago}", "chat-time"));
            row.Add(top);
            bool there = !m.gone && !m.hidden;
            row.Add(Plain(m.gone ? "This message was removed." : m.hidden ? "This message was reported and is being checked." : m.text, "chat-text", there ? "" : "away"));
            if (!mine && there)
            {
                Audio.UiSounds.Taps(row);
                row.RegisterCallback<ClickEvent>(_ => MessageChoices(m, name));
            }
            return row;
        }

        void MessageChoices(ChatMessage m, string name)
        {
            VisualElement panel = ReportPopup.Panel();
            panel.Add(Plain(name, "popup-name"));
            panel.Add(Plain(m.text, "popup-text"));
            var buttons = UiKit.Div("clan-popup-buttons");
            buttons.Add(Named("chat-report", UiKit.Btn("Report", () => ReportPopup.Show(Ctx, ReportIn.OfMessage, m.id, "this message"), "btn-small", "plain")));
            buttons.Add(Named("chat-block", UiKit.Btn("Block player", () => Sure($"Block {name}?", "Their messages disappear for you, and they cannot ask to be your friend.", "Block", async () =>
            {
                string wrong = await OnlineService.Current.Friends.Block(m.userId);
                if (wrong == null)
                    Chat.Forget(m.userId);
                return wrong;
            }, $"{name} is blocked"), "btn-small", "plain")));
            buttons.Add(Named("chat-close", UiKit.Btn("Close", Ctx.Host.HidePopup, "btn-small", "btn-primary", "plain")));
            panel.Add(buttons);
            Ctx.Host.ShowPopup(panel);
        }
    }
}
