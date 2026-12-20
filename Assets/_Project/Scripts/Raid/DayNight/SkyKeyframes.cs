using UnityEngine;

namespace Dustline.Raid
{
    // Everything the time of day changes in a scene: the sun (or moon), the ambient light and two post-processing values.
    public struct SkyState
    {
        public Color SunColor;
        public float SunIntensity;
        // degrees above the horizon (the light's x rotation)
        public float SunPitch;
        public float ShadowStrength;
        public Color AmbientSky;
        public Color AmbientEquator;
        public Color AmbientGround;
        // absolute values for the ColorAdjustments and WhiteBalance overrides of "Scene Look Volume"; these only take
        // effect when that volume exists (not in the normal raid flow), so they are not tuned
        public float Exposure;
        public float Temperature;
        // 0 by day, 1 at full night: how dark it is, for everything that reacts to the night (lights, glow, enemy sight)
        public float Darkness;

        public static SkyState Lerp(SkyState a, SkyState b, float t) => new SkyState
        {
            SunColor = Color.Lerp(a.SunColor, b.SunColor, t),
            SunIntensity = Mathf.Lerp(a.SunIntensity, b.SunIntensity, t),
            SunPitch = Mathf.Lerp(a.SunPitch, b.SunPitch, t),
            ShadowStrength = Mathf.Lerp(a.ShadowStrength, b.ShadowStrength, t),
            AmbientSky = Color.Lerp(a.AmbientSky, b.AmbientSky, t),
            AmbientEquator = Color.Lerp(a.AmbientEquator, b.AmbientEquator, t),
            AmbientGround = Color.Lerp(a.AmbientGround, b.AmbientGround, t),
            Exposure = Mathf.Lerp(a.Exposure, b.Exposure, t),
            Temperature = Mathf.Lerp(a.Temperature, b.Temperature, t),
            Darkness = Mathf.Lerp(a.Darkness, b.Darkness, t)
        };
    }

    // The look of the day as a short table of keyframes, blended smoothly in between (and around midnight).
    // All values are starting points, tuned by eye in Play Mode.
    public static class SkyKeyframes
    {
        // The shadows always fall the same way (as SceneLook explains: cut-away rooms must not sit in the shadow of their
        // back walls). Only the sun's height changes, so only the shadow length does. Never below the horizon.
        public const float SunYaw = 100f;
        public const float MinSunPitch = 15f;

        // The day state is today's SceneLook look, so day raids look the way they do now.
        public static readonly SkyState Day = Make(
            new Color(1f, 0.86f, 0.66f), 1.5f, 50f, 1f,
            new Color(0.36f, 0.49f, 0.53f), new Color(0.31f, 0.35f, 0.33f), new Color(0.16f, 0.15f, 0.12f),
            -0.1f, 8f, 0f);

        public static readonly SkyState Night = Make(
            new Color(0.50f, 0.55f, 0.95f), 0.22f, 40f, 0.6f,
            new Color(0.065f, 0.075f, 0.145f), new Color(0.05f, 0.055f, 0.105f), new Color(0.025f, 0.025f, 0.045f),
            0.2f, -18f, 1f);

        public static readonly SkyState Dawn = Make(
            new Color(1f, 0.44f, 0.60f), 0.85f, 15f, 0.8f,
            new Color(0.64f, 0.34f, 0.70f), new Color(0.50f, 0.27f, 0.50f), new Color(0.20f, 0.11f, 0.18f),
            -0.1f, 12f, 0.5f);

        public static readonly SkyState Morning = Make(
            new Color(1f, 0.93f, 0.82f), 1.3f, 35f, 1f,
            new Color(0.34f, 0.46f, 0.52f), new Color(0.30f, 0.34f, 0.33f), new Color(0.15f, 0.14f, 0.12f),
            -0.1f, 9f, 0f);

        public static readonly SkyState Evening = Make(
            new Color(1f, 0.46f, 0.17f), 1.1f, 25f, 1f,
            new Color(0.68f, 0.28f, 0.38f), new Color(0.56f, 0.22f, 0.24f), new Color(0.24f, 0.10f, 0.08f),
            -0.1f, 14f, 0.2f);

        public static readonly SkyState Dusk = Make(
            new Color(0.68f, 0.25f, 0.70f), 0.65f, 20f, 0.8f,
            new Color(0.46f, 0.24f, 0.70f), new Color(0.34f, 0.17f, 0.50f), new Color(0.14f, 0.07f, 0.18f),
            -0.2f, 0f, 0.6f);

        // Ascending hours. Night comes first and last, so the table wraps around midnight on its own.
        public static readonly float[] KeyHours = { 4f, 5f, 7.5f, 13f, 19f, 20.5f, 22f };
        static readonly SkyState[] KeyStates = { Night, Dawn, Morning, Day, Evening, Dusk, Night };

        public static SkyState Evaluate(float hour)
        {
            hour = TimeOfDay.Wrap(hour);

            // last keyframe at or before this hour; before the first one, that is the last (22:00 of the day before)
            int previous = KeyHours.Length - 1;
            for (int i = 0; i < KeyHours.Length; i++)
            {
                if (KeyHours[i] > hour)
                    break;
                previous = i;
            }

            int next = (previous + 1) % KeyHours.Length;
            float from = KeyHours[previous];
            float to = KeyHours[next];
            if (to <= from)
                to += 24f;
            float now = hour < from ? hour + 24f : hour;

            float t = Mathf.Clamp01((now - from) / (to - from));
            t = t * t * (3f - 2f * t);
            return SkyState.Lerp(KeyStates[previous], KeyStates[next], t);
        }

        static SkyState Make(Color sun, float intensity, float pitch, float shadow, Color sky, Color equator, Color ground,
            float exposure, float temperature, float darkness) => new SkyState
        {
            SunColor = sun,
            SunIntensity = intensity,
            SunPitch = pitch,
            ShadowStrength = shadow,
            AmbientSky = sky,
            AmbientEquator = equator,
            AmbientGround = ground,
            Exposure = exposure,
            Temperature = temperature,
            Darkness = darkness
        };
    }
}
