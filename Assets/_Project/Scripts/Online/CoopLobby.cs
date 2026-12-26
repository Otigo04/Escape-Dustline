using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dustline.Coop;

namespace Dustline.Online
{
    // Getting together for a co-op raid: the host opens a group and asks friends and clan members, they come in by the
    // invitation. Who sits where after that is told by the line (CoopSession). Nothing of it is kept anywhere.
    public sealed class CoopLobby
    {
        public const int Seats = 3;
        // a reason of Join: the invitation was good for two minutes only
        public const string RanOut = "RAN_OUT";
        // An invitation is good for two minutes, but nobody tells the host about a no: so soon the friend can be asked again.
        const long AskAgainAfter = 30;
        // how long the server may take to give a seat
        const int Looks = 60;
        const float LookEvery = 0.2f;

        readonly OnlineSession session;
        readonly Func<string, ICoopLine> line;
        readonly Func<long> now;
        readonly string version;
        readonly Func<float, Task> wait;
        readonly Dictionary<string, long> asked = new Dictionary<string, long>();
        List<string> known = new List<string>();
        string ended;
        bool busy;
        // every tap counts up: a list that was asked for before it is older than what the player sees
        int taps;

        // Can go with whoever asks. An own group nobody has come to is no reason to miss a friend.
        public static bool Free => !CoopSession.InGroup || CoopSession.Alone;

        public List<CoopInvite> Invites { get; private set; } = new List<CoopInvite>();
        public event Action Changed;
        // something the player should read in the camp
        public event Action<string> Said;

        // line: the way into the raid with this id
        public CoopLobby(OnlineSession session, Func<string, ICoopLine> line, Func<long> now, string version, Func<float, Task> wait = null)
        {
            this.session = session;
            this.line = line;
            this.now = now;
            this.version = version;
            this.wait = wait ?? (seconds => Task.Delay((int)(seconds * 1000f)));
            CoopSession.Changed += OnGroup;
            CoopSession.Over += OnOver;
        }

        public void Close()
        {
            CoopSession.Changed -= OnGroup;
            CoopSession.Over -= OnOver;
        }

        // Who invites this player right now. A code, or null.
        public async Task<string> Load()
        {
            int before = taps;
            RpcResult<CoopInvitesOut> answer = await session.Send<Nothing, CoopInvitesOut>(Rpc.CoopList, new Nothing());
            if (!answer.Ok)
                return answer.Code;
            if (before == taps)
                Keep(answer.Data.invites);
            return null;
        }

        void Keep(List<CoopInvite> invites)
        {
            bool same = invites.Count == Invites.Count && invites.TrueForAll(i => Invites.Exists(o => o.id == i.id && o.players == i.players));
            Invites = invites;
            if (!same)
                Changed?.Invoke();
        }

        // Asked a moment ago, into the group that is open now.
        public bool Asked(string userId) => CoopSession.InGroup && asked.TryGetValue(userId, out long until) && until > now();

        // Asks somebody to come along; the first one opens the group. A code, or null.
        public Task<string> Invite(string userId) => Alone(async () =>
        {
            if (!CoopSession.InGroup)
            {
                asked.Clear();
                RpcResult<CoopIdOut> made = await session.Send<CoopCreateIn, CoopIdOut>(Rpc.CoopCreate, new CoopCreateIn { map = CoopSession.FirstMap, version = version });
                string wrong = made.Ok ? await Enter(made.Data.id) : made.Code;
                if (wrong != null)
                    return wrong;
                group = made.Data.id;
            }
            if (!CoopSession.IsHost)
                return Codes.NotAllowed;
            RpcResult<Nothing> answer = await session.Send<CoopInviteIn, Nothing>(Rpc.CoopInvite, new CoopInviteIn { id = group, userId = userId });
            if (!answer.Ok)
                return answer.Code;
            asked[userId] = now() + AskAgainAfter;
            Changed?.Invoke();
            return null;
        });

        string group = "";

        public Task<string> Join(string id) => Alone(async () =>
        {
            CoopInvite invite = Invites.Find(i => i.id == id);
            if (invite == null)
                return Codes.NotFound;
            if (invite.version != version)
                return Codes.Version;
            string wrong = await Enter(id);
            if (wrong == Codes.NotAllowed)
                wrong = RanOut;
            // it does not get better by asking again
            if (wrong == null || wrong == RanOut || wrong == Codes.Closed || wrong == Codes.Started)
                Drop(id);
            return wrong;
        });

        public Task<string> Decline(string id) => Alone(async () =>
        {
            Drop(id);
            RpcResult<Nothing> answer = await session.Send<CoopIdIn, Nothing>(Rpc.CoopDecline, new CoopIdIn { id = id });
            return answer.Ok ? null : answer.Code;
        });

        void Drop(string id)
        {
            if (Invites.RemoveAll(i => i.id == id) > 0)
                Changed?.Invoke();
        }

        async Task<string> Alone(Func<Task<string>> action)
        {
            if (busy)
                return Codes.OneMoment;
            busy = true;
            taps++;
            try
            {
                return await action();
            }
            finally
            {
                busy = false;
                taps++;
            }
        }

        // In once the server has given a seat.
        async Task<string> Enter(string id)
        {
            ended = null;
            ICoopLine mine = line(id);
            known = null;
            CoopSession.Enter(mine);
            for (int i = 0; i < Looks; i++)
            {
                if (CoopSession.Line != mine)
                    return ended ?? Codes.Closed;
                if (mine.Roster != null)
                    return null;
                await wait(LookEvery);
            }
            if (CoopSession.Line == mine)
                CoopSession.Leave();
            return Codes.NoConnection;
        }

        // Somebody came or went.
        void OnGroup()
        {
            CoopRoster seats = CoopSession.Roster;
            if (CoopSession.InGroup && seats != null && !CoopSession.InRaid)
            {
                var here = seats.players.FindAll(p => p.slot != seats.you);
                if (known != null)
                {
                    foreach (CoopSeat p in here)
                        if (!known.Contains(p.Shown))
                            Said?.Invoke($"{p.Shown} is in your group");
                    foreach (string name in known)
                        if (!here.Exists(p => p.Shown == name))
                            Said?.Invoke($"{name} has left your group");
                }
                known = here.ConvertAll(p => p.Shown);
                foreach (CoopSeat p in here)
                    asked.Remove(p.userId);
            }
            Changed?.Invoke();
        }

        void OnOver(string reason)
        {
            ended = reason;
            // known: the player was in, and did not just try to
            if (!CoopSession.InRaid && known != null)
                Said?.Invoke(OnlineText.OfCoop(reason));
        }
    }
}
