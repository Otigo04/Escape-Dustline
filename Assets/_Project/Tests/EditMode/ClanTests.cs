using System.Linq;
using System.Threading.Tasks;
using Dustline.Economy;
using Dustline.Online;
using NUnit.Framework;

namespace Dustline.Tests
{
    // Clans played against the server in memory, which follows the rules of the real one.
    public class ClanTests
    {
        FakeServer server;

        [SetUp]
        public void SetUp() => server = new FakeServer();

        (Clans clans, OnlineSession session) Join(string device, int level = 10)
        {
            var session = new OnlineSession(new FakeBackend(server), device, "0.7.0", "test", _ => Task.CompletedTask);
            session.Connect().Wait();
            server.Find(session.UserId).Level = level;
            return (new Clans(session), session);
        }

        static ClanIn Form(string name = "Dust Devils", string tag = "DUST", string join = Clan.Open) => new ClanIn { name = name, tag = tag, badge = "0-1-2-3", join = join };

        [Test]
        public void Founding_CostsCoins_OnlyWhenItWorked()
        {
            var a = Join("a");
            var wallet = new Wallet(Clans.FoundingCost + 10, 0);
            Assert.AreEqual(Codes.NameRejected, a.clans.Found(Form("badword"), wallet).Result);
            Assert.AreEqual(Clans.FoundingCost + 10, wallet.Coins);
            Assert.IsNull(a.clans.Found(Form(), wallet).Result);
            Assert.AreEqual(10, wallet.Coins);
            Assert.IsTrue(a.clans.InClan && a.clans.Leads);

            var b = Join("b");
            Assert.AreEqual(Codes.NoCoins, b.clans.Found(Form("Others", "OTH"), new Wallet(5, 0)).Result);
            Assert.AreEqual(1, server.ClansById.Count, "the server is not even asked");
            var rich = new Wallet(Clans.FoundingCost, 0);
            Assert.AreEqual(Codes.NameTaken, b.clans.Found(Form("dust devils", "OTH"), rich).Result);
            Assert.AreEqual(Codes.TagTaken, b.clans.Found(Form("Others"), rich).Result);
            Assert.AreEqual(Clans.FoundingCost, rich.Coins);
            Assert.AreEqual(Codes.Level, Join("c", 7).clans.Found(Form("Third", "TRD"), rich).Result);
        }

        // The clan window builds itself anew on Changed and asks again: an answer like the last one must stay silent.
        [Test]
        public void Load_TellsOnlyAboutNews()
        {
            var a = Join("a");
            var b = Join("b");
            Assert.IsNull(a.clans.Create(Form(join: Clan.Request)).Result);
            int told = 0;
            a.clans.Changed += () => told++;
            for (int i = 0; i < 5; i++)
                Assert.IsNull(a.clans.Load().Result);
            Assert.LessOrEqual(told, 1);
            told = 0;
            Assert.IsNull(b.clans.Join(a.clans.State.clan.id).Result);
            Assert.IsNull(a.clans.Load().Result);
            Assert.AreEqual(1, told, "somebody wants in");
        }

        [Test]
        public void Request_IsAnsweredByWhoRunsTheClan()
        {
            var a = Join("a");
            var b = Join("b");
            var c = Join("c");
            Assert.IsNull(a.clans.Create(Form(join: Clan.Request)).Result);
            string id = a.clans.State.clan.id;
            Assert.IsNull(b.clans.Join(id).Result);
            Assert.IsFalse(b.clans.InClan);
            Assert.AreEqual(1, b.clans.State.asked.Count);
            Assert.IsNull(a.clans.Load().Result);
            Assert.AreEqual(1, a.clans.Waiting);
            Assert.IsNull(a.clans.Answer(b.session.UserId, true).Result);
            Assert.IsNull(b.clans.Load().Result);
            Assert.AreEqual(ClanMember.Member, b.clans.State.role);

            Assert.IsNull(c.clans.Join(id).Result);
            Assert.IsNull(b.clans.Load().Result);
            Assert.AreEqual(0, b.clans.State.requests.Count, "a member does not see who asks");
            Assert.AreEqual(Codes.NotAllowed, b.clans.Answer(c.session.UserId, true).Result);
            Assert.IsNull(c.clans.Cancel(id).Result);
            Assert.AreEqual(0, c.clans.State.asked.Count);
        }

