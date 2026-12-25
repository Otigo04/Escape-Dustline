using System;
using System.Collections.Generic;
using System.Linq;

namespace Dustline.Online
{
    // Clans on the server in memory. The same rules as src/clans.ts of the real one.
    public sealed partial class FakeServer
    {
        public const int ClanSize = 30;
        const int ClanRequests = 5, LeaveWait = 3600, Absent = 30 * 86400;

        public sealed class FakeClan
        {
            public Clan Card;
            // in the order they came
            public readonly List<ClanMember> Members = new List<ClanMember>();
            public readonly List<string> Applicants = new List<string>();
        }

        public readonly Dictionary<string, FakeClan> ClansById = new Dictionary<string, FakeClan>();
        // account and clan, who invited
        readonly Dictionary<(string, string), string> clanInvites = new Dictionary<(string, string), string>();
        readonly Dictionary<string, long> clanWait = new Dictionary<string, long>();
        public readonly List<ReportIn> Reports = new List<ReportIn>();
        int clansMade;

        FakeClan ClanOf(string userId) => ClansById.Values.FirstOrDefault(c => c.Members.Any(m => m.userId == userId));

        public FakeClan MakeClan(Account leader, ClanIn d)
        {
            var clan = new FakeClan { Card = new Clan { id = "clan-" + ++clansMade, name = d.name, tag = d.tag, maxMembers = ClanSize } };
            Dress(clan.Card, d);
            ClansById[clan.Card.id] = clan;
            PutIn(clan, leader.Id, ClanMember.Leader);
            return clan;
        }

        static void Dress(Clan card, ClanIn d)
        {
            card.description = d.description;
            card.badge = d.badge;
            card.join = d.join;
            card.language = d.language;
            card.minLevel = d.minLevel;
        }

        public void PutIn(FakeClan clan, string userId, string role = ClanMember.Member)
        {
            foreach (FakeClan other in ClansById.Values)
                other.Applicants.Remove(userId);
            foreach (var key in clanInvites.Keys.Where(k => k.Item1 == userId).ToList())
                clanInvites.Remove(key);
            clan.Members.Add(new ClanMember { userId = userId, role = role, since = Now });
            if (clan.Members.Count > 1)
                Say(clan.Card.id, Find(userId), ChatMessage.Joined, "");
        }

        static bool Sound(ClanIn d) => d.description.Length <= Clans.MaxDescription && d.badge.Split('-').Length == 4 && d.minLevel >= 1 && d.minLevel <= 50
            && (d.join == Clan.Open || d.join == Clan.Request || d.join == Clan.Invite);

        object RunClan(Account me, string rpc, object data, out string error)
        {
            error = null;
            if (rpc == Rpc.ClanFind)
            {
                var find = (ClanFindIn)data;
                string text = find.text.Trim();
                IEnumerable<Clan> all = ClansById.Values.Select(Card);
                all = text.Length > 0
                    ? all.Where(c => c.name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0 || c.tag == text.TrimStart('#').ToUpperInvariant())
                    : all.Where(c => c.members < c.maxMembers && c.join != Clan.Invite && c.minLevel <= me.Level).OrderByDescending(c => c.language == find.language);
                return new ClansOut { clans = all.Take(20).ToList() };
            }
            if (rpc == Rpc.ClanShow)
            {
                if (!ClansById.TryGetValue(((ClanIdIn)data).id, out FakeClan shown))
                    error = Codes.NotFound;
                return shown == null ? null : new ClanShowOut { clan = Card(shown), members = People(shown, false) };
            }
            error = ChangeClan(me, rpc, data);
            return StateOf(me);
        }

