using UnityEngine;

namespace Dustline.Hub
{
    // Tells a short tap from a drag: a press that is let go quickly without moving more than a few pixels is a tap.
    // Used by the camp stick (a tap there is a tap into the world: Mara, a stall, a building) and by the world tap on
    // the rest of the screen. Units are whatever the caller measures in (panel or screen pixels).
    public class TapGesture
    {
        // Longest press that still counts as a tap (seconds).
        public const float MaxSeconds = 0.25f;
        // How far the finger may wander and still tap (reference pixels of the camp UI).
        public const float DefaultSlop = 24f;

        readonly float slop;
        Vector2 start;
        float startTime;
        float travel;

        public TapGesture(float slop = DefaultSlop) => this.slop = slop;

        public bool Active { get; private set; }

        public Vector2 Start => start;

        public void Begin(Vector2 position, float time)
        {
            Active = true;
            start = position;
            startTime = time;
            travel = 0f;
        }

        public void Move(Vector2 position)
        {
            if (Active)
                travel = Mathf.Max(travel, (position - start).magnitude);
        }

        // True while the press can still end as a tap: not moved too far, not held too long.
        public bool CouldBeTap(float time) => Active && travel <= slop && time - startTime <= MaxSeconds;

        // Ends the press. True if it was a tap.
        public bool End(Vector2 position, float time)
        {
            Move(position);
            bool tap = CouldBeTap(time);
            Active = false;
            return tap;
        }

        public void Cancel() => Active = false;
    }
}
