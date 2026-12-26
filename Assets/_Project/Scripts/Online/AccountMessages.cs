using System;

namespace Dustline.Online
{
    // account_delete, account_keep. The contract is in Multiplayer/plaene/01-server-konto-spielstand.md.
    [Serializable]
    public sealed class DeleteIn
    {
        public bool confirm;
    }

    [Serializable]
    public sealed class DeleteOut
    {
        // unix seconds, 0: the account stays
        public long deleteAt;
    }

    // One line of the studio over the running game.
    [Serializable]
    public sealed class Banner
    {
        public string id = "";
        // empty: nothing to say
        public string text = "";
        // unix seconds
        public long until;
    }

    [Serializable]
    public sealed class PresenceOut
    {
        public Banner banner = new Banner();
        // the revision of the save on the server, 0: it does not say. Higher than the own one: somebody changed the save.
        public int saveRev;
        // the number of the goods the traders have, 0: an older server. A new one: ask trade_get.
        public int tradeRev;
    }
}
