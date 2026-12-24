using Dustline.UI;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class LoadingLayoutTests
    {
        // the size of the panel on a screen (LoadingPanel: 1660 x 934, match 0.5)
        internal static Vector2 Panel(float width, float height) =>
            new Vector2(width, height) / Mathf.Sqrt(width / 1660f * (height / 934f));

        [TestCase(2048, 1536)]   // 4:3
        [TestCase(2360, 1640)]
        [TestCase(1920, 1200)]
        [TestCase(1920, 1080)]
        [TestCase(2532, 1170)]   // 19.5:9
        [TestCase(2400, 1080)]
        [TestCase(2520, 1080)]   // 21:9
        [TestCase(2560, 1080)]
        [TestCase(640, 360)]
        [TestCase(500, 480)]
        [TestCase(1080, 1920)]
        [TestCase(2560, 720)]
        public void Logo_IsWhole_OnEveryScreen(int width, int height)
        {
            Vector2 screen = Panel(width, height);
            foreach (float notch in new[] { 0f, 0.05f })
                foreach (float top in new[] { 0f, 40f })
                {
                    float side = screen.x * notch;
                    Rect art = LoadingLayout.Art(screen, top, side), logo = LoadingLayout.LogoOn(art);
                    const float least = LoadingLayout.Margin - 0.1f;
                    Assert.GreaterOrEqual(logo.xMin, side + least, "left");
                    Assert.LessOrEqual(logo.xMax, screen.x - side - least, "right");
                    Assert.GreaterOrEqual(logo.yMin, top + least, "top");
                    Assert.LessOrEqual(logo.yMax, screen.y - LoadingLayout.BottomRoom + 0.1f, "under the bar");
                    Assert.AreEqual(LoadingLayout.ArtAspect, art.width / art.height, 0.001f, "squashed");
                }
        }

        [TestCase(2048, 1536)]
        [TestCase(1920, 1080)]
        [TestCase(2532, 1170)]
        [TestCase(2560, 1080)]
        public void Picture_CoversEveryUsualScreen(int width, int height)
        {
            Vector2 screen = Panel(width, height);
            Rect art = LoadingLayout.Art(screen, 0f, screen.x * 0.05f);
            Assert.LessOrEqual(art.xMin, 0.1f);
            Assert.LessOrEqual(art.yMin, 0.1f);
            Assert.GreaterOrEqual(art.xMax, screen.x - 0.1f);
            Assert.GreaterOrEqual(art.yMax, screen.y - 0.1f);
        }
    }
}
