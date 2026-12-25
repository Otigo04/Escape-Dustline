using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Profile;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // The snowstorm over the time since it was called: a warning, it closes in, stays, and clears up slowly.
    public static class WhiteoutMath
    {
        public const float Warn = 5f, Rise = 6f, Hold = 60f, Clear = 8f;
        public const float Seconds = Warn + Rise + Hold + Clear;
        // how far enemies still see in the middle of it
        public const float Sight = 0.4f;

        // 0..1: how thick the snow is
        public static float Snow(float t) => t < Warn + Rise + Hold ? Mathf.Clamp01((t - Warn) / Rise) : Mathf.Clamp01(1f - (t - Warn - Rise - Hold) / Clear);

        public static float SightAt(float snow) => Mathf.Lerp(1f, Sight, snow);
    }

    // The whiteout: white haze over the picture (the sheet of the dust storm in another colour), flakes across the wind,
    // a pale sky. Nobody sees far, and every footprint is gone after a moment. Made by ForestDirector.
    [DefaultExecutionOrder(510)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Whiteout : MonoBehaviour
    {
        const float PrintSeconds = 3f;
        const float SkyEvery = 0.2f, WindSpeed = 9f;
        const int Flakes = 90;
        static readonly Vector2 Wind = new Vector2(0.86f, 0.51f);
        static readonly int NoiseId = Shader.PropertyToID("_Noise"), LightId = Shader.PropertyToID("_Light"), DarkId = Shader.PropertyToID("_Dark");
        static readonly int ShapeId = Shader.PropertyToID("_Shape"), WindId = Shader.PropertyToID("_Wind"), ViewId = Shader.PropertyToID("_View"), HeroId = Shader.PropertyToID("_Hero");
        static readonly Color Lit = new Color(0.93f, 0.96f, 1f), Shade = new Color(0.62f, 0.7f, 0.8f);

        Material material;
        Texture2D noise;
        MeshRenderer sheet;
        ParticleSystem flakes;
        Camera eye;
        System.Func<SkyState, SkyState> inner, mine;
        System.Func<float> sight;
        float t, snow, skySnow, nextSky, nextGust, drift;
        bool blows;

        public bool Running { get; private set; }
        public float Snow => Running ? snow : 0f;

        public void Begin()
        {
            if (Running)
                return;
            Running = enabled = true;
            t = snow = skySnow = drift = 0f;
            blows = false;
            Build();
            inner = MapSky.Modifier;
            mine ??= Tint;
            MapSky.Modifier = mine;
            sight ??= SightNow;
            RangedEnemy.SightScale = sight;
            ForestSounds.PlayFlat("whiteout_wind", 0.6f);
        }

        float SightNow() => WhiteoutMath.SightAt(Snow);

        // Everything back as it was.
        public void End()
        {
            if (!Running)
                return;
            Running = enabled = false;
            snow = 0f;
            if (RangedEnemy.SightScale == sight)
                RangedEnemy.SightScale = () => 1f;
            SnowTracks.Current?.Blow(0f);
            if (sheet != null)
                sheet.enabled = false;
            Emit(0f);
            // somebody may have put a new sky over ours, then ours only passes the light on
            if (MapSky.Modifier == mine)
                MapSky.Modifier = inner;
            if (DayNightCycle.Instance != null)
                DayNightCycle.Instance.Refresh();
        }

        void OnDestroy()
        {
            // the map may have taken its own sky away already, so it is not put back
            if (Running && MapSky.Modifier == mine)
                MapSky.Modifier = null;
            End();
            Destroy(material);
            Destroy(noise);
        }

        SkyState Tint(SkyState s)
        {
            if (inner != null)
                s = inner(s);
            if (snow <= 0f)
                return s;
            SkyState storm = s;
            storm.SunColor = Color.Lerp(s.SunColor, new Color(0.82f, 0.88f, 1f), 0.7f);
            storm.SunIntensity = s.SunIntensity * 0.55f;
            storm.ShadowStrength = s.ShadowStrength * 0.25f;
            storm.AmbientSky = s.AmbientSky * new Color(1.08f, 1.12f, 1.18f);
            storm.AmbientEquator = s.AmbientEquator * new Color(1.08f, 1.12f, 1.18f);
            return SkyState.Lerp(s, storm, snow);
        }

        void Build()
        {
            if (sheet != null || flakes != null)
                return;
            HarvestContent content = HarvestContent.Load();
            Shader shader = content != null && content.dust != null ? content.dust.shader : Shader.Find("Dustline/HarvestDust");
            if (shader != null && shader.isSupported)
            {
                material = new Material(shader) { name = "Whiteout (runtime)" };
                noise = MakeNoise(64);
                material.SetTexture(NoiseId, noise);
                sheet = HazardParts.Quad(transform, "Snow Sheet", material);
                sheet.enabled = false;
            }
            FxAssets fx = FxAssets.Load();
            if (fx == null)
                return;
            flakes = AmbientParticles.Create(transform, "Flakes", Vector3.zero, 0f, 1.1f, 0.6f, 0.2f, new Color(1f, 1f, 1f, 0.85f), new Vector3(24f, 4f, 24f), fx.smoke, Wind * WindSpeed);
            ParticleSystem.MainModule main = flakes.main;
            main.prewarm = false;
            main.maxParticles = Flakes;
            ParticleSystem.VelocityOverLifetimeModule velocity = flakes.velocityOverLifetime;
            velocity.x = new ParticleSystem.MinMaxCurve(Wind.x * 8f, Wind.x * 13f);
            velocity.y = new ParticleSystem.MinMaxCurve(-2.5f, -0.5f);
            velocity.z = new ParticleSystem.MinMaxCurve(Wind.y * 8f, Wind.y * 13f);
        }

        // Soft values on a wrapped grid, two sizes of them.
        internal static Texture2D MakeNoise(int size)
        {
            var random = new System.Random(20261);
            var pixels = new Color32[size * size];
            var sum = new float[size * size];
            for (int cells = 6; cells <= 12; cells *= 2)
            {
                var values = new float[cells * cells];
                for (int i = 0; i < values.Length; i++)
                    values[i] = (float)random.NextDouble() * (cells == 6 ? 0.65f : 0.35f);
                for (int i = 0; i < sum.Length; i++)
                {
                    float x = i % size * cells / (float)size, y = i / size * cells / (float)size;
                    int x0 = (int)x, y0 = (int)y, x1 = (x0 + 1) % cells, y1 = (y0 + 1) % cells;
                    float a = Mathf.SmoothStep(0f, 1f, x - x0), b = Mathf.SmoothStep(0f, 1f, y - y0);
                    sum[i] += Mathf.Lerp(Mathf.Lerp(values[y0 * cells + x0], values[y0 * cells + x1], a), Mathf.Lerp(values[y1 * cells + x0], values[y1 * cells + x1], a), b);
                }
            }
            for (int i = 0; i < pixels.Length; i++)
            {
                byte v = (byte)(255f * Mathf.Clamp01(sum[i]));
                pixels[i] = new Color32(v, v, v, 255);
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { name = "Whiteout Noise", wrapMode = TextureWrapMode.Repeat };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        void LateUpdate()
        {
            if (!Running)
                return;
            t += Time.deltaTime;
            if (t >= WhiteoutMath.Seconds)
            {
                End();
                return;
            }
            snow = WhiteoutMath.Snow(t);
            if (!blows && snow > 0.5f)
            {
                blows = true;
                SnowTracks.Current?.Blow(PrintSeconds);
            }
            if (eye == null)
                eye = Camera.main;
            RaidManager manager = RaidManager.Instance;
            Vector3 hero = manager != null && manager.Player != null ? manager.Player.transform.position : Vector3.zero;

            Emit(snow * 80f * GraphicsApplier.Knobs.ParticleDensity);
            if (flakes != null)
                flakes.transform.position = hero + new Vector3(-Wind.x * 5f, 3f, -Wind.y * 5f);
            if (Time.time >= nextGust)
            {
                nextGust = Time.time + 4f;
                ForestSounds.PlayFlat("whiteout_wind", 0.35f + 0.5f * snow);
            }
            // listeners of the sky do real work, so in steps
            if (Time.time >= nextSky && Mathf.Abs(snow - skySnow) > 0.02f)
            {
                nextSky = Time.time + SkyEvery;
                skySnow = snow;
                if (DayNightCycle.Instance != null)
                    DayNightCycle.Instance.Refresh();
            }
            ShowSheet(hero);
        }

        void ShowSheet(Vector3 hero)
        {
            if (sheet == null || eye == null)
                return;
            sheet.enabled = snow > 0f;
            Transform view = eye.transform;
            float high = eye.orthographicSize * 2.1f;
            sheet.transform.SetPositionAndRotation(view.position + view.forward * (eye.nearClipPlane + 0.3f), view.rotation);
            sheet.transform.localScale = new Vector3(high * eye.aspect, high, 1f);
            drift += Time.deltaTime * WindSpeed * 0.6f;
            // the front is far past the map: it is everywhere at once
            material.SetVector(ShapeId, new Vector4(7f, 1000f, snow * 0.92f, drift));
            material.SetVector(WindId, new Vector4(Wind.x, Wind.y, 0f, 0f));
            material.SetVector(ViewId, view.forward);
            material.SetVector(HeroId, new Vector4(hero.x, hero.z, 4.5f, 11f));
            // as bright as the light of the hour
            Color light = RenderSettings.ambientSkyColor.linear * 1.3f;
            Light sun = RenderSettings.sun;
            if (sun != null)
                light += sun.color.linear * (sun.intensity * 0.4f);
            float bright = Mathf.Clamp(light.maxColorComponent, 0.14f, 1f);
            material.SetColor(LightId, Lit * bright);
            material.SetColor(DarkId, Shade * bright);
        }

        void Emit(float rate)
        {
            if (flakes == null)
                return;
            ParticleSystem.EmissionModule emission = flakes.emission;
            emission.rateOverTime = rate;
        }
    }
}
