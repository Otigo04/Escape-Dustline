using Dustline.Profile;
using Dustline.Save;
using NUnit.Framework;

namespace Dustline.Tests
{
    public class PlayerCodeTests
    {
        [TestCase("#K7M2XP", "#K7M2XP")]
        [TestCase("k7m2xp", "#K7M2XP")]
        [TestCase("  #k7m2xp ", "#K7M2XP")]
        [TestCase("#K7M2X", null)]
        [TestCase("#K7M2XPP", null)]
        [TestCase("##K7M2X", null)]
        [TestCase("#K7M2X0", null)]
        [TestCase("#A7M2XP", null)]
        [TestCase("", null)]
        [TestCase(null, null)]
        public void Clean(string typed, string code) => Assert.AreEqual(code, PlayerCode.Clean(typed));

        [Test]
        public void NewPlayer_HasNoneUntilTheServerGivesOne() => Assert.AreEqual("", GameState.CreateNew().PlayerCode);

        [Test]
        public void Code_SurvivesSavingAndLoading()
        {
            GameState state = GameState.CreateNew();
            state.SetPlayerCode("#K7M2XP");

            Assert.AreEqual("#K7M2XP", GameState.FromSaveData(state.ToSaveData(), null).PlayerCode);
        }

        [Test]
        public void BrokenCode_ChangesNothing()
        {
            GameState state = GameState.CreateNew();
            state.SetPlayerCode("#K7M2XP");
            state.SetPlayerCode("hello");
            state.SetPlayerCode(null);

            Assert.AreEqual("#K7M2XP", state.PlayerCode);
        }

        [Test]
        public void OldSaveWithoutCode_Loads()
        {
            SaveData data = GameState.CreateNew().ToSaveData();
            data.playerCode = null;

            Assert.AreEqual("", GameState.FromSaveData(data, null).PlayerCode);
        }
    }
}
