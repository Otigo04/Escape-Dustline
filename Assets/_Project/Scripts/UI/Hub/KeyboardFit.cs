using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The keyboard of a phone covers the lower 55 to 60 percent of the screen in landscape. While a text field is typed
    // into, everything above it that is not needed steps out of the way, so the field and its button stand in the upper
    // 40 percent. Text goes right into the field, without the text box of the system above the keyboard.
    public static class KeyboardFit
    {
        // Set in the editor to see the layout of a phone without one.
        public static bool TestKeyboard;

        public static bool OnScreen => Application.isMobilePlatform || TestKeyboard;

        // Tapping the button beside the field takes the focus away first: things only come back when that tap is long over.
        const long BackAfterMs = 700;

        // hidden: what stands above the field and can go while typing.
        public static void Attach(TextField field, params VisualElement[] hidden)
        {
            field.hideMobileInput = true;
            if (!OnScreen)
                return;

            IVisualElementScheduledItem back = null;
            field.RegisterCallback<FocusInEvent>(e =>
            {
                back?.Pause();
                Hide(hidden, true);
            });
            field.RegisterCallback<FocusOutEvent>(e =>
            {
                back?.Pause();
                back = field.schedule.Execute(() => Hide(hidden, false)).StartingIn(BackAfterMs);
            });
        }

        // Takes elements out of the layout or puts them back. Not with the display style: that one belongs to whoever shows
        // and hides the element otherwise (ModalHost.ShowSpeech).
        public static void Hide(VisualElement[] elements, bool hide)
        {
            foreach (VisualElement element in elements)
            {
                if (element == null)
                    continue;
                element.style.position = hide ? Position.Absolute : new StyleEnum<Position>(StyleKeyword.Null);
                element.style.visibility = hide ? Visibility.Hidden : new StyleEnum<Visibility>(StyleKeyword.Null);
            }
        }

        // The window an element is in (a class of ModalHost: "modal-layer", "window"), null outside of one.
        public static VisualElement Parent(VisualElement element, string className)
        {
            for (VisualElement e = element; e != null; e = e.parent)
                if (e.ClassListContains(className))
                    return e;
            return null;
        }
    }
}
