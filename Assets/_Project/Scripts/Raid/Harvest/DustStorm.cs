using Dustline.Fx;
using Dustline.Profile;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // The dust storm: the wind rises, a bank of dust rolls over the map (HarvestDust, one quad before the camera), then
    // 45 seconds of haze in which nobody sees far, and a slow clearing. The light goes through MapSky, so the day/night
    // cycle keeps the last word and everything is as before afterwards.
    [DefaultExecutionOrder(510)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class DustStorm : MonoBehaviour
    {
        const float BankHeight = 9f;
        const float StormWind = 1.25f;
        const float SkyEvery = 0.2f;

        static readonly int NoiseId = Shader.PropertyToID("_Noise"), LightId = Shader.PropertyToID("_Light"), DarkId = Shader.PropertyToID("_Dark");
        static readonly int ShapeId = Shader.PropertyToID("_Shape"), WindId = Shader.PropertyToID("_Wind");
        static readonly int ViewId = Shader.PropertyToID("_View"), HeroId = Shader.PropertyToID("_Hero");
        static readonly Color Lit = new Color(0.9f, 0.69f, 0.42f), Shade = new Color(0.44f, 0.3f, 0.18f);

        Material material;
        Texture2D noise;
        MeshRenderer sheet;
        ParticleSystem grit;
        Camera eye;
        System.Func<SkyState, SkyState> inner, mine;
        float started, reached;
        float drift;
        float dust, skyDust = -1f, nextSky, nextGust;

        public bool Running { get; private set; }
        // How much of it is over the player, 0..1.
        public float Dust => Running ? dust : 0f;
        // The dust is over the map (not the warning before it).
        public bool OverMap => Running && Time.time - started > StormMath.WarnSeconds;

        public float Begin()
        {
            if (Running)
                return 0f;
            Running = true;
            enabled = true;
            started = Time.time;
            reached = float.PositiveInfinity;
            dust = drift = 0f;
            skyDust = -1f;
            Build();
            inner = MapSky.Modifier;
            mine = Tint;
            MapSky.Modifier = mine;
            Audio.Sfx.PlayFlat("storm_siren", 0.8f);
            return StormMath.Longest + 1f;
        }

        // Everything back as it was.
        public void End()
        {
            if (!Running)
                return;
            Running = false;
            enabled = false;
            dust = 0f;
            Wheat.WindStrength = Wheat.CalmWind;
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
            // the raid is over: the map may have taken its own sky away already, so it is not put back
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
            if (dust <= 0f)
                return s;
            SkyState storm = s;
            storm.SunColor = Color.Lerp(s.SunColor, new Color(1f, 0.62f, 0.32f), 0.7f);
            storm.SunIntensity = s.SunIntensity * 0.5f;
            storm.ShadowStrength = s.ShadowStrength * 0.25f;
            storm.AmbientSky = s.AmbientSky * new Color(1.15f, 0.92f, 0.68f);
            storm.AmbientEquator = s.AmbientEquator * new Color(1.15f, 0.92f, 0.68f);
            storm.AmbientGround = s.AmbientGround * new Color(1.1f, 0.92f, 0.7f);
            return SkyState.Lerp(s, storm, dust);
        }

        void Build()
        {
            if (sheet != null)
                return;
            HarvestContent content = HarvestContent.Load();
            Shader shader = content != null && content.dust != null ? content.dust.shader : Shader.Find("Dustline/HarvestDust");
            FxAssets fx = FxAssets.Load();
            if (shader != null && shader.isSupported)
            {
                material = content != null && content.dust != null ? new Material(content.dust) : new Material(shader);
                material.name = "Harvest Dust (runtime)";
                noise = MakeNoise(128);
                material.SetTexture(NoiseId, noise);
                sheet = HazardParts.Quad(transform, "Dust Sheet", material);
                sheet.enabled = false;
            }
            if (fx != null)
            {
                Vector2 wind = Wheat.WindDirection;
                grit = AmbientParticles.Create(transform, "Grit", Vector3.zero, 0f, 1.1f, 0.6f, 0.5f, new Color(0.86f, 0.68f, 0.42f, 0.5f), new Vector3(26f, 2.5f, 26f), fx.smoke, wind * 11f);
                ParticleSystem.MainModule main = grit.main;
                main.prewarm = false;
                main.maxParticles = 90;
                // the usual drift only spreads along x, the storm has one direction
                ParticleSystem.VelocityOverLifetimeModule velocity = grit.velocityOverLifetime;
                velocity.x = new ParticleSystem.MinMaxCurve(wind.x * 9f, wind.x * 14f);
                velocity.y = new ParticleSystem.MinMaxCurve(-0.3f, 0.6f);
                velocity.z = new ParticleSystem.MinMaxCurve(wind.y * 9f, wind.y * 14f);
            }
        }

        // Soft noise that repeats without a seam: three octaves of values on a wrapped grid.
        static Texture2D MakeNoise(int size)
        {
            var random = new System.Random(4711);
            var pixels = new Color32[size * size];
            var sum = new float[size * size];
            float weight = 0.55f;
            for (int cells = 6; cells <= 24; cells *= 2, weight *= 0.5f)
            {
                var values = new float[cells * cells];
                for (int i = 0; i < values.Length; i++)
                    values[i] = (float)random.NextDouble();
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float fx = x * cells / (float)size, fy = y * cells / (float)size;
                        int x0 = (int)fx, y0 = (int)fy, x1 = (x0 + 1) % cells, y1 = (y0 + 1) % cells;
                        float tx = Mathf.SmoothStep(0f, 1f, fx - x0), ty = Mathf.SmoothStep(0f, 1f, fy - y0);
                        sum[y * size + x] += weight * Mathf.Lerp(Mathf.Lerp(values[y0 * cells + x0], values[y0 * cells + x1], tx),
                            Mathf.Lerp(values[y1 * cells + x0], values[y1 * cells + x1], tx), ty);
                    }
            }
            for (int i = 0; i < pixels.Length; i++)
            {
                byte v = (byte)(255f * Mathf.Clamp01(sum[i] / 0.9625f));
                pixels[i] = new Color32(v, v, v, 255);
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { name = "Harvest Dust Noise", wrapMode = TextureWrapMode.Repeat };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        void LateUpdate()
        {
            if (!Running)
                return;
            float t = Time.time - started;
            if (eye == null)
                eye = Camera.main;
            RaidManager manager = RaidManager.Instance;
            Vector3 hero = manager != null && manager.Player != null ? manager.Player.transform.position : Vector3.zero;

            Vector2 wind = Wheat.WindDirection;
            float front = StormMath.Front(t);
            float over = front - (hero.x * wind.x + hero.z * wind.y);
            // whoever outruns it meets it at the edge of the map at the latest
            if (float.IsPositiveInfinity(reached) && (over > 0f || front >= StormMath.FrontTo))
                reached = t;
            float density = float.IsPositiveInfinity(reached) ? 1f : StormMath.Density(t, reached);
            dust = density * Mathf.Clamp01(over / 12f);
            if (density <= 0f)
            {
                End();
                return;
            }

            // the wind rises before the dust comes
            float rise = Mathf.Clamp01(t / StormMath.WarnSeconds) * 0.5f + 0.5f * Mathf.Clamp01((over + 10f) / 20f);
            Wheat.WindStrength = Mathf.Lerp(Wheat.CalmWind, StormWind, rise * density);
            Emit(dust * 60f * GraphicsApplier.Knobs.ParticleDensity);
            if (grit != null)
                grit.transform.position = hero + Vector3.up * 1.2f - new Vector3(wind.x, 0f, wind.y) * 5f;
            if (Time.time >= nextGust && over > -30f)
            {
                nextGust = Time.time + 4f;
                Audio.Sfx.PlayFlat("storm_gust", 0.4f + 0.6f * dust);
            }

            // listeners of the sky do real work, so in steps
            if (Time.time >= nextSky && Mathf.Abs(dust - skyDust) > 0.02f)
            {
                nextSky = Time.time + SkyEvery;
                skyDust = dust;
                if (DayNightCycle.Instance != null)
                    DayNightCycle.Instance.Refresh();
            }
            ShowSheet(t, front, density, hero, wind);
        }

        void ShowSheet(float t, float front, float density, Vector3 hero, Vector2 wind)
        {
            if (sheet == null || eye == null)
                return;
            sheet.enabled = t > StormMath.WarnSeconds;
            if (!sheet.enabled)
                return;
            Transform view = eye.transform;
            float high = eye.orthographicSize * 2.1f;
            sheet.transform.SetPositionAndRotation(view.position + view.forward * (eye.nearClipPlane + 0.3f), view.rotation);
            sheet.transform.localScale = new Vector3(high * eye.aspect, high, 1f);

            drift += Time.deltaTime * StormMath.FrontSpeed * 0.6f;
            material.SetVector(ShapeId, new Vector4(BankHeight, front, density, drift));
            material.SetVector(WindId, new Vector4(wind.x, wind.y, 0f, 0f));
            material.SetVector(ViewId, view.forward);
            material.SetVector(HeroId, new Vector4(hero.x, hero.z, 3.5f, 10f));
            // as bright as the light of the hour
            Color light = RenderSettings.ambientSkyColor.linear * 1.2f;
            Light sun = RenderSettings.sun;
            if (sun != null)
                light += sun.color.linear * (sun.intensity * 0.35f);
            float bright = Mathf.Clamp(light.maxColorComponent, 0.12f, 1f);
            material.SetColor(LightId, Lit * bright);
            material.SetColor(DarkId, Shade * bright);
        }

        void Emit(float rate)
        {
            if (grit == null)
                return;
            ParticleSystem.EmissionModule emission = grit.emission;
            emission.rateOverTime = rate;
        }
    }
}