        string ChangeClan(Account me, string rpc, object data)
        {
            FakeClan mine = ClanOf(me.Id);
            ClanMember self = mine?.Members.First(m => m.userId == me.Id);
            int rank = self != null ? Clans.Rank(self.role) : 3;
            bool waits = clanWait.TryGetValue(me.Id, out long until) && until > Now;
            var person = data as ClanPersonIn;
            ClanMember other = person != null ? mine?.Members.FirstOrDefault(m => m.userId == person.userId) : null;
            FakeClan wanted = null;
            if (data is ClanIdIn idIn)
                ClansById.TryGetValue(idIn.id, out wanted);
            switch (rpc)
            {
                case Rpc.ClanGet:
                    return null;
                case Rpc.ClanCreate:
                    var d = (ClanIn)data;
                    if (!Sound(d) || d.tag.Length < 2 || d.tag.Length > Clans.MaxTag)
                        return Codes.BadInput;
                    if (d.name.Trim().Length < 3 || d.name.Length > Clans.MaxName || (d.name + d.description).Contains("badword"))
                        return Codes.NameRejected;
                    if (mine != null)
                        return Codes.Already;
                    if (me.Level < Clans.CreateLevel)
                        return Codes.Level;
                    if (waits)
                        return Codes.Wait;
                    if (ClansById.Values.Any(c => string.Equals(c.Card.name, d.name, StringComparison.OrdinalIgnoreCase)))
                        return Codes.NameTaken;
                    if (ClansById.Values.Any(c => c.Card.tag == d.tag))
                        return Codes.TagTaken;
                    MakeClan(me, d);
                    return null;
                case Rpc.ClanEdit:
                    if (rank > 1)
                        return Codes.NotAllowed;
                    if (!Sound((ClanIn)data))
                        return Codes.BadInput;
                    if (((ClanIn)data).description.Contains("badword"))
                        return Codes.NameRejected;
                    Dress(mine.Card, (ClanIn)data);
                    return null;
                case Rpc.ClanJoin:
                    if (wanted == null)
                        return Codes.NotFound;
                    if (mine != null)
                        return Codes.Already;
                    bool invited = clanInvites.ContainsKey((me.Id, wanted.Card.id));
                    if (!invited && wanted.Card.join == Clan.Invite)
                        return Codes.Closed;
                    if (!invited && me.Level < wanted.Card.minLevel)
                        return Codes.Level;
                    if (wanted.Members.Count >= ClanSize)
                        return Codes.Full;
                    if (waits)
                        return Codes.Wait;
                    if (invited || wanted.Card.join == Clan.Open)
                        PutIn(wanted, me.Id);
                    else if (!wanted.Applicants.Contains(me.Id))
                    {
                        if (ClansById.Values.Count(c => c.Applicants.Contains(me.Id)) >= ClanRequests)
                            return Codes.TooMany;
                        wanted.Applicants.Add(me.Id);
                    }
                    return null;
                case Rpc.ClanCancel:
                    wanted?.Applicants.Remove(me.Id);
                    clanInvites.Remove((me.Id, ((ClanIdIn)data).id));
                    return null;
                case Rpc.ClanAnswer:
                    if (rank > 1)
                        return Codes.NotAllowed;
                    if (!mine.Applicants.Contains(person.userId))
                        return Codes.NotFound;
                    if (person.accept && mine.Members.Count >= ClanSize)
                        return Codes.Full;
                    mine.Applicants.Remove(person.userId);
                    if (person.accept)
                        PutIn(mine, person.userId);
                    return null;
                case Rpc.ClanInvite:
                    if (mine == null)
                        return Codes.NotAllowed;
                    Account guest = person.code.Length > 0 ? Accounts.Values.FirstOrDefault(a => a.Code == person.code) : Find(person.userId);
                    if (guest == null || guest.Blocked.Contains(me.Id))
                        return Codes.NotFound;
                    if (mine.Members.Count >= ClanSize)
                        return Codes.Full;
                    if (ClanOf(guest.Id) == mine)
                        return Codes.Already;
                    clanInvites[(guest.Id, mine.Card.id)] = me.Name.Length > 0 ? me.Name : me.Code;
                    return null;
                case Rpc.ClanRole:
                    if (rank != 0)
                        return Codes.NotAllowed;
                    if (other == null)
                        return Codes.NotFound;
                    if (other == self)
                        return Codes.Self;
                    other.role = person.role;
                    Say(mine.Card.id, Find(other.userId), "role_" + person.role, "", me.Name);
                    // there is one leader: the old one steps down
                    if (person.role == ClanMember.Leader)
                        self.role = ClanMember.CoLeader;
                    return null;
                case Rpc.ClanKick:
                    if (rank > 1)
                        return Codes.NotAllowed;
                    if (other == null)
                        return Codes.NotFound;
                    if (Clans.Rank(other.role) <= rank)
                        return Codes.NotAllowed;
                    mine.Members.Remove(other);
                    Say(mine.Card.id, Find(other.userId), ChatMessage.Kicked, "", me.Name);
                    return null;
                case Rpc.ClanLeave:
                    if (mine == null)
                        return Codes.NotFound;
                    mine.Members.Remove(self);
                    Say(mine.Card.id, me, ChatMessage.Left, "");
                    if (mine.Members.Count == 0)
                        ClansById.Remove(mine.Card.id);
                    else if (rank == 0)
                        mine.Members.OrderBy(m => Clans.Rank(m.role)).First().role = ClanMember.Leader;
                    clanWait[me.Id] = Now + LeaveWait;
                    return null;
                case Rpc.ClanDissolve:
                    if (rank != 0)
                        return Codes.NotAllowed;
                    ClansById.Remove(mine.Card.id);
                    return null;
                case Rpc.ClanClaim:
                    if (rank != 1)
                        return Codes.NotAllowed;
                    ClanMember leader = mine.Members.First(m => m.role == ClanMember.Leader);
                    if (LastSeen(Find(leader.userId)) > Now - Absent)
                        return Codes.Wait;
                    leader.role = ClanMember.CoLeader;
                    self.role = ClanMember.Leader;
                    return null;
                default:
                    return Codes.BadInput;
            }
        }

