using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dustline.Profile;
using UnityEngine;

namespace Dustline.Online
{
    // The server in memory, with the rules the real one has to follow. Several FakeBackends on one FakeServer are several
    // phones. For tests, and to try the screens without a server.
    public sealed partial class FakeServer
    {
        public sealed class Account
        {
            public string Id, Code, Name = "", DeviceNow = "";
            public int Level = 1;
            public SaveOut Save = new SaveOut();
            public Presence Presence = new Presence();
            public bool Banned, Online;
            public List<Mail.MailMessage> Mails = new List<Mail.MailMessage>();
            public long DeleteAt;
            public readonly HashSet<string> Friends = new HashSet<string>(), Asked = new HashSet<string>(), Blocked = new HashSet<string>();
        }

        public const int MaxSave = 512 * 1024;

        public readonly Dictionary<string, Account> Accounts = new Dictionary<string, Account>();
        public readonly Dictionary<string, string> Devices = new Dictionary<string, string>();
        readonly Dictionary<string, object> answers = new Dictionary<string, object>();

        public long Now { get => realTime ? DateTimeOffset.UtcNow.ToUnixTimeSeconds() : now; set => now = value; }
        long now = 1_800_000_000;
        readonly bool realTime;

        // realTime: for playing. The game takes over the clock of its server and keeps it in the save, so an invented one does harm.
        public FakeServer(bool realTime = false) => this.realTime = realTime;
        public string MinVersion = "0.0.0", Maintenance = "";
        public Banner Banner = new Banner();
        public readonly List<BugReportIn> Bugs = new List<BugReportIn>();
        // tests: what the server says to a bug report, null for fine
        public Func<BugReportIn, string> BugAnswer;
        public readonly List<string> Features = new List<string>();
        // rpcs that had an effect, repeated ones do not count
        public int Handled { get; private set; }

        public Account Find(string userId) => userId != null && Accounts.TryGetValue(userId, out Account a) ? a : null;

        public Account SignIn(string deviceId, out bool created)
        {
            created = !Devices.TryGetValue(deviceId, out string id);
            if (created)
            {
                id = "user-" + (Accounts.Count + 1);
                Devices[deviceId] = id;
                Accounts[id] = new Account { Id = id, Code = CodeFor(Accounts.Count) };
                if (realTime && Accounts.Count == 1)
                    People(Accounts[id]);
            }
            return Accounts[id];
        }

        // Somebody to see in the friends window when one plays against this server.
        void People(Account me)
        {
            Account Make(string name, int level, bool online, string state, string map)
            {
                Account a = SignIn("fake-" + name, out _);
                a.Name = name;
                a.Level = level;
                a.Online = online;
                a.Presence = new Presence { state = state, map = map, since = Now };
                return a;
            }
            Account[] friends = { Make("Test Raider", 23, true, Presence.Raid, "valeria"), Make("Test Camper", 8, true, Presence.Camp, ""), Make("Test Sleeper", 41, false, "", "") };
            foreach (Account friend in friends)
            {
                me.Friends.Add(friend.Id);
                friend.Friends.Add(me.Id);
            }
            me.Mails.Add(new Mail.MailMessage { id = "fake_server_letter", from = "Test Server", subject = "A letter from the server", body = "It came over the line.", sentUtc = Now });
            Account stranger = Make("Test Stranger", 5, true, Presence.Camp, "");
            stranger.Asked.Add(me.Id);
            SomeClans(me, new List<Account>(friends), stranger);
        }

        static string CodeFor(int number)
        {
            var code = new char[PlayerCode.Length];
            for (int i = code.Length - 1; i >= 0; i--, number /= PlayerCode.Alphabet.Length)
                code[i] = PlayerCode.Alphabet[number % PlayerCode.Alphabet.Length];
            return "#" + new string(code);
        }

        public object Handle(Account me, string deviceId, string rpc, object data, string opId, out string error)
        {
            error = null;
            if (me.Banned)
                error = Codes.Banned;
            else if (rpc == Rpc.Hello)
                me.DeviceNow = deviceId;
            else if (me.DeviceNow != deviceId)
                error = Codes.OtherDevice;
            else if (Maintenance.Length > 0)
                error = Codes.Maintenance;
            if (error != null)
                return null;

            string key = me.Id + "/" + opId;
            if (opId != null && answers.TryGetValue(key, out object stored))
                return stored;

            object result = Run(me, rpc, data, out error);
            if (error != null)
                return null;
            Handled++;
            if (opId != null)
                answers[key] = result;
            return result;
        }

