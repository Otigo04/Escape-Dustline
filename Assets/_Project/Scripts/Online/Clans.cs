using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dustline.Economy;
using Dustline.Profile;
using UnityEngine;

namespace Dustline.Online
{
    // The clan of the player as the server last sent it, and what one can do with it. Every action answers with the new
    // state, so the screen never guesses. Rules and limits are the server's (plan 6).
    public sealed class Clans
    {
        public const int CreateLevel = 8, MaxName = 20, MaxTag = 4, MaxDescription = 200;
        public const int FoundingCost = 2500;
        // seconds without the leader until a co-leader may take over
        public const long LeaderAway = 30 * 86400;

        readonly OnlineSession session;

        public ClanOut State { get; private set; } = new ClanOut();
        public bool Loaded { get; private set; }
        public bool InClan => State.clan.id.Length > 0;
        public bool Leads => State.role == ClanMember.Leader;
        // answers requests, removes members, changes the clan
        public bool Runs => Leads || State.role == ClanMember.CoLeader;
        // somebody waits for an answer: a request to the clan, or an invitation to the player
        public int Waiting => State.requests.Count + State.invites.Count;
        public event Action Changed;

        public Clans(OnlineSession session) => this.session = session;

        // Each returns the code of what went wrong, or null.
        // Changed only tells about a list that differs: windows build themselves anew on it.
        public Task<string> Load() => Do(Rpc.ClanGet, new Nothing(), true);
        public Task<string> Create(ClanIn clan) => Do(Rpc.ClanCreate, clan);

        // The server does not know the coins yet (plan 4), so the game takes them once the clan is there.
        public async Task<string> Found(ClanIn clan, Wallet wallet)
        {
            if (!wallet.CanAfford(Currency.Coins, FoundingCost))
                return Codes.NoCoins;
            string wrong = await Create(clan);
            if (wrong == null)
                wallet.TrySpend(Currency.Coins, FoundingCost);
            return wrong;
        }

        public Task<string> Edit(ClanIn clan) => Do(Rpc.ClanEdit, clan);
        public Task<string> Join(string id) => Do(Rpc.ClanJoin, new ClanIdIn { id = id });
        // takes back a request or turns down an invitation
        public Task<string> Cancel(string id) => Do(Rpc.ClanCancel, new ClanIdIn { id = id });
        public Task<string> Answer(string userId, bool accept) => Do(Rpc.ClanAnswer, new ClanPersonIn { userId = userId, accept = accept });
        public Task<string> Role(string userId, string role) => Do(Rpc.ClanRole, new ClanPersonIn { userId = userId, role = role });
        public Task<string> Kick(string userId) => Do(Rpc.ClanKick, new ClanPersonIn { userId = userId });
        public Task<string> InviteFriend(string userId) => Do(Rpc.ClanInvite, new ClanPersonIn { userId = userId });
        public Task<string> Leave() => Do(Rpc.ClanLeave, new Nothing());
        public Task<string> Dissolve() => Do(Rpc.ClanDissolve, new Nothing());
        // the leader was away for a month
        public Task<string> Claim() => Do(Rpc.ClanClaim, new Nothing());

        public Task<string> InviteCode(string typedCode)
        {
            string code = PlayerCode.Clean(typedCode);
            return code == null ? Task.FromResult(Codes.BadInput) : Do(Rpc.ClanInvite, new ClanPersonIn { code = code });
        }

        // Searching changes nothing here, the window keeps what it found.
        public Task<RpcResult<ClansOut>> Find(string text, string language) =>
            session.Send<ClanFindIn, ClansOut>(Rpc.ClanFind, new ClanFindIn { text = text ?? "", language = language });

        public Task<RpcResult<ClanShowOut>> Show(string id) => session.Send<ClanIdIn, ClanShowOut>(Rpc.ClanShow, new ClanIdIn { id = id });

        // May the player remove this one? Only somebody of lower rank.
        public bool MayKick(ClanMember m) => Runs && Rank(m.role) > Rank(State.role);

        // What a tag may hold: up to four letters A to Z and digits.
        public static string CleanTag(string typed)
        {
            var tag = new System.Text.StringBuilder();
            foreach (char c in (typed ?? "").ToUpperInvariant())
                if (tag.Length < MaxTag && (c >= 'A' && c <= 'Z' || c >= '0' && c <= '9'))
                    tag.Append(c);
            return tag.ToString();
        }

        public static int Rank(string role) => role == ClanMember.Leader ? 0 : role == ClanMember.CoLeader ? 1 : 2;

        // by rank, then who is online, then by level
        public List<ClanMember> Sorted()
        {
            var sorted = new List<ClanMember>(State.members);
            sorted.Sort((a, b) => Rank(a.role) != Rank(b.role) ? Rank(a.role) - Rank(b.role)
                : a.online != b.online ? (a.online ? -1 : 1)
                : a.level != b.level ? b.level - a.level
                : string.CompareOrdinal(a.userId, b.userId));
            return sorted;
        }

        string last;
        // every tap counts up: a list that was asked for before it is older than what the player sees
        int taps;

        async Task<string> Do<T>(string rpc, T data, bool onlyNews = false)
        {
            if (!onlyNews)
                taps++;
            int before = taps;
            RpcResult<ClanOut> answer = await session.Send<T, ClanOut>(rpc, data);
            if (!onlyNews)
                taps++;
            if (!answer.Ok)
            {
                // somebody else was faster: the list here is an old one
                if (!onlyNews && (answer.Code == Codes.NotFound || answer.Code == Codes.Already))
                    _ = Load();
                return answer.Code;
            }
            if (onlyNews && before != taps)
                return null;
            string print = OnlineText.News(JsonUtility.ToJson(answer.Data));
            bool same = Loaded && print == last;
            last = print;
            State = answer.Data;
            Loaded = true;
            if (!same || !onlyNews)
                Changed?.Invoke();
            return null;
        }
    }
}