        // tests set it, otherwise everybody was here a moment ago
        public readonly Dictionary<string, long> Seen = new Dictionary<string, long>();
        long LastSeen(Account a) => Seen.TryGetValue(a.Id, out long at) ? at : Now;

        static Clan Card(FakeClan c)
        {
            c.Card.members = c.Members.Count;
            return c.Card;
        }

        List<ClanMember> People(FakeClan clan, bool inside) => clan.Members.Select(m =>
        {
            Account a = Find(m.userId);
            return new ClanMember
            {
                userId = a.Id, name = a.Name, code = a.Code, level = a.Level, role = m.role, since = inside ? m.since : 0, online = inside && a.Online,
                presence = inside && a.Online ? a.Presence : new Presence(), lastSeen = inside ? LastSeen(a) : 0
            };
        }).ToList();

        ClanOut StateOf(Account me)
        {
            FakeClan mine = ClanOf(me.Id);
            if (mine == null)
                return new ClanOut
                {
                    waitUntil = clanWait.TryGetValue(me.Id, out long until) && until > Now ? until : 0,
                    asked = ClansById.Values.Where(c => c.Applicants.Contains(me.Id)).Select(Card).ToList(),
                    invites = clanInvites.Where(i => i.Key.Item1 == me.Id && ClansById.ContainsKey(i.Key.Item2))
                        .Select(i => new ClanInvite { clan = Card(ClansById[i.Key.Item2]), by = i.Value }).ToList()
                };
            string role = mine.Members.First(m => m.userId == me.Id).role;
            return new ClanOut
            {
                clan = Card(mine), role = role, members = People(mine, true),
                requests = Clans.Rank(role) > 1 ? new List<Friend>() : mine.Applicants.Select(id => Show(Find(id), false)).ToList()
            };
        }

        // Some clans to see when one plays against this server.
        void SomeClans(Account me, List<Account> friends, Account stranger)
        {
            me.Level = 20;
            FakeClan open = MakeClan(friends[0], new ClanIn { name = "Dust Devils", tag = "DUST", badge = "0-4-0-9", description = "Raids every evening. Bring your own ammo.", minLevel = 5 });
            PutIn(open, friends[1].Id, ClanMember.CoLeader);
            Say(open.Card.id, friends[0], ChatMessage.Text, "Who comes along to Valeria tonight?");
            Say(open.Card.id, friends[1], ChatMessage.Text, "Me! <b>Bring</b> medkits.");
            MakeClan(friends[2], new ClanIn { name = "Night Shift", tag = "NITE", badge = "2-1-5-2", description = "We sleep when it rains.", join = Clan.Request, language = "de" });
            FakeClan closed = MakeClan(stranger, new ClanIn { name = "Old Guard", tag = "OG", badge = "4-5-7-1", description = "By invitation.", join = Clan.Invite });
            clanInvites[(me.Id, closed.Card.id)] = stranger.Name;
        }
    }
}
