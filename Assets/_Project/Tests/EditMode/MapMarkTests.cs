using Dustline.Raid;
using Dustline.UI;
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

        [TestCase(KeyPlace.Ring)]
        [TestCase(KeyPlace.Backpack)]
        [TestCase(KeyPlace.Safe)]
        public void Lock_WithItsKey_ShowsOnBothMaps(KeyPlace key)
        {
            Assert.AreEqual(LockLook.HasKey, LockMark.For(true, key, true));
            Assert.AreEqual(LockLook.HasKey, LockMark.For(true, key, false));
        }

        [Test]
        public void Lock_WithoutItsKey_ShowsOnTheWholeMapOnly()
        {
            Assert.AreEqual(LockLook.Locked, LockMark.For(true, KeyPlace.None, true));
            Assert.AreEqual(LockLook.None, LockMark.For(true, KeyPlace.None, false));
        }

        [Test]
        public void Lock_IsGone_OnceTheDoorIsOpen()
        {
            foreach (KeyPlace key in System.Enum.GetValues(typeof(KeyPlace)))
                foreach (bool wholeMap in new[] { true, false })
                    Assert.AreEqual(LockLook.None, LockMark.For(false, key, wholeMap), $"{key}, whole map {wholeMap}");
        }
    }
}
