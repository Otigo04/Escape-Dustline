using System.Collections.Generic;
using Dustline.Audio;
using Dustline.Core;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Profile;
using Dustline.Save;
using Dustline.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Brings the weather of the region (GameState.Weather) into a raid: the light, rain or snow around the player with rings
    // on the ground, fog, lightning, and the sound of it. It lies over whatever the map or an event does with its own sky.
    // Created for every raid scene with a sky; the tutorial and the arena always have sun.
    [DefaultExecutionOrder(505)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class WeatherDirector : MonoBehaviour
    {
        // half of the area around the player that gets rain (the view is about 23 x 14 m)
        const float Reach = 14f, Fall = 17f, DropLife = 0.5f, FlakeFall = 2.6f, FlakeLife = 2.6f, BlizzardFall = 5.5f, BlizzardLife = 1.3f;
        const int MaxDrops = 480, MaxFlakes = 760, MaxRings = 40;
        const float TurnSeconds = 4f, SkyEvery = 0.12f, HousesEvery = 0.5f, HouseRange = 45f;
        // the level of the other background beds (MusicPlayer), and what is left of it under a roof
        const float SoundLevel = 1.6f, Indoors = 0.5f, IndoorsCut = 1400f, OpenCut = 21000f;
        static readonly Color Drop = new Color(0.78f, 0.86f, 0.96f, 0.8f), Flake = new Color(0.96f, 0.98f, 1f, 0.9f), Ring = new Color(0.8f, 0.88f, 0.95f, 0.45f);

        public static WeatherDirector Current { get; private set; }

        public WeatherKind Kind { get; private set; }
        public WeatherLook Look { get; private set; } = WeatherLook.Of(WeatherKind.Sunny);

        readonly List<BuildingCutaway> houses = new List<BuildingCutaway>(), near = new List<BuildingCutaway>();
        System.Func<SkyState, SkyState> sky;
        WeatherLook from, to;
        float turned = 1f, nextSky, nextHouses, dropDue, ringDue, flash, flashAt = float.NegativeInfinity, nextFlash, thunderAt = float.PositiveInfinity, thunderLoud;
        bool snows, roofed;
        ParticleSystem falling, rings;
        HazeSheet haze;
        AudioSource sound;
        AudioLowPassFilter muffle;
        float soundMix;
        string soundId;
        Camera eye;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Create(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Create(scene);

        static void Create(Scene scene)
        {
            if (Current != null || WeatherOf.Underground(scene.name) || FindAnyObjectByType<RaidManager>() == null)
                return;
            var go = new GameObject("Weather");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<WeatherDirector>();
        }

        // What this raid gets.
        static WeatherKind Wanted()
        {
            GameState state = GameSession.Current;
            if (state == null || RaidManager.Instance != null && RaidManager.Instance.TutorialRun || !state.TutorialDone || Cheats.ArenaSession.Active)
                return WeatherKind.Sunny;
            return (WeatherKind)state.Weather.kind;
        }

        void Awake()
        {
            Current = this;
            snows = WeatherOf.Snows(gameObject.scene.name);
            Kind = Wanted();
            Look = from = to = WeatherLook.Of(Kind, snows);
            MapSky.Weather = sky = Tint;
            Sight();
        }

        void Start()
        {
            houses.AddRange(FindObjectsByType<BuildingCutaway>());
            nextFlash = Time.time + Random.Range(5f, 12f);
            Sky();
        }

        void OnDestroy()
        {
            if (Current != this)
                return;
            Current = null;
            if (MapSky.Weather == sky)
                MapSky.Weather = null;
            RangedEnemy.Haze = float.PositiveInfinity;
            RangedEnemy.WeatherNotice = 1f;
            haze?.Destroy();
        }

        // Turns the weather of the running raid (Cheat Mode).
        public void Turn(WeatherKind kind)
        {
            Kind = kind;
            from = Look;
            to = WeatherLook.Of(kind, snows);
            turned = 0f;
        }

        void Sight()
        {
            RangedEnemy.Haze = Look.Haze > 0.3f ? Look.Sight : float.PositiveInfinity;
            RangedEnemy.WeatherNotice = Look.Notice;
        }

        SkyState Tint(SkyState s)
        {
            s = Look.Tint(s);
            s.SunIntensity += flash * 1.1f;
            s.SunColor = Color.Lerp(s.SunColor, new Color(0.8f, 0.88f, 1f), flash);
            return s;
        }

        static void Sky()
        {
            if (DayNightCycle.Instance != null)
                DayNightCycle.Instance.Refresh();
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (turned < 1f)
            {
                turned = Mathf.Min(1f, turned + dt / TurnSeconds);
                Look = WeatherLook.Lerp(from, to, turned);
                Sight();
                if (Time.time >= nextSky || turned >= 1f)
                {
                    nextSky = Time.time + SkyEvery;
                    Sky();
                }
            }

            RaidManager raid = RaidManager.Instance;
            if (eye == null)
                eye = Camera.main;
            if (raid == null || raid.Player == null)
                return;
            Vector3 hero = raid.Player.transform.position;
            if (Time.time >= nextHouses)
            {
                nextHouses = Time.time + HousesEvery;
                near.Clear();
                foreach (BuildingCutaway house in houses)
                    if (house != null && ArrivalPlan.Flat(house.Center, hero) < HouseRange)
                        near.Add(house);
                roofed = Roofed(hero);
            }

            Rain(hero, dt);
            if (Look.Haze > 0f && haze == null)
                haze = new HazeSheet(transform);
            haze?.Show(eye, hero, Look.Haze, Look.Sight, dt);
            Lightning();
            Sound(dt);
        }

        // Inside the walls of a building, where nothing falls from the sky.
        public bool Roofed(Vector3 at)
        {
            foreach (BuildingCutaway house in near)
                if (house != null && house.Contains(at))
                    return true;
            return StoreyBuilding.At(at) != null;
        }

        // ----- rain and snow -----

        void Rain(Vector3 hero, float dt)
        {
            if (Look.Drops <= 0f)
                return;
            if (falling == null && !Build())
                return;
            float share = GraphicsApplier.Knobs.ParticleDensity;
            // the harder the wind, the faster the flakes come down
            float driven = snows ? Mathf.InverseLerp(2f, 9f, Look.Wind) : 0f;
            float fall = snows ? Mathf.Lerp(FlakeFall, BlizzardFall, driven) : Fall, life = snows ? Mathf.Lerp(FlakeLife, BlizzardLife, driven) : DropLife;
            var wind = new Vector2(0.86f, 0.51f) * (Look.Wind * (snows ? 0.9f : 1f));
            float rate = snows ? Look.Drops * 0.22f : Look.Drops;
            dropDue = Mathf.Min(dropDue + rate * share * dt, 40f);
            for (; dropDue >= 1f; dropDue -= 1f)
            {
                // picked where it lands, so the wind blows none into a house
                var land = new Vector3(hero.x + Random.Range(-Reach, Reach), hero.y, hero.z + Random.Range(-Reach, Reach));
                if (Roofed(land))
                    continue;
                float speed = fall * Random.Range(0.85f, 1.15f), time = life * Random.Range(0.8f, 1f);
                var way = new Vector3(wind.x * Random.Range(0.8f, 1.2f), -speed, wind.y * Random.Range(0.8f, 1.2f));
                Vector3 start = land - way * time;
                // indoors the roof is cut away: a drop beside the house would still be seen in front of the room
                if (roofed && (Roofed(Behind(start, hero.y)) || Roofed(Behind((start + land) * 0.5f, hero.y))))
                    continue;
                falling.Emit(new ParticleSystem.EmitParams { position = start, velocity = way, startLifetime = time }, 1);
            }
            if (snows)
                return;
            ringDue = Mathf.Min(ringDue + Look.Rings * share * dt, 8f);
            for (; ringDue >= 1f; ringDue -= 1f)
            {
                var above = new Vector3(hero.x + Random.Range(-10f, 10f), hero.y + 6f, hero.z + Random.Range(-10f, 10f));
                // only on flat ground: roofs, walls and heads get none
                if (Roofed(new Vector3(above.x, hero.y, above.z)) || !Physics.Raycast(above, Vector3.down, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore)
                    || hit.normal.y < 0.95f || hit.collider is CharacterController)
                    continue;
                rings.Emit(new ParticleSystem.EmitParams { position = hit.point + Vector3.up * 0.04f }, 1);
            }
        }

        // The spot on the floor that the camera sees behind a point in the air.
        Vector3 Behind(Vector3 at, float floor) => eye == null ? at : SeenBehind(at, eye.transform.forward, floor);

        public static Vector3 SeenBehind(Vector3 at, Vector3 look, float floor) =>
            look.y > -0.05f ? at : at + look * ((at.y - floor) / -look.y);

        bool Build()
        {
            FxAssets fx = FxAssets.Load();
            if (fx == null)
                return false;
            falling = Particles(snows ? "Snow" : "Rain", fx.smoke, snows ? MaxFlakes : MaxDrops, snows ? Flake : Drop, snows ? 0.1f : 0.055f, snows ? 0.2f : 0.095f, 0.1f);
            if (!snows)
            {
                var look = falling.GetComponent<ParticleSystemRenderer>();
                look.renderMode = ParticleSystemRenderMode.Stretch;
                look.velocityScale = 0.055f;
                look.lengthScale = 3f;
                rings = Particles("Rain Rings", fx.ring, MaxRings, Ring, 0.4f, 0.7f, 0.05f);
                ParticleSystem.MainModule main = rings.main;
                main.startLifetime = 0.45f;
                ParticleSystem.SizeOverLifetimeModule grow = rings.sizeOverLifetime;
                grow.enabled = true;
                grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.15f, 1f, 1f));
                rings.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            }
            return true;
        }

        // Fed by hand, moves on in world space, casts no shadow.
        ParticleSystem Particles(string label, Material material, int most, Color color, float small, float big, float fadeIn)
        {
            ParticleSystem system = AmbientParticles.Create(transform, label, Vector3.zero, 0f, 1f, 0f, 1f, color, Vector3.one, material, Vector2.zero);
            ParticleSystem.MainModule main = system.main;
            main.prewarm = false;
            main.maxParticles = most;
            main.startSize = new ParticleSystem.MinMaxCurve(small, big);
            ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
            velocity.enabled = false;
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fadeIn), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            return system;
        }

        // ----- lightning -----

        // Two soft pulses, never more than that in a second, then the thunder: later and quieter the farther away it was.
        void Lightning()
        {
            if (Kind == WeatherKind.Storm && turned >= 1f && !snows && Time.time >= nextFlash)
            {
                nextFlash = Time.time + Random.Range(11f, 26f);
                flashAt = Time.time;
                float far = Random.value;
                thunderAt = Time.time + Mathf.Lerp(0.5f, 2.6f, far);
                thunderLoud = Mathf.Lerp(0.85f, 0.4f, far);
            }
            float since = Time.time - flashAt;
            float now = since < 0.7f ? Mathf.Max(Mathf.Clamp01(1f - since / 0.18f) * 0.7f, since > 0.24f ? Mathf.Clamp01(1f - (since - 0.24f) / 0.4f) : 0f) : 0f;
            if (now > 0f || flash > 0f)
            {
                flash = now;
                if (Time.time >= nextSky || flash <= 0f)
                {
                    nextSky = Time.time + 0.04f;
                    Sky();
                }
            }
            if (Time.time >= thunderAt)
            {
                thunderAt = float.PositiveInfinity;
                Sfx.PlayFlat("thunder_roll", thunderLoud * (roofed ? 0.7f : 1f));
            }
        }

        // ----- sound -----

        string SoundOf(WeatherKind kind)
        {
            if (snows)
                return kind == WeatherKind.Storm ? "blizzard_wind" : null;
            switch (kind)
            {
                case WeatherKind.Drizzle: return "rain_drizzle";
                case WeatherKind.Rain: return "rain_steady";
                case WeatherKind.Storm: return "rain_storm";
                default: return null;
            }
        }

        void Sound(float dt)
        {
            string wanted = SoundOf(Kind);
            if (wanted == null && sound == null)
                return;
            if (sound == null)
            {
                sound = gameObject.AddComponent<AudioSource>();
                sound.playOnAwake = false;
                sound.loop = true;
                sound.spatialBlend = 0f;
                sound.priority = 0;
                sound.volume = 0f;
                muffle = gameObject.AddComponent<AudioLowPassFilter>();
                muffle.cutoffFrequency = OpenCut;
            }
            bool right = wanted == soundId;
            soundMix = Mathf.MoveTowards(soundMix, right && wanted != null ? 1f : 0f, dt / 2.5f);
            if (!right && soundMix <= 0f)
            {
                soundId = wanted;
                SoundLibrary.Entry entry = wanted != null && AudioService.Exists ? AudioService.Instance.Find(wanted) : null;
                sound.Stop();
                sound.clip = entry != null && entry.clips.Length > 0 ? entry.clips[0] : null;
                if (sound.clip != null)
                    sound.Play();
            }
            float volume = SoundLevel / OutputLimiter.Boost * AudioService.SfxVolume / AudioService.DefaultSfxVolume * 0.7f * MusicDirector.FadeGain(soundMix);
            sound.volume = Mathf.MoveTowards(sound.volume, volume * (roofed ? Indoors : 1f), dt * 0.8f);
            muffle.cutoffFrequency = Mathf.Lerp(muffle.cutoffFrequency, roofed ? IndoorsCut : OpenCut, 1f - Mathf.Exp(-5f * dt));
        }
    }
}
