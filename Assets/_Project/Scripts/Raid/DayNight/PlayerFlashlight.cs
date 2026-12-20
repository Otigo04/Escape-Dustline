using UnityEngine;

namespace Dustline.Raid
{
    // The player's flashlight: a spot light at chest height, pointing where the player faces and a little down.
    // Toggled from the raid HUD (or F). Switches itself on at the start of a raid when it is dark. No shadows (mobile
    // has none for extra lights), no battery.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class PlayerFlashlight : MonoBehaviour
    {
        public const float Range = 12f;
        public const float Angle = 50f;

        public static PlayerFlashlight Instance { get; private set; }
        public static bool IsOn => Instance != null && Instance.On;

        public bool On => beam != null && beam.enabled;

        Light beam;

        void Awake()
        {
            Instance = this;

            var go = new GameObject("Flashlight");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.4f, 0.3f);
            go.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);

            beam = go.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.range = Range;
            beam.spotAngle = Angle;
            beam.innerSpotAngle = Angle * 0.6f;
            beam.intensity = 8f;
            beam.color = new Color(1f, 0.95f, 0.85f);
            beam.shadows = LightShadows.None;
            beam.enabled = false;
        }

        void Start() => Set(NightLights.On(DayNightCycle.CurrentDarkness));

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Toggle() => Set(!On);

        public void Set(bool on)
        {
            if (beam != null)
                beam.enabled = on;
        }
    }
}
