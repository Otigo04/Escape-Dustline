using UnityEngine;

namespace Dustline.UI
{
    // In a fight the buttons SEARCH, the door hint and the quest action stay away: they stand over the ground south of the
    // player and hide the enemies there. They come back a moment after the last own shot and the last bullet taken.
    // Pure rule, ContainerInteraction feeds it. An enemy who only shoots past does not count, otherwise nobody could
    // search a crate from cover.
    public sealed class FightPause
    {
        public const float Seconds = 1.25f;

        float until = float.NegativeInfinity;
        // of whoever fought last, for what lies outside the raid screen
        static float last = float.NegativeInfinity;

        // the player aims, shoots or takes a bullet at this moment
        public void Note(float now)
        {
            until = Mathf.Max(until, now + Seconds);
            last = now;
        }

        // No fight for this long. Before the last one: the clock began again (fast enter play mode keeps statics).
        public static bool Quiet(float now, float seconds) => now < last || now - last >= seconds;

        public bool Active(float now) => now < until;
    }
}
