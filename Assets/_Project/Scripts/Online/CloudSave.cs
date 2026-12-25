using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace Dustline.Online
{
    public enum CloudChoice
    {
        // both sides are the same, or there is nothing on either
        KeepLocal,
        // the device has something the server lacks
        Upload,
        // the server has the newer one
        TakeServer,
        // both went on without each other: the player decides, nothing is overwritten in silence
        Ask,
        // the save on the server comes from a newer version of the game
        UpdateGame
    }

    // What this device knows about the save on the server, kept next to save.json.
    [Serializable]
    public sealed class CloudMark
    {
        public string userId = "";
        // revision the local save goes back to
        public int rev;
        // changed since
        public bool pending;
        // Fingerprints of saves that went out without an answer. If the server holds one of them, the line broke after it
        // was stored: that is this device's own save and no conflict.
        public List<string> unanswered = new List<string>();
        // the player's name both sides had last (NameSync)
        public string name = "";
    }

    // The save of the player on the server. save.json stays the copy the game works with; this class decides at the start
    // which side counts and brings changes up afterwards. Rules: plan 1, "Spielstand".
    public sealed class CloudSave
    {
        public const string MarkFile = "cloud.json", BeforeOnline = "save.before-online.json";
        // seconds after a change
        public const float UploadAfter = 10f;

        readonly OnlineSession session;
        readonly string directory;
        float dueAt = float.PositiveInfinity;
        bool sending;
        // counts the changes, so one that comes in during an upload is not forgotten
        int changes;
        // a save on the way keeps its opId until there is an answer: the same save sent again is no conflict
        string openOp, openJson;

        public CloudMark Mark { get; private set; }
        public SaveOut Server { get; private set; }
        // the server has another save than expected: another device played on
        public bool InConflict { get; private set; }
        public event Action Conflict;

        public CloudSave(OnlineSession session, string directory)
        {
            this.session = session;
            this.directory = directory;
            Mark = ReadMark();
        }

        // hasProgress: the local save is more than a game that was just begun
        public static CloudChoice Decide(CloudMark mark, string userId, SaveOut server, bool hasLocal, bool hasProgress, int knownVersion)
        {
            if (server == null || server.rev <= 0)
                return hasLocal ? CloudChoice.Upload : CloudChoice.KeepLocal;
            if (server.saveVersion > knownVersion)
                return CloudChoice.UpdateGame;
            if (!hasLocal)
                return CloudChoice.TakeServer;

            // revision 0 with an own save on the server: the answer to the very first upload got lost
            bool known = mark != null && mark.userId == userId, own = known && IsOwn(mark, server);
            if (!own && (!known || mark.rev <= 0))
                return hasProgress ? CloudChoice.Ask : CloudChoice.TakeServer;
            if (own || server.rev == mark.rev)
                return mark.pending ? CloudChoice.Upload : CloudChoice.KeepLocal;
            return mark.pending ? CloudChoice.Ask : CloudChoice.TakeServer;
        }

        // Asks the server and says what has to happen. Null without an answer.
        public async Task<CloudChoice?> Compare(bool hasLocal, bool hasProgress, int knownVersion)
        {
            RpcResult<SaveOut> answer = await session.Send<Nothing, SaveOut>(Rpc.SaveGet, new Nothing());
            if (!answer.Ok)
                return null;
            Server = answer.Data;
            CloudChoice choice = Decide(Mark, session.UserId, Server, hasLocal, hasProgress, knownVersion);
            // An upload follows on what the server holds now, not on what this device remembers: the server may have none
            // (another account, a server that was set up again).
            if (choice == CloudChoice.Upload)
            {
                Remember(Server.rev, true);
                InConflict = false;
            }
            else if (Mark.userId == session.UserId && IsOwn(Mark, Server))
                Remember(Server.rev, Mark.pending);
            return choice;
        }

        static bool IsOwn(CloudMark mark, SaveOut server) => mark.unanswered != null && mark.unanswered.Contains(Print(server.json));

        // FNV-1a, the same on every device
        public static string Print(string json)
        {
            ulong hash = 14695981039346656037UL;
            foreach (char c in json ?? "")
                hash = (hash ^ c) * 1099511628211UL;
            return hash.ToString("x16");
        }

        // The save of the server becomes the local one. The old local file is kept under its own name. Call before the game loads.
        public void TakeServer()
        {
            KeepOld();
            string path = Path.Combine(directory, Save.SaveService.FileName);
            Directory.CreateDirectory(directory);
            string fresh = path + ".cloud";
            File.WriteAllText(fresh, Server.json);
            if (File.Exists(path))
                File.Delete(path);
            File.Move(fresh, path);
            Remember(Server.rev, false);
            // the name in that save was not typed here: when the server has another one by now, that one counts
            NameSettled(JsonUtility.FromJson<Save.SaveData>(Server.json)?.playerName ?? "");
            InConflict = false;
        }

        public void NameSettled(string name)
        {
            OwnMark();
            Mark.name = name;
            WriteMark();
        }

        // The player keeps what is on this device, also over the save of the server (which the server keeps in its history).
        public Task<bool> KeepLocal(string json, int saveVersion)
        {
            KeepOld();
            return Put(json, saveVersion, Server?.rev ?? 0, true);
        }

        // The game has written its file.
        public void Changed(float time)
        {
            changes++;
            if (!Mark.pending)
                Remember(Mark.rev, true);
            if (float.IsPositiveInfinity(dueAt))
                dueAt = time + UploadAfter;
        }

        // The server holds a newer save than the last one this device knows of.
        public bool Behind(int serverRev) => !sending && !InConflict && Mark.userId == session.UserId && serverRev > Mark.rev;

        public bool Due(float time) => !sending && !InConflict && Mark.pending && session.IsOnline && time >= dueAt;

        // At once: after a raid, after a purchase, when the app goes to the background.
        public Task<bool> Upload(string json, int saveVersion) => Put(json, saveVersion, Mark.rev, false);

        async Task<bool> Put(string json, int saveVersion, int baseRev, bool replace)
        {
            if (sending || InConflict && !replace)
                return false;
            sending = true;
            int sent = changes;
            if (openOp == null || openJson != json)
            {
                openOp = OnlineSession.NewOp();
                openJson = json;
            }
            try
            {
                NoteSent(json);
                RpcResult<SavePutOut> answer = await Send(json, saveVersion, baseRev, replace);
                if (answer.Code == Codes.Conflict && !replace)
                {
                    // perhaps the server only has the save whose answer got lost
                    RpcResult<SaveOut> there = await session.Send<Nothing, SaveOut>(Rpc.SaveGet, new Nothing());
                    if (there.Ok)
                        Server = there.Data;
                    if (there.Ok && IsOwn(Mark, there.Data))
                    {
                        openOp = OnlineSession.NewOp();
                        answer = await Send(json, saveVersion, there.Data.rev, false);
                    }
                }
                if (answer.Code != Codes.NoConnection && answer.Code != Codes.ServerError && answer.Code != Codes.Busy)
                    openOp = openJson = null;
                if (answer.Ok)
                {
                    InConflict = false;
                    Remember(answer.Data.rev, changes != sent);
                    return true;
                }
                if (answer.Code == Codes.Conflict || answer.Code == Codes.ProgressLost)
                {
                    InConflict = true;
                    Conflict?.Invoke();
                }
                return false;
            }
            finally
            {
                sending = false;
                // whatever is still open goes with the next Tick after a pause
                dueAt = Mark.pending ? now + UploadAfter : float.PositiveInfinity;
            }
        }

        Task<RpcResult<SavePutOut>> Send(string json, int saveVersion, int baseRev, bool replace) =>
            session.Send<SavePutIn, SavePutOut>(Rpc.SavePut,
                new SavePutIn { baseRev = baseRev, saveVersion = saveVersion, json = json, replace = replace }, openOp);

        const int SentKept = 8;

        // a mark of another account says nothing about this one
        void OwnMark()
        {
            if (Mark.userId != session.UserId)
                Mark = new CloudMark { userId = session.UserId, pending = Mark.pending };
        }

        void NoteSent(string json)
        {
            OwnMark();
            string print = Print(json);
            if (Mark.unanswered.Contains(print))
                return;
            Mark.unanswered.Add(print);
            if (Mark.unanswered.Count > SentKept)
                Mark.unanswered.RemoveAt(0);
            WriteMark();
        }

        float now;
        public void Tick(float time) => now = time;

        void Remember(int rev, bool pending)
        {
            string user = session.UserId.Length > 0 ? session.UserId : Mark.userId;
            Mark = new CloudMark { userId = user, rev = rev, pending = pending, name = user == Mark.userId ? Mark.name : "" };
            WriteMark();
        }

        void WriteMark()
        {
            try
            {
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory, MarkFile), JsonUtility.ToJson(Mark));
            }
            catch (IOException exception)
            {
                Debug.LogWarning("The cloud mark could not be written: " + exception.Message);
            }
        }

        CloudMark ReadMark()
        {
            try
            {
                string path = Path.Combine(directory, MarkFile);
                if (File.Exists(path))
                    return JsonUtility.FromJson<CloudMark>(File.ReadAllText(path)) ?? new CloudMark();
            }
            catch (Exception exception)
            {
                // without the mark the player is asked, nothing gets lost
                Debug.LogWarning("The cloud mark could not be read: " + exception.Message);
            }
            return new CloudMark();
        }

        // Once: the file from the time before the account. Later ones are in the daily copies.
        void KeepOld()
        {
            string path = Path.Combine(directory, Save.SaveService.FileName), copy = Path.Combine(directory, BeforeOnline);
            if (File.Exists(path) && !File.Exists(copy))
                File.Copy(path, copy);
        }
    }
}
