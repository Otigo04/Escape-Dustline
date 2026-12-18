using UnityEngine;

namespace Dustline.Fx
{
    // The numbers behind the camera shake: "trauma" (0..1) grows with every impact and fades out, the visible shake is
    // trauma squared, so small hits barely move and big ones hit hard. Kick is a short push along a direction (recoil),
    // punch a tiny zoom. All three decay on their own. No Unity objects, so the numbers are unit-tested.
    public sealed class ShakeModel
    {
        public const float TraumaDecayPerSecond = 1.6f;
        public const float KickDecayPerSecond = 14f;
        public const float PunchDecayPerSecond = 9f;

        public float Trauma { get; private set; }
        public Vector3 Kick { get; private set; }
        public float Punch { get; private set; }

        // The visible strength of the shake, 0..1.
        public float Intensity => Trauma * Trauma;

        public void AddTrauma(float amount) => Trauma = Mathf.Clamp01(Trauma + Mathf.Max(0f, amount));

        // Pushes the view along direction (world space, length = distance in meters). Stronger kicks replace weaker ones.
        public void AddKick(Vector3 push)
        {
            if (push.sqrMagnitude > Kick.sqrMagnitude)
                Kick = push;
        }

        // Zooms in a little (fraction of the view size, clamped to 0.1).
        public void AddPunch(float amount) => Punch = Mathf.Min(0.1f, Mathf.Max(Punch, amount));

        public void Tick(float dt)
        {
            Trauma = Mathf.Max(0f, Trauma - TraumaDecayPerSecond * dt);
            Kick *= Mathf.Exp(-KickDecayPerSecond * dt);
            if (Kick.sqrMagnitude < 0.00001f)
                Kick = Vector3.zero;
            Punch *= Mathf.Exp(-PunchDecayPerSecond * dt);
            if (Punch < 0.0001f)
                Punch = 0f;
        }
    }
}
