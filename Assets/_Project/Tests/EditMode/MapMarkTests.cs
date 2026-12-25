using Dustline.Raid;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The marks of the raid map that change during a raid: bosses and locked rooms.
    public class MapMarkTests
    {
        [Test]
        public void Skull_IsRedInView_AndGreyOtherwise()
        {
            Color seen = MinimapView.SkullColor(true), unseen = MinimapView.SkullColor(false);
            Assert.Greater(seen.r, seen.g * 2f);
            Assert.AreEqual(unseen.r, unseen.g, 0.1f);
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
