using UnityEngine;

namespace Dustline.UI
{
    // The room windows keep free at the screen edges. The safe area of an iPhone in landscape leaves out the width of the
    // Dynamic Island on both sides, although it is only on one: a window may use most of the other side.
    public struct ScreenInsets
    {
        public float Left, Right, Top, Bottom;

        // Of a full inset without a cutout (rounded corners, home bar) this much stays free.
        public const float SoftShare = 0.5f;

        // Set in the editor to see a phone's safe area (screen pixels); null: the real one.
        public static Rect? TestArea;

        public static Rect SafeArea => TestArea ?? Screen.safeArea;

        // Set in the editor to see a phone turned to one side; null: the real orientation.
        public static ScreenOrientation? TestOrientation;

        // Of this screen, in screen pixels.
        public static ScreenInsets Current() =>
            ForWindows(SafeArea, Screen.width, Screen.height, TestOrientation ?? Screen.orientation);

        // In screen pixels.
        public static ScreenInsets ForWindows(Rect safe, float width, float height, ScreenOrientation orientation)
        {
            float left = Mathf.Max(0f, safe.xMin), right = Mathf.Max(0f, width - safe.xMax);
            // equal on both sides: the cutout is on one of them, the orientation tells which
            if (left > 0f && Mathf.Abs(left - right) < 1f)
            {
                if (orientation == ScreenOrientation.LandscapeLeft)
                    right *= SoftShare;
                else if (orientation == ScreenOrientation.LandscapeRight)
                    left *= SoftShare;
            }

            return new ScreenInsets
            {
                Left = left,
                Right = right,
                Top = Mathf.Max(0f, height - safe.yMax),
                Bottom = Mathf.Max(0f, safe.yMin) * SoftShare
            };
        }
    }
}
