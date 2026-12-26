using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Dustline.Coop
{
    // The line over the web socket of the game server. Its rules are in Multiplayer/plaene/07-koop-raid.md.
    // A line that breaks is built up again by itself, as long as the server keeps the seat.
    public sealed class NakamaLine : ICoopLine
    {
        const float TryEvery = 2f, PingEvery = 5f;
        // the server keeps the seat of a player for 60 s and waits 15 s for the host
        public const float GiveUpAfter = 60f;
        // no word for so long: the line is dead although nobody said so
        const float Silence = 12f;

        [Serializable]
        sealed class Envelope
        {
            public string cid;
            public MatchData match_data;
            public MatchIn match;
            public Error error;
        }

        [Serializable]
        sealed class MatchData
        {
            public string op_code, data;
        }

        [Serializable]
        sealed class MatchIn
        {
            public string match_id;
        }

        [Serializable]
        sealed class Error
        {
            public int code;
            public string message;
        }

        [Serializable]
        sealed class EndOut
        {
            public string reason;
        }

        sealed class Link
        {
            public readonly ClientWebSocket Socket = new ClientWebSocket();
            public readonly CancellationTokenSource Stop = new CancellationTokenSource();
            public readonly ConcurrentQueue<string> In = new ConcurrentQueue<string>();
            public readonly ConcurrentQueue<string> Out = new ConcurrentQueue<string>();
            public readonly SemaphoreSlim More = new SemaphoreSlim(0);
            public volatile bool Broken;

            public void Put(string text)
            {
                Out.Enqueue(text);
                More.Release();
            }
        }

        readonly Func<Task<string>> address;
        readonly string match, version;
        Link link;
        bool joined, asking;
        float nextTry, nextPing, heard, downSince = -1f;

        public CoopRoster Roster { get; private set; }
        public bool Closed { get; private set; }
        public bool Up => joined && !Closed;
        public event Action<CoopRoster> RosterChanged;
        public event Action<int, int, byte[]> Received;
        public event Action<string> Ended;

        // address: where to go, with a fresh token in it; null when there is none right now
        public NakamaLine(Func<Task<string>> address, string match, string version)
        {
            this.address = address;
            this.match = match;
            this.version = version;
        }

        public void Tick(float now)
        {
            if (Closed)
                return;
            if (link == null)
            {
                if (!asking && now >= nextTry)
                {
                    nextTry = now + TryEvery;
                    _ = Connect(now);
                }
            }
            else
            {
                while (!Closed && link != null && link.In.TryDequeue(out string text))
                {
                    heard = now;
                    Take(text);
                }
                if (link != null && !Closed && (link.Broken || now - heard > Silence))
                    Drop();
                else if (link != null && now >= nextPing)
                {
                    nextPing = now + PingEvery;
                    link.Put("{\"cid\":\"p\",\"ping\":{}}");
                }
            }

            if (Closed || Up)
                downSince = -1f;
            else if (downSince < 0f)
                downSince = now;
            else if (now - downSince > GiveUpAfter)
                End("NO_CONNECTION");
        }

        async Task Connect(float now)
        {
            asking = true;
            Link fresh = null;
            try
            {
                string to = await address();
                if (to == null || Closed)
                    return;
                fresh = new Link();
                fresh.Socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(10);
                using (var patience = new CancellationTokenSource(8000))
                    await fresh.Socket.ConnectAsync(new Uri(to), patience.Token);
                if (Closed)
                {
                    Shut(fresh);
                    return;
                }
                link = fresh;
                heard = Time.realtimeSinceStartup;
                Link mine = fresh;
                _ = Task.Run(() => Listen(mine));
                _ = Task.Run(() => Talk(mine));
                fresh.Put($"{{\"cid\":\"j\",\"match_join\":{{\"match_id\":\"{match}\",\"metadata\":{{\"version\":\"{version}\"}}}}}}");
            }
            catch (Exception e)
            {
                // the address has the token in it, so only the kind of the error goes to the log
                Debug.LogWarning($"[Coop] no line: {e.GetType().Name}");
                if (fresh != null)
                    Shut(fresh);
            }
            finally
            {
                asking = false;
            }
        }

        static async Task Listen(Link link)
        {
            var buffer = new byte[32 * 1024];
            var text = new System.IO.MemoryStream();
            try
            {
                while (!link.Stop.IsCancellationRequested)
                {
                    WebSocketReceiveResult part = await link.Socket.ReceiveAsync(new ArraySegment<byte>(buffer), link.Stop.Token).ConfigureAwait(false);
                    if (part.MessageType == WebSocketMessageType.Close)
                        break;
                    text.Write(buffer, 0, part.Count);
                    if (!part.EndOfMessage)
                        continue;
                    link.In.Enqueue(Encoding.UTF8.GetString(text.GetBuffer(), 0, (int)text.Length));
                    text.SetLength(0);
                }
            }
            catch (Exception)
            {
                // seen by Tick
            }
            link.Broken = true;
        }

        static async Task Talk(Link link)
        {
            try
            {
                while (!link.Stop.IsCancellationRequested)
                {
                    await link.More.WaitAsync(link.Stop.Token).ConfigureAwait(false);
                    if (link.Out.TryDequeue(out string text))
                        await link.Socket.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(text)), WebSocketMessageType.Text, true, link.Stop.Token).ConfigureAwait(false);
                }
            }
            catch (Exception)
            {
                link.Broken = true;
            }
        }

        void Take(string text)
        {
            var got = JsonUtility.FromJson<Envelope>(text);
            if (got == null)
                return;
            if (got.cid == "j")
            {
                if (!string.IsNullOrEmpty(got.match?.match_id))
                    joined = true;
                else
                    Refused(got.error?.message ?? "");
                return;
            }
            if (string.IsNullOrEmpty(got.match_data?.op_code) || !int.TryParse(got.match_data.op_code, out int op))
                return;
            byte[] data = Convert.FromBase64String(got.match_data.data ?? "");
            if (op == CoopOp.Roster)
            {
                Roster = JsonUtility.FromJson<CoopRoster>(Encoding.UTF8.GetString(data));
                RosterChanged?.Invoke(Roster);
            }
            else if (op == CoopOp.End)
                End(JsonUtility.FromJson<EndOut>(Encoding.UTF8.GetString(data))?.reason ?? "CLOSED");
            else if (data.Length > 0)
                Received?.Invoke(data[0], op, data);
        }

        // Only a clear no ends it, everything else may be a server that is just busy.
        void Refused(string why)
        {
            foreach (string code in new[] { "VERSION", "NOT_ALLOWED", "FULL", "STARTED", "CLOSED", "BANNED", "OTHER_DEVICE", "MAINTENANCE" })
                if (why.Contains(code))
                {
                    End(code);
                    return;
                }
            if (why.IndexOf("not found", StringComparison.OrdinalIgnoreCase) >= 0)
                End("CLOSED");
            else
                Drop();
        }

        public void Send(int op, int to, byte[] data, int length)
        {
            if (!Up || link == null)
                return;
            string body = "";
            if (length > 0)
            {
                data[0] = (byte)to;
                body = Convert.ToBase64String(data, 0, length);
            }
            link.Put($"{{\"match_data_send\":{{\"match_id\":\"{match}\",\"op_code\":\"{op}\",\"data\":\"{body}\",\"reliable\":true}}}}");
        }

        void Drop()
        {
            joined = false;
            if (link != null)
                Shut(link);
            link = null;
        }

        static void Shut(Link link)
        {
            link.Stop.Cancel();
            link.Socket.Abort();
        }

        void End(string reason)
        {
            if (Closed)
                return;
            Closed = true;
            Drop();
            Ended?.Invoke(reason);
        }

        // On purpose: nobody has to wait for this player.
        public void Leave()
        {
            if (Closed)
                return;
            Closed = true;
            joined = false;
            Link old = link;
            link = null;
            if (old == null)
                return;
            old.Put($"{{\"match_leave\":{{\"match_id\":\"{match}\"}}}}");
            // the word has to get out first
            _ = Task.Run(async () =>
            {
                await Task.Delay(600);
                Shut(old);
            });
        }
    }
}
