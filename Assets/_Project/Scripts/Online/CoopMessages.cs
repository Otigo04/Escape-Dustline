using System;
using System.Collections.Generic;

namespace Dustline.Online
{
    // The calls around a co-op raid (Multiplayer/plaene/07-koop-raid.md). Everything after joining goes over the socket.
    [Serializable]
    public sealed class CoopCreateIn
    {
        public string map = "", version = "";
    }

    [Serializable]
    public sealed class CoopIdOut
    {
        public string id = "";
    }

    [Serializable]
    public sealed class CoopIdIn
    {
        public string id = "";
    }

    [Serializable]
    public sealed class CoopInviteIn
    {
        public string id = "", userId = "";
    }

    [Serializable]
    public sealed class CoopInvite
    {
        public string id = "", map = "", version = "";
        public Friend host = new Friend();
        public int players;
        // unix seconds
        public long until;
    }

    [Serializable]
    public sealed class CoopInvitesOut
    {
        public List<CoopInvite> invites = new List<CoopInvite>();
    }
}
