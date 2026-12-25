using Dustline.Save;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Dustline.Tests
{
    // Typing on a phone: what stands above the text field makes room for it.
    public class KeyboardFitTests
    {
        [TearDown]
        public void TearDown() => KeyboardFit.TestKeyboard = false;

        [Test]
        public void Hide_TakesThingsOutOfTheLayout_AndLeavesTheirDisplayAlone()
        {
            var speech = new VisualElement();
            speech.style.display = DisplayStyle.Flex;
            KeyboardFit.Hide(new[] { speech, null }, true);
            Assert.AreEqual(Position.Absolute, speech.style.position.value);
            Assert.AreEqual(Visibility.Hidden, speech.style.visibility.value);
            KeyboardFit.Hide(new[] { speech, null }, false);
            Assert.AreEqual(StyleKeyword.Null, speech.style.position.keyword);
            Assert.AreEqual(StyleKeyword.Null, speech.style.visibility.keyword);
            Assert.AreEqual(DisplayStyle.Flex, speech.style.display.value);
        }

        [Test]
        public void NameDialog_StandsAtTheTop_WithTheButtonBesideTheField()
        {
            KeyboardFit.TestKeyboard = true;
            var root = new VisualElement();
            var modal = new ModalHost(root, new HubContext { State = new GameState(0, 0), Toast = _ => { } });
            modal.Open(new NameWindow());
            var field = root.Q<TextField>("player-name");
            Assert.AreEqual(Justify.FlexStart, root.Q(className: "modal-layer").style.justifyContent.value);
            Assert.AreSame(field.parent, root.Q<Button>("name-confirm").parent);
            Assert.IsTrue(field.hideMobileInput);
            Assert.AreSame(root.Q(className: "window"), KeyboardFit.Parent(field, "window"));
        }
    }
}
