using System;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // News of the server build a list anew. While a finger or the mouse is down that would take the button away before the
    // release, and the tap would do nothing. So the news wait until the press is over.
    public sealed class CalmRebuild
    {
        const long LookMs = 50;
        // looks without a press until it is safe: the release itself is still on its way to the button
        const int Quiet = 2;

        readonly Func<bool> pressed;
        IVisualElementScheduledItem waiting;
        int quiet;

        public CalmRebuild(Func<bool> pressed = null) => this.pressed = pressed ?? Pressed;

        static bool Pressed() => Pointer.current != null && Pointer.current.press.isPressed;

        // Several news during one press build only once. on: an element that lives as long as the window.
        public void Run(VisualElement on, Action build)
        {
            if (waiting == null && !pressed())
            {
                build();
                return;
            }
            if (waiting != null)
                return;
            quiet = 0;
            waiting = on.schedule.Execute(() =>
            {
                if (!Look())
                    return;
                Stop();
                build();
            }).Every(LookMs);
        }

        // Counted by itself so that a test needs no window.
        public bool Look()
        {
            quiet = pressed() ? 0 : quiet + 1;
            return quiet >= Quiet;
        }

        public void Stop()
        {
            waiting?.Pause();
            waiting = null;
        }
    }
}
