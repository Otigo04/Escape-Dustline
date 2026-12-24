using System.Collections.Generic;
using Dustline.Mail;
using Dustline.Pass;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class MailboxTests
    {
        class FakeRewards : IPassRewards
        {
            public int Coins;
            public int Gems;
            public bool Fits = true;
            public int Level => 50;
            public int Crystals => Gems;
            public bool TrySpendCrystals(int amount) => false;
            public bool CanFit(IEnumerable<PassReward> rewards) => Fits;

            public void Grant(PassReward r)
            {
                if (r.kind == "COINS")
                    Coins += r.count;
                if (r.kind == "CRYSTALS")
                    Gems += r.count;
            }
        }

        long now = 1_000_000;
        FakeRewards rewards;
        SavedMail save;
        Mailbox box;
        int changes;

        [SetUp]
        public void SetUp()
        {
            rewards = new FakeRewards();
            save = new SavedMail();
            changes = 0;
            box = new Mailbox(save, rewards, () => now, () => changes++);
        }

        static MailMessage Letter(string id, int coins = 0, long expires = 0) => new MailMessage
        {
            id = id,
            from = "Mara",
            subject = "Hi",
            body = "Text",
            expiresUtc = expires,
            attachments = coins > 0 ? new List<PassReward> { new PassReward { kind = "COINS", id = "", count = coins } } : new List<PassReward>(),
        };

        [Test]
        public void Deliver_SameIdOnlyOnce_EvenAfterDelete()
        {
            Assert.IsTrue(box.Deliver(Letter("a")));
            Assert.IsFalse(box.Deliver(Letter("a")));
            box.MarkRead("a");
            Assert.AreEqual(MailResult.Ok, box.Delete("a"));
            Assert.IsFalse(box.Deliver(Letter("a")));
            Assert.AreEqual(0, box.Letters.Count);
        }

        [Test]
        public void Deliver_StampsTime_AndKeepsTheSourceUntouched()
        {
            MailMessage source = Letter("a", 100);
            source.read = true;
            box.Deliver(source);
            MailMessage inbox = box.Find("a");
            Assert.AreNotSame(source, inbox);
            Assert.IsFalse(inbox.read);
            Assert.AreEqual(now, inbox.sentUtc);
        }

        [Test]
        public void Deliver_RejectsMissingIdAndExpired()
        {
            Assert.IsFalse(box.Deliver(Letter("")));
            Assert.IsFalse(box.Deliver(Letter("old", 0, now - 1)));
        }

        [Test]
        public void Claim_PaysOnce_AndMarksRead()
        {
            box.Deliver(Letter("a", 250));
            Assert.AreEqual(1, box.Pending);
            Assert.AreEqual(MailResult.Ok, box.Claim("a"));
            Assert.AreEqual(250, rewards.Coins);
            Assert.AreEqual(MailResult.NothingToClaim, box.Claim("a"));
            Assert.AreEqual(250, rewards.Coins);
            Assert.AreEqual(0, box.Pending);
        }

        [Test]
        public void Claim_FullStorage_KeepsTheGift()
        {
            box.Deliver(Letter("a", 50));
            rewards.Fits = false;
            Assert.AreEqual(MailResult.StorageFull, box.Claim("a"));
            Assert.AreEqual(0, rewards.Coins);
            Assert.IsTrue(box.Find("a").GiftWaiting);
        }

        [Test]
        public void Delete_RefusesAWaitingGift()
        {
            box.Deliver(Letter("a", 50));
            Assert.AreEqual(MailResult.GiftWaiting, box.Delete("a"));
            box.Claim("a");
            Assert.AreEqual(MailResult.Ok, box.Delete("a"));
        }

        [Test]
        public void Expiry_BlocksClaim_AndPruneRemoves()
        {
            box.Deliver(Letter("a", 50, now + 60));
            now += 61;
            Assert.AreEqual(MailResult.Expired, box.Claim("a"));
            Assert.AreEqual(1, box.Prune());
            Assert.IsNull(box.Find("a"));
        }

        [Test]
        public void ClaimAll_AndDeleteRead()
        {
            box.Deliver(Letter("a", 10));
            box.Deliver(Letter("b", 20));
            box.Deliver(Letter("c"));
            Assert.AreEqual(2, box.ClaimAll());
            Assert.AreEqual(30, rewards.Coins);
            // c is unread, so it stays
            Assert.AreEqual(2, box.DeleteRead());
            Assert.AreEqual(1, box.Letters.Count);
        }

        [Test]
        public void Letters_NewestFirst_AndOldReadOnesMakeRoom()
        {
            for (int i = 0; i < Mailbox.MaxLetters; i++)
            {
                now++;
                box.Deliver(Letter("l" + i));
                box.MarkRead("l" + i);
            }
            now++;
            box.Deliver(Letter("gift", 5));
            Assert.AreEqual(Mailbox.MaxLetters, box.Letters.Count);
            Assert.IsNull(box.Find("l0"));
            Assert.AreEqual("gift", box.Letters[0].id);
        }

        [Test]
        public void SaveRoundTrip_KeepsLettersAndDeliveredIds()
        {
            var state = GameState.CreateNew();
            var mail = new Mailbox(state.MailSave, rewards, () => now);
            mail.Deliver(Letter("a", 10));
            mail.MarkRead("a");

            SaveData data = state.ToSaveData();
            SaveData back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            GameState loaded = GameState.FromSaveData(back, null);

            Assert.AreEqual(1, loaded.MailSave.inbox.Count);
            Assert.IsTrue(loaded.MailSave.inbox[0].read);
            Assert.IsTrue(loaded.MailSave.inbox[0].GiftWaiting);
            CollectionAssert.Contains(loaded.MailSave.delivered, "a");
        }

        [Test]
        public void BuiltInMailFiles_Parse()
        {
            TextAsset[] files = Resources.LoadAll<TextAsset>(GameMail.Folder);
            Assert.IsNotEmpty(files);
            var ids = new HashSet<string>();
            foreach (TextAsset file in files)
            {
                MailFile parsed = JsonUtility.FromJson<MailFile>(file.text);
                Assert.IsNotEmpty(parsed.mails, file.name);
                foreach (MailMessage m in parsed.mails)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(m.id), file.name);
                    Assert.IsTrue(ids.Add(m.id), "duplicate mail id " + m.id);
                    Assert.IsFalse(string.IsNullOrEmpty(m.subject), m.id);
                    foreach (PassReward r in m.attachments)
                        CollectionAssert.Contains(new[] { "COINS", "CRYSTALS", "ITEM", "COSMETIC" }, r.kind, m.id);
                }
            }
        }
    }
}
