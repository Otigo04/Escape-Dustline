using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dustline.CameraRig
{
    // Two fingers that change the view size, next to the touch sticks: only fingers that come down together, close to each
    // other and not on a stick or button count, so two thumbs on the sticks never zoom. The mouse wheel does the same.
    public sealed class PinchZoom
    {
        // the second finger follows the first within this time
        public const float Together = 0.35f;
        // farther apart than this share of the screen width it is two thumbs
        public const float Widest = 0.45f;
        const float WheelStep = 0.1f;

        // True for a screen position (origin bottom left) that belongs to a stick, a button or a window.
        public Func<Vector2, bool> Blocked { get; set; }

        // From the start of a pinch until the last finger is up. The sticks have to let go meanwhile.
        public bool Active { get; private set; }

        bool decided, pinching;
        float lastDistance;

        public static bool IsPinch(Vector2 firstStart, Vector2 secondStart, double timeBetween, float screenWidth) =>
            Math.Abs(timeBetween) <= Together && Vector2.Distance(firstStart, secondStart) <= screenWidth * Widest;

        // How much larger the view gets this frame, 1 = unchanged.
        public float Read()
        {
            Touchscreen screen = Touchscreen.current;
            int count = 0;
            Vector2 a = default, b = default, startA = default, startB = default;
            double timeA = 0, timeB = 0;
            if (screen != null)
                foreach (var touch in screen.touches)
                {
                    if (!touch.press.isPressed)
                        continue;
                    if (count == 0)
                    {
                        a = touch.position.ReadValue();
                        startA = touch.startPosition.ReadValue();
                        timeA = touch.startTime.ReadValue();
                    }
                    else if (count == 1)
                    {
                        b = touch.position.ReadValue();
                        startB = touch.startPosition.ReadValue();
                        timeB = touch.startTime.ReadValue();
                    }
                    count++;
                }

            if (count == 0)
                Active = false;
            if (count != 2)
            {
                decided = pinching = false;
                return count == 0 ? Wheel() : 1f;
            }

            float distance = Mathf.Max(1f, Vector2.Distance(a, b));
            if (!decided)
            {
                decided = true;
                pinching = IsPinch(startA, startB, timeB - timeA, Screen.width) && !IsBlocked(startA) && !IsBlocked(startB);
                Active |= pinching;
                lastDistance = distance;
            }
            if (!pinching)
                return 1f;

            float factor = lastDistance / distance;
            lastDistance = distance;
            return factor;
        }

        float Wheel()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
                return 1f;
            float scroll = mouse.scroll.ReadValue().y;
            return Mathf.Abs(scroll) < 0.01f || IsBlocked(mouse.position.ReadValue()) ? 1f : 1f - Mathf.Sign(scroll) * WheelStep;
        }

        bool IsBlocked(Vector2 at) => Blocked != null && Blocked(at);
    }

    // How close and how far the raid can be seen: half the height of the view in meters. A scope on the weapon lets the
    // player zoom out farther (GearModifiers.View).
    public static class RaidView
    {
        public const float Closest = 4.2f, Normal = 5.4f, Farthest = 6.6f;

        public static float Limit(float scope) => Farthest * (1f + Mathf.Max(0f, scope));

        public static float Clamp(float size, float scope) => Mathf.Clamp(size, Closest, Limit(scope));

        // The camera steps back when the view is wide, so trees and roofs at the lower edge are not cut open.
        public static float StepBack(float size) => Mathf.Max(0f, size - Normal) * 0.5f;
    }
}
