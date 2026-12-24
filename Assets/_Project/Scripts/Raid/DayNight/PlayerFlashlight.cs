using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Dustline.Raid
{
    // The player's flashlight: a wide spot light, pointing where the player faces and down on the ground before him. It
    // hangs higher and further back than his hand: from the hand it only grazed the ground, which then stayed as dark as
    // without it, and the first meter was glaring. What it does against the night's own light: GroundGain, with a test.
    // Toggled from the raid HUD (or F). Switches itself on at the start of a raid when it is dark. No battery.
    // Walls and doors stop it: the only lamp with a shadow map, and only the plain boxes of LightBlockers are drawn into that.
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
        public Transform Lamp => beam.transform;
        public float Reach => beam.range;

        // From here it looks for what is around him: over the middle, that is 1.6 m high.
        const float Eye = 0.5f;
        // the lamp keeps this far from the wall behind him, or it would shine from the next room
        const float FromWall = 0.2f;
        const float FeelSeconds = 0.1f, ReachSpeed = 40f, BackSpeed = 4f;
        static readonly float[] Fan = { -30f, -14f, 0f, 14f, 30f };

        Light beam;
        LightBlockers blockers;
        readonly RaycastHit[] hits = new RaycastHit[16];
        float back = -Mount.z, wantedReach = Range, nextFeel;

        // The light may reach a good way past the furthest wall before him, no more: nothing is computed for what the walls
        // hide anyway, and beyond the shadow distance of the camera nothing shines through.
        public static float ReachFor(float furthestWall) => Mathf.Clamp(furthestWall * 1.6f + 2f, 7f, Range);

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
            beam.shadows = LightShadows.Soft;
            beam.shadowNearPlane = 0.1f;
            beam.enabled = false;
            UniversalAdditionalLightData data = beam.GetUniversalAdditionalLightData();
            data.customShadowLayers = true;
            data.shadowRenderingLayers = LightBlockers.Layer;
            blockers = new LightBlockers(transform);
            Resolution();
            Profile.GraphicsApplier.Changed += Resolution;
        }

        void Resolution()
        {
            int size = Profile.GraphicsApplier.Knobs.FlashlightShadow;
            beam.GetUniversalAdditionalLightData().additionalLightsShadowResolutionTier = size <= 256 ? 0 : size <= 512 ? 1 : 2;
        }

        // after he has moved
        void LateUpdate()
        {
            if (!On)
                return;
            blockers.Follow(transform.position.y - Middle);

            Vector3 eye = transform.position + Vector3.up * Eye;
            // at once away from a wall, slowly back again
            float free = Mathf.Max(0f, Free(eye, -transform.forward, -Mount.z + FromWall) - FromWall);
            back = free < back ? free : Mathf.MoveTowards(back, free, BackSpeed * Time.deltaTime);
            float up = Mathf.Max(Eye, Eye + Free(eye, Vector3.up, Mount.y - Eye + FromWall) - FromWall);
            beam.transform.localPosition = new Vector3(Mount.x, up, -back);

            if (Time.time >= nextFeel)
            {
                nextFeel = Time.time + FeelSeconds;
                float furthest = 0f;
                foreach (float angle in Fan)
                    furthest = Mathf.Max(furthest, Free(eye, Quaternion.AngleAxis(angle, Vector3.up) * transform.forward, Range));
                wantedReach = ReachFor(furthest);
            }
            beam.range = Mathf.MoveTowards(beam.range, wantedReach, ReachSpeed * Time.deltaTime);
        }

        // How far it is to something solid. People do not count.
        float Free(Vector3 from, Vector3 way, float most)
        {
            int count = Physics.RaycastNonAlloc(from, way, hits, most, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].distance < most && !(hits[i].collider is CharacterController) && !hits[i].transform.IsChildOf(transform) && hits[i].rigidbody == null)
                    most = hits[i].distance;
            return most;
        }

        void Start() => Set(NightLights.On(DayNightCycle.CurrentDarkness));

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            Profile.GraphicsApplier.Changed -= Resolution;
            blockers?.Drop();
        }

        public void Toggle() => Set(!On);

        public void Set(bool on)
        {
            if (beam == null)
                return;
            beam.enabled = on;
            blockers.Show(on);
        }
    }
}
