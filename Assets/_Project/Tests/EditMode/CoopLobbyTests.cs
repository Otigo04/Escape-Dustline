using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dustline.Coop;
using Dustline.Online;
using NUnit.Framework;

namespace Dustline.Tests
{
    // Getting together for a raid: opening a group, asking, joining, and what the player reads about it.
    public class CoopLobbyTests
    {
        // gives a seat at once, or says no
        sealed class SeatLine : ICoopLine
        {
            public string No;
            public CoopRoster Roster { get; set; }
            public bool Closed { get; private set; }
            public bool Up => Roster != null && !Closed;
            public event Action<CoopRoster> RosterChanged;
            public event Action<int, int, byte[]> Received { add { } remove { } }
            public event Action<string> Ended;

            public void Send(int op, int to, byte[] data, int length) { }
            public void Tick(float now) { }
            public void Leave() => Closed = true;

            public void Seat(int you, params string[] names)
            {
                Roster = new CoopRoster { you = you };
                for (int i = 0; i < names.Length; i++)
                    Roster.players.Add(new CoopSeat { slot = i, userId = names[i], name = names[i], here = true });
                RosterChanged?.Invoke(Roster);
            }

            public void End(string why)
            {
                Closed = true;
                Ended?.Invoke(why);
            }
        }

        FakeServer server;
        OnlineSession ann, bob;
        CoopLobby lobby, other;
        SeatLine line;
        string refuse;
        List<string> said;

        [SetUp]
        public void SetUp()
        {
            CoopSession.Leave();
            // the editor may have been stopped in the middle of a raid
            CoopSession.EndRaid();
            server = new FakeServer();
            refuse = null;
            said = new List<string>();
            ann = Connect("a");
            bob = Connect("b");
            server.Find(ann.UserId).Friends.Add(bob.UserId);
            server.Find(bob.UserId).Friends.Add(ann.UserId);
            lobby = Lobby(ann, "0.7.2");
            lobby.Said += said.Add;
            other = Lobby(bob, "0.7.2");
        }

        [TearDown]
        public void TearDown()
        {
            CoopSession.Leave();
            lobby.Close();
            other.Close();
        }

        OnlineSession Connect(string device)
        {
            var s = new OnlineSession(new FakeBackend(server), device, "0.7.2", "test", _ => Task.CompletedTask);
            s.Connect().Wait();
            return s;
        }

        CoopLobby Lobby(OnlineSession session, string version) =>
            new CoopLobby(session, id => line = new SeatLine { No = refuse }, () => server.Now, version, Wait);

        // the server answers while the game waits
        Task Wait(float seconds)
        {
            if (line.No != null)
                line.End(line.No);
            else if (line.Roster == null)
                line.Seat(0, "Ann");
            return Task.CompletedTask;
        }

        [Test]
        public void FirstInvitation_OpensTheGroup_AndReachesTheFriend()
        {
            Assert.IsNull(lobby.Invite(bob.UserId).Result);
            Assert.IsTrue(CoopSession.InGroup && CoopSession.IsHost);
            Assert.IsTrue(lobby.Asked(bob.UserId));
            Assert.AreEqual(1, server.Groups.Count);

            Assert.IsNull(other.Load().Result);
            Assert.AreEqual(ann.UserId, other.Invites[0].host.userId);
            server.Now += 200;
            Assert.IsFalse(lobby.Asked(bob.UserId));
            Assert.IsNull(other.Load().Result);
            Assert.AreEqual(0, other.Invites.Count, "an invitation does not last");
        }

        [Test]
        public void Strangers_CannotBeAsked()
        {
            OnlineSession cat = Connect("c");
            Assert.AreEqual(Codes.NotAllowed, lobby.Invite(cat.UserId).Result);
            Assert.IsFalse(lobby.Asked(cat.UserId));
        }

        [Test]
        public void AnotherVersion_IsToldBeforeJoining()
        {
            lobby.Invite(bob.UserId).Wait();
            CoopSession.Leave();
            using var old = new Closing(Lobby(bob, "0.7.1"));
            old.Lobby.Load().Wait();
            Assert.AreEqual(Codes.Version, old.Lobby.Join(old.Lobby.Invites[0].id).Result);
            Assert.IsFalse(CoopSession.InGroup);
        }

