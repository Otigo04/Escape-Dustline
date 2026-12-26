using UnityEngine;

namespace Dustline.Combat
{
    // The white of a flashbang in the player's eyes, as plain C#. One soft rise and one long fade, never a flicker: while one
    // glare is on the screen, and for a while after, the next one cannot make it brighter again.
    public sealed class GlareModel
    {
        public const float RiseSeconds = 0.12f;
        public const float HoldSeconds = 0.35f;
        public const float FadeSeconds = 1.6f;
        // never quite white: the fight stays visible behind it, and much less with "Screen shake" switched off
        public const float Peak = 0.72f;
        public const float GentlePeak = 0.3f;
        public const float Pause = 3f;
        // too little to be worth a glare
        public const float Least = 0.08f;

        float start = float.NegativeInfinity;
        float peak;

        // strength 0 (nothing) to 1 (looked right into it). False if it does not show.
        public bool Trigger(float now, float strength, bool gentle)
        {
            if (strength < Least || now < start + Pause)
                return false;
            start = now;
            peak = (gentle ? GentlePeak : Peak) * Mathf.Clamp01(strength);
            return true;
        }

        public float Alpha(float now)
        {
            float age = now - start;
            if (age < 0f || age >= RiseSeconds + HoldSeconds + FadeSeconds)
                return 0f;
            if (age < RiseSeconds)
                return peak * age / RiseSeconds;
            float fade = Mathf.Clamp01((age - RiseSeconds - HoldSeconds) / FadeSeconds);
            return peak * (1f - fade) * (1f - fade);
        }

        // How hard it hits the eyes: the closer the brighter, and half of it from behind.
        public static float Strength(float distance, float radius, float facing)
        {
            if (radius <= 0f || distance >= radius)
                return 0f;
            float near = 1f - Mathf.Clamp01(distance / radius);
            return Mathf.Lerp(0.35f, 1f, near) * Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(facing * 0.5f + 0.5f));
        }
    }

    // The one glare of the player on this phone; the raid HUD draws it (RaidHud), the flashbang sets it off.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class PlayerGlare
    {
        static GlareModel model = new GlareModel();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => model = new GlareModel();

        public static float Alpha => model.Alpha(Time.unscaledTime);

        public static void Flash(Vector3 at, float radius, Health player)
        {
            // the eyes of a friend are on another device
            if (player == null || player.IsDead || player.Elsewhere != null || Blast.Shielded(at, player))
                return;
            Vector3 to = at - player.transform.position;
            to.y = 0f;
            float facing = to.sqrMagnitude < 0.25f ? 1f : Vector3.Dot(player.transform.forward, to.normalized);
            model.Trigger(Time.unscaledTime, GlareModel.Strength(to.magnitude, radius, facing), Save.GameSession.Current is Save.GameState state && !state.Settings.screenShake);
        }
    }
}
