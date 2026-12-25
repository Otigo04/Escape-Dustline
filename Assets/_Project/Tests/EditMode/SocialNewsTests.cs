using System.Threading.Tasks;
using Dustline.Online;
using Dustline.Profile;
using NUnit.Framework;

namespace Dustline.Tests
{
    // What pops up in the camp: requests, invitations, messages. Against the server in memory, several players at once.
    public class SocialNewsTests
    {
        FakeServer server;

        sealed class Phone
        {
            public OnlineSession Session;
            public Friends Friends;
            public Clans Clans;
            public Chat Chat;
            public SocialNews News;
            public string Seen = "";
            public string Code => Session.Hello.playerCode;

            // what the camp does every few seconds
            public void Poll()
            {
                Friends.Load().Wait();
                Clans.Load().Wait();
                if (Clans.InClan)
                    Chat.Load().Wait();
            }
        }

        [SetUp]
        public void SetUp() => server = new FakeServer();

        Phone Connect(string device)
        {
            var p = new Phone { Session = new OnlineSession(new FakeBackend(server), device, "0.7.0", "test", _ => Task.CompletedTask) };
            p.Session.Connect().Wait();
            server.Find(p.Session.UserId).Level = 10;
            p.Friends = new Friends(p.Session);
            p.Clans = new Clans(p.Session);
            p.Chat = new Chat(p.Session, () => p.Seen, v => p.Seen = v);
            p.Clans.Changed += () => p.Chat.Enter(p.Clans.State.clan.id);
            p.News = new SocialNews(p.Friends, p.Clans, p.Chat);
            p.Poll();
            return p;
        }

        static ClanIn Form(string join) => new ClanIn { name = "Dust Devils", tag = "DUST", badge = "0-0-0-9", join = join };

        [Test]
        public void FriendRequest_PopsUp_UntilItIsAnswered()
        {
            Phone a = Connect("a"), b = Connect("b");
            Assert.IsNull(b.News.Next());
            a.Friends.Add(b.Code).Wait();
            b.Poll();
            Ask ask = b.News.Next();
            Assert.AreEqual(AskKind.Friend, ask.Kind);
            Assert.AreEqual(a.Session.UserId, ask.Id);
            Assert.AreEqual(a.Code, ask.Sub);
            Assert.IsNull(b.Friends.Answer(ask.Id, true).Result);
            Assert.IsNull(b.News.Next());
            Assert.IsNull(b.News.TakeWords(), "who said yes needs no message about it");
            a.Poll();
            StringAssert.Contains("is your friend now", a.News.TakeWords());
            a.Poll();
            Assert.IsNull(a.News.TakeWords(), "said once");
        }

        [Test]
        public void Later_AsksNoMore_ButANewRequestDoes()
        {
            Phone a = Connect("a"), b = Connect("b"), c = Connect("c");
            a.Friends.Add(b.Code).Wait();
            b.Poll();
            b.News.Later(b.News.Next());
            b.Poll();
            Assert.IsNull(b.News.Next());
            Assert.AreEqual(1, b.Friends.Requests, "it still waits in the window");
            c.Friends.Add(b.Code).Wait();
            b.Poll();
            Assert.AreEqual(c.Session.UserId, b.News.Next().Id);
            a.Friends.Remove(b.Session.UserId).Wait();
            b.Poll();
            a.Friends.Add(b.Code).Wait();
            b.Poll();
            c.Friends.Remove(b.Session.UserId).Wait();
            b.Poll();
            Assert.AreEqual(a.Session.UserId, b.News.Next().Id, "taken back and asked again");
        }

        [Test]
        public void ClanInvitation_PopsUp_AndLeadsIntoTheClan()
        {
            Phone a = Connect("a"), b = Connect("b");
            a.Clans.Create(Form(Clan.Invite)).Wait();
            Assert.IsNull(a.Clans.InviteCode(b.Code).Result);
            b.Poll();
            Ask ask = b.News.Next();
            Assert.AreEqual(AskKind.ClanInvite, ask.Kind);
            StringAssert.Contains("Dust Devils", ask.Name);
            Assert.IsNull(b.Clans.Join(ask.Id).Result);
            Assert.IsTrue(b.Clans.InClan);
            Assert.IsNull(b.News.Next());
        }

        [Test]
        public void WhoWantsIn_PopsUpForTheLeader_AndHearsTheAnswer()
        {
            Phone a = Connect("a"), b = Connect("b");
            a.Clans.Create(Form(Clan.Request)).Wait();
            b.Clans.Join(a.Clans.State.clan.id).Wait();
            Assert.IsFalse(b.Clans.InClan);
            a.Poll();
            Ask ask = a.News.Next();
            Assert.AreEqual(AskKind.ClanRequest, ask.Kind);
            Assert.IsNull(a.Clans.Answer(ask.Id, true).Result);
            Assert.IsNull(a.News.Next());
            b.Poll();
            Assert.AreEqual("Welcome to Dust Devils", b.News.TakeWords());
        }

        [Test]
        public void ChatMessages_AreTold_UnlessTheChatWasOpen()
        {
            Phone a = Connect("a"), b = Connect("b");
            a.Clans.Create(Form(Clan.Open)).Wait();
            b.Clans.Join(a.Clans.State.clan.id).Wait();
            a.Poll();
            b.Poll();
            Assert.IsNull(b.News.TakeWords());
            a.Chat.AcceptRules().Wait();
            Assert.IsNull(a.Chat.Send("Who comes along?").Result);
            Assert.IsNull(a.News.TakeWords(), "the own message is no news");
            b.Poll();
            StringAssert.EndsWith(": Who comes along?", b.News.TakeWords());
            Assert.IsNull(b.News.TakeWords());
            Assert.AreEqual(1, b.Chat.Unread, "the red dot stays until the chat was open");

            string clan = a.Clans.State.clan.id;
            server.Say(clan, server.Find(a.Session.UserId), ChatMessage.Text, "one");
            server.Say(clan, server.Find(a.Session.UserId), ChatMessage.Text, "two");
            b.Poll();
            Assert.AreEqual("2 new messages in the clan chat", b.News.TakeWords());

            server.Say(clan, server.Find(a.Session.UserId), ChatMessage.Text, "read at once");
            b.Poll();
            b.Chat.MarkRead();
            Assert.IsNull(b.News.TakeWords());
        }

        [Test]
        public void Codes_MayBeTypedWithSpaces()
        {
            Assert.AreEqual("#K7M2XP", PlayerCode.Clean("# k7m 2xp "));
            Assert.IsNull(PlayerCode.Clean("K7M2X"));
        }
    }
}
