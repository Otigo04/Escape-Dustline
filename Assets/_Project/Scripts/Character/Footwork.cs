using UnityEngine;

namespace Dustline.Characters
{
    // Where the hips and feet point while the upper body looks somewhere else (twin-stick aiming).
    // Moving: the hips turn to the direction of travel, up to MaxTwist to the side; further round the gait runs backwards.
    // Standing: the feet stay planted while the body turns, and catch up with small steps when the twist gets too big.
    public struct Footwork
    {
        public const float MaxTwist = 80f;
        // Beyond this angle between view and travel the gait runs backwards, and forwards again below the second one.
        const float BackwardsFrom = 105f, ForwardsBelow = 75f;
        const float MovingSpeed = 0.25f;
        const float PlantedTwist = 50f, RelaxTwist = 14f, RelaxAfter = 0.6f;
        const float StepTurnSpeed = 300f;

        float feetYaw;
        float standing;
        bool started;

        // Degrees the hips are turned against the body (positive = clockwise from above).
        public float HipYaw { get; private set; }
        public bool Backwards { get; private set; }
        // Turning on the spot: the feet are catching up.
        public bool Stepping { get; private set; }

        // velocity: world, on the ground plane. yaw: where the body looks (degrees).
        public void Tick(float dt, float yaw, Vector3 velocity)
        {
            if (!started)
            {
                started = true;
                feetYaw = yaw;
            }

            if (velocity.magnitude > MovingSpeed)
            {
                float travel = Mathf.DeltaAngle(yaw, Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg);
                if (Backwards ? Mathf.Abs(travel) < ForwardsBelow : Mathf.Abs(travel) > BackwardsFrom)
                    Backwards = !Backwards;
                float want = Mathf.Clamp(Backwards ? Mathf.DeltaAngle(180f, travel) : travel, -MaxTwist, MaxTwist);
                HipYaw = Mathf.Lerp(HipYaw, want, 1f - Mathf.Exp(-dt * 14f));
                feetYaw = yaw + HipYaw;
                standing = 0f;
                Stepping = false;
                return;
            }

            Backwards = false;
            standing += dt;
            float twist = Mathf.DeltaAngle(yaw, feetYaw);
            if (Mathf.Abs(twist) > PlantedTwist || standing > RelaxAfter && Mathf.Abs(twist) > RelaxTwist)
                Stepping = true;
            if (Stepping)
            {
                twist = Mathf.MoveTowards(twist, 0f, StepTurnSpeed * dt);
                if (Mathf.Abs(twist) < 0.5f)
                    Stepping = false;
            }

            HipYaw = Mathf.Clamp(twist, -MaxTwist, MaxTwist);
            feetYaw = yaw + HipYaw;
        }

        // The feet follow the body at once (menus turn the character like on a turntable).
        public void Plant(float yaw)
        {
            started = true;
            feetYaw = yaw;
            HipYaw = 0f;
            standing = 0f;
            Backwards = Stepping = false;
        }
    }
}
