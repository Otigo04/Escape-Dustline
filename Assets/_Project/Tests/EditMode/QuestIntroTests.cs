using Dustline.Loot;
using Dustline.Quests;
using Dustline.Save;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.Tests
{
    // The short introduction to the quests after the first real raid.
    public class QuestIntroTests
    {
        static ItemCatalog Items => Resources.Load<ItemCatalog>("ItemCatalog");

        sealed class FakeWorld : IQuestWorld
        {
            public int Stored(string id) => 0;
            public int Owned(string id) => 0;
            public bool Take(string id, int count) => count <= 0;
            public int Give(string id, int count) => 0;
            public bool ItemExists(string id) => true;
            public bool IsQuestItem(string id) => false;
            public string ItemName(string id) => id;
            public int TraderRank(string id) => 1;
            public bool TraderBuilt(string id) => true;
            public bool MapAvailable(string id) => true;
            public bool TutorialDone => true;
            public bool CampDone => true;
            public int PlayerLevel => 1;
            public void Grant(int coins, int crystals, int xp) { }
            public bool GiveCosmetic(string id) => false;
            public void HandedIn(string id, int count) { }
        }

        static QuestDef Quest(string id, string giver, string kind)
        {
            var q = new QuestDef { id = id, giver = giver, chapter = 1, act = 1, name = id };
            q.objectives.Add(new QuestObjective { kind = kind, item = "scrap", count = 3 });
            return q;
        }

        static QuestBook Book(params QuestDef[] quests)
        {
            var pack = new QuestPack { id = "test" };
            pack.quests.AddRange(quests);
            pack.Heal();
            return new QuestBook(pack, new SavedQuests(), new FakeWorld());
        }

        static readonly QuestIntroView Camp = new QuestIntroView { Camp = true, Calm = true };

        // ----- steps -----

        [Test]
        public void Flow_LeadsFromMaraToTheAcceptButton()
        {
            Assert.AreEqual(QuestIntroCue.Tell, QuestIntro.Cue(QuestIntroStep.Tell, true, true, Camp));
            Assert.AreEqual(QuestIntroCue.CharacterButton, QuestIntro.Cue(QuestIntroStep.Take, true, true, Camp));

            var view = new QuestIntroView { CharacterScreen = true };
            Assert.AreEqual(QuestIntroCue.QuestsPage, QuestIntro.Cue(QuestIntroStep.Take, true, true, view));
            view.QuestsPage = true;
            Assert.AreEqual(QuestIntroCue.OpenQuests, QuestIntro.Cue(QuestIntroStep.Take, true, true, view));
            view.OpenQuests = true;
            Assert.AreEqual(QuestIntroCue.QuestCard, QuestIntro.Cue(QuestIntroStep.Take, true, true, view));
            view.Picked = true;
            Assert.AreEqual(QuestIntroCue.Accept, QuestIntro.Cue(QuestIntroStep.Take, true, true, view));
        }

        [Test]
        public void Waits_ForTheRaid_AQuest_AndAQuietCamp()
        {
            Assert.AreEqual(QuestIntroCue.None, QuestIntro.Cue(QuestIntroStep.Tell, false, true, Camp), "no real raid yet");
            foreach (QuestIntroStep step in new[] { QuestIntroStep.Tell, QuestIntroStep.Take })
            {
                Assert.AreEqual(QuestIntroCue.None, QuestIntro.Cue(step, true, false, Camp), "no quest to take");
                // another window is open, or the player builds
                Assert.AreEqual(QuestIntroCue.None, QuestIntro.Cue(step, true, true, new QuestIntroView()));
            }
            Assert.AreEqual(QuestIntroCue.None, QuestIntro.Cue(QuestIntroStep.Tell, true, true, new QuestIntroView { Camp = true }), "something just closed");
        }

        [Test]
        public void Over_ShowsNothing_AndATakenQuestEndsIt()
        {
            Assert.AreEqual(QuestIntroCue.None, QuestIntro.Cue(QuestIntroStep.Over, true, true, Camp));
            Assert.AreEqual(QuestIntroStep.Over, QuestIntro.Advance(QuestIntroStep.Tell, true));
            Assert.AreEqual(QuestIntroStep.Over, QuestIntro.Advance(QuestIntroStep.Take, true));
            Assert.AreEqual(QuestIntroStep.Take, QuestIntro.Advance(QuestIntroStep.Take, false));
            Assert.AreEqual(QuestIntroStep.Over, QuestIntro.Read(99));
            Assert.AreEqual(QuestIntroStep.Over, QuestIntro.Read(-1));
        }

        // ----- quests -----

        [Test]
        public void Suggests_ATraderQuestForTheRaid_First()
        {
            QuestDef story = Quest("M1", QuestKinds.Mara, QuestKinds.Kill);
            QuestDef goods = Quest("T1", "quartermaster", QuestKinds.HandIn);
            QuestDef hunt = Quest("T2", "quartermaster", QuestKinds.Kill);

            Assert.AreEqual("T2", QuestIntro.Suggest(Book(story, goods, hunt)).id);
            Assert.AreEqual("M1", QuestIntro.Suggest(Book(story, goods)).id);
            Assert.AreEqual("T1", QuestIntro.Suggest(Book(goods)).id);
            Assert.IsNull(QuestIntro.Suggest(Book()));
            Assert.IsNull(QuestIntro.Suggest(null), "the quests are off");
        }

        [Test]
        public void Taken_DoesNotCountStepsThatStartByThemselves()
        {
            QuestDef auto = Quest("A1", QuestKinds.Mara, QuestKinds.Kill);
            auto.auto = true;
            QuestBook book = Book(auto, Quest("T1", "quartermaster", QuestKinds.Kill));
            book.Refresh();

            Assert.IsNotNull(book.Save.Find("A1"));
            Assert.IsFalse(QuestIntro.AnyTaken(book));
            Assert.IsFalse(QuestIntro.AnyTaken(null));

            Assert.AreEqual(QuestResult.Ok, book.Accept("T1"));
            Assert.IsTrue(QuestIntro.AnyTaken(book));
            book.Save.Find("T1").state = QuestState.Done;
            Assert.IsTrue(QuestIntro.AnyTaken(book), "a finished quest counts too");
        }

        // ----- save -----

        [Test]
        public void Progress_SurvivesSaving()
        {
            var state = new GameState(0, 0);
            Assert.IsFalse(state.FirstRaidDone);
            // the tutorial raid ends without having been marked as started
            state.MarkRaidEnded();
            Assert.IsFalse(state.FirstRaidDone);

            state.MarkRaidStarted();
            state.MarkRaidEnded();
            state.SetQuestIntro((int)QuestIntroStep.Take);
            GameState copy = GameState.FromSaveData(state.ToSaveData(), Items);

            Assert.IsTrue(copy.FirstRaidDone);
            Assert.AreEqual((int)QuestIntroStep.Take, copy.QuestIntro);
        }

        [Test]
        public void ARaidTheAppWasClosedIn_CountsAsTheFirstRaid()
        {
            var state = new GameState(0, 0);
            state.MarkRaidStarted();
            GameState next = GameState.FromSaveData(state.ToSaveData(), Items);
            Assert.IsFalse(next.FirstRaidDone);
            Assert.IsTrue(next.ResolveAbandonedRaid());
            Assert.IsTrue(next.FirstRaidDone);
        }

        [Test]
        public void OldFiles_LoadAndStartAtTheBeginning()
        {
            GameState fresh = Load("{\"version\":1,\"tutorialDone\":true,\"stats\":{\"raids\":3,\"extractions\":1,\"deaths\":2}}");
            Assert.AreEqual((int)QuestIntroStep.Tell, fresh.QuestIntro);
            Assert.IsFalse(fresh.FirstRaidDone, "that can all be the tutorial");

            GameState veteran = Load("{\"version\":1,\"tutorialDone\":true,\"stats\":{\"raids\":9,\"extractions\":5}}");
            Assert.IsTrue(veteran.FirstRaidDone);
        }

        [Test]
        public void OldFiles_WithAQuest_NeverSeeIt()
        {
            foreach (int status in new[] { (int)QuestState.Active, (int)QuestState.Done })
            {
                GameState state = Load("{\"version\":1,\"tutorialDone\":true,\"quests\":{\"quests\":[{\"id\":\"T1\",\"state\":" + status + "}]}}");
                var pack = new QuestPack { id = "test" };
                pack.quests.Add(Quest("T1", "quartermaster", QuestKinds.Kill));
                pack.Heal();
                var book = new QuestBook(pack, state.QuestsSave, new FakeWorld());
                QuestIntroStep step = QuestIntro.Advance(QuestIntro.Read(state.QuestIntro), QuestIntro.AnyTaken(book));
                Assert.AreEqual(QuestIntroStep.Over, step);
            }
        }

        static GameState Load(string json) => GameState.FromSaveData(JsonUtility.FromJson<SaveData>(json), Items);

        // ----- banner -----

        [Test]
        public void Banner_HasAnXOnlyWhenItCanBeDismissed()
        {
            var banner = new GuideBanner { Solid = true };
            banner.Show("Tap Character", "QUESTS", null, () => { });
            Assert.AreEqual(DisplayStyle.Flex, banner.Q("guide-close").style.display.value);
            Assert.AreEqual(PickingMode.Position, banner.Q("guide-close").pickingMode);
            banner.Show("Walk to the Storage");
            Assert.AreEqual(DisplayStyle.None, banner.Q("guide-close").style.display.value);
        }
    }
}
