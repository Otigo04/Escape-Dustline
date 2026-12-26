using System;
using System.Collections.Generic;

namespace Dustline.Online
{
    // What goes over the line, by rpc name. Plain public fields for JsonUtility. Fields are only ever added, never renamed:
    // old versions of the app stay around for weeks. The table in Multiplayer/plaene/01-server-konto-spielstand.md is the contract.
    public static class Rpc
    {
        public const string Hello = "hello", SaveGet = "save_get", SavePut = "save_put", SetName = "profile_set_name";
        public const string Presence = "presence_set";
        // answers with Trading.TraderShelves.Answer
        public const string TradeGet = "trade_get";
        // answers with Mail.MailFile, the same shape as the mail files of the game
        public const string MailList = "mail_list";
        public const string BaseGet = "base_get";
        public const string FriendsList = "friends_list", FriendAdd = "friend_add", FriendAnswer = "friend_answer";
        public const string FriendRemove = "friend_remove", FriendBlock = "friend_block", FriendUnblock = "friend_unblock";
        public const string ClanGet = "clan_get", ClanFind = "clan_find", ClanShow = "clan_show", ClanCreate = "clan_create", ClanEdit = "clan_edit";
        public const string ClanJoin = "clan_join", ClanCancel = "clan_cancel", ClanAnswer = "clan_answer", ClanInvite = "clan_invite", ClanRole = "clan_role";
        public const string ClanKick = "clan_kick", ClanLeave = "clan_leave", ClanDissolve = "clan_dissolve", ClanClaim = "clan_claim";
        public const string ChatList = "chat_list", ChatSend = "chat_send", ChatRules = "chat_rules", Report = "report", BugReport = "bug_report";
        public const string CoopCreate = "coop_create", CoopInvite = "coop_invite", CoopList = "coop_list", CoopDecline = "coop_decline";
        public const string AccountDelete = "account_delete", AccountKeep = "account_keep";
    }

    [Serializable]
    public sealed class Nothing { }

    [Serializable]
    public sealed class AccountInfo
    {
        public string userId = "";
        // true: this sign-in made the account
        public bool created;
    }

    [Serializable]
    public sealed class HelloIn
    {
        public string version = "", platform = "", deviceId = "";
    }

    [Serializable]
    public sealed class HelloOut
    {
        // the oldest version that may play
        public string minVersion = "";
        // not empty: closed, this is what the player reads
        public string maintenance = "";
        public string playerCode = "";
        public string name = "";
        // unix seconds: the player asked for the account to go, 0 if not (AccountDeletion)
        public long deleteAt;
        // switched on for this player
        public List<string> features = new List<string>();
    }

    [Serializable]
    public sealed class SaveOut
    {
        // 0: the account has no save yet
        public int rev;
        public int saveVersion;
        // unix seconds
        public long savedAt;
        public string json = "";
        // the studio wrote it in the portal, no device did
        public bool byAdmin;
    }

    [Serializable]
    public sealed class SavePutIn
    {
        // the revision this save was made from
        public int baseRev;
        public int saveVersion;
        public string json = "";
        // the player chose this save over the one on the server, less progress is meant
        public bool replace;
    }

    [Serializable]
    public sealed class SavePutOut
    {
        public int rev;
    }

    [Serializable]
    public sealed class NameIn
    {
        public string name = "";
    }

    [Serializable]
    public sealed class NameOut
    {
        public string name = "";
    }

    // Where a player is. State: Presence.Camp, Shop, Raid.
    [Serializable]
    public sealed class Presence
    {
        public const string Camp = "camp", Shop = "shop", Raid = "raid";

        public string state = "";
        // id of the raid map, empty outside
        public string map = "";
        // unix seconds
        public long since;
    }

    [Serializable]
    public sealed class Friend
    {
        public string userId = "", name = "", code = "";
        public int level;
        public bool online;
        // empty when offline or when the player hides it
        public Presence presence = new Presence();
        // unix seconds
        public long lastSeen;
    }

    [Serializable]
    public sealed class FriendsOut
    {
        public List<Friend> friends = new List<Friend>();
        // they ask, the player asked, the player blocked
        public List<Friend> incoming = new List<Friend>(), outgoing = new List<Friend>(), blocked = new List<Friend>();
    }

    [Serializable]
    public sealed class CodeIn
    {
        // #K7M2XP
        public string code = "";
    }

    // The camp of a friend: a SaveData that holds nothing but the buildings and the looks of its owner (plan 5).
    [Serializable]
    public sealed class BaseOut
    {
        public string userId = "", name = "", code = "";
        public int level;
        // unix seconds of the last save
        public long updatedAt;
        public string json = "";
    }

    [Serializable]
    public sealed class UserIn
    {
        public string userId = "";
        // only friend_answer
        public bool accept;
    }
}
