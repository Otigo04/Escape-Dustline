using Dustline.BaseBuilding;
using Dustline.Hub;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class UpgradeBarTests
    {
        [TestCase(-5, "0s")]
        [TestCase(45, "45s")]
        [TestCase(300, "5m 00s")]
        [TestCase(754, "12m 34s")]
        [TestCase(3600, "1h 00m")]
        [TestCase(11100, "3h 05m")]
        [TestCase(86400, "1d 0h")]
        public void Time_IsShort(long seconds, string text) => Assert.AreEqual(text, UpgradeBars.TimeText(seconds));

        [Test]
        public void EveryUpgradableBuilding_HasASignForItsBar()
        {
            foreach (string id in BuildingLevels.Upgradable)
            {
                HubPlace place = HubPlaceInfo.ForBuilding(id);
                Assert.IsTrue(CampSigns.HasSign(place), id);
                Assert.AreEqual(id, CampSigns.BuildingAt(place));
            }
            Assert.AreNotEqual(UpgradeBars.ColorOf(HubPlace.WeaponForge), UpgradeBars.ColorOf(HubPlace.Container), "the bar has the color of its quarter");
        }

        [Test]
        public void Texture_IsThere() => Assert.IsNotNull(Resources.Load<Texture2D>(UpgradeBars.Texture));
    }
}
