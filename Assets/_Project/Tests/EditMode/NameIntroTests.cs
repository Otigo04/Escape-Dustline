using Dustline.Loot;
using Dustline.Profile;
using Dustline.Save;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.Tests
{
    // The camp asks for the name after the tutorial, once.
    public class NameIntroTests
    {
        static GameState Load(string json) => GameState.FromSaveData(JsonUtility.FromJson<SaveData>(json), Resources.Load<ItemCatalog>("ItemCatalog"));

        // ----- the name itself -----

        [TestCase("Orhan", "Orhan")]
        [TestCase("  Orhan\n", "Orhan")]
        [TestCase("Anna   Lena", "Anna Lena")]
        [TestCase("<b>Neo</b>", "Neo")]
        [TestCase("<color=#FF0000>Neo", "Neo")]
        [TestCase("<<b>size=90>Neo", "size=90Neo")]
        [TestCase("a<b", "ab")]
        [TestCase("Ne\u200Bo\u202E", "Neo")]
        [TestCase("Jürgen Ağa", "Jürgen Ağa")]
        [TestCase("", PlayerProfile.DefaultName)]
        [TestCase(" \t\n ", PlayerProfile.DefaultName)]
        [TestCase("<b></b>", PlayerProfile.DefaultName)]
        [TestCase("\u0007\u200B", PlayerProfile.DefaultName)]
        public void CleanName_KeepsOnlyWhatIsAName(string typed, string expected)
        {
            Assert.AreEqual(expected, PlayerProfile.CleanName(typed));
            Assert.AreEqual(expected != PlayerProfile.DefaultName, PlayerProfile.IsName(typed));
        }

        [Test]
        public void CleanName_CutsLongNames_ButNoEmojiInHalf()
        {
            Assert.AreEqual(PlayerProfile.MaxNameLength, PlayerProfile.CleanName(new string('x', 40)).Length);
            string name = PlayerProfile.CleanName(new string('x', PlayerProfile.MaxNameLength - 1) + "\U0001F600");
            Assert.AreEqual(new string('x', PlayerProfile.MaxNameLength - 1), name);
        }

        // ----- when Mara asks -----

        [Test]
        public void ANewcomerIsAskedAtOnce_OthersWhenItIsCalm_NobodyTwice()
        {
            Assert.IsTrue(NameIntro.Due(asked: false, newcomer: true, walking: true, calm: false));
            Assert.IsFalse(NameIntro.Due(false, true, walking: false, calm: false), "not on top of a window");
            Assert.IsFalse(NameIntro.Due(false, false, true, calm: false));
            Assert.IsTrue(NameIntro.Due(false, false, true, calm: true));
            Assert.IsFalse(NameIntro.Due(asked: true, true, true, true));
        }

        [Test]
        public void OldFiles_AreAskedOnce_UnlessTheyHaveAName()
        {
            Assert.IsFalse(Load("{\"version\":1,\"tutorialDone\":true,\"playerName\":\"Survivor\"}").NameAsked);
            Assert.IsFalse(Load("{\"version\":1,\"tutorialDone\":true}").NameAsked);
            Assert.IsTrue(Load("{\"version\":1,\"tutorialDone\":true,\"playerName\":\"Neo\"}").NameAsked);
        }

        [Test]
        public void TheAnswer_AndASkip_SurviveSaving()
        {
            var state = new GameState(0, 0);
            state.MarkNameAsked();
            GameState copy = GameState.FromSaveData(state.ToSaveData(), null);
            Assert.IsTrue(copy.NameAsked);
            Assert.AreEqual(PlayerProfile.DefaultName, copy.Profile.Name);
        }

        // ----- the dialog -----

        static (GameState, ModalHost, VisualElement) Open()
        {
            var state = new GameState(0, 0);
            var root = new VisualElement();
            var modal = new ModalHost(root, new HubContext { State = state, Toast = _ => { } });
            modal.Open(new NameWindow());
            return (state, modal, root);
        }

        [Test]
        public void Closing_LeavesSurvivor_AndDoesNotAskAgain()
        {
            var (state, modal, root) = Open();
            Assert.IsNotNull(root.Q<TextField>("player-name"));
            Assert.IsFalse(root.Q<Button>("name-confirm").enabledSelf, "nothing typed yet");
            Assert.IsFalse(state.NameAsked);
            modal.Close();
            Assert.IsTrue(state.NameAsked);
            Assert.AreEqual(PlayerProfile.DefaultName, state.Profile.Name);
        }

        [Test]
        public void Greetings_UseTheName([Values(0, 1, 2, 3, 4, 77)] int raids) =>
            StringAssert.Contains("Neo", NameIntro.Greeting("Neo", raids));
    }
}
