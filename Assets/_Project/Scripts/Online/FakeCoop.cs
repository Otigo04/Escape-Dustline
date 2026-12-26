using System.Collections.Generic;
using System.Linq;

namespace Dustline.Online
{
    // The invitations to a co-op raid in the server in memory. The raid itself needs a line of its own (tools/coop/relay.py).
    public sealed partial class FakeServer
    {
        public sealed class FakeGroup
        {
            public string Id, Host, Map, Version;
            public readonly Dictionary<string, long> Invited = new Dictionary<string, long>();
        }

        public readonly List<FakeGroup> Groups = new List<FakeGroup>();

        object RunCoop(Account me, string rpc, object data, out string error)
        {
            error = null;
            switch (rpc)
            {
                case Rpc.CoopCreate:
                    var create = (CoopCreateIn)data;
                    Groups.RemoveAll(g => g.Host == me.Id);
                    var made = new FakeGroup { Id = "group-" + (Handled + 1), Host = me.Id, Map = create.map, Version = create.version };
                    Groups.Add(made);
                    return new CoopIdOut { id = made.Id };
                case Rpc.CoopInvite:
                    var ask = (CoopInviteIn)data;
                    FakeGroup mine = Groups.Find(g => g.Id == ask.id && g.Host == me.Id);
                    if (mine == null || Find(ask.userId) == null)
                        error = Codes.NotFound;
                    else if (!me.Friends.Contains(ask.userId) && (ClanOf(me.Id) == null || ClanOf(me.Id) != ClanOf(ask.userId)))
                        error = Codes.NotAllowed;
                    else
                        mine.Invited[ask.userId] = Now + 120;
                    return new Nothing();
                case Rpc.CoopDecline:
                    Groups.Find(g => g.Id == ((CoopIdIn)data).id)?.Invited.Remove(me.Id);
                    return new Nothing();
                case Rpc.CoopList:
                    return new CoopInvitesOut
                    {
                        invites = Groups.Where(g => g.Invited.TryGetValue(me.Id, out long until) && until > Now).Select(g => new CoopInvite
                        {
                            id = g.Id, map = g.Map, version = g.Version, players = 1, until = g.Invited[me.Id],
                            host = new Friend { userId = g.Host, name = Find(g.Host).Name, code = Find(g.Host).Code, level = Find(g.Host).Level }
                        }).ToList()
                    };
                default:
                    error = Codes.BadInput;
                    return null;
            }
        }
    }
}
