using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Dustline.Raid
{
    // Runs the time of day in a raid: ticks the clock and writes the matching look into the sun, the ambient light and
    // the "Scene Look Volume". Created automatically after a scene loads, but only where a RaidManager exists, so the camp
    // and the boot scene are untouched. Writes every update after SceneLook's one-time setup, so it always wins.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class DayNightCycle : MonoBehaviour
    {
        // same name SceneLook gives its volume
        const string VolumeName = "Scene Look Volume";
        // only write when the clock moved by about a game minute
        const float ApplyStepHours = 1f / 60f;

        public static DayNightCycle Instance { get; private set; }

        public float Hour => clock.Hour;

        TimeOfDay clock;
        Light sun;
        ColorAdjustments color;
        WhiteBalance balance;
        float applied = float.NaN;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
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
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Start()
        {
            sun = FindSun();
            if (sun == null)
            {
                Debug.LogWarning("Day Night Cycle: no directional light in the scene, the cycle is off.");
                enabled = false;
                return;
            }

            FindVolumeOverrides();
            RenderSettings.ambientMode = AmbientMode.Trilight;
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
        }
    }
}
