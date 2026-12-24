using System.IO;
using System.Text.RegularExpressions;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.Tests
{
    public class ScrollLookTests
    {
        [Test]
        public void Thumb_StaysOnTheTrack_AndIsNeverTooSmall()
        {
            foreach (float all in new[] { 600f, 1000f, 40000f })
                foreach (float part in new[] { 0f, 0.3f, 1f })
                {
                    (float size, float top) = ScrollLook.Thumb(500f, all, part * (all - 500f), 500f);
                    Assert.GreaterOrEqual(size * 500f, 43.9f);
                    Assert.AreEqual(part * (1f - size), top, 0.0001f);
                    Assert.LessOrEqual(top + size, 1.0001f);
                }
        }

        [Test]
        public void Edges_AreClear_WhereNothingIsHidden()
        {
            Assert.AreEqual((0f, 0f), ScrollLook.Edges(500f, 400f, 0f), "everything fits");
            Assert.AreEqual((0f, 1f), ScrollLook.Edges(500f, 900f, 0f), "at the top");
            Assert.AreEqual((1f, 0f), ScrollLook.Edges(500f, 900f, 400f), "at the end");
        }

        [Test]
        public void Apply_HidesTheOldBars_AndAddsOneThumb()
        {
            var view = new ScrollView(ScrollViewMode.Vertical);
            DragScroll.Enable(view);
            ScrollLook.Apply(view);
            Assert.AreEqual(ScrollerVisibility.Hidden, view.verticalScrollerVisibility);
            Assert.AreEqual(ScrollerVisibility.Hidden, view.horizontalScrollerVisibility);
            Assert.AreEqual(1, view.Query(className: "soft-bar").ToList().Count, "asked for twice, added once");
            Assert.AreEqual(0, view.childCount, "not part of the content");
        }

        // A list with the bars of UI Toolkit is what looked ugly: nobody creates one without the shared look.
        [Test]
        public void EveryScrollView_GetsTheLook()
        {
            foreach (string file in Directory.GetFiles(Path.Combine(Application.dataPath, "_Project/Scripts"), "*.cs", SearchOption.AllDirectories))
            {
                string code = File.ReadAllText(file);
                int made = Regex.Matches(code, @"new ScrollView\(").Count;
                int styled = Regex.Matches(code, @"(DragScroll\.Enable|ScrollLook\.Apply|(?<!void )\bEnable)\(").Count;
                Assert.GreaterOrEqual(styled, made, Path.GetFileName(file));
            }
        }
    }
}
