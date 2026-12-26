using System.Threading.Tasks;

namespace Dustline.Online
{
    // The only door to the server (Multiplayer/plaene/00-architektur.md, 5 and 6). It only carries messages: who is signed
    // in, what waits and what comes next is decided by OnlineSession. FakeBackend plays the server in tests and in the editor.
    public interface IBackend
    {
        // Signs in with the id of this installation and creates the account the first time.
        Task<RpcResult<AccountInfo>> SignIn(string deviceId);

        // The same opId twice has the effect of once: the server answers with the stored result.
        Task<RpcResult<TOut>> Call<TIn, TOut>(string rpc, TIn data, string opId) where TOut : class;

        // Where the socket for a co-op raid is, with a fresh token in it: never write it to a log. Null when there is none now.
        Task<string> SocketAddress();
    }

    // What came back. Fails with a code, the text for the player is made in the game (OnlineText).
    public sealed class RpcResult<T>
    {
        public bool Ok;
        public string Code = "";
        // unix seconds, 0 without an answer
        public long ServerTime;
        public T Data;

        public static RpcResult<T> Good(T data, long serverTime) => new RpcResult<T> { Ok = true, Data = data, ServerTime = serverTime };
        public static RpcResult<T> Bad(string code, long serverTime = 0) => new RpcResult<T> { Code = code, ServerTime = serverTime };
    }

    public static class Codes
    {
        // made by the game itself, everything else comes from the server
        public const string NoConnection = "NO_CONNECTION";
        // the server is older than the game and does not know this request; the line is fine
        public const string Unknown = "UNKNOWN_REQUEST";
        // the server stumbled over this one request; the line is fine
        public const string ServerError = "SERVER_ERROR";

        public const string Conflict = "CONFLICT", TooOld = "UPDATE_REQUIRED", Maintenance = "MAINTENANCE", Banned = "BANNED";
        public const string OtherDevice = "OTHER_DEVICE", BadInput = "BAD_INPUT", TooBig = "TOO_BIG", ProgressLost = "PROGRESS_LOST";
        public const string NameRejected = "NAME_REJECTED";
        public const string NotFound = "NOT_FOUND", Self = "SELF", Already = "ALREADY", Blocked = "BLOCKED", Full = "FULL";
        public const string Level = "LEVEL", NameTaken = "NAME_TAKEN", TagTaken = "TAG_TAKEN", Wait = "WAIT", Closed = "CLOSED";
        public const string TooMany = "TOO_MANY", NotAllowed = "NOT_ALLOWED", Busy = "BUSY";
        // chat: agree to the rules first, muted, too fast, the same again, a link or number, a word of the filter, switched off
        public const string Rules = "RULES", Muted = "MUTED", Slow = "SLOW", Repeat = "REPEAT", Link = "LINK", Words = "WORDS", ChatOff = "CHAT_OFF";
        // enough bug reports for today
        public const string Limit = "LIMIT";
        // co-op: another version of the game, already in the raid, the host went
        public const string Version = "VERSION", Started = "STARTED", HostLeft = "HOST_LEFT";
        // the game itself: the last tap is still on its way
        public const string OneMoment = "ONE_MOMENT";
        // the game itself: not enough coins
        public const string NoCoins = "NO_COINS";
    }
}
