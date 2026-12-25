using Dustline.UI;
using NUnit.Framework;

namespace Dustline.Tests
{
    // The SEARCH button stays away while the player fights.
    public class FightPauseTests
    {
        [Test]
        public void ButtonShows_BeforeAnyFight() => Assert.IsFalse(new FightPause().Active(0f));

        [Test]
        public void ButtonWaits_AfterTheLastShot()
        {
            var pause = new FightPause();
            pause.Note(10f);
            pause.Note(11f);
            Assert.IsTrue(pause.Active(11f));
            Assert.IsTrue(pause.Active(11f + FightPause.Seconds - 0.01f));
            Assert.IsFalse(pause.Active(11f + FightPause.Seconds));
        }

        // Orhan: one to one and a half seconds
        [Test]
        public void TheWait_IsShort()
        {
            Assert.GreaterOrEqual(FightPause.Seconds, 1f);
            Assert.LessOrEqual(FightPause.Seconds, 1.5f);
        }
    }
}