        object Run(Account me, string rpc, object data, out string error)
        {
            error = null;
            if (rpc.StartsWith("coop_"))
                return RunCoop(me, rpc, data, out error);
            if (rpc.StartsWith("clan_"))
                return RunClan(me, rpc, data, out error);
            if (rpc.StartsWith("chat_"))
                return RunChat(me, rpc, data, out error);
            switch (rpc)
            {
                case Rpc.Hello:
                    me.Online = true;
                    return new HelloOut { minVersion = MinVersion, maintenance = Maintenance, playerCode = me.Code, name = me.Name, deleteAt = me.DeleteAt, features = new List<string>(Features) };
                case Rpc.SaveGet:
                    return JsonUtility.FromJson<SaveOut>(JsonUtility.ToJson(me.Save));
                case Rpc.SavePut:
                    return PutSave(me, (SavePutIn)data, out error);
                case Rpc.SetName:
                    string name = (((NameIn)data).name ?? "").Trim();
                    if (name.Length < 3 || name.Length > PlayerProfile.MaxNameLength || name.Contains("badword"))
                        error = Codes.NameRejected;
                    else
                        me.Name = name;
                    return new NameOut { name = me.Name };
                case Rpc.Presence:
                    me.Presence = (Presence)data;
                    me.Presence.since = Now;
                    return new PresenceOut { banner = Banner, saveRev = me.Save.rev };
                case Rpc.AccountDelete:
                    if (!((DeleteIn)data).confirm)
                        error = Codes.BadInput;
                    else if (me.DeleteAt == 0)
                        me.DeleteAt = Now + AccountDeletion.Days * 86400;
                    return new DeleteOut { deleteAt = me.DeleteAt };
                case Rpc.AccountKeep:
                    me.DeleteAt = 0;
                    return new DeleteOut();
                case Rpc.MailList:
                    return new Mail.MailFile { mails = new List<Mail.MailMessage>(me.Mails) };
                case Rpc.BaseGet:
                    return Camp(me, ((UserIn)data).userId, out error);
                case Rpc.BugReport:
                    var bug = (BugReportIn)data;
                    error = BugAnswer?.Invoke(bug);
                    if (error == null && !Bugs.Exists(b => b.id == bug.id))
                        Bugs.Add(bug);
                    return new Nothing();
                case Rpc.Report:
                    Reports.Add((ReportIn)data);
                    return new Nothing();
                case Rpc.FriendsList:
                    return ListOf(me);
                case Rpc.FriendAdd:
                    error = Add(me, ((CodeIn)data).code);
                    return ListOf(me);
                default:
                    error = data is UserIn user ? Change(me, rpc, user) : Codes.BadInput;
                    return ListOf(me);
            }
        }

        object PutSave(Account me, SavePutIn put, out string error)
        {
            error = string.IsNullOrEmpty(put.json) ? Codes.BadInput
                : put.json.Length > MaxSave ? Codes.TooBig
                : put.baseRev != me.Save.rev ? Codes.Conflict
                : !put.replace && LosesProgress(me.Save.json, put.json) ? Codes.ProgressLost
                : null;
            if (error != null)
                return null;
            me.Save = new SaveOut { rev = me.Save.rev + 1, saveVersion = put.saveVersion, savedAt = Now, json = put.json };
            return new SavePutOut { rev = me.Save.rev };
        }

        // Only for friends, and only what one may see of a camp.
        BaseOut Camp(Account me, string userId, out string error)
        {
            Account other = Find(userId);
            error = other == null || (!me.Friends.Contains(userId) && (ClanOf(userId) == null || ClanOf(userId) != ClanOf(me.Id))) || other.Save.rev <= 0 ? Codes.NotFound : null;
            if (error != null)
                return null;
            Save.SaveData all = JsonUtility.FromJson<Save.SaveData>(other.Save.json);
            var seen = new Save.SaveData { version = all.version, placed = all.placed, quarters = all.quarters, equipment = all.equipment, appearance = all.appearance };
            foreach (BaseBuilding.SavedBuilding b in all.buildings)
                seen.buildings.Add(new BaseBuilding.SavedBuilding { id = b.id, level = b.level });
            return new BaseOut { userId = other.Id, name = other.Name, code = other.Code, level = other.Level, updatedAt = other.Save.savedAt, json = JsonUtility.ToJson(seen) };
        }

        [Serializable]
        sealed class Progress
        {
            public int totalXp;
        }

        // an empty game must not replace a full one
        static bool LosesProgress(string before, string after)
        {
            if (string.IsNullOrEmpty(before))
                return false;
            return JsonUtility.FromJson<Progress>(after).totalXp < JsonUtility.FromJson<Progress>(before).totalXp / 2;
        }

