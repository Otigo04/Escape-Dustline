using System.Collections.Generic;
using System.Linq;
using Dustline.Fx;
using Dustline.Quests;
using NUnit.Framework;

namespace Dustline.Tests
{
    // Work for a quest with a button: what needs one, how long it takes, what breaks it off, how much is put down.
    public class QuestActionTests
    {
        static QuestObjective O(string kind, string action = "", string thing = "") =>
            new QuestObjective { kind = kind, place = "p", item = kind == QuestKinds.Place ? "candle" : "", action = action, thing = thing };

        static QuestPack Pack(QuestObjective o) => new QuestPack
        {
            places = new List<QuestPlace> { new QuestPlace { id = "p", map = "valeria", name = "the chapel" } },
            quests = new List<QuestDef> { new QuestDef { id = "Q", giver = "quartermaster", chapter = 1, name = "Test", objectives = new List<QuestObjective> { o } } }
        };

        [Test]
        public void OnlyWorkNeedsTheButton()
        {
            Assert.IsTrue(O(QuestKinds.Place).ByHand);
            Assert.IsTrue(O(QuestKinds.Visit, "hack").ByHand);
            foreach (string kind in QuestKinds.All.Where(k => k != QuestKinds.Place))
                Assert.IsFalse(O(kind).ByHand, kind);
        }

        [Test]
        public void Run_TakesFifteenSeconds_AndIsDoneOnce()
        {
            var run = new QuestActionRun();
            Assert.AreEqual(QuestActionRun.Step.Idle, run.Tick(1f, false, true));
            run.Start();
            for (int i = 0; i < 14; i++)
                Assert.AreEqual(QuestActionRun.Step.Running, run.Tick(1f, false, true));
            Assert.AreEqual(1f, run.SecondsLeft, 0.001f);
            Assert.AreEqual(QuestActionRun.Step.Done, run.Tick(1f, false, true));
            Assert.IsFalse(run.Running);
            Assert.AreEqual(QuestActionRun.Step.Idle, run.Tick(1f, false, true));
        }

        [TestCase(true, true)]
        [TestCase(false, false)]
        public void Run_BrokenOff_StartsFromZero(bool disturbed, bool possible)
        {
            var run = new QuestActionRun();
            run.Start();
            run.Tick(14.9f, false, true);
            // even in the last moment
            Assert.AreEqual(QuestActionRun.Step.Broken, run.Tick(1f, disturbed, possible));
            Assert.IsFalse(run.Running);
            run.Start();
            Assert.AreEqual(0f, run.Progress);
            Assert.AreEqual(QuestActionRun.Step.Running, run.Tick(1f, false, true));
        }

        [Test]
        public void Run_ADoubleTapIsNoCancel()
        {
            var run = new QuestActionRun();
            run.Start();
            run.Tick(0.2f, false, true);
            Assert.IsFalse(run.CanCancel);
            run.Tick(0.4f, false, true);
            Assert.IsTrue(run.CanCancel);
        }

        // Two candles asked, one in the backpack: one goes down, the place still waits for the other.
        [Test]
        public void ToPut_NeverMoreThanNeeded_AndTheRestStaysOpen()
        {
            Assert.AreEqual(1, QuestActions.ToPut(2, 0, 0, 1));
            Assert.AreEqual(1, QuestActions.Left(2, 0, 1));
            Assert.AreEqual(1, QuestActions.ToPut(2, 0, 1, 9));
            Assert.AreEqual(1, QuestActions.ToPut(3, 2, 0, 9), "two from the raid before");
            Assert.AreEqual(0, QuestActions.ToPut(2, 2, 0, 9));
            Assert.AreEqual(0, QuestActions.ToPut(2, 0, 0, 0));
        }

        [Test]
        public void SeveralJobs_WhatCanBeDoneGoesFirst()
        {
            var missing = new QuestActions.Offer(false, true, 0f, 0);
            var other = new QuestActions.Offer(true, false, 3f, 2);
            var tracked = new QuestActions.Offer(true, true, 4f, 3);
            var same = new QuestActions.Offer(true, true, 4f, 1);
            Assert.IsTrue(QuestActions.Before(other, missing));
            Assert.IsTrue(QuestActions.Before(tracked, other));
            Assert.IsTrue(QuestActions.Before(same, tracked), "the order of the quest");
            Assert.IsFalse(QuestActions.Before(tracked, same));
        }

        [Test]
        public void Texts_NameTheWork()
        {
            QuestObjective hack = O(QuestKinds.Visit, "hack", "the terminal"), read = O(QuestKinds.Visit, "read"), hold = O(QuestKinds.Visit);
            hold.hold = 20f;
            Assert.AreEqual("Hack the terminal at the chapel, extract", QuestText.Objective(hack, Pack(hack), null));
            Assert.AreEqual("Read the chapel, extract", QuestText.Objective(read, Pack(read), null));
            Assert.AreEqual("Hold the chapel for 20 s, extract", QuestText.Objective(hold, Pack(hold), null));
            QuestObjective light = O(QuestKinds.Place, "light"), place = O(QuestKinds.Place);
            Assert.AreEqual("Light Candle at the chapel", QuestText.Objective(light, Pack(light), _ => "Candle"));
            Assert.AreEqual("Place Candle at the chapel", QuestText.Objective(place, Pack(place), _ => "Candle"));
        }

        [Test]
        public void Validator_FindsWhatCannotWork()
        {
            Assert.IsEmpty(QuestPack.Validate(Pack(O(QuestKinds.Visit, "hack", "the terminal"))));
            Assert.IsNotEmpty(QuestPack.Validate(Pack(O(QuestKinds.Visit, "juggle"))));
            Assert.IsNotEmpty(QuestPack.Validate(Pack(O(QuestKinds.Kill, "hack"))));
            Assert.IsNotEmpty(QuestPack.Validate(Pack(O(QuestKinds.Visit, "", "the terminal"))));
            QuestObjective held = O(QuestKinds.Place);
            held.hold = 5f;
            Assert.IsNotEmpty(QuestPack.Validate(Pack(held)));
            QuestObjective moving = O(QuestKinds.Visit, "hack");
            moving.cond.Add(QuestKinds.OnTrain);
            Assert.IsNotEmpty(QuestPack.Validate(Pack(moving)));
        }

        [Test]
        public void EveryWord_FitsOnTheButton()
        {
            foreach (string word in QuestActions.Words)
            {
                QuestActions.Verb verb = QuestActions.Of(O(QuestKinds.Visit, word));
                Assert.LessOrEqual(verb.Button.Length, 10, word);
                StringAssert.EndsWith("ing", verb.Doing);
            }
        }

        [Test]
        public void Ring_IsSmall_AlsoForLargePlaces()
        {
            Assert.LessOrEqual(QuestSpotMarker.RadiusFor(88f), 2.2f);
            Assert.Less(QuestSpotMarker.RadiusFor(8f), 8f / 3f);
            Assert.GreaterOrEqual(QuestSpotMarker.RadiusFor(2.5f), 0.9f);
        }
    }
}
