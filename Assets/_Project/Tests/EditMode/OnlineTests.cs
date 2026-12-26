using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Dustline.Online;
using Dustline.Save;
using NUnit.Framework;

namespace Dustline.Tests
{
    // The account, the save on the server and the friends, played against the server in memory (FakeServer).
    public class OnlineTests
    {
        const int Version = SaveData.CurrentVersion;

        FakeServer server;
        string folder;

        [SetUp]
        public void SetUp()
        {
            server = new FakeServer();
            folder = Path.Combine(Path.GetTempPath(), "dustline-online-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        }

        sealed class Phone
        {
            public FakeBackend Line;
            public OnlineSession Session;
            public CloudSave Cloud;
            public Friends Friends;
        }

        Phone Connect(string device, bool connect = true, string version = "0.7.0")
        {
            var phone = new Phone { Line = new FakeBackend(server) };
            phone.Session = new OnlineSession(phone.Line, device, version, "test", _ => Task.CompletedTask);
            phone.Cloud = new CloudSave(phone.Session, Path.Combine(folder, device));
            phone.Friends = new Friends(phone.Session);
            if (connect)
                phone.Session.Connect().Wait();
            return phone;
        }

        static string Json(int xp) => $"{{\"version\":1,\"totalXp\":{xp}}}";

        // ----- Connection -----

        [Test]
        public void FirstStart_MakesOneAccount_AndTheSameDeviceFindsItAgain()
        {
            Phone first = Connect("a");
            Assert.AreEqual(OnlineState.Online, first.Session.State);
            Assert.IsNotNull(Dustline.Profile.PlayerCode.Clean(first.Session.Hello.playerCode));
            Assert.AreEqual(first.Session.UserId, Connect("a").Session.UserId);
            Assert.AreNotEqual(first.Session.UserId, Connect("b").Session.UserId);
            Assert.AreEqual(2, server.Accounts.Count);
        }

        [Test]
        public void WithoutALine_ItTriesAgain_WithGrowingPauses()
        {
            Phone phone = Connect("a", false);
            phone.Line.Down = true;
            phone.Session.Tick(0f);
            Assert.AreEqual(OnlineState.Offline, phone.Session.State);
            Assert.AreEqual(1f, phone.Session.RetryIn);
            phone.Session.Tick(1f);
            Assert.AreEqual(2f, phone.Session.RetryIn);
            phone.Session.Tick(3f);
            Assert.AreEqual(4f, phone.Session.RetryIn);
            phone.Line.Down = false;
            phone.Session.Tick(6.9f);
            Assert.AreEqual(OnlineState.Offline, phone.Session.State);
            phone.Session.Tick(7f);
            Assert.AreEqual(OnlineState.Online, phone.Session.State);
        }

        [Test]
        public void OldApp_HasToUpdate_AndStopsTrying()
        {
            server.MinVersion = "0.10.0";
            Phone phone = Connect("a", version: "0.9.5");
            Assert.AreEqual(OnlineState.UpdateRequired, phone.Session.State);
            int calls = phone.Line.Calls;
            phone.Session.Tick(1000f);
            Assert.AreEqual(calls, phone.Line.Calls);
        }

        [Test]
        public void Maintenance_KeepsPlayersOut_UntilItIsOver()
        {
            server.Maintenance = "Back in ten minutes.";
            Phone phone = Connect("a");
            Assert.AreEqual(OnlineState.Maintenance, phone.Session.State);
            Assert.AreEqual(1, server.Accounts.Count);
            server.Maintenance = "";
            phone.Session.Tick(1000f);
            Assert.AreEqual(OnlineState.Online, phone.Session.State);
        }

        [Test]
        public void SecondDevice_TakesOver_TheFirstIsTold()
        {
            Phone old = Connect("a");
            server.Devices["b"] = old.Session.UserId;
            Connect("b");
            Assert.AreEqual(Codes.OtherDevice, old.Friends.Load().Result);
            Assert.AreEqual(OnlineState.OtherDevice, old.Session.State);
            // nothing happens by itself, or two phones would throw each other out for ever
            old.Session.Connect().Wait();
            Assert.AreEqual(OnlineState.OtherDevice, old.Session.State);
        }

        [Test]
        public void BannedPlayer_StaysOut()
        {
            Phone phone = Connect("a");
            server.Find(phone.Session.UserId).Banned = true;
            Phone locked = Connect("a");
            Assert.AreEqual(OnlineState.Banned, locked.Session.State);
            locked.Session.TakeBack().Wait();
            Assert.AreEqual(OnlineState.Banned, locked.Session.State);

            // the lock is over: no new start of the app needed
            server.Find(phone.Session.UserId).Banned = false;
            locked.Session.TakeBack().Wait();
            Assert.IsTrue(locked.Session.IsOnline);
        }

        [Test]
        public void LostAnswer_IsAskedAgain_WithoutCountingTwice()
        {
            Phone phone = Connect("a");
            phone.Line.LoseAnswers = 2;
            Assert.IsTrue(phone.Cloud.Upload(Json(10), Version).Result);
            Assert.AreEqual(1, server.Find(phone.Session.UserId).Save.rev);
            Assert.AreEqual(1, phone.Cloud.Mark.rev);
        }

        // a tap while the line is down asks at once instead of saying "No connection" until the next try
        [Test]
        public void RequestWithoutALine_BringsItBack()
        {
            Phone phone = Connect("a");
            phone.Line.Down = true;
            Assert.AreEqual(Codes.NoConnection, phone.Friends.Load().Result);
            Assert.AreEqual(OnlineState.Offline, phone.Session.State);
            phone.Line.Down = false;
            Assert.IsNull(phone.Friends.Load().Result);
            Assert.IsTrue(phone.Session.IsOnline);
        }

        // gold given in the portal
        [Test]
        public void ChangeInThePortal_IsNoticed_OnlyOnce()
        {
            Phone phone = Connect("a");
            Assert.IsTrue(phone.Cloud.Upload(Json(500), Version).Result);
            int Rev() => phone.Session.Send<Presence, PresenceOut>(Rpc.Presence, new Presence { state = Presence.Camp }).Result.Data.saveRev;
            Assert.IsFalse(phone.Cloud.Behind(Rev()), "the own save is not news");
            server.Find(phone.Session.UserId).Save = new SaveOut { rev = 2, saveVersion = Version, json = Json(501), byAdmin = true };
            Assert.IsTrue(phone.Cloud.Behind(Rev()));
            Assert.IsFalse(phone.Cloud.Behind(0), "an older server does not say");
            Assert.AreEqual(CloudChoice.TakeServer, phone.Cloud.Compare(true, true, Version).Result);
            Assert.IsTrue(phone.Cloud.Server.byAdmin);
            phone.Cloud.TakeServer();
            Assert.IsFalse(phone.Cloud.Behind(Rev()));
        }

        // the settings load the save at the very start, long before the server has answered
        [Test]
        public void SaveOfTheServer_ReplacesTheOneInMemory()
        {
            Phone phone = Connect("a");
            Assert.IsTrue(phone.Cloud.Upload(Json(500), Version).Result);
            GameSession.Use(GameState.CreateNew());
            try
            {
                phone.Cloud.Compare(true, true, Version).Wait();
                OnlineService.TakeServer(phone.Cloud);
                Assert.IsFalse(GameSession.IsLoaded);
            }
            finally
            {
                GameSession.Reset();
            }
        }

        [TestCase("0.7.0", "0.7.0", false)]
        [TestCase("0.7", "0.7.0", false)]
        [TestCase("0.9.9", "0.10", true)]
        [TestCase("1.0", "0.99.9", false)]
        [TestCase("", "0.1", true)]
        [TestCase("0.7.0", "", false)]
        public void Versions_AreComparedByNumber(string version, string than, bool older) => Assert.AreEqual(older, AppVersion.IsOlder(version, than));

        // ----- Save -----

        static SaveOut OnServer(int rev, string json = "x", int version = Version) => new SaveOut { rev = rev, json = json, saveVersion = version };
        static CloudMark Known(int rev, bool pending) => new CloudMark { userId = "me", rev = rev, pending = pending };

        [Test]
        public void Start_PicksTheRightSide()
        {
            CloudChoice Pick(CloudMark mark, SaveOut there, bool local, bool progress) => CloudSave.Decide(mark, "me", there, local, progress, Version);

            Assert.AreEqual(CloudChoice.KeepLocal, Pick(null, OnServer(0), false, false), "new player");
            Assert.AreEqual(CloudChoice.Upload, Pick(null, OnServer(0), true, true), "player from before the accounts");
            Assert.AreEqual(CloudChoice.TakeServer, Pick(null, OnServer(4), false, false), "new phone");
            Assert.AreEqual(CloudChoice.TakeServer, Pick(null, OnServer(4), true, false), "new phone, game just begun");
            Assert.AreEqual(CloudChoice.Ask, Pick(null, OnServer(4), true, true), "two games with progress");
            Assert.AreEqual(CloudChoice.KeepLocal, Pick(Known(4, false), OnServer(4), true, true), "nothing happened");
            Assert.AreEqual(CloudChoice.Upload, Pick(Known(4, true), OnServer(4), true, true), "played without a line");
            Assert.AreEqual(CloudChoice.TakeServer, Pick(Known(4, false), OnServer(5), true, true), "played on another phone");
            Assert.AreEqual(CloudChoice.Ask, Pick(Known(4, true), OnServer(5), true, true), "played on both");
            Assert.AreEqual(CloudChoice.UpdateGame, Pick(Known(4, false), OnServer(5, "x", Version + 1), true, true), "save of a newer game");
        }

        [Test]
        public void AnotherAccount_OnTheSamePhone_IsAsked()
        {
            var mark = new CloudMark { userId = "somebody", rev = 4 };
            Assert.AreEqual(CloudChoice.Ask, CloudSave.Decide(mark, "me", OnServer(4), true, true, Version));
        }

        [Test]
        public void ChangesGoUp_AfterAWhile_AndOnlyWhenThereAreSome()
        {
            Phone phone = Connect("a");
            Assert.IsFalse(phone.Cloud.Due(100f));
            phone.Cloud.Changed(100f);
            Assert.IsFalse(phone.Cloud.Due(100f + CloudSave.UploadAfter - 0.1f));
            Assert.IsTrue(phone.Cloud.Due(100f + CloudSave.UploadAfter));
            Assert.IsTrue(phone.Cloud.Upload(Json(5), Version).Result);
            Assert.IsFalse(phone.Cloud.Mark.pending);
            Assert.IsFalse(phone.Cloud.Due(1000f));
        }

        [Test]
        public void PlayedOffline_ComesUpAtTheNextStart()
        {
            Phone phone = Connect("a");
            Assert.IsTrue(phone.Cloud.Upload(Json(5), Version).Result);
            phone.Line.Down = true;
            phone.Cloud.Changed(0f);
            Assert.IsFalse(phone.Cloud.Upload(Json(9), Version).Result);
            Assert.IsTrue(phone.Cloud.Mark.pending);

            Phone again = Connect("a");
            Assert.AreEqual(CloudChoice.Upload, again.Cloud.Compare(true, true, Version).Result);
            Assert.IsTrue(again.Cloud.Upload(Json(9), Version).Result);
            Assert.AreEqual(Json(9), server.Find(again.Session.UserId).Save.json);
        }

        [Test]
        public void SaveThatArrived_ButWasNeverAnswered_IsNoConflict()
        {
            Phone phone = Connect("a");
            phone.Cloud.Changed(0f);
            phone.Line.LoseAnswers = 99;
            Assert.IsFalse(phone.Cloud.Upload(Json(5), Version).Result);
            Assert.AreEqual(1, server.Find(phone.Session.UserId).Save.rev);

            // the app was closed, the player went on, the server is one revision ahead
            Phone again = Connect("a");
            Assert.AreEqual(CloudChoice.Upload, again.Cloud.Compare(true, true, Version).Result);
            Assert.IsTrue(again.Cloud.Upload(Json(7), Version).Result);
            Assert.AreEqual(Json(7), server.Find(again.Session.UserId).Save.json);
            Assert.IsFalse(again.Cloud.InConflict);
        }

        [Test]
        public void VeryFirstUpload_WithoutAnAnswer_IsNoConflictAtTheNextStart()
        {
            // the first start brings the old save up before the game runs, so nothing has changed yet
            Phone phone = Connect("a");
            phone.Line.LoseAnswers = 99;
            Assert.IsFalse(phone.Cloud.Upload(Json(5), Version).Result);

            Phone again = Connect("a");
            Assert.AreEqual(CloudChoice.KeepLocal, again.Cloud.Compare(true, true, Version).Result);
            Assert.AreEqual(1, again.Cloud.Mark.rev);
            Assert.IsTrue(again.Cloud.Upload(Json(7), Version).Result);
            Assert.AreEqual(2, server.Find(again.Session.UserId).Save.rev);
        }

        [Test]
        public void WhatAFriendDoes_IsSaidInWords()
        {
            string Of(bool online, string state, string map, long seen = 0) =>
                OnlineText.Doing(new Friend { online = online, lastSeen = seen, presence = new Presence { state = state, map = map } }, 100000);
            Assert.AreEqual("in camp", Of(true, Presence.Camp, ""));
            Assert.AreEqual("in a raid: Valeria Village", Of(true, Presence.Raid, "valeria"));
            // a map of a newer version
            Assert.AreEqual("in a raid", Of(true, Presence.Raid, "moon"));
            Assert.AreEqual("online", Of(true, "", ""));
            Assert.AreEqual("last seen 2h ago", Of(false, "", "", 100000 - 7300));
            Assert.AreEqual("last seen just now", Of(false, "", "", 100050));
            // requests carry no time
            Assert.AreEqual("", Of(false, "", ""));
        }

        [Test]
        public void EveryScene_IsAPlaceFriendsUnderstand()
        {
            Assert.AreEqual(Presence.Camp, OnlineService.Place(Dustline.Core.SceneNames.Base).state);
            foreach (Dustline.Raid.RaidMap map in Dustline.Raid.RaidMaps.All)
                if (map.Available)
                {
                    Presence place = OnlineService.Place(map.Scene);
                    Assert.AreEqual(Presence.Raid, place.state);
                    Assert.AreEqual(map.Id, place.map);
                }
            Assert.AreEqual("", OnlineService.Place("Boot").state);
        }

        // the portal put an older save back and sent the player away
        [Test]
        public void SaveFromThePortal_IsTakenInSilence_WhenNothingIsOpen()
        {
            Phone phone = Connect("a");
            Assert.IsTrue(phone.Cloud.Upload(Json(500), Version).Result);
            FakeServer.Account me = server.Find(phone.Session.UserId);
            me.Save = new SaveOut { rev = 9, saveVersion = Version, json = Json(400) };
            me.DeviceNow = "";
            Assert.AreEqual(Codes.OtherDevice, phone.Session.Send<Nothing, SaveOut>(Rpc.SaveGet, new Nothing()).Result.Code);
            Assert.AreEqual(OnlineState.OtherDevice, phone.Session.State);
            phone.Session.TakeBack().Wait();
            Assert.IsTrue(phone.Session.IsOnline);
            Assert.AreEqual(CloudChoice.TakeServer, phone.Cloud.Compare(true, true, Version).Result);
            phone.Cloud.TakeServer();
            Assert.AreEqual(9, phone.Cloud.Mark.rev);

            // with own changes the player is asked
            me.Save = new SaveOut { rev = 12, saveVersion = Version, json = Json(300) };
            phone.Cloud.Changed(0f);
            Assert.AreEqual(CloudChoice.Ask, phone.Cloud.Compare(true, true, Version).Result);
        }

        [TestCase("Ann", "Ann", "Ann", NameStep.Same)]
        [TestCase("Ann", "", "", NameStep.Send)]
        [TestCase("Bob", "Ann", "Ann", NameStep.Send)]
        [TestCase("Ann", "Ann", "Survivor 4821", NameStep.TakeServer)]
        [TestCase("Bob", "Ann", "Survivor 4821", NameStep.Send)]
        [TestCase("Al", "Al", "", NameStep.Same)]
        public void Names_KnowWhoChangedThem(string local, string synced, string onServer, NameStep step) =>
            Assert.AreEqual(step, NameSync.Decide(local, synced, onServer));

        [Test]
        public void NameTakenAwayByAnAdmin_StaysAway()
        {
            Phone phone = Connect("a");
            var profile = new Dustline.Profile.PlayerProfile("Ann", 0);
            Assert.IsNull(NameSync.Run(phone.Session, phone.Cloud, profile).Result.words);
            FakeServer.Account me = server.Find(phone.Session.UserId);
            Assert.AreEqual("Ann", me.Name);
            Assert.IsTrue(phone.Cloud.Upload("{\"version\":1,\"totalXp\":10,\"playerName\":\"Ann\"}", Version).Result);

            me.Name = "Survivor 4821";
            // the next start of the app: a new session, the mark comes from the file
            phone = Connect("a");
            Assert.IsNotNull(NameSync.Run(phone.Session, phone.Cloud, profile).Result.words);
            Assert.AreEqual("Survivor 4821", profile.Name);
            Assert.AreEqual("Survivor 4821", me.Name);
            Assert.IsNull(NameSync.Run(phone.Session, phone.Cloud, profile).Result.words);

            // a new phone gets the save with the old name in it
            Phone second = Connect("a");
            second.Cloud.Compare(false, false, Version).Wait();
            second.Cloud.TakeServer();
            var old = new Dustline.Profile.PlayerProfile("Ann", 0);
            NameSync.Run(second.Session, second.Cloud, old).Wait();
            Assert.AreEqual("Survivor 4821", old.Name);
            Assert.AreEqual("Survivor 4821", me.Name);

            // the player may choose a new one
            old.Rename("Bob");
            NameSync.Run(second.Session, second.Cloud, old).Wait();
            Assert.AreEqual("Bob", me.Name);
        }

        [Test]
        public void RefusedName_GoesBackToTheLastGoodOne()
        {
            Phone phone = Connect("a");
            var profile = new Dustline.Profile.PlayerProfile("Ann", 0);
            NameSync.Run(phone.Session, phone.Cloud, profile).Wait();
            profile.Rename("badword");
            StringAssert.Contains("not allowed", NameSync.Run(phone.Session, phone.Cloud, profile).Result.words);
            Assert.AreEqual("Ann", profile.Name);
            int calls = phone.Line.Calls;
            NameSync.Run(phone.Session, phone.Cloud, profile).Wait();
            Assert.AreEqual(calls, phone.Line.Calls);
        }

        [Test]
        public void LettersOfTheServer_KeepTheirGift()
        {
            Phone phone = Connect("a");
            server.Find(phone.Session.UserId).Mails.Add(new Dustline.Mail.MailMessage
            {
                id = "m1", subject = "Sorry", attachments = new System.Collections.Generic.List<Dustline.Pass.PassReward> { new Dustline.Pass.PassReward { kind = "COINS", count = 50 } }
            });
            var letters = phone.Session.Send<Nothing, Dustline.Mail.MailFile>(Rpc.MailList, new Nothing()).Result.Data.mails;
            Assert.AreEqual(1, letters.Count);
            Assert.AreEqual(50, letters[0].attachments[0].count);
        }

        // the game keeps the time of its server in the save
        [Test]
        public void FakeServerForPlaying_HasTheRealTime()
        {
            long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            Assert.That(new FakeServer(true).Now, Is.InRange(now - 5, now + 60));
        }

        // a server that was set up again, while the phone remembers the old one
        [Test]
        public void ServerWithoutASave_TakesTheOneOfThePhone()
        {
            Phone phone = Connect("a");
            Assert.IsTrue(phone.Cloud.Upload(Json(5), Version).Result);
            Assert.IsTrue(phone.Cloud.Upload(Json(6), Version).Result);
            Assert.AreEqual(2, phone.Cloud.Mark.rev);
            server = new FakeServer();

            Phone again = Connect("a");
            Assert.AreEqual(CloudChoice.Upload, again.Cloud.Compare(true, true, Version).Result);
            Assert.IsTrue(again.Cloud.Upload(Json(7), Version).Result);
            Assert.IsFalse(again.Cloud.InConflict);
            Assert.AreEqual(Json(7), server.Find(again.Session.UserId).Save.json);
        }

        [Test]
        public void SameWithoutARestart_IsNoConflictEither()
        {
            Phone phone = Connect("a");
            phone.Cloud.Changed(0f);
            phone.Line.LoseAnswers = 3;
            Assert.IsFalse(phone.Cloud.Upload(Json(5), Version).Result);
            phone.Session.Tick(5f);
            Assert.IsTrue(phone.Session.IsOnline);
            Assert.IsTrue(phone.Cloud.Upload(Json(7), Version).Result);
            Assert.AreEqual(2, server.Find(phone.Session.UserId).Save.rev);
        }

        [Test]
        public void TwoPhones_NothingIsOverwrittenInSilence()
        {
            Phone a = Connect("a");
            Assert.IsTrue(a.Cloud.Upload(Json(100), Version).Result);
            server.Devices["b"] = a.Session.UserId;
            Phone b = Connect("b");
            Assert.AreEqual(CloudChoice.TakeServer, b.Cloud.Compare(false, false, Version).Result);
            b.Cloud.TakeServer();
            Assert.AreEqual(Json(100), File.ReadAllText(Path.Combine(folder, "b", SaveService.FileName)));
            Assert.IsTrue(b.Cloud.Upload(Json(150), Version).Result);

            // back on the first phone, which had something open
            a = Connect("a");
            a.Cloud.Changed(0f);
            bool told = false;
            a.Cloud.Conflict += () => told = true;
            Assert.IsFalse(a.Cloud.Upload(Json(110), Version).Result);
            Assert.IsTrue(told);
            Assert.IsTrue(a.Cloud.InConflict);
            Assert.AreEqual(Json(150), server.Find(a.Session.UserId).Save.json);

            Assert.AreEqual(CloudChoice.Ask, a.Cloud.Compare(true, true, Version).Result);
            Assert.IsTrue(a.Cloud.KeepLocal(Json(110), Version).Result);
            Assert.AreEqual(Json(110), server.Find(a.Session.UserId).Save.json);
            Assert.IsFalse(a.Cloud.InConflict);
        }

        [Test]
        public void EmptyGame_DoesNotReplaceAFullOne()
        {
            Phone phone = Connect("a");
            Assert.IsTrue(phone.Cloud.Upload(Json(5000), Version).Result);
            Assert.IsFalse(phone.Cloud.Upload(Json(0), Version).Result);
            Assert.AreEqual(Json(5000), server.Find(phone.Session.UserId).Save.json);
        }

        [Test]
        public void TakingTheServersSave_KeepsTheOldFile()
        {
            Phone phone = Connect("a");
            string dir = Path.Combine(folder, "a");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, SaveService.FileName), Json(3));
            server.Find(phone.Session.UserId).Save = OnServer(2, Json(80));
            Assert.AreEqual(CloudChoice.Ask, phone.Cloud.Compare(true, true, Version).Result);
            phone.Cloud.TakeServer();
            Assert.AreEqual(Json(80), File.ReadAllText(Path.Combine(dir, SaveService.FileName)));
            Assert.AreEqual(Json(3), File.ReadAllText(Path.Combine(dir, CloudSave.BeforeOnline)));
            Assert.AreEqual(2, phone.Cloud.Mark.rev);
        }

