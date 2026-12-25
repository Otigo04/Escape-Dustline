using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Dustline.Online;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The wire format of the real server, without a server.
    public class HttpBackendTests
    {
        readonly List<HttpBackend.Call> calls = new List<HttpBackend.Call>();
        Func<HttpBackend.Call, HttpBackend.Answer> server;
        IBackend backend;

        [SetUp]
        public void SetUp()
        {
            calls.Clear();
            server = c => c.Url.Contains("authenticate") ? Session("user-7") : Ok("{}");
            backend = new HttpBackend("play.example", 443, "key", "0.7.0", c =>
            {
                calls.Add(c);
                return Task.FromResult(server(c));
            });
        }

        static HttpBackend.Answer Session(string user)
        {
            string middle = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{{\"uid\":\"{user}\",\"exp\":1}}")).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            return new HttpBackend.Answer { Status = 200, Body = $"{{\"created\":true,\"token\":\"h.{middle}.s\",\"refresh_token\":\"r\"}}" };
        }

        static HttpBackend.Answer Expired(ref int asked)
        {
            asked++;
            return new HttpBackend.Answer { Status = 401, Body = "{}" };
        }

        [Serializable]
        sealed class Text
        {
            public string payload;
        }

        static HttpBackend.Answer Payload(string payload) => new HttpBackend.Answer { Status = 200, Body = JsonUtility.ToJson(new Text { payload = payload }) };
        static HttpBackend.Answer Ok(string data) => Payload($"{{\"ok\":true,\"serverTime\":1800000000,\"data\":{data}}}");

        [Test]
        public void SignIn_SendsTheDevice_AndReadsTheAccount()
        {
            RpcResult<AccountInfo> result = backend.SignIn("abc").Result;
            Assert.IsTrue(result.Ok);
            Assert.AreEqual("user-7", result.Data.userId);
            Assert.IsTrue(result.Data.created);
            Assert.AreEqual("https://play.example/v2/account/authenticate/device?create=true", calls[0].Url);
            Assert.AreEqual("{\"id\":\"abc\"}", calls[0].Body);
            Assert.AreEqual("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("key:")), calls[0].Authorization);
        }

        [Test]
        public void Call_WrapsTheRequest_AndASaveComesThroughUnharmed()
        {
            backend.SignIn("abc").Wait();
            const string save = "{\"name\":\"\\\"Ä\\\" \\\\ ü\",\"n\":1}";
            server = c => Ok("{\"rev\":3}");
            RpcResult<SavePutOut> result = backend.Call<SavePutIn, SavePutOut>(Rpc.SavePut, new SavePutIn { baseRev = 2, saveVersion = 9, json = save }, "op1").Result;
            Assert.IsTrue(result.Ok);
            Assert.AreEqual(3, result.Data.rev);
            Assert.AreEqual(1800000000, result.ServerTime);

            HttpBackend.Call sent = calls[1];
            Assert.AreEqual("https://play.example/v2/rpc/save_put", sent.Url);
            StringAssert.StartsWith("Bearer h.", sent.Authorization);
            // a json text that holds the request
            string inner = JsonUtility.FromJson<Text>("{\"payload\":" + sent.Body + "}").payload;
            StringAssert.StartsWith("{\"opId\":\"op1\",\"clientVersion\":\"0.7.0\",\"data\":{", inner);
            Assert.AreEqual(save, JsonUtility.FromJson<SavePutIn>(inner.Substring(inner.IndexOf("\"data\":", StringComparison.Ordinal) + 7).TrimEnd('}') + "}").json);
        }

        [Test]
        public void Refusals_KeepTheirCode_AndTheTime()
        {
            backend.SignIn("abc").Wait();
            server = c => Payload("{\"ok\":false,\"code\":\"CONFLICT\",\"serverTime\":5}");
            RpcResult<SavePutOut> result = backend.Call<SavePutIn, SavePutOut>(Rpc.SavePut, new SavePutIn(), "x").Result;
            Assert.IsFalse(result.Ok);
            Assert.AreEqual(Codes.Conflict, result.Code);
            Assert.AreEqual(5, result.ServerTime);
        }

        // a server from before these two fields
        [Test]
        public void MissingFields_MeanNothing()
        {
            backend.SignIn("abc").Wait();
            server = c => Ok("{\"banner\":{\"id\":\"\",\"text\":\"\",\"until\":0}}");
            Assert.AreEqual(0, backend.Call<Presence, PresenceOut>(Rpc.Presence, new Presence(), "x").Result.Data.saveRev);
            server = c => Ok("{\"rev\":4}");
            Assert.IsFalse(backend.Call<Nothing, SaveOut>(Rpc.SaveGet, new Nothing(), "x").Result.Data.byAdmin);
        }

        [TestCase(0, Codes.NoConnection)]
        [TestCase(429, Codes.Busy)]
        [TestCase(500, Codes.ServerError)]
        [TestCase(502, Codes.NoConnection)]
        [TestCase(413, Codes.TooBig)]
        [TestCase(404, Codes.Unknown)]
        public void TroubleOnTheLine_IsNoAnswer(int status, string code)
        {
            backend.SignIn("abc").Wait();
            server = c => new HttpBackend.Answer { Status = status, Body = "<html>" };
            Assert.AreEqual(code, backend.Call<Nothing, SaveOut>(Rpc.SaveGet, new Nothing(), "x").Result.Code);
        }

        [Test]
        public void ClosedAccount_IsToldAtTheDoor()
        {
            server = c => new HttpBackend.Answer { Status = 403, Body = "{}" };
            Assert.AreEqual(Codes.Banned, backend.SignIn("abc").Result.Code);
        }

        [Test]
        public void ExpiredToken_SignsInAgain_WithTheSameRequest()
        {
            backend.SignIn("abc").Wait();
            int rpcs = 0;
            server = c => c.Url.Contains("authenticate") ? Session("user-7") : rpcs++ == 0 ? new HttpBackend.Answer { Status = 401, Body = "{}" } : Ok("{\"rev\":4}");
            Assert.AreEqual(4, backend.Call<Nothing, SaveOut>(Rpc.SaveGet, new Nothing(), "same").Result.Data.rev);
            Assert.AreEqual(2, rpcs);
            Assert.AreEqual(calls[1].Body, calls[3].Body);

            // never more than once in a row
            rpcs = 0;
            server = c => c.Url.Contains("authenticate") ? Session("user-7") : Expired(ref rpcs);
            Assert.AreEqual(Codes.NoConnection, backend.Call<Nothing, SaveOut>(Rpc.SaveGet, new Nothing(), "x").Result.Code);
            Assert.AreEqual(2, rpcs);
        }

        [Test]
        public void Friends_ComeThroughWithTheirLists()
        {
            backend.SignIn("abc").Wait();
            server = c => Ok("{\"friends\":[{\"userId\":\"u\",\"name\":\"Max\",\"code\":\"#K7M2XP\",\"level\":4,\"online\":true,\"presence\":{\"state\":\"raid\",\"map\":\"valeria\",\"since\":9},\"lastSeen\":8}],\"incoming\":[],\"outgoing\":[],\"blocked\":[]}");
            FriendsOut list = backend.Call<Nothing, FriendsOut>(Rpc.FriendsList, new Nothing(), "x").Result.Data;
            Assert.AreEqual("Max", list.friends[0].name);
            Assert.AreEqual("valeria", list.friends[0].presence.map);
            Assert.AreEqual(0, list.incoming.Count);
        }
    }
}
