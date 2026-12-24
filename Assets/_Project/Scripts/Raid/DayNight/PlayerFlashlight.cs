using UnityEngine;

namespace Dustline.Raid
{
    // The player's flashlight: a wide spot light, pointing where the player faces and down on the ground before him. It
    // hangs higher and further back than his hand: from the hand it only grazed the ground, which then stayed as dark as
    // without it, and the first meter was glaring. What it does against the night's own light: GroundGain, with a test.
    // Toggled from the raid HUD (or F). Switches itself on at the start of a raid when it is dark. No shadows (mobile
    // has none for extra lights), no battery.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class PlayerFlashlight : MonoBehaviour
    {
        public const float Range = 20f;
        public const float Angle = 74f, InnerAngle = 36f;
        public const float Intensity = 70f;
        // degrees down from the horizon
        public const float Pitch = 21f;
        // the player's position is his middle, this far above the ground
        const float Middle = 1.1f;
        public static readonly Vector3 Mount = new Vector3(0f, 1.9f, -1.1f);
        public static readonly Vector3 Aim = new Vector3(0f, -Mathf.Sin(Pitch * Mathf.Deg2Rad), Mathf.Cos(Pitch * Mathf.Deg2Rad));

        // Light on flat ground straight ahead of the player, in the units of a directional light's intensity (which gives
        // intensity * cosine): the falloff of URP's spot lights.
        public static float OnGround(float ahead)
        {
            var way = new Vector3(0f, -Mount.y - Middle, ahead - Mount.z);
            float square = way.sqrMagnitude, distance = Mathf.Sqrt(square);
            float window = Mathf.Clamp01(1f - square * square / (Range * Range * Range * Range));
            float inner = Mathf.Cos(InnerAngle * 0.5f * Mathf.Deg2Rad), outer = Mathf.Cos(Angle * 0.5f * Mathf.Deg2Rad);
            float cone = Mathf.Clamp01((Vector3.Dot(way, Aim) / distance - outer) / (inner - outer));
            return Intensity / square * window * window * cone * cone * (-way.y / distance);
        }

        public static PlayerFlashlight Instance { get; private set; }
        public static bool IsOn => Instance != null && Instance.On;

        public bool On => beam != null && beam.enabled;

        Light beam;

        void Awake()
        {
            Instance = this;

            var go = new GameObject("Flashlight");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Mount;
            go.transform.localRotation = Quaternion.Euler(Pitch, 0f, 0f);

            beam = go.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.range = Range;
            beam.spotAngle = Angle;
            beam.innerSpotAngle = InnerAngle;
            beam.intensity = Intensity;
            // a phone lights each object with four lamps at most: this one is always among them
            beam.renderMode = LightRenderMode.ForcePixel;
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
