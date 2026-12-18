using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Safety net against dead input: an element that captured the pointer and never got the release would swallow every
    // later click. Once nothing has been pressed for a few frames, any capture that is left over is released.
    public static class PointerGuard
    {
        const int QuietFrames = 3;
        // the mouse and the first fingers
        const int Pointers = 12;

        static int quiet;
        static int lastFrame = -1;

        public static void Tick(IPanel panel)
        {
            if (panel == null)
                return;

            if (lastFrame != UnityEngine.Time.frameCount)
            {
                lastFrame = UnityEngine.Time.frameCount;
                quiet = Pressed ? 0 : quiet + 1;
            }

            if (quiet < QuietFrames)
                return;

            for (int id = 0; id < Pointers; id++)
                if (panel.GetCapturingElement(id) != null)
                    panel.ReleasePointer(id);
        }

        static bool Pressed
        {
            get
            {
                Mouse mouse = Mouse.current;
                if (mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed))
                    return true;

                Touchscreen touch = Touchscreen.current;
                if (touch != null)
                    foreach (var finger in touch.touches)
                        if (finger.press.isPressed)
                            return true;

                return Pen.current != null && Pen.current.tip.isPressed;
            }
        }
    }
}
