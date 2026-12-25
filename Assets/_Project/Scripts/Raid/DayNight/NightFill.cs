using Dustline.Enemies;
using Dustline.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Dustline.Raid
{
    // A soft moonlight from above that only the world receives, not the characters (phone test: the night was far too
    // dark on a phone screen; Orhan wants the surroundings readable while enemies stay as dark as they are).
    // Tester of 0.6.1: with it at 0.55 the night was so bright that the flashlight did nothing. Now it only keeps the shapes
    // of the surroundings readable, seeing well is the flashlight's job.
    // Works through a rendering layer: at raid start every renderer outside a character gets FillLayer, and this light
    // only lights that layer. Its strength follows the darkness, 0 by day.
    public sealed class NightFill : MonoBehaviour
    {
        public const uint FillLayer = 1u << 5;
        public const float MaxIntensity = 0.27f;
        static readonly Color MoonColor = new Color(0.62f, 0.7f, 1f);

        Light fill;

        public static NightFill Create(Transform parent)
        {
            var go = new GameObject("Night Fill");
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(70f, 30f, 0f);
            return go.AddComponent<NightFill>();
        }

        // the fill's strength at a darkness (0 day .. 1 night)
        public static float IntensityAt(float darkness) => MaxIntensity * Mathf.Clamp01(darkness);

        // characters are the player and every enemy, with everything they carry
        public static bool IsCharacter(Renderer renderer) =>
            renderer.GetComponentInParent<RangedEnemy>() != null || renderer.GetComponentInParent<PlayerController>() != null;

        void Awake()
        {
            fill = gameObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.shadows = LightShadows.None;
            fill.color = MoonColor;
            fill.intensity = 0f;
            fill.renderingLayerMask = (int)FillLayer;
            UniversalAdditionalLightData data = fill.GetUniversalAdditionalLightData();
            if (data != null)
                data.renderingLayers = FillLayer;
        }

        void Start()
        {
            foreach (Renderer renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                if (renderer.gameObject.scene == gameObject.scene && !(renderer is ParticleSystemRenderer) && !IsCharacter(renderer))
                    renderer.renderingLayerMask |= FillLayer;
        }

        void Update()
        {
            float intensity = IntensityAt(DayNightCycle.CurrentDarkness) * World.MapSky.Fill;
            fill.intensity = intensity;
            fill.enabled = intensity > 0.01f;
        }
    }
}
