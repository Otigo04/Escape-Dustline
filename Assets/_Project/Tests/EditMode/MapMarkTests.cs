using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The marks of the raid map that change during a raid: bosses and locked rooms.
    public class MapMarkTests
    {
        static readonly Vector3 Home = new Vector3(10f, 0f, 20f), Away = new Vector3(-30f, 0f, 5f);

        [Test]
        public void Boss_StaysAtHome_UntilHeIsMet()
        {
            var mark = new BossMark { Home = Home };
            mark.Notice(false, false, false);
            Assert.IsFalse(mark.Met);
            Assert.AreEqual(Home, mark.At(Away));
        }

        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, true)]
        public void Boss_OnceMet_IsFollowedForGood(bool engaged, bool hurt, bool seen)
        {
            var mark = new BossMark { Home = Home };
            mark.Notice(engaged, hurt, seen);
            Assert.AreEqual(Away, mark.At(Away));
            // the player ran, he lost sight and walks back
            mark.Notice(false, false, false);
            Assert.IsTrue(mark.Met);
            Assert.AreEqual(Away, mark.At(Away));
        }
    }
}