        string Add(Account me, string code)
        {
            Account other = null;
            foreach (Account a in Accounts.Values)
                if (a.Code == code)
                    other = a;
            // who is blocked learns nothing about it
            if (other == null || other.Blocked.Contains(me.Id))
                return Codes.NotFound;
            if (other == me)
                return Codes.Self;
            if (me.Blocked.Contains(other.Id))
                return Codes.Blocked;
            if (me.Friends.Contains(other.Id) || me.Asked.Contains(other.Id))
                return Codes.Already;
            // both asked: friends at once
            if (other.Asked.Contains(me.Id))
                return Accept(me, other);
            if (me.Friends.Count >= Friends.MaxFriends || me.Asked.Count >= Friends.MaxRequests)
                return Codes.Full;
            me.Asked.Add(other.Id);
            return null;
        }

        static string Accept(Account me, Account other)
        {
            if (me.Friends.Count >= Friends.MaxFriends || other.Friends.Count >= Friends.MaxFriends)
                return Codes.Full;
            other.Asked.Remove(me.Id);
            me.Asked.Remove(other.Id);
            me.Friends.Add(other.Id);
            other.Friends.Add(me.Id);
            return null;
        }

        static void Part(Account me, Account other)
        {
            me.Friends.Remove(other.Id);
            other.Friends.Remove(me.Id);
            me.Asked.Remove(other.Id);
            other.Asked.Remove(me.Id);
        }

        string Change(Account me, string rpc, UserIn data)
        {
            Account other = Find(data.userId);
            if (other == null)
                return Codes.NotFound;
            switch (rpc)
            {
                case Rpc.FriendAnswer:
                    if (!other.Asked.Contains(me.Id))
                        return Codes.NotFound;
                    if (data.accept)
                        return Accept(me, other);
                    other.Asked.Remove(me.Id);
                    return null;
                case Rpc.FriendRemove:
                    Part(me, other);
                    return null;
                case Rpc.FriendBlock:
                    if (other == me)
                        return Codes.Self;
                    Part(me, other);
                    me.Blocked.Add(other.Id);
                    return null;
                case Rpc.FriendUnblock:
                    me.Blocked.Remove(other.Id);
                    return null;
                default:
                    return Codes.BadInput;
            }
        }

        FriendsOut ListOf(Account me)
        {
            var list = new FriendsOut();
            foreach (Account other in Accounts.Values)
            {
                if (me.Friends.Contains(other.Id))
                    list.friends.Add(Show(other, true));
                if (other.Asked.Contains(me.Id))
                    list.incoming.Add(Show(other, false));
                if (me.Asked.Contains(other.Id))
                    list.outgoing.Add(Show(other, false));
                if (me.Blocked.Contains(other.Id))
                    list.blocked.Add(Show(other, false));
            }
            return list;
        }

        // only friends see what somebody is doing
        Friend Show(Account a, bool friend) => new Friend
        {
            userId = a.Id, name = a.Name, code = a.Code, level = a.Level, online = friend && a.Online,
            presence = friend && a.Online ? a.Presence : new Presence(), lastSeen = friend ? Now : 0
        };
    }

    public sealed class FakeBackend : IBackend
    {
        readonly FakeServer server;
        string deviceId;
        FakeServer.Account me;

        // the line is cut
        public bool Down;
        // the server does it, but the answer gets lost: this many times
        public int LoseAnswers;
        public int Calls { get; private set; }

        public FakeBackend(FakeServer server) => this.server = server;

        public Task<RpcResult<AccountInfo>> SignIn(string device)
        {
            if (Down)
                return Task.FromResult(RpcResult<AccountInfo>.Bad(Codes.NoConnection));
            deviceId = device;
            me = server.SignIn(device, out bool created);
            return Task.FromResult(me.Banned
                ? RpcResult<AccountInfo>.Bad(Codes.Banned, server.Now)
                : RpcResult<AccountInfo>.Good(new AccountInfo { userId = me.Id, created = created }, server.Now));
        }

        // tools/coop/relay.py can stand in for the socket
        public string Socket;
        public Task<string> SocketAddress() => Task.FromResult(Down ? null : Socket);

        public Task<RpcResult<TOut>> Call<TIn, TOut>(string rpc, TIn data, string opId) where TOut : class
        {
            Calls++;
            if (Down || me == null)
                return Task.FromResult(RpcResult<TOut>.Bad(Codes.NoConnection));
            // over the line as text, like the real one: what JsonUtility cannot carry shows here
            var sent = JsonUtility.FromJson<TIn>(JsonUtility.ToJson(data));
            object result = server.Handle(me, deviceId, rpc, sent, opId, out string error);
            if (LoseAnswers > 0)
            {
                LoseAnswers--;
                return Task.FromResult(RpcResult<TOut>.Bad(Codes.NoConnection));
            }
            return Task.FromResult(error != null
                ? RpcResult<TOut>.Bad(error, server.Now)
                : RpcResult<TOut>.Good(JsonUtility.FromJson<TOut>(JsonUtility.ToJson(result)), server.Now));
        }
    }
}