        // ----- Friends -----

        [Test]
        public void AskAndAccept_MakesFriendsOnBothSides()
        {
            Phone a = Connect("a"), b = Connect("b");
            Assert.IsNull(a.Friends.Add(" " + b.Session.Hello.playerCode.ToLowerInvariant()).Result);
            Assert.AreEqual(1, a.Friends.List.outgoing.Count);
            Assert.IsNull(b.Friends.Load().Result);
            Assert.AreEqual(1, b.Friends.Requests);
            Assert.IsNull(b.Friends.Answer(a.Session.UserId, true).Result);
            Assert.AreEqual(1, b.Friends.List.friends.Count);
            Assert.IsNull(a.Friends.Load().Result);
            Assert.AreEqual(1, a.Friends.List.friends.Count);
            Assert.IsEmpty(a.Friends.List.outgoing);
        }

        [Test]
        public void BothAsk_IsAYes()
        {
            Phone a = Connect("a"), b = Connect("b");
            Assert.IsNull(a.Friends.Add(b.Session.Hello.playerCode).Result);
            Assert.IsNull(b.Friends.Add(a.Session.Hello.playerCode).Result);
            Assert.AreEqual(1, b.Friends.List.friends.Count);
        }

        [Test]
        public void WrongRequests_AreRefused()
        {
            Phone a = Connect("a"), b = Connect("b");
            Assert.AreEqual(Codes.BadInput, a.Friends.Add("hello").Result);
            Assert.AreEqual(Codes.Self, a.Friends.Add(a.Session.Hello.playerCode).Result);
            Assert.AreEqual(Codes.NotFound, a.Friends.Add("#ZZZZZZ").Result);
            Assert.IsNull(a.Friends.Add(b.Session.Hello.playerCode).Result);
            Assert.AreEqual(Codes.Already, a.Friends.Add(b.Session.Hello.playerCode).Result);
            Assert.AreEqual(Codes.NotFound, a.Friends.Answer(b.Session.UserId, true).Result, "nobody can accept for the other side");
        }

