using System;
using System.Collections.Generic;

namespace Dustline.Online
{
    // What goes over the line for clans. The contract is in Multiplayer/plaene/06-clans-chat.md.
    [Serializable]
    public sealed class Clan
    {
        // who gets in: everybody, after a question, only with an invitation
        public const string Open = "open", Request = "request", Invite = "invite";

        // empty: no clan
        public string id = "";
        public string name = "", tag = "", description = "";
        // "shape-symbol-color-color", see ClanBadge
        public string badge = "";
        public string join = "", language = "";
        public int minLevel, members, maxMembers;
    }

    // The fields of Friend and the place in the clan. JsonUtility reads no inherited lists, so they stand here again.
    [Serializable]
    public sealed class ClanMember
    {
        public const string Leader = "leader", CoLeader = "co", Member = "member";

        public string userId = "", name = "", code = "";
        public int level;
        public bool online;
        public Presence presence = new Presence();
        // unix seconds
        public long lastSeen, since;
        public string role = "";

        public Friend AsFriend() => new Friend { userId = userId, name = name, code = code, level = level, online = online, presence = presence, lastSeen = lastSeen };
    }

    [Serializable]
    public sealed class ClanInvite
    {
        public Clan clan = new Clan();
        // name of who asked
        public string by = "";
    }

    // The answer to every change.
    [Serializable]
    public sealed class ClanOut
    {
        public Clan clan = new Clan();
        // of the player: ClanMember.Leader, CoLeader, Member, or empty
        public string role = "";
        public List<ClanMember> members = new List<ClanMember>();
        // who wants in, only for the leader and co-leaders
        public List<Friend> requests = new List<Friend>();
        public List<ClanInvite> invites = new List<ClanInvite>();
        // the clans the player asked
        public List<Clan> asked = new List<Clan>();
        // unix seconds: the next clan is possible from then on, 0 at once
        public long waitUntil;
    }

    [Serializable]
    public sealed class ClansOut
    {
        public List<Clan> clans = new List<Clan>();
    }

    [Serializable]
    public sealed class ClanShowOut
    {
        public Clan clan = new Clan();
        public List<ClanMember> members = new List<ClanMember>();
    }

    [Serializable]
    public sealed class ClanFindIn
    {
        // empty: suggestions in this language
        public string text = "", language = "";
    }

    [Serializable]
    public sealed class ClanIdIn
    {
        public string id = "";
    }

    // clan_create, and clan_edit without name and tag
    [Serializable]
    public sealed class ClanIn
    {
        public string name = "", tag = "", description = "", badge = "", join = Clan.Open, language = "en";
        public int minLevel = 1;
    }

    // answer, invite, role, kick: each takes the fields it needs
    [Serializable]
    public sealed class ClanPersonIn
    {
        public string userId = "", code = "", role = "";
        public bool accept;
    }

    // report: something a player should not have to read
    [Serializable]
    public sealed class ReportIn
    {
        public const string OfMessage = "message", OfPlayer = "player", OfClan = "clan";

        public string kind = "", id = "";
        // threat, sexual, hate, insult, contact, cheating, spam, other
        public string reason = "";
        // what the player adds in their own words, may be empty
        public const int MaxNote = 300;
        public string note = "";
    }
}
