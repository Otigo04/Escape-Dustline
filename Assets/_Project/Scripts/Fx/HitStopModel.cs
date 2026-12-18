using UnityEngine;

namespace Dustline.Fx
{
    // Decides when the game freezes for a split second on a hit (and when it must not). Only the numbers: the host sets the
    // time scale. A pause by a menu (time scale 0) or an already running slow motion is never touched.
    public sealed class HitStopModel
    {
        public const float FrozenScale = 0.04f;

        public float Remaining { get; private set; }
        public bool Active { get; private set; }

        // The time scale a pause has to go back to: never the frozen one, which nobody would release anymore.
        public static float AfterPause(float scaleBeforePause) =>
            Mathf.Approximately(scaleBeforePause, FrozenScale) ? 1f : scaleBeforePause;

        // True if a new stop begins now (the caller sets the time scale), false if it was merged or refused.
        public bool Request(float seconds, float currentTimeScale)
        {
            if (seconds <= 0f)
                return false;

            if (Active)
            {
                Remaining = Mathf.Max(Remaining, seconds);
                return false;
            }

            if (currentTimeScale < 0.99f)
                return false;

            Active = true;
            Remaining = seconds;
            return true;
        }

        // Counts down in real time. Returns true on the frame the stop ends.
        public bool Tick(float unscaledDt)
        {
            if (!Active)
                return false;

            Remaining -= unscaledDt;
            if (Remaining > 0f)
                return false;

            Active = false;
            Remaining = 0f;
            return true;
        }
    }
}
