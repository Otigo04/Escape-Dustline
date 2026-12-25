using System.Threading.Tasks;
using Dustline.Online;
using Dustline.UI;
using NUnit.Framework;

namespace Dustline.Tests
{
    public class AccountTests
    {
        FakeServer server;
        FakeBackend line;

        OnlineSession Join()
        {
            line = new FakeBackend(server);
            var session = new OnlineSession(line, "a", "0.7.0", "test", _ => Task.CompletedTask);
            session.Connect().Wait();
            return session;
        }

        [SetUp]
        public void SetUp() => server = new FakeServer();

        [Test]
        public void Deletion_WaitsTwoWeeks_AndCanBeTakenBack()
        {
            var deletion = new AccountDeletion(Join());
            Assert.AreEqual(0, deletion.At);
            Assert.IsFalse(deletion.TakeReminder());
            Assert.IsNull(deletion.Delete().Result);
            long at = deletion.At;
            Assert.AreEqual(server.Now + 14 * 86400, at);
            Assert.IsFalse(deletion.TakeReminder(), "just asked for it");

            server.Now += 86400;
            var later = new AccountDeletion(Join());
            Assert.AreEqual(at, later.At);
            Assert.IsTrue(later.TakeReminder());
            Assert.IsFalse(later.TakeReminder(), "once per start");
            Assert.IsNull(later.Delete().Result);
            Assert.AreEqual(at, later.At, "asking twice does not start the time again");
            Assert.IsNull(later.Keep().Result);
            Assert.AreEqual(0, later.At);
            Assert.AreEqual(0, new AccountDeletion(Join()).At);
        }

        [Test]
        public void Deletion_WithoutALine_ChangesNothing()
        {
            var deletion = new AccountDeletion(Join());
            line.Down = true;
            Assert.AreEqual(Codes.NoConnection, deletion.Delete().Result);
            Assert.AreEqual(0, deletion.At);
        }

        [Test]
        public void Banner_ComesWithTheSignOfLife_AndStaysClosed()
        {
            string closed = "";
            var box = new BannerBox("", id => closed = id);
            Assert.IsNull(box.Text(server.Now));
            server.Banner = new Banner { id = "one", text = " Restart\nin 10 minutes ", until = server.Now + 600 };
            RpcResult<PresenceOut> answer = Join().Send<Presence, PresenceOut>(Rpc.Presence, new Presence { state = Presence.Camp }).Result;
            box.Take(answer.Data.banner);
            Assert.AreEqual("Restart in 10 minutes", box.Text(server.Now));
            Assert.IsNull(box.Text(server.Now + 600), "over");
            box.Close();
            Assert.IsNull(box.Text(server.Now));
            var restarted = new BannerBox(closed, _ => { });
            restarted.Take(answer.Data.banner);
            Assert.IsNull(restarted.Text(server.Now));
            box.Take(new Banner { id = "two", text = new string('x', 200), until = server.Now + 600 });
            Assert.AreEqual(BannerBox.MaxText, box.Text(server.Now).Length);
            box.Take(null);
            Assert.IsNull(box.Text(server.Now));
        }

        [Test]
        public void Banner_WaitsForQuiet()
        {
            new FightPause().Note(100f);
            Assert.IsFalse(FightPause.Quiet(104.9f, 5f));
            Assert.IsTrue(FightPause.Quiet(105f, 5f));
            Assert.IsTrue(FightPause.Quiet(3f, 5f), "the clock started again with the next play");
        }
    }
}