        [Test]
        public void ARefusal_ComesBackAsItsReason_AndIsSaidOnlyOnce()
        {
            refuse = Codes.Full;
            Assert.AreEqual(Codes.Full, lobby.Invite(bob.UserId).Result);
            Assert.IsFalse(CoopSession.InGroup);
            Assert.AreEqual(0, said.Count);
        }

        [Test]
        public void ComingAndGoing_IsSaid()
        {
            lobby.Invite(bob.UserId).Wait();
            line.Seat(0, "Ann", "Bob");
            line.Seat(0, "Ann", "Bob");
            line.Seat(0, "Ann");
            line.End(Codes.Closed);
            CollectionAssert.AreEqual(new[] { "Bob is in your group", "Bob has left your group", OnlineText.OfCoop(Codes.Closed) }, said);
        }

        [Test]
        public void TheInvitation_AsksFirst_AndGoesWhenDeclined()
        {
            lobby.Invite(bob.UserId).Wait();
            CoopSession.Leave();
            var clans = new Clans(bob);
            var news = new SocialNews(new Friends(bob), clans, new Chat(bob, () => "", _ => { }), other);
            other.Load().Wait();
            Assert.AreEqual(AskKind.Coop, news.Next().Kind);
            Assert.IsNull(other.Decline(news.Next().Id).Result);
            Assert.IsNull(news.Next());
            other.Load().Wait();
            Assert.IsNull(news.Next());
        }

        // Whoever has only one friend must not wait two minutes for the next try.
        [Test]
        public void AFriend_CanBeAskedAgain_AfterTheGroupIsLeft_OrWithoutAnAnswer()
        {
            lobby.Invite(bob.UserId).Wait();
            CoopSession.Leave();
            Assert.IsFalse(lobby.Asked(bob.UserId), "that group is gone");
            Assert.IsNull(lobby.Invite(bob.UserId).Result);
            Assert.IsTrue(lobby.Asked(bob.UserId));
            other.Load().Wait();
            other.Decline(other.Invites[0].id).Wait();
            server.Now += 31;
            Assert.IsFalse(lobby.Asked(bob.UserId), "nobody tells the host about a no");
            Assert.IsNull(lobby.Invite(bob.UserId).Result);
            other.Load().Wait();
            Assert.AreEqual(1, other.Invites.Count);
        }

        // Both tap Invite before they see the question of the other.
        [Test]
        public void TwoWhoAskEachOther_StillFindTogether()
        {
            lobby.Invite(bob.UserId).Wait();
            // from here on this is the device of Bob, who asks as well and sits in a group of his own
            CoopSession.Leave();
            Assert.IsNull(other.Invite(ann.UserId).Result);
            Assert.IsTrue(CoopSession.Alone);
            var news = new SocialNews(new Friends(bob), new Clans(bob), new Chat(bob, () => "", _ => { }), other);
            other.Load().Wait();
            Assert.AreEqual(AskKind.Coop, news.Next()?.Kind);
            line.Seat(0, "Bob", "Cat");
            Assert.IsFalse(CoopLobby.Free);
            Assert.IsNull(news.Next(), "not once somebody has come");
        }

        [Test]
        public void PutOff_StaysPutOff_WhenAGroupComesAndGoes()
        {
            lobby.Invite(bob.UserId).Wait();
            CoopSession.Leave();
            var news = new SocialNews(new Friends(bob), new Clans(bob), new Chat(bob, () => "", _ => { }), other);
            other.Load().Wait();
            news.Later(news.Next());
            var mine = new SeatLine();
            CoopSession.Enter(mine);
            mine.Seat(0, "Bob", "Cat");
            CoopSession.Leave();
            Assert.IsNull(news.Next());
        }

        [Test]
        public void AnInvitationThatRanOut_IsSaidAsThat_AndGone()
        {
            lobby.Invite(bob.UserId).Wait();
            CoopSession.Leave();
            other.Load().Wait();
            refuse = Codes.NotAllowed;
            Assert.AreEqual(CoopLobby.RanOut, other.Join(other.Invites[0].id).Result);
            Assert.AreEqual(0, other.Invites.Count);
        }

        sealed class Closing : IDisposable
        {
            public readonly CoopLobby Lobby;
            public Closing(CoopLobby lobby) => Lobby = lobby;
            public void Dispose() => Lobby.Close();
        }
    }
}
