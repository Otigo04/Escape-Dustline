using Dustline.Raid;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class RaidPanelLayoutTests
    {
        // How many lines a text takes, word by word.
        static int Lines(string text, float width)
        {
            int perLine = Mathf.FloorToInt(width / RaidPanelLayout.Letter), lines = 1, used = 0;
            foreach (string word in text.Split(' '))
            {
                if (used > 0 && used + 1 + word.Length > perLine)
                {
                    lines++;
                    used = 0;
                }
                used += (used > 0 ? 1 : 0) + word.Length;
            }
            return lines;
        }

        // Description, enemies, boss, the loadout with its line of numbers and all buttons, without scrolling: for every map
        // on every screen, open and locked.
        [TestCase(2048, 1536, 0f, 0f)]
        [TestCase(1920, 1200, 0f, 0f)]
        [TestCase(1920, 1080, 0f, 0f)]
        [TestCase(2532, 1170, 0.105f, 0.03f)]   // notch and home bar
        [TestCase(2400, 1080, 0.06f, 0f)]
        [TestCase(2520, 1080, 0f, 0.02f)]
        [TestCase(2560, 1080, 0.06f, 0.03f)]
        public void Everything_FitsInThePanel(int width, int height, float sides, float bottom)
        {
            Vector2 screen = LoadingLayoutTests.Panel(width, height);
            // the window without its padding, see ModalHost.ApplyInsets and .window.full
            var room = new Vector2(screen.x - Mathf.Max(24f, sides * screen.x) - 48f, screen.y - 10f - Mathf.Max(10f, bottom * screen.y) - 38f);
            float panel = WorldMapLayout.Fit(room).Panel, text = panel - RaidPanelLayout.SideRoom;
            foreach (RaidMap map in RaidMaps.All)
            {
                Assert.LessOrEqual(map.Description.Length, RaidPanelLayout.LongestDescription, map.Id);
                float facts = (Lines(map.Enemies, text - 124f) + Lines(map.Boss, text - 124f)) * RaidPanelLayout.Fact;
                float needed = Lines(map.Description, text) * RaidPanelLayout.Line + RaidPanelLayout.DescriptionGap + facts;
                Assert.LessOrEqual(needed, RaidPanelLayout.TextRoom(room.y, true, panel), map.Id + " open");
                // the note why it is closed: three lines at most
                Assert.LessOrEqual(needed + 145f, RaidPanelLayout.TextRoom(room.y, false, panel), map.Id + " locked");
            }
        }

        [Test]
        public void Snap_NeverCutsALine()
        {
            var breaks = new[] { 35f, 70f, 105f, 151f, 189f };
            Assert.AreEqual(189f, RaidPanelLayout.Snap(400f, breaks), "all of it fits");
            Assert.AreEqual(105f, RaidPanelLayout.Snap(150f, breaks));
            Assert.AreEqual(151f, RaidPanelLayout.Snap(151f, breaks));
            Assert.AreEqual(0f, RaidPanelLayout.Snap(20f, breaks));
        }
    }
}
