using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Dustline.Online
{
    public enum OnlineState { Offline, Connecting, Online, UpdateRequired, Maintenance, Banned, OtherDevice }

    // The connection of this player: signs in, says hello, notices when the line is gone and tries again with growing pauses.
    // Pure C#: OnlineService calls Tick, the time comes in from outside.
    public sealed class OnlineSession
    {
        // pause before the next try, in seconds; the last one stays
        static readonly float[] Pauses = { 1f, 2f, 4f, 8f, 15f, 30f };
        // tries of one request with the same opId before the caller gets the answer NO_CONNECTION
        const int Tries = 3;
        // a request made while the line is just coming back waits for it: so many looks, so far apart
        const int Looks = 24;
        const float LookEvery = 0.25f;

        readonly IBackend backend;
        readonly string deviceId, version, platform;
        readonly Func<float, Task> wait;
        float now, nextTry;
        int failed;

        public OnlineState State { get; private set; } = OnlineState.Offline;
        public event Action<OnlineState> StateChanged;
        // after every hello: server time, player code, switches
        public event Action<HelloOut, long> Greeted;

        public string UserId { get; private set; } = "";
        public HelloOut Hello { get; private set; } = new HelloOut();
        public bool IsOnline => State == OnlineState.Online;
        // no more tries by itself: the player has to update, or somebody else has to act
        public bool Closed => State == OnlineState.UpdateRequired || State == OnlineState.Banned || State == OnlineState.OtherDevice;
        // seconds until the next try, for the screen
        public float RetryIn => State == OnlineState.Offline || State == OnlineState.Maintenance ? Math.Max(0f, nextTry - now) : 0f;

        public OnlineSession(IBackend backend, string deviceId, string version, string platform, Func<float, Task> wait = null)
        {
            this.backend = backend;
            this.deviceId = deviceId;
            this.version = version;
            this.platform = platform;
            this.wait = wait ?? (seconds => Task.Delay((int)(seconds * 1000f)));
        }

        // Every frame with the running time in seconds.
        public void Tick(float time)
        {
            now = time;
            if ((State == OnlineState.Offline || State == OnlineState.Maintenance) && now >= nextTry)
                _ = Connect();
        }

        // Also the button "Try again".
        public async Task Connect()
        {
            if (State == OnlineState.Connecting || State == OnlineState.Online || Closed)
                return;
            Set(OnlineState.Connecting);

            RpcResult<AccountInfo> account = await Safe(() => backend.SignIn(deviceId));
            if (!account.Ok)
            {
                Fail(account.Code);
                return;
            }
            UserId = account.Data.userId;
            await Greet();
        }

        // "Play here" takes the account back from the other device. A locked account asks whether the lock is over.
        public Task TakeBack()
        {
            if (State == OnlineState.OtherDevice || State == OnlineState.Banned)
                Set(OnlineState.Offline);
            return Connect();
        }

        // Asks for the time and the switches again, e.g. when the app comes back to the front.
        public async Task Greet()
        {
            var data = new HelloIn { version = version, platform = platform, deviceId = deviceId };
            RpcResult<HelloOut> hello = await Safe(() => backend.Call<HelloIn, HelloOut>(Rpc.Hello, data, NewOp()));
            if (!hello.Ok)
            {
                Fail(hello.Code);
                return;
            }

            Hello = hello.Data;
            if (AppVersion.IsOlder(version, Hello.minVersion))
            {
                Fail(Codes.TooOld);
                return;
            }
            if (!string.IsNullOrEmpty(Hello.maintenance))
            {
                Fail(Codes.Maintenance);
                return;
            }
            failed = 0;
            Greeted?.Invoke(Hello, hello.ServerTime);
            Set(OnlineState.Online);
        }

        // What the game asks by itself. The server takes 240 calls a minute and refuses everything after that, so these may only
        // use a part of them: whatever goes wrong here, a tap of the player always gets through.
        public const int AsksPerMinute = 60;
        static readonly HashSet<string> Asks = new HashSet<string> { Rpc.ClanGet, Rpc.FriendsList, Rpc.ChatList, Rpc.MailList, Rpc.Presence, Rpc.CoopList };
        readonly Queue<float> asked = new Queue<float>();

        bool Allowed(string rpc)
        {
            if (!Asks.Contains(rpc))
                return true;
            while (asked.Count > 0 && now - asked.Peek() >= 60f)
                asked.Dequeue();
            if (asked.Count >= AsksPerMinute)
                return false;
            asked.Enqueue(now);
            return true;
        }

        // One request. Without an answer it is sent again with the same opId, so it never counts twice.
        public async Task<RpcResult<TOut>> Send<TIn, TOut>(string rpc, TIn data, string opId = null) where TOut : class
        {
            if (!Allowed(rpc))
                return RpcResult<TOut>.Bad(Codes.Busy);
            if (!IsOnline && !await LineBack())
                return RpcResult<TOut>.Bad(Codes.NoConnection);

            string op = opId ?? NewOp();
            RpcResult<TOut> answer = null;
            for (int i = 0; i < Tries; i++)
            {
                if (i > 0)
                    await wait(Pauses[i - 1]);
                answer = await Safe(() => backend.Call<TIn, TOut>(rpc, data, op));
                if (answer.Code != Codes.NoConnection)
                    break;
            }
            if (!answer.Ok && ClosesLine(answer.Code))
                Fail(answer.Code);
            return answer;
        }

        // Somebody wants something now: no waiting for the next try.
        async Task<bool> LineBack()
        {
            if (State == OnlineState.Offline)
                await Connect();
            for (int i = 0; i < Looks && State == OnlineState.Connecting; i++)
                await wait(LookEvery);
            return IsOnline;
        }

        // For big things nobody waits for (bug reports): one try, and no answer does not count as a lost line.
        public async Task<RpcResult<TOut>> SendQuietly<TIn, TOut>(string rpc, TIn data) where TOut : class
        {
            if (!IsOnline)
                return RpcResult<TOut>.Bad(Codes.NoConnection);
            RpcResult<TOut> answer = await Safe(() => backend.Call<TIn, TOut>(rpc, data, NewOp()));
            if (!answer.Ok && answer.Code != Codes.NoConnection && ClosesLine(answer.Code))
                Fail(answer.Code);
            return answer;
        }

        public Task<string> SocketAddress() => backend.SocketAddress();

        public bool Has(string feature) => Hello.features != null && Hello.features.Contains(feature);

        public static string NewOp() => Guid.NewGuid().ToString("N");

        static bool ClosesLine(string code) => code == Codes.NoConnection || code == Codes.TooOld || code == Codes.Maintenance ||
                                               code == Codes.Banned || code == Codes.OtherDevice;

        // a backend that throws is a line that broke
        static async Task<RpcResult<T>> Safe<T>(Func<Task<RpcResult<T>>> call)
        {
            try
            {
                return await call() ?? RpcResult<T>.Bad(Codes.NoConnection);
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning($"[Online] {typeof(T).Name}: {e.GetType().Name} {e.Message}");
                return RpcResult<T>.Bad(Codes.NoConnection);
            }
        }

        void Fail(string code)
        {
            UnityEngine.Debug.LogWarning($"[Online] line closed: {code}");
            nextTry = now + Pauses[Math.Min(failed, Pauses.Length - 1)];
            failed++;
            Set(code == Codes.TooOld ? OnlineState.UpdateRequired
                : code == Codes.Maintenance ? OnlineState.Maintenance
                : code == Codes.Banned ? OnlineState.Banned
                : code == Codes.OtherDevice ? OnlineState.OtherDevice
                : OnlineState.Offline);
        }

        void Set(OnlineState state)
        {
            if (State == state)
                return;
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
