using Dustline.Core;
using Dustline.Enemies;
using Dustline.Profile;
using Dustline.Raid;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Dustline.World
{
    // The light of the Industrial Zone: a pale sun behind smoke, a longer shadow distance because the camera stands
    // farther back there, and the power failure (SetBlackout). Creates itself on that scene and undoes everything when
    // it goes, so no other map notices.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class IndustrialLook : MonoBehaviour
    {
        public const float LampDarkness = 0.35f;
        public const float BlackoutDarkness = 0.85f;
        // enemies see 35 % less far while the power is out
        public const float BlackoutSight = 0.65f;
        // 34 m instead of 24 m, scaled the same for the lower graphics levels
        const float ShadowScale = 34f / 24f;
        const float BlackoutFade = 1.2f;

        static readonly Color SunTint = new Color(0.624f, 0.690f, 0.737f);     // #9FB0BC
        static readonly Color SkyTint = new Color(0.337f, 0.384f, 0.424f);     // #56626C
        static readonly Color HorizonTint = new Color(0.298f, 0.290f, 0.282f); // #4C4A48
        static readonly Color GroundTint = new Color(0.200f, 0.188f, 0.180f);  // #33302E

        public static IndustrialLook Current { get; private set; }

        bool powerOut;
        float blackout;
        UniversalRenderPipelineAsset shadowAsset;
        float shadowBefore;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        // The entry point fires once, for the first scene; raids load later, so listen to every scene load too.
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
            if (scene.name != SceneNames.RaidIndustrial || FindAnyObjectByType<IndustrialLook>() != null)
                return;
            var go = new GameObject("Industrial Look");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<IndustrialLook>();
        }

        // The power fails or comes back (event "blackout"). Fades over a second.
        public static void SetBlackout(bool on)
        {
            if (Current != null)
                Current.powerOut = on;
        }

        void OnEnable()
        {
            Current = this;
            MapSky.Modifier = Sky;
            RangedEnemy.SightScale = Sight;
            GraphicsApplier.Changed += StretchShadows;
            PowerGrid.Changed += OnPower;
            powerOut = !PowerGrid.On;
            // the sky may be set already when this comes later than the cycle
            DayNightCycle.Instance?.Refresh();
        }

        static void OnPower(bool on) => SetBlackout(!on);

        void Start() => StretchShadows();

        void OnDisable()
        {
            GraphicsApplier.Changed -= StretchShadows;
            PowerGrid.Changed -= OnPower;
            if (shadowAsset != null)
                shadowAsset.shadowDistance = shadowBefore;
            shadowAsset = null;
            if (Current != this)
                return;
            Current = null;
            MapSky.Modifier = null;
            RangedEnemy.SightScale = () => 1f;
        }

        void Update()
        {
            float target = powerOut ? 1f : 0f;
            if (Mathf.Approximately(blackout, target))
                return;
            blackout = Mathf.MoveTowards(blackout, target, Time.deltaTime / BlackoutFade);
            DayNightCycle.Instance?.Refresh();
        }

        SkyState Sky(SkyState s) => Tint(s, blackout);

        float Sight() => Mathf.Lerp(1f, BlackoutSight, blackout);

        // The sky of the zone for a plain sky, with the power failure as 0..1. The sun keeps its height, so shadows stay put.
        public static SkyState Tint(SkyState s, float blackout)
        {
            s.SunColor = Color.Lerp(s.SunColor, SunTint, 0.45f);
            s.SunIntensity *= 0.95f;
            s.ShadowStrength *= 0.85f;
            // little of the haze's grey at night, or the zone is the only map without a dark one
            float haze = Mathf.Lerp(0.5f, 0.15f, Mathf.Clamp01(s.Darkness));
            s.AmbientSky = Dim(Color.Lerp(s.AmbientSky, SkyTint, haze));
            s.AmbientEquator = Dim(Color.Lerp(s.AmbientEquator, HorizonTint, haze));
            s.AmbientGround = Dim(Color.Lerp(s.AmbientGround, GroundTint, haze));
            s.Darkness = Mathf.Max(s.Darkness, LampDarkness);
            if (blackout <= 0f)
                return s;

            // most of the way to the night, but figures stay readable
            float pitch = s.SunPitch;
            float dark = Mathf.Max(s.Darkness, BlackoutDarkness);
            float darkness = Mathf.Lerp(s.Darkness, dark, blackout);
            s = SkyState.Lerp(s, Tint(SkyKeyframes.Night, 0f), 0.6f * Mathf.Clamp01(blackout));
            s.SunPitch = pitch;
            s.Darkness = darkness;
            return s;
        }

        static Color Dim(Color c) => new Color(c.r * 0.85f, c.g * 0.85f, c.b * 0.85f, c.a);

        // Only ever on GraphicsApplier's runtime copy: the pipeline asset of the project must not change on disk.
        void StretchShadows()
        {
            var asset = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            if (asset == null || !asset.name.EndsWith("(runtime)", System.StringComparison.Ordinal))
                return;
            shadowAsset = asset;
            shadowBefore = GraphicsApplier.Knobs.ShadowDistance;
            asset.shadowDistance = shadowBefore * ShadowScale;
        }
    }
}
