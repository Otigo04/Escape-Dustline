using UnityEngine;

namespace Dustline.Raid
{
    public enum NightGlowKind
    {
        Loot,
        Container,
        Enemy
    }

    // When lamps and fire lights are on.
    public static class NightLights
    {
        public const float Threshold = 0.5f;

        public static bool On(float darkness) => darkness >= Threshold;
    }

    // How far enemies see the player at night: farther with the flashlight on, shorter without it. 1 by day.
    public static class NightSight
    {
        public const float WithLamp = 1.5f;
        public const float WithoutLamp = 0.7f;

        public static float Scale(float darkness, bool flashlightOn) =>
            Mathf.Lerp(1f, flashlightOn ? WithLamp : WithoutLamp, Mathf.Clamp01(darkness));
    }

    // How strongly things glow at night, at full darkness: loot most, then containers, enemies least.
    public static class NightGlowStrength
    {
        public const float Loot = 0.6f;
        public const float Container = 0.3f;
        public const float Enemy = 0.3f;

        public static float For(NightGlowKind kind, float darkness)
        {
            float full = kind == NightGlowKind.Loot ? Loot : kind == NightGlowKind.Container ? Container : Enemy;
            return full * Mathf.Clamp01(darkness);
        }
    }
}
