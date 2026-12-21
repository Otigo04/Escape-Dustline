using Dustline.UI;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Dustline.Tests
{
    // Phone test 21.12.: hit flash only at the edges and scaled by damage; hints take their own touches.
    public class HudPolishTests
    {
        [Test]
        public void FlashGrowsWithDamage()
        {
            Assert.AreEqual(0f, RaidHud.FlashStrength(0f, 100f));
            float graze = RaidHud.FlashStrength(3f, 100f);
            float hit = RaidHud.FlashStrength(12f, 100f);
            float heavy = RaidHud.FlashStrength(40f, 100f);
            Assert.Greater(graze, 0.25f);
            Assert.Less(graze, hit);
            Assert.Less(hit, heavy);
            Assert.AreEqual(1f, heavy, 1e-4f);
            Assert.LessOrEqual(RaidHud.FlashSeconds, 0.4f);
        }

        [Test]
        public void FlashLeavesTheMiddleClear()
        {
            Assert.AreEqual(0f, RaidHud.EdgeAlpha(0.5f, 0.5f));
            // the inner part of the screen (where the fight is) stays clear
            Assert.AreEqual(0f, RaidHud.EdgeAlpha(0.3f, 0.5f));
            Assert.AreEqual(0f, RaidHud.EdgeAlpha(0.5f, 0.3f));
            Assert.Greater(RaidHud.EdgeAlpha(0.01f, 0.5f), 0.35f);
            Assert.Greater(RaidHud.EdgeAlpha(0.99f, 0.99f), 0.6f);
            Assert.LessOrEqual(RaidHud.EdgeAlpha(0f, 0f), 0.71f);
        }

        [Test]
        public void SolidBannerTakesTouchesAndShowsItCanBeTapped()
        {
            var banner = new GuideBanner { Solid = true };
            banner.Show("Open the Shop", "CAMP 2 / 9", () => { });
            Assert.IsTrue(banner.ClassListContains("tappable"));
            Assert.AreEqual(PickingMode.Position, banner.Q(className: "guide-text").pickingMode);
            Assert.AreEqual(PickingMode.Position, banner.Q(className: "guide-face").pickingMode);

            banner.Show("Walk to the Storage");
            Assert.IsFalse(banner.ClassListContains("tappable"));
            Assert.AreEqual(PickingMode.Position, banner.Q(className: "guide-text").pickingMode);

            // the raid tutorial keeps its banner see-through for touches (the sticks lie under it)
            var raid = new GuideBanner();
            raid.Show("Move with the left stick");
            Assert.AreEqual(PickingMode.Ignore, raid.Q(className: "guide-text").pickingMode);
        }
    }
}
