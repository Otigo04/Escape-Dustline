using System;
using System.Collections.Generic;
using System.Linq;

namespace Dustline.Online
{
    // The clan chat of the server in memory. The same rules as src/chat.ts of the real one, the word filter is one word.
    public sealed partial class FakeServer
    {
        const int ChatPause = 3, ChatRepeat = 60;

        public readonly Dictionary<string, List<ChatMessage>> ChatOf = new Dictionary<string, List<ChatMessage>>();
        public readonly HashSet<string> ChatRules = new HashSet<string>();
        public readonly Dictionary<string, (long until, string text)> Muted = new Dictionary<string, (long, string)>();
        readonly Dictionary<string, (long at, string text)> chatLast = new Dictionary<string, (long, string)>();
        // microseconds; every message a little later than the one before
        long chatClock;

        public ChatMessage Say(string clan, Account who, string kind, string text, string by = "")
        {
            if (!ChatOf.TryGetValue(clan, out List<ChatMessage> list))
                ChatOf[clan] = list = new List<ChatMessage>();
            chatClock = Math.Max(chatClock + 1, Now * 1_000_000);
            var m = new ChatMessage
            {
                id = "message-" + chatClock, at = chatClock / 1_000_000, created = chatClock, updated = chatClock, userId = who.Id, code = who.Code, name = who.Name, level = who.Level,
                kind = kind, text = text, by = by
            };
            list.Add(m);
            return m;
        }

        // What a moderator or several reports do.
        public void Change(ChatMessage m, bool hidden, bool gone)
        {
            chatClock = Math.Max(chatClock + 1, Now * 1_000_000);
            m.hidden = hidden;
            m.gone = gone;
            m.updated = chatClock;
        }

        object RunChat(Account me, string rpc, object data, out string error)
        {
            error = null;
            if (rpc == Rpc.ChatRules)
            {
                ChatRules.Add(me.Id);
                return new Nothing();
            }
            var d = (ChatIn)data;
            FakeClan mine = ClanOf(me.Id);
            error = mine == null ? Codes.NotFound : rpc == Rpc.ChatSend ? Refuse(me, d.text.Trim()) : null;
            if (error != null)
                return null;
            string clan = mine.Card.id;
            if (rpc == Rpc.ChatSend)
            {
                chatLast[me.Id] = (Now, d.text.Trim());
                Say(clan, me, ChatMessage.Text, d.text.Trim());
            }
            IEnumerable<ChatMessage> all = ChatOf.TryGetValue(clan, out List<ChatMessage> list) ? list : new List<ChatMessage>();
            List<ChatMessage> shown = d.before > 0 ? all.Where(m => m.created < d.before).Reverse().Take(Chat.Page).Reverse().ToList()
                : d.after > 0 ? all.Where(m => m.updated > d.after - 2_000_000).ToList()
                : all.Reverse().Take(Chat.Page).Reverse().ToList();
            Muted.TryGetValue(me.Id, out (long until, string text) mute);
            return new ChatOut
            {
                messages = shown.Where(m => !me.Blocked.Contains(m.userId)).Select(m => new ChatMessage
                {
                    id = m.id, at = m.at, created = m.created, updated = m.updated, userId = m.userId, code = m.code, name = m.name, level = m.level, kind = m.kind,
                    text = m.hidden || m.gone ? "" : m.text, by = m.by, hidden = m.hidden, gone = m.gone
                }).ToList(),
                cursor = shown.Select(m => m.updated).DefaultIfEmpty(d.after).Max(), rules = ChatRules.Contains(me.Id),
                mutedUntil = mute.until > Now ? mute.until : 0, muteText = mute.until > Now ? mute.text : ""
            };
        }

        string Refuse(Account me, string text)
        {
            if (text.Length == 0 || text.Length > Chat.MaxLength)
                return Codes.BadInput;
            if (!ChatRules.Contains(me.Id))
                return Codes.Rules;
            if (Muted.TryGetValue(me.Id, out (long until, string text) mute) && mute.until > Now)
                return Codes.Muted;
            if (chatLast.TryGetValue(me.Id, out (long at, string text) last))
            {
                if (Now - last.at < ChatPause)
                    return Codes.Slow;
                if (last.text == text && Now - last.at < ChatRepeat)
                    return Codes.Repeat;
            }
            return text.Contains("www.") ? Codes.Link : text.Contains("badword") ? Codes.Words : null;
        }
    }
}
