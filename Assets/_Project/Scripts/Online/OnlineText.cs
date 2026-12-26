namespace Dustline.Online
{
    // What the player reads about the connection and about codes of the server.
    public static class OnlineText
    {
        // A second tap while the first one is still on its way.
        public const string StillBusy = "One moment...";

        // An answer without what moves on by itself: when somebody was last seen is no news.
        public static string News(string json) => System.Text.RegularExpressions.Regex.Replace(json, "\"lastSeen\":\\d+", "");

        public static string Title(OnlineState state)
        {
            switch (state)
            {
                case OnlineState.UpdateRequired: return "UPDATE NEEDED";
                case OnlineState.Maintenance: return "BACK SOON";
                case OnlineState.Banned: return "ACCOUNT LOCKED";
                case OnlineState.OtherDevice: return "PLAYING ELSEWHERE";
                case OnlineState.Offline: return "NO CONNECTION";
                default: return "CONNECTING";
            }
        }

        public static string Words(OnlineState state, string maintenance = "")
        {
            switch (state)
            {
                case OnlineState.UpdateRequired: return "This version is too old. Update Dustline to play on. Nothing is lost.";
                case OnlineState.Maintenance: return string.IsNullOrEmpty(maintenance) ? "The server is being looked after." : maintenance;
                case OnlineState.Banned: return "This account cannot play right now. Write to us if you think that is wrong.";
                case OnlineState.OtherDevice: return "Your account is open on another device. Only one can play at a time.";
                case OnlineState.Offline: return "Dustline needs the internet. Your progress on this device is safe.";
                default: return "Looking for the camp...";
            }
        }

        // What a friend does right now, or when they were last seen. now: unix seconds of the server.
        public static string Doing(Friend f, long now)
        {
            if (!f.online)
            {
                if (f.lastSeen <= 0)
                    return "";
                return "last seen " + Ago(f.lastSeen, now);
            }
            switch (f.presence.state)
            {
                case Presence.Camp: return "in camp";
                case Presence.Shop: return "in the shop";
                case Presence.Raid:
                    // a map this version does not know yet has no name
                    Raid.RaidMap map = System.Array.Find(Raid.RaidMaps.All, m => m.Id == f.presence.map);
                    return map != null ? "in a raid: " + map.Name : "in a raid";
                default: return "online";
            }
        }

        public static string Place(string map) => System.Array.Find(Raid.RaidMaps.All, m => m.Id == map)?.Name ?? "a raid";

        public static string Ago(long then, long now)
        {
            long away = System.Math.Max(0, now - then);
            return away < 60 ? "just now" : away < 3600 ? $"{away / 60}m ago" : away < 86400 ? $"{away / 3600}h ago" : $"{away / 86400}d ago";
        }

        public static string Name(Friend f) => f.name.Length > 0 ? f.name : f.code;

        public static string Role(string role) => role == ClanMember.Leader ? "Leader" : role == ClanMember.CoLeader ? "Co-leader" : "Member";

        // A clan in one line: how full, who gets in.
        public static string About(Clan c)
        {
            string join = c.join == Clan.Open ? "open" : c.join == Clan.Request ? "on request" : "by invitation";
            string from = c.minLevel > 1 ? $"  ·  from level {c.minLevel}" : "";
            return $"{c.members} / {c.maxMembers}  ·  {join}{from}  ·  {c.language.ToUpperInvariant()}";
        }

        // What happened in the clan, for the chat.
        public static string Happened(ChatMessage m, string name)
        {
            switch (m.kind)
            {
                case ChatMessage.Joined: return $"{name} joined the clan";
                case ChatMessage.Left: return $"{name} left the clan";
                case ChatMessage.Kicked: return m.by.Length > 0 ? $"{m.by} removed {name}" : $"{name} was removed";
                case "role_leader": return $"{name} leads the clan now";
                case "role_co": return $"{name} is a co-leader now";
                case "role_member": return $"{name} is a member now";
                // something a newer version knows
                default: return name;
            }
        }

        public static string OfChat(string code)
        {
            switch (code)
            {
                case Codes.Rules: return "Agree to the rules first";
                case Codes.Muted: return "You are muted";
                case Codes.Slow: return "Not so fast";
                case Codes.Repeat: return "You just wrote that";
                case Codes.Link: return "No links or phone numbers";
                case Codes.Words: return "Say it in other words";
                case Codes.ChatOff: return "The chat is switched off right now";
                case Codes.BadInput: return "This message is empty or too long";
                case Codes.NotFound: return "You are in no clan";
                case Codes.Level: return "Your level is too low to write here";
                default: return Of(code);
            }
        }

        // The same codes mean something else around clans.
        public static string OfClan(string code)
        {
            switch (code)
            {
                case Codes.NotFound: return "Nobody there. The clan or player is gone";
                case Codes.Already: return "Already in a clan";
                case Codes.Full: return "The clan is full";
                case Codes.Level: return "Your level is too low for this clan";
                case Codes.NameRejected: return "This name or text does not work, try another";
                case Codes.NameTaken: return "Another clan has this name";
                case Codes.TagTaken: return "Another clan has this tag";
                case Codes.Wait: return "Not yet, try again later";
                case Codes.Closed: return "Only with an invitation";
                case Codes.TooMany: return "Too many open requests";
                case Codes.NotAllowed: return "Your rank does not allow this";
                case Codes.Busy: return "Try again in a moment";
                case Codes.NoCoins: return "Not enough coins";
                case Codes.BadInput: return "Something is missing. Check what you typed";
                case Codes.Self: return "That is you";
                default: return Of(code);
            }
        }

        // About a player in the list, not about a typed code.
        // Around a co-op raid: why somebody does not get in, or why it is over.
        public static string OfCoop(string code)
        {
            switch (code)
            {
                case Codes.OneMoment: return StillBusy;
                case Codes.Version: return "You need the same version of the game to raid together";
                case Codes.NotAllowed: return "This only works with friends and clan members who are invited";
                case Codes.Full: return "The group is full";
                case Codes.Started: return "They are already in the raid";
                case Codes.Already: return "Already in the group";
                case Codes.HostLeft: return "The host has closed the group";
                case CoopLobby.RanOut: return "The invitation has run out. Ask for a new one";
                case Codes.Closed: case Codes.NotFound: return "This group is gone";
                case Coop.CoopSession.NoWeapon: return "Take a weapon with you first";
                default: return Of(code);
            }
        }

        public static string OfFriend(string code) => code == Codes.NotFound ? "This is no longer open" : Of(code);

        // A code of the server, for a toast.
        public static string Of(string code)
        {
            switch (code)
            {
                case Codes.ServerError: return "The server had a problem. Try again";
                case Codes.NoConnection: return "No connection";
                case Codes.BadInput: return "That is no player code. It looks like #K7M2XP";
                case Codes.Self: return "That is your own code";
                case Codes.NotFound: return "Nobody has this code";
                case Codes.Already: return "Already asked, or already friends";
                case Codes.Blocked: return "You blocked this player";
                case Codes.Full: return "A friends list is full, yours or theirs";
                case Codes.Busy: return "Too much at once. Try again in a moment";
                case Codes.NameRejected: return "This name does not work, try another";
                case Codes.OtherDevice: return "You are playing on another device";
                case Codes.Banned: return "This account is locked";
                case Codes.Maintenance: return "The server is being worked on. Try again later";
                default: return "That did not work";
            }
        }
    }
}