        [Test]
        public void Invitation_OpensAClosedClan()
        {
            var a = Join("a");
            var b = Join("b");
            Assert.IsNull(a.clans.Create(Form(join: Clan.Invite)).Result);
            string id = a.clans.State.clan.id;
            Assert.AreEqual(Codes.Closed, b.clans.Join(id).Result);
            Assert.AreEqual(Codes.BadInput, a.clans.InviteCode("no code").Result);
            Assert.IsNull(a.clans.InviteCode(b.session.Hello.playerCode.ToLowerInvariant()).Result);
            Assert.IsNull(b.clans.Load().Result);
            Assert.AreEqual(1, b.clans.Waiting);
            Assert.IsNull(b.clans.Join(id).Result);
            Assert.IsTrue(b.clans.InClan);
            Assert.AreEqual(0, b.clans.Waiting);
        }

        [Test]
        public void Ranks_DecideWhoMayRemoveWhom_AndThereIsOneLeader()
        {
            var a = Join("a");
            var b = Join("b");
            var c = Join("c");
            Assert.IsNull(a.clans.Create(Form()).Result);
            string id = a.clans.State.clan.id;
            Assert.IsNull(b.clans.Join(id).Result);
            Assert.IsNull(c.clans.Join(id).Result);
            Assert.AreEqual(Codes.NotAllowed, b.clans.Kick(c.session.UserId).Result);
            Assert.IsNull(a.clans.Role(b.session.UserId, ClanMember.CoLeader).Result);
            Assert.IsNull(b.clans.Load().Result);
            ClanMember Of(OnlineSession s) => b.clans.State.members.First(m => m.userId == s.UserId);
            Assert.IsFalse(b.clans.MayKick(Of(a.session)));
            Assert.IsFalse(b.clans.MayKick(Of(b.session)));
            Assert.IsTrue(b.clans.MayKick(Of(c.session)));
            Assert.AreEqual(a.session.UserId, b.clans.Sorted()[0].userId, "the leader first");

            Assert.AreEqual(Codes.Wait, b.clans.Claim().Result);
            server.Seen[a.session.UserId] = server.Now - Clans.LeaderAway - 1;
            Assert.IsNull(b.clans.Claim().Result);
            Assert.AreEqual(1, b.clans.State.members.Count(m => m.role == ClanMember.Leader));
            Assert.IsTrue(b.clans.Leads);
        }

        [Test]
        public void WhoLeaves_WaitsForTheNextClan_AndTheLastOneEndsIt()
        {
            var a = Join("a");
            var b = Join("b");
            Assert.IsNull(a.clans.Create(Form()).Result);
            string id = a.clans.State.clan.id;
            Assert.IsNull(b.clans.Join(id).Result);
            Assert.IsNull(a.clans.Leave().Result);
            Assert.IsFalse(a.clans.InClan);
            Assert.AreEqual(Codes.Wait, a.clans.Join(id).Result);
            Assert.IsNull(b.clans.Load().Result);
            Assert.IsTrue(b.clans.Leads, "somebody has to lead");
            Assert.IsNull(b.clans.Leave().Result);
            Assert.AreEqual(0, server.ClansById.Count);
        }

        [Test]
        public void MembersMayVisitEachOther_StrangersMayNot()
        {
            var a = Join("a");
            var b = Join("b");
            server.Find(b.session.UserId).Save = new SaveOut { rev = 1, json = "{\"version\":1}" };
            RpcResult<BaseOut> Look() => a.session.Send<UserIn, BaseOut>(Rpc.BaseGet, new UserIn { userId = b.session.UserId }).Result;
            Assert.AreEqual(Codes.NotFound, Look().Code);
            Assert.IsNull(a.clans.Create(Form()).Result);
            Assert.IsNull(b.clans.Join(a.clans.State.clan.id).Result);
            Assert.IsTrue(Look().Ok);
        }

        [Test]
        public void Tag_IsShortAndPlain()
        {
            Assert.AreEqual("AB1", Clans.CleanTag("a b-1"));
            Assert.AreEqual("ABCD", Clans.CleanTag("abcdef"));
            Assert.AreEqual("", Clans.CleanTag("öß"));
        }

        [Test]
        public void Badge_OfANewerVersion_StillShowsSomething()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, UI.ClanBadge.Read("1-2-3-4"));
            CollectionAssert.AreEqual(new[] { 0, 2, 0, 4 }, UI.ClanBadge.Read("77-2-99-4"));
            Assert.AreEqual(4, UI.ClanBadge.Read("nonsense").Length);
            Assert.AreEqual("1-2-3-4", UI.ClanBadge.Write(UI.ClanBadge.Read("1-2-3-4")));
        }
    }
}
