using System.Collections.Generic;

namespace Dustline.Online
{
    public enum AskKind
    {
        // somebody wants to be a friend
        Friend,
        // a clan wants the player
        ClanInvite,
        // somebody wants into the clan the player runs
        ClanRequest,
        // somebody wants to go on a raid together
        Coop
    }

    // Somebody waits for a yes or no of the player.
    public sealed class Ask
    {
        public AskKind Kind;
        // of the player who asks, or of the clan
        public string Id = "";
        // written by others: show them without rich text
        public string Name = "", Sub = "";
        public int Level;
        // only for ClanInvite
        public string Badge = "";
        public string Key => Kind + ":" + Id;
    }

    // What friends, the clan and its chat have to tell, for the pop-up and the messages in the camp. It only looks at the
    // lists the server sent last, so nothing here can go stale: an answered or withdrawn request is gone by itself.
    public sealed class SocialNews
    {
        // a longer message is cut in the camp, the chat shows all of it
        const int Cut = 60;

        readonly Friends friends;
        readonly Clans clans;
        readonly Chat chat;
        readonly CoopLobby coop;
        // put off by the player; they wait in the window with a red dot and come again after a restart
        readonly HashSet<string> later = new HashSet<string>();
        readonly Queue<string> words = new Queue<string>();
        readonly HashSet<string> hoped = new HashSet<string>(), askedClans = new HashSet<string>();
        long told;

        public SocialNews(Friends friends, Clans clans, Chat chat, CoopLobby coop = null)
        {
            this.friends = friends;
            this.clans = clans;
            this.chat = chat;
            this.coop = coop;
            if (coop != null)
            {
                coop.Changed += Tidy;
                coop.Said += words.Enqueue;
            }
            friends.Changed += OnFriends;
            clans.Changed += OnClans;
        }

        // The oldest question nobody has answered or put off, or null.
        public Ask Next()
        {
            foreach (Ask ask in All())
                if (!later.Contains(ask.Key))
                    return ask;
            return null;
        }

        public void Later(Ask ask) => later.Add(ask.Key);

        IEnumerable<Ask> All()
        {
            // first, these do not wait long
            if (coop != null && CoopLobby.Free)
                foreach (CoopInvite i in coop.Invites)
                    yield return new Ask { Kind = AskKind.Coop, Id = i.id, Name = OnlineText.Name(i.host), Sub = OnlineText.Place(i.map) + $"  ·  {i.players} / {CoopLobby.Seats} players", Level = i.host.level };
            foreach (Friend f in friends.List.incoming)
                yield return new Ask { Kind = AskKind.Friend, Id = f.userId, Name = OnlineText.Name(f), Sub = f.code, Level = f.level };
            foreach (ClanInvite i in clans.State.invites)
                yield return new Ask { Kind = AskKind.ClanInvite, Id = i.clan.id, Name = $"{i.clan.name}  [{i.clan.tag}]", Sub = "Invited by " + i.by, Badge = i.clan.badge };
            foreach (Friend f in clans.State.requests)
                yield return new Ask { Kind = AskKind.ClanRequest, Id = f.userId, Name = OnlineText.Name(f), Sub = f.code, Level = f.level };
        }

        // Something good to know, once. Null when there is nothing.
        public string TakeWords()
        {
            if (words.Count > 0)
                return words.Dequeue();

            // read at this moment: what the open chat has shown is no news any more
            if (chat.Unread == 0)
                return null;
            ChatMessage newest = null;
            int fresh = 0;
            foreach (ChatMessage m in chat.UnreadMessages())
                if (m.created > told)
                {
                    newest ??= m;
                    fresh++;
                }
            if (newest == null)
                return null;
            told = newest.created;
            if (fresh > 1)
                return $"{fresh} new messages in the clan chat";
            string text = newest.text.Length > Cut ? newest.text.Substring(0, Cut).TrimEnd() + "..." : newest.text;
            return $"{(newest.name.Length > 0 ? newest.name : newest.code)}: {text}";
        }

        void OnFriends()
        {
            foreach (Friend f in friends.List.friends)
                if (hoped.Contains(f.userId))
                    words.Enqueue($"{OnlineText.Name(f)} is your friend now");
            hoped.Clear();
            foreach (Friend f in friends.List.outgoing)
                hoped.Add(f.userId);
            Tidy();
        }

        void OnClans()
        {
            if (clans.InClan && askedClans.Contains(clans.State.clan.id))
                words.Enqueue($"Welcome to {clans.State.clan.name}");
            askedClans.Clear();
            foreach (Clan c in clans.State.asked)
                askedClans.Add(c.id);
            Tidy();
        }

        // Who takes a request back and asks again is new.
        void Tidy()
        {
            var open = new HashSet<string>();
            foreach (Ask ask in All())
                open.Add(ask.Key);
            // in a group nobody is asked, but what was put off stays put off
            if (coop != null)
                foreach (CoopInvite i in coop.Invites)
                    open.Add(AskKind.Coop + ":" + i.id);
            later.IntersectWith(open);
        }
    }
}
