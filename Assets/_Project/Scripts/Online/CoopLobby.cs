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
        // seconds an invitation lasts on the server
        const long InviteLasts = 120;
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
            RpcResult<CoopInvitesOut> answer = await session.Send<Nothing, CoopInvitesOut>(Rpc.CoopList, new Nothing());
            if (!answer.Ok)
                return answer.Code;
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

        // Asked, and the invitation is still good.
        public bool Asked(string userId) => asked.TryGetValue(userId, out long until) && until > now();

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
            asked[userId] = now() + InviteLasts;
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
            if (wrong == null)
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
            try
            {
                return await action();
            }
            finally
            {
                busy = false;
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
