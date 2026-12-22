using Dustline.UI;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Dustline.Tests
{
    public class UiKitDotTests
    {
        // A Button with children no longer measures its own text: the "Codex" tab shrank to a stub under its red dot.
        [Test]
        public void Dot_MovesTheTextIntoALabel()
        {
            Button tab = UiKit.Btn("Codex", () => { }, "tab");
            VisualElement dot = UiKit.AddDot(tab, "tab-dot");
            Assert.AreEqual(string.Empty, tab.text);
            Assert.AreEqual("Codex", tab.Q<Label>(className: "btn-label").text);
            Assert.AreSame(tab, dot.parent);
            Assert.AreEqual(PickingMode.Ignore, dot.pickingMode);
        }

        [Test]
        public void Dot_KeepsAButtonWithAnIconAsItIs()
        {
            var tab = new Button();
            tab.Add(new Label("Materials"));
            UiKit.AddDot(tab, "tab-dot");
            Assert.AreEqual(2, tab.childCount);
        }
    }
}
