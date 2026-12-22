using UnityEngine;

namespace Dustline.Raid
{
    // How a loose rock comes down: it tips for 0.8 s while the lane below turns red, falls over the edge and rolls on.
    public readonly struct RockRoll
    {
        public const float TipSeconds = 0.8f, FallSeconds = 0.75f, RollSeconds = 1.9f;
        public const float Seconds = TipSeconds + FallSeconds + RollSeconds;
        public const float Damage = 70f, BossDamage = 80f, Hits = 60f;
        // slower than this it hurts nobody
        const float HurtsUntil = 0.88f;

        readonly Vector3 from, impact, landing;

        public RockRoll(Vector3 from, Vector3 impact, Vector3 landing)
        {
            this.from = from;
            this.impact = impact;
            this.landing = landing;
        }

        // The foot of the rock after t seconds.
        public Vector3 At(float t)
        {
            t -= TipSeconds;
            if (t <= 0f)
                return from;
            if (t < FallSeconds)
            {
                float u = t / FallSeconds;
                Vector3 p = Vector3.Lerp(from, impact, u);
                p.y = Mathf.Lerp(from.y, impact.y, u * u);
                return p;
            }
            float roll = Mathf.Clamp01((t - FallSeconds) / RollSeconds);
            Vector3 at = Vector3.Lerp(impact, landing, 1f - (1f - roll) * (1f - roll));
            // two small hops
            at.y += 0.5f * (1f - roll) * Mathf.Abs(Mathf.Sin(Mathf.Min(1f, roll * 1.6f) * Mathf.PI * 2f));
            return at;
        }

        public static bool Hurts(float t) => t >= TipSeconds + FallSeconds * 0.8f && t < TipSeconds + FallSeconds + RollSeconds * HurtsUntil;
        public static bool Done(float t) => t >= Seconds;
    }
}