        [Test]
        public void Blocking_EndsTheFriendship_AndTellsNothing()
        {
            Phone a = Connect("a"), b = Connect("b");
            a.Friends.Add(b.Session.Hello.playerCode).Wait();
            b.Friends.Answer(a.Session.UserId, true).Wait();
            Assert.IsNull(b.Friends.Block(a.Session.UserId).Result);
            Assert.IsEmpty(b.Friends.List.friends);
            a.Friends.Load().Wait();
            Assert.IsEmpty(a.Friends.List.friends);
            Assert.AreEqual(Codes.NotFound, a.Friends.Add(b.Session.Hello.playerCode).Result);
        }

        [Test]
        public void OnlyFriendsSee_WhatSomebodyDoes()
        {
            Phone a = Connect("a"), b = Connect("b");
            b.Session.Send<Presence, PresenceOut>(Rpc.Presence, new Presence { state = Presence.Raid, map = "mine" }).Wait();
            a.Friends.Add(b.Session.Hello.playerCode).Wait();
            Assert.AreEqual("", a.Friends.List.outgoing[0].presence.map);
            b.Friends.Answer(a.Session.UserId, true).Wait();
            a.Friends.Load().Wait();
            Assert.AreEqual("mine", a.Friends.List.friends[0].presence.map);
        }

