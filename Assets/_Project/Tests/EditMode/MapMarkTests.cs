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

        // On the bright snow of Blackpine Forest grey names could not be read.
        [Test]
        public void NamesOfRooms_StandOutFromTheirPlate_OnAnyMap()
        {
            foreach (float ground in new[] { 0f, 0.5f, 1f })
            {
                Color plate = Color.Lerp(new Color(ground, ground, ground), MinimapView.PlateColor, MinimapView.PlateColor.a);
                foreach (Color word in new[] { LockMark.LockColor, LockMark.KeyColor })
                    Assert.Greater((Light(word) + 0.05f) / (Light(plate) + 0.05f), 4.5f, $"{word} on {ground}");
            }
        }

        static float Light(Color c) => 0.2126f * c.linear.r + 0.7152f * c.linear.g + 0.0722f * c.linear.b;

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
