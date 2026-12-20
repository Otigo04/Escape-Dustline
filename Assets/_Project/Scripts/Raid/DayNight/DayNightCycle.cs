using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Runs the time of day in a raid: ticks the clock and writes the sun and ambient light about once per game minute.
    // It also writes exposure and white balance into the "Scene Look Volume" if that exists. In the normal Boot, Camp,
    // Raid flow it does not (SceneLook only runs for the first scene), so those two writes do nothing; when it does exist
    // (a raid opened as the first scene) the cycle's writes win over SceneLook's one-time values. Created automatically
    // whenever a scene with a RaidManager has loaded, so the camp and the boot scene are untouched.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class DayNightCycle : MonoBehaviour
    {
        // same name SceneLook gives its volume
        const string VolumeName = "Scene Look Volume";
        // only write when the clock moved by about a game minute
        const float ApplyStepHours = 1f / 60f;

        public static DayNightCycle Instance { get; private set; }

        public float Hour => clock.Hour;

        // 0 by day, 1 at full night. Computed from the clock, so it is valid from Awake on.
        // Cached (set in Awake, Apply and SetHour) because enemies read it every frame through DetectionScale.
        public float Darkness => darkness;
        public bool LightsOn => NightLights.On(Darkness);

        // Darkness of the running raid; 0 where there is no cycle (camp, boot).
        public static float CurrentDarkness => Instance != null ? Instance.Darkness : 0f;

        // Fires about once per game minute with the new darkness (lamps, fire lights, night glow listen to it).
        // static: subscribe in OnEnable, unsubscribe in OnDisable
        public static event System.Action<float> DarknessChanged;

        TimeOfDay clock;
        Light sun;
        ColorAdjustments color;
        WhiteBalance balance;
        float applied = float.NaN;
        float darkness;

        // The entry point fires once, for the first scene; raids load later, so listen to every scene load too.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Create();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Create();

        static void Create()
        {
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<DayNightCycle>() != null)
                return;

            new GameObject("Day Night Cycle").AddComponent<DayNightCycle>();
        }

        void Awake()
        {
            Instance = this;
            clock = new TimeOfDay(RaidTimeChoice.StartHour);
            darkness = SkyKeyframes.Evaluate(clock.Hour).Darkness;
            Dustline.Enemies.RangedEnemy.DetectionScale = NightDetectionScale;
            Dustline.Enemies.RangedEnemy.Spawned += OnEnemySpawned;
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                Dustline.Enemies.RangedEnemy.DetectionScale = () => 1f;
                Dustline.Enemies.RangedEnemy.Spawned -= OnEnemySpawned;
            }
        }

        // How far enemies see: 1 by day (and without a cycle), farther at night with the flashlight on, shorter with it off.
        // Called per enemy per decision, so it is a cached method group and reads the cached darkness.
        static float NightDetectionScale() => NightSight.Scale(CurrentDarkness, PlayerFlashlight.IsOn);

        static void OnEnemySpawned(Dustline.Enemies.RangedEnemy enemy) =>
            NightGlow.Attach(enemy.gameObject, NightGlowKind.Enemy, Color.white);

        void Start()
        {
            sun = FindSun();
            if (sun == null)
            {
                Debug.LogWarning("Day Night Cycle: no directional light in the scene, the cycle is off.");
                darkness = 0f;
                enabled = false;
                return;
            }

            FindVolumeOverrides();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            AttachNightGlows();
            Apply(true);
        }

        void Update()
        {
            // the clock stands still once the raid is over
            RaidManager raid = RaidManager.Instance;
            if (raid != null && raid.State != RaidState.Running)
                return;

            clock.Advance(Time.deltaTime);
            Apply(false);
        }

        // Jumps to an hour (used by Cheat Mode to look at every time of day).
        public void SetHour(float hour)
        {
            clock.Set(hour);
            darkness = SkyKeyframes.Evaluate(clock.Hour).Darkness;
            if (sun != null)
                Apply(true);
        }

        static Light FindSun()
        {
            Light found = RenderSettings.sun;
            if (found != null)
                return found;

            foreach (Light l in FindObjectsByType<Light>())
                if (l.type == LightType.Directional)
                    return l;

            return null;
        }

        // Everything already in the scene that should glow at night. Loot dropped later attaches itself (LootPickup),
        // enemies that appear later come through the RangedEnemy.Spawned hook (OnEnemySpawned).
        static void AttachNightGlows()
        {
            foreach (Dustline.Loot.LootContainer container in FindObjectsByType<Dustline.Loot.LootContainer>())
                NightGlow.Attach(container.gameObject, NightGlowKind.Container, Color.white);
            foreach (Dustline.Loot.LootPickup pickup in FindObjectsByType<Dustline.Loot.LootPickup>())
                NightGlow.Attach(pickup.gameObject, NightGlowKind.Loot, LootTint(pickup));
            foreach (Dustline.Enemies.RangedEnemy enemy in FindObjectsByType<Dustline.Enemies.RangedEnemy>())
                NightGlow.Attach(enemy.gameObject, NightGlowKind.Enemy, Color.white);
        }

        public static Color LootTint(Dustline.Loot.LootPickup pickup) =>
            pickup.Item != null ? Dustline.Loot.RarityColors.Get(pickup.Item.Rarity) : Color.white;

        void FindVolumeOverrides()
        {
            GameObject go = GameObject.Find(VolumeName);
            Volume volume = go != null ? go.GetComponent<Volume>() : null;
            if (volume == null || volume.sharedProfile == null)
                return;

            volume.sharedProfile.TryGet(out color);
            volume.sharedProfile.TryGet(out balance);
        }

        void Apply(bool force)
        {
            float moved = Mathf.Abs(clock.Hour - applied);
            if (moved > 12f)
                moved = 24f - moved;
            if (!force && moved < ApplyStepHours)
                return;

            applied = clock.Hour;
            SkyState s = SkyKeyframes.Evaluate(clock.Hour);

            sun.color = s.SunColor;
            sun.intensity = s.SunIntensity;
            sun.shadowStrength = s.ShadowStrength;
            sun.transform.rotation = Quaternion.Euler(s.SunPitch, SkyKeyframes.SunYaw, 0f);

            RenderSettings.ambientSkyColor = s.AmbientSky;
            RenderSettings.ambientEquatorColor = s.AmbientEquator;
            RenderSettings.ambientGroundColor = s.AmbientGround;

            if (color != null)
                color.postExposure.value = s.Exposure;
            if (balance != null)
                balance.temperature.value = s.Temperature;

            float previous = darkness;
            darkness = s.Darkness;
            // listeners only need to know when the darkness really moved (and on every forced apply)
            if (force || Mathf.Abs(s.Darkness - previous) > 0.0005f)
                DarknessChanged?.Invoke(s.Darkness);
        }
    }
}
