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

        // the player aims, shoots or takes a bullet at this moment
        public void Note(float now) => until = Mathf.Max(until, now + Seconds);

        public bool Active(float now) => now < until;
    }
}
