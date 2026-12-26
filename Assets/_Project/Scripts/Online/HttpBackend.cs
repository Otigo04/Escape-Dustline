using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Dustline.Online
{
    // The real server: Nakama over HTTPS, without its package, since the game only needs to sign in and to call rpcs
    // (everything else is closed on the server). Unity has to be on its main thread.
    // Keeps nothing on the device: the token lives in memory, the id of the installation signs in again at any time.
    public sealed class HttpBackend : IBackend
    {
        public struct Call
        {
            public string Url, Authorization, Body;
        }

        public struct Answer
        {
            // 0: nothing came back
            public long Status;
            public string Body;
        }

        const int TimeoutSeconds = 12;
        // a picture needs longer on a phone line
        const int BytesPerSecond = 25000;

        readonly string root, basic, version;
        readonly Func<Call, Task<Answer>> send;
        string deviceId, token;
        // a token holds for an hour, a co-op raid may need one again at its end
        const double FreshMinutes = 30;
        DateTime signedAt;

        // send: tests put their own line in
        public HttpBackend(string host, int port, string serverKey, string version, Func<Call, Task<Answer>> send = null)
        {
            // always encrypted, there is no switch for it
            root = $"https://{host.Trim()}{(port == 443 ? "" : ":" + port)}";
            basic = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(serverKey + ":"));
            this.version = version;
            this.send = send ?? Post;
        }

        // ----- what goes over the line; JsonUtility needs fields with the names of the server -----

        [Serializable]
        sealed class DeviceIn
        {
            public string id;
        }

        [Serializable]
        sealed class SessionOut
        {
            public bool created;
            public string token;
        }

        [Serializable]
        sealed class Claims
        {
            public string uid;
        }

        [Serializable]
        sealed class Text
        {
            public string payload;
        }

        [Serializable]
        sealed class Request<T>
        {
            public string opId, clientVersion;
            public T data;
        }

        [Serializable]
        sealed class Reply<T>
        {
            public bool ok;
            public string code;
            public long serverTime;
            public T data;
        }

        public async Task<RpcResult<AccountInfo>> SignIn(string device)
        {
            deviceId = device;
            token = null;
            Answer answer = await send(new Call
            {
                Url = root + "/v2/account/authenticate/device?create=true", Authorization = basic, Body = JsonUtility.ToJson(new DeviceIn { id = device })
            });
            if (answer.Status != 200)
                Debug.LogWarning($"[Online] sign in: http {answer.Status}");
            if (answer.Status != 200)
                return RpcResult<AccountInfo>.Bad(answer.Status == 403 ? Codes.Banned : CodeOf(answer.Status));

            var session = JsonUtility.FromJson<SessionOut>(answer.Body);
            string user = UserOf(session.token);
            if (string.IsNullOrEmpty(user))
                return RpcResult<AccountInfo>.Bad(Codes.NoConnection);
            token = session.token;
            signedAt = DateTime.UtcNow;
            return RpcResult<AccountInfo>.Good(new AccountInfo { userId = user, created = session.created }, 0);
        }

        async Task<RpcResult<TOut>> IBackend.Call<TIn, TOut>(string rpc, TIn data, string opId)
        {
            string body = Quote(JsonUtility.ToJson(new Request<TIn> { opId = opId ?? "", clientVersion = version, data = data }));
            Answer answer = default;
            for (int i = 0; i < 2; i++)
            {
                if (token == null)
                {
                    if (deviceId == null)
                        return RpcResult<TOut>.Bad(Codes.NoConnection);
                    RpcResult<AccountInfo> signed = await SignIn(deviceId);
                    if (!signed.Ok)
                        return RpcResult<TOut>.Bad(signed.Code);
                }
                answer = await send(new Call { Url = root + "/v2/rpc/" + rpc, Authorization = "Bearer " + token, Body = body });
                // the token ran out: sign in once more, the same opId keeps the request from counting twice
                if (answer.Status != 401)
                    break;
                token = null;
            }
            if (answer.Status != 200)
            {
                // for the log of a tester: what failed and how, never who
                Debug.LogWarning($"[Online] {rpc}: http {answer.Status}");
                return RpcResult<TOut>.Bad(CodeOf(answer.Status));
            }

            var reply = JsonUtility.FromJson<Reply<TOut>>(JsonUtility.FromJson<Text>(answer.Body).payload);
            if (reply == null || !reply.ok && string.IsNullOrEmpty(reply.code))
                return RpcResult<TOut>.Bad(Codes.NoConnection);
            return reply.ok ? RpcResult<TOut>.Good(reply.data, reply.serverTime) : RpcResult<TOut>.Bad(reply.code, reply.serverTime);
        }

        public async Task<string> SocketAddress()
        {
            if (token == null || (DateTime.UtcNow - signedAt).TotalMinutes > FreshMinutes)
                if (deviceId == null || !(await SignIn(deviceId)).Ok)
                    return null;
            return $"wss{root.Substring("https".Length)}/ws?format=json&status=false&token={token}";
        }

        // Only without a server the line counts as lost: no answer, a sign-in that does not hold, a server that starts again
        // behind its door (502 to 504). One request that fails must not send the player out of the camp.
        static string CodeOf(long status) => status == 413 ? Codes.TooBig : status == 404 ? Codes.Unknown : status == 429 ? Codes.Busy
            : status == 0 || status == 401 || status >= 502 && status <= 504 ? Codes.NoConnection : Codes.ServerError;

        // Nakama wants the request as a text inside of json.
        static string Quote(string json)
        {
            string wrapped = JsonUtility.ToJson(new Text { payload = json });
            int from = wrapped.IndexOf(':') + 1;
            return wrapped.Substring(from, wrapped.Length - from - 1);
        }

        // The id of the account stands in the middle part of the token. The server checks the token, the game only reads it.
        static string UserOf(string jwt)
        {
            string[] parts = (jwt ?? "").Split('.');
            if (parts.Length != 3)
                return null;
            string middle = parts[1].Replace('-', '+').Replace('_', '/');
            middle = middle.PadRight(middle.Length + (4 - middle.Length % 4) % 4, '=');
            return JsonUtility.FromJson<Claims>(Encoding.UTF8.GetString(Convert.FromBase64String(middle)))?.uid;
        }

        static async Task<Answer> Post(Call call)
        {
            using (var request = new UnityWebRequest(call.Url, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(call.Body));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = TimeoutSeconds + call.Body.Length / BytesPerSecond;
                // a redirect could carry the token to somebody else
                request.redirectLimit = 0;
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Authorization", call.Authorization);
                await request.SendWebRequest();
                bool came = request.result == UnityWebRequest.Result.Success || request.result == UnityWebRequest.Result.ProtocolError;
                return new Answer { Status = came ? request.responseCode : 0, Body = request.downloadHandler.text };
            }
        }
    }
}