        // The server refuses everything after 240 calls a minute: what the game asks by itself must leave room for the player.
        [Test]
        public void ALoopOfTheGame_NeverBlocksThePlayer()
        {
            Phone a = Connect("a"), b = Connect("b");
            a.Session.Tick(100f);
            for (int i = 0; i < OnlineSession.AsksPerMinute; i++)
                Assert.IsNull(a.Friends.Load().Result);
            Assert.AreEqual(Codes.Busy, a.Friends.Load().Result);
            Assert.IsNull(a.Friends.Add(b.Session.Hello.playerCode).Result, "a tap gets through");
            a.Session.Tick(161f);
            Assert.IsNull(a.Friends.Load().Result, "a minute later it goes on");
        }

        [Test]
        public void AList_WaitsUntilThePressIsOver()
        {
            bool down = true;
            var calm = new UI.CalmRebuild(() => down);
            Assert.IsFalse(calm.Look());
            Assert.IsFalse(calm.Look());
            down = false;
            Assert.IsFalse(calm.Look(), "the release is still on its way to the button");
            Assert.IsTrue(calm.Look());

            int built = 0;
            new UI.CalmRebuild(() => false).Run(null, () => built++);
            Assert.AreEqual(1, built, "at once when nothing is pressed");
        }

        [Test]
        public void LastSeen_IsNoNews()
        {
            Assert.AreEqual(OnlineText.News("{\"online\":true,\"lastSeen\":17}"), OnlineText.News("{\"online\":true,\"lastSeen\":99}"));
            Assert.AreNotEqual(OnlineText.News("{\"online\":true,\"lastSeen\":17}"), OnlineText.News("{\"online\":false,\"lastSeen\":17}"));
        }

        [Test]
        public void TooManyRequests_AreStopped()
        {
            Phone a = Connect("a");
            var codes = new List<string>();
            for (int i = 0; i <= Friends.MaxRequests; i++)
                codes.Add(Connect("other" + i).Session.Hello.playerCode);
            for (int i = 0; i < Friends.MaxRequests; i++)
                Assert.IsNull(a.Friends.Add(codes[i]).Result);
            Assert.AreEqual(Codes.Full, a.Friends.Add(codes[Friends.MaxRequests]).Result);
        }
    }
}
