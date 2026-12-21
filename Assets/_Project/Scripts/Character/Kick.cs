using UnityEngine;

namespace Dustline.Characters
{
    // A short push that rises softly and settles without swinging (critically damped spring): weapon recoil, hit flinch.
    // One Punch() peaks at about 1 after 1 / Stiffness seconds.
    public struct Kick
    {
        const float LongestStep = 1f / 480f;
        const float Highest = 1.25f;

        readonly float stiffness;
        float velocity;

        public Kick(float stiffness)
        {
            this.stiffness = stiffness;
            velocity = 0f;
            Value = 0f;
        }

        public float Value { get; private set; }

        public void Punch() => velocity = Mathf.Max(velocity, 0f) + stiffness * 2.7183f;

        public void Step(float dt)
        {
            dt = Mathf.Min(dt, 0.25f);
            while (dt > 0f)
            {
                float step = Mathf.Min(dt, LongestStep);
                dt -= step;
                velocity -= (stiffness * stiffness * Value + 2f * stiffness * velocity) * step;
                Value += velocity * step;
                if (Value > Highest)
                {
                    Value = Highest;
                    velocity = Mathf.Min(velocity, 0f);
                }
            }

            if (Mathf.Abs(Value) < 0.0005f && Mathf.Abs(velocity) < 0.01f)
                Value = velocity = 0f;
        }
    }
}
