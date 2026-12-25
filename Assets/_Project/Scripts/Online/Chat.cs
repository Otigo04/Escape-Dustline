using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Dustline.Online
{
    [Serializable]
    public sealed class ChatMessage
    {
        public const string Text = "text", Joined = "joined", Left = "left", Kicked = "kicked";

        public string id = "";
        // unix seconds
        public long at;
        // microseconds, for sorting and as the place to ask on from
        public long created, updated;
        public string userId = "", code = "", name = "";
        public int level;
        // Text, or what happened in the clan (joined, left, kicked, role_leader, role_co, role_member)
        public string kind = Text;
        // written by somebody else: show it without rich text
        public string text = "";
        // who did it, for what happened in the clan
        public string by = "";
        // reported by several, removed by a moderator
        public bool hidden, gone;
    }

    [Serializable]
    public sealed class ChatIn
    {
        // "clan"
        public string channel = "clan", text = "";
        // ask for what is newer than the cursor, or older than a message
        public long after, before;
    }

    [Serializable]
    public sealed class ChatOut
    {
        public List<ChatMessage> messages = new List<ChatMessage>();
        public long cursor;
        // the player agreed to the rules
        public bool rules;
        // unix seconds, 0 when the player may write
        public long mutedUntil;
        public string muteText = "";
    }

    [Serializable]
    public sealed class RulesIn
    {
        public bool accept = true;
    }

    // The chat of the clan: what came so far, put together by id, because a message can come twice or change later
    // (hidden, gone). Rules and limits are the server's (plan 6).
    public sealed class Chat
    {
        public const int MaxLength = 200, Kept = 300, Page = 50;

        readonly OnlineSession session;
        readonly Func<string> readSeen;
        readonly Action<string> writeSeen;
        readonly Dictionary<string, ChatMessage> byId = new Dictionary<string, ChatMessage>();
        string clan = "";
        long cursor, seen;

        // newest first
        public List<ChatMessage> Messages { get; private set; } = new List<ChatMessage>();
        public bool Loaded { get; private set; }
        public bool Rules { get; private set; }
        public long MutedUntil { get; private set; }
        public string MuteText { get; private set; } = "";
        // there may be older ones on the server
        public bool More { get; private set; }
        public event Action Changed;

        // readSeen, writeSeen: keeps up to where the player has read, over a restart
        public Chat(OnlineSession session, Func<string> readSeen = null, Action<string> writeSeen = null)
        {
            this.session = session;
            this.readSeen = readSeen;
            this.writeSeen = writeSeen;
        }

        // Another clan, another chat. An empty id: no clan.
        public void Enter(string clanId)
        {
            if (clanId == clan)
                return;
            clan = clanId;
            byId.Clear();
            Messages = new List<ChatMessage>();
            cursor = 0;
            Loaded = More = false;
            string[] kept = (readSeen?.Invoke() ?? "").Split(':');
            seen = kept.Length == 2 && kept[0] == clan && long.TryParse(kept[1], out long at) ? at : 0;
            Changed?.Invoke();
        }

        // What others wrote since the player last looked.
        public int Unread
        {
            get
            {
                int count = 0;
                foreach (ChatMessage _ in UnreadMessages())
                    count++;
                return count;
            }
        }

        // newest first
        public IEnumerable<ChatMessage> UnreadMessages()
        {
            foreach (ChatMessage m in Messages)
                if (m.created > seen && m.kind == ChatMessage.Text && !m.hidden && !m.gone && m.userId != session.UserId)
                    yield return m;
        }

        public void MarkRead()
        {
            if (Messages.Count == 0 || Messages[0].created <= seen)
                return;
            seen = Messages[0].created;
            writeSeen?.Invoke(clan + ":" + seen);
        }

        // Each returns the code of what went wrong, or null.
        public Task<string> Load() => Ask(Rpc.ChatList, new ChatIn { after = cursor });
        public Task<string> Older() => Messages.Count == 0 ? Load() : Ask(Rpc.ChatList, new ChatIn { before = Messages[Messages.Count - 1].created });
        public Task<string> Send(string text) => Ask(Rpc.ChatSend, new ChatIn { text = text, after = cursor });

        public async Task<string> AcceptRules()
        {
            RpcResult<Nothing> answer = await session.Send<RulesIn, Nothing>(Rpc.ChatRules, new RulesIn());
            if (!answer.Ok)
                return answer.Code;
            Rules = true;
            Changed?.Invoke();
            return null;
        }

        // Somebody the player just blocked: the server leaves them out from now on, here they go at once.
        public void Forget(string userId)
        {
            foreach (ChatMessage m in Messages)
                if (m.userId == userId)
                    byId.Remove(m.id);
            Sort();
            Changed?.Invoke();
        }

        async Task<string> Ask(string rpc, ChatIn what)
        {
            string asked = clan;
            RpcResult<ChatOut> answer = await session.Send<ChatIn, ChatOut>(rpc, what);
            if (!answer.Ok)
                return answer.Code;
            // the player left the clan meanwhile
            if (asked != clan)
                return null;
            ChatOut got = answer.Data;
            bool news = !Loaded || Rules != got.rules || MutedUntil != got.mutedUntil;
            foreach (ChatMessage m in got.messages)
            {
                news |= !byId.TryGetValue(m.id, out ChatMessage old) || old.updated != m.updated;
                byId[m.id] = m;
            }
            if (what.before > 0)
            {
                news |= More;
                More = got.messages.Count >= Page && byId.Count < Kept;
            }
            else
            {
                if (!Loaded)
                    More = got.messages.Count >= Page;
                cursor = Math.Max(cursor, got.cursor);
            }
            Rules = got.rules;
            MutedUntil = got.mutedUntil;
            MuteText = got.muteText;
            Sort();
            // new in this clan: the old talk is not news
            if (!Loaded && seen == 0)
                MarkRead();
            Loaded = true;
            if (news)
                Changed?.Invoke();
            return null;
        }

        void Sort()
        {
            Messages = new List<ChatMessage>(byId.Values);
            Messages.Sort((a, b) => a.created != b.created ? b.created.CompareTo(a.created) : string.CompareOrdinal(b.id, a.id));
            for (int i = Messages.Count - 1; i >= Kept; i--)
            {
                byId.Remove(Messages[i].id);
                Messages.RemoveAt(i);
            }
        }
    }
}
