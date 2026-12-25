using System.Linq;
using System.Threading.Tasks;
using Dustline.Online;
using NUnit.Framework;

namespace Dustline.Tests
{
    // The clan chat against the server in memory.
    public class ChatTests
    {
        FakeServer server;

        sealed class Phone
        {
            public OnlineSession Session;
            public Clans Clans;
            public Chat Chat;
            public Friends Friends;
            public string Seen = "";
        }

        [SetUp]
        public void SetUp() => server = new FakeServer();

        Phone Connect(string device)
        {
            var p = new Phone { Session = new OnlineSession(new FakeBackend(server), device, "0.7.0", "test", _ => Task.CompletedTask) };
            p.Session.Connect().Wait();
            server.Find(p.Session.UserId).Level = 10;
            p.Clans = new Clans(p.Session);
            p.Friends = new Friends(p.Session);
            p.Chat = new Chat(p.Session, () => p.Seen, v => p.Seen = v);
            return p;
        }

        (Phone a, Phone b) TwoInAClan()
        {
            Phone a = Connect("a"), b = Connect("b");
            Assert.IsNull(a.Clans.Create(new ClanIn { name = "Dust Devils", tag = "DUST", badge = "0-0-0-9" }).Result);
            Assert.IsNull(b.Clans.Join(a.Clans.State.clan.id).Result);
            foreach (Phone p in new[] { a, b })
            {
                p.Chat.Enter(a.Clans.State.clan.id);
                Assert.IsNull(p.Chat.Load().Result);
            }
            return (a, b);
        }

        [Test]
        public void NobodyWrites_BeforeAgreeingToTheRules()
        {
            (Phone a, Phone b) = TwoInAClan();
            Assert.IsFalse(a.Chat.Rules);
            Assert.AreEqual(Codes.Rules, a.Chat.Send("hello").Result);
            Assert.IsNull(a.Chat.AcceptRules().Result);
            Assert.IsNull(a.Chat.Send("hello").Result);
            Assert.AreEqual("hello", a.Chat.Messages[0].text);
            Assert.IsNull(b.Chat.Load().Result);
            Assert.AreEqual("hello", b.Chat.Messages[0].text);
            Assert.AreEqual(1, b.Chat.Unread);
            Assert.AreEqual(0, a.Chat.Unread, "the own words are no news");
        }

        [Test]
        public void MessagesComeOnce_NewestFirst_AndChangeLater()
        {
            (Phone a, Phone b) = TwoInAClan();
            string clan = a.Clans.State.clan.id;
            FakeServer.Account who = server.Find(a.Session.UserId);
            ChatMessage first = server.Say(clan, who, ChatMessage.Text, "one");
            Assert.IsNull(b.Chat.Load().Result);
            server.Say(clan, who, ChatMessage.Text, "two");
            Assert.IsNull(b.Chat.Load().Result);
            Assert.IsNull(b.Chat.Load().Result);
            CollectionAssert.AreEqual(new[] { "two", "one" }, b.Chat.Messages.Where(m => m.kind == ChatMessage.Text).Select(m => m.text));

            int changes = 0;
            b.Chat.Changed += () => changes++;
            Assert.IsNull(b.Chat.Load().Result);
            Assert.AreEqual(0, changes, "nothing new, nothing to draw");
            server.Change(first, true, false);
            Assert.IsNull(b.Chat.Load().Result);
            Assert.AreEqual(1, changes);
            Assert.IsTrue(b.Chat.Messages.First(m => m.id == first.id).hidden);
            Assert.AreEqual("", b.Chat.Messages.First(m => m.id == first.id).text);
            Assert.AreEqual(1, b.Chat.Unread, "a hidden one does not count");
        }

        [Test]
        public void OlderMessages_ComePageByPage()
        {
            (Phone a, Phone b) = TwoInAClan();
            string clan = a.Clans.State.clan.id;
            for (int i = 0; i < 70; i++)
                server.Say(clan, server.Find(a.Session.UserId), ChatMessage.Text, "line " + i);
            var late = new Chat(b.Session);
            late.Enter(clan);
            Assert.IsNull(late.Load().Result);
            Assert.AreEqual(Chat.Page, late.Messages.Count);
            Assert.AreEqual(0, late.Unread, "the old talk is no news for who just came");
            Assert.IsTrue(late.More);
            Assert.IsNull(late.Older().Result);
            Assert.IsFalse(late.More);
            Assert.IsTrue(late.Messages.Any(m => m.text == "line 0"));
            Assert.AreEqual("line 69", late.Messages[0].text);
        }

        [Test]
        public void WhatIsRead_StaysRead_AfterARestart_ButNotInAnotherClan()
        {
            (Phone a, Phone b) = TwoInAClan();
            string clan = a.Clans.State.clan.id;
            server.Say(clan, server.Find(a.Session.UserId), ChatMessage.Text, "one");
            Assert.IsNull(b.Chat.Load().Result);
            Assert.AreEqual(1, b.Chat.Unread);
            b.Chat.MarkRead();
            Assert.AreEqual(0, b.Chat.Unread);
            server.Say(clan, server.Find(a.Session.UserId), ChatMessage.Text, "two");
            var again = new Chat(b.Session, () => b.Seen, v => b.Seen = v);
            again.Enter(clan);
            Assert.IsNull(again.Load().Result);
            Assert.AreEqual(1, again.Unread);
            again.Enter("");
            Assert.AreEqual(0, again.Messages.Count);
        }

        [Test]
        public void Blocked_AreGoneAtOnce_AndStayGone()
        {
            (Phone a, Phone b) = TwoInAClan();
            server.Say(a.Clans.State.clan.id, server.Find(a.Session.UserId), ChatMessage.Text, "one");
            Assert.IsNull(b.Chat.Load().Result);
            Assert.IsNull(b.Friends.Block(a.Session.UserId).Result);
            b.Chat.Forget(a.Session.UserId);
            Assert.IsFalse(b.Chat.Messages.Any(m => m.userId == a.Session.UserId));
            Assert.IsNull(b.Chat.Load().Result);
            Assert.IsFalse(b.Chat.Messages.Any(m => m.userId == a.Session.UserId));
        }

        [Test]
        public void TheServerSaysNo_AndEveryNoHasWords()
        {
            (Phone a, _) = TwoInAClan();
            Assert.IsNull(a.Chat.AcceptRules().Result);
            Assert.AreEqual(Codes.Link, a.Chat.Send("www.test.de").Result);
            Assert.AreEqual(Codes.Words, a.Chat.Send("badword").Result);
            Assert.IsNull(a.Chat.Send("hello").Result);
            Assert.AreEqual(Codes.Slow, a.Chat.Send("more").Result);
            server.Now += 10;
            Assert.AreEqual(Codes.Repeat, a.Chat.Send("hello").Result);
            server.Muted[a.Session.UserId] = (server.Now + 3600, "Insults");
            Assert.AreEqual(Codes.Muted, a.Chat.Send("again").Result);
            Assert.IsNull(a.Chat.Load().Result);
            Assert.AreEqual(server.Now + 3600, a.Chat.MutedUntil);

            string unknown = OnlineText.OfChat("SOMETHING_NEW");
            foreach (string code in new[] { Codes.Rules, Codes.Muted, Codes.Slow, Codes.Repeat, Codes.Link, Codes.Words, Codes.ChatOff, Codes.BadInput, Codes.NotFound })
                Assert.AreNotEqual(unknown, OnlineText.OfChat(code), code);
        }
    }
}
