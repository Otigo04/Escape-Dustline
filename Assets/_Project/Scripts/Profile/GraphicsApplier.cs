using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Dustline.Profile
{
    // Puts a graphics level to work at runtime: render scale, MSAA, HDR, shadows and lights per object on a copy of the
    // active URP asset (the project's Mobile_RPAsset / PC_RPAsset are never changed, so play mode leaves nothing dirty),
    // and the effect budget that FxHost reads (Knobs). The quality level itself (Mobile on phones, PC on computers) stays
    // as the platform picked it. Called by SettingsApplier at boot and whenever the settings change.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GraphicsApplier
    {
        static RenderPipelineAsset original;
        static UniversalRenderPipelineAsset copy;
        static bool hooked;

        public static GraphicsLevel Level { get; private set; } = GraphicsLevel.High;
        public static GraphicsKnobs Knobs { get; private set; } = GraphicsLevels.For(GraphicsLevel.High);

        // Fires after a new level was applied (FxHost re-sizes its light budget).
        public static event System.Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            original = null;
            copy = null;
            hooked = false;
            Level = GraphicsLevel.High;
            Knobs = GraphicsLevels.For(GraphicsLevel.High);
            Changed = null;
            mapLights = 0;
        }

        // How many lamps may meet on one object of this map (0: what the level says). A mesh with more lamps than URP allows
        // drops some of them, and a whole ground tile turns dark with hard edges.
        static int mapLights;
        public static int MapLights
        {
            get => mapLights;
            set
            {
                mapLights = value;
                if (copy != null)
                    copy.maxAdditionalLightsCount = LightsFor(Knobs, mapLights);
            }
        }

        public static int LightsFor(GraphicsKnobs knobs, int map) => Mathf.Clamp(Mathf.Max(knobs.LightsPerObject, map), 0, 8);

        public static void Apply(int setting)
        {
            GraphicsLevel level = GraphicsLevels.Resolve(setting, GraphicsLevels.DeviceInfo.Current);
            bool first = copy == null;
            if (!first && level == Level)
                return;

            Level = level;
            Knobs = GraphicsLevels.For(level);
            ApplyPipeline(Knobs);
            Changed?.Invoke();
        }

        static void ApplyPipeline(GraphicsKnobs k)
        {
            if (copy == null)
            {
                RenderPipelineAsset active = QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline;
                if (!(active is UniversalRenderPipelineAsset urp))
                    return;

                original = QualitySettings.renderPipeline;
                copy = Object.Instantiate(urp);
                copy.name = urp.name + " (runtime)";
                Hook();
            }

            copy.renderScale = k.RenderScale;
            copy.msaaSampleCount = k.Msaa;
            copy.supportsHDR = k.Hdr;
            copy.shadowDistance = k.ShadowDistance;
            copy.mainLightShadowmapResolution = k.ShadowResolution;
            // the player's flashlight is the only lamp with a shadow map
            copy.additionalLightsShadowmapResolution = k.FlashlightShadow;
            copy.maxAdditionalLightsCount = LightsFor(k, mapLights);
            if (QualitySettings.renderPipeline != copy)
                QualitySettings.renderPipeline = copy;
        }

        // Put the project's asset back when the game ends (in the editor: when play mode ends), so nothing is saved with
        // the runtime copy in it.
        static void Hook()
        {
            if (hooked)
                return;
            hooked = true;
            Application.quitting += Restore;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged += state =>
            {
                if (state == UnityEditor.PlayModeStateChange.ExitingPlayMode || state == UnityEditor.PlayModeStateChange.EnteredEditMode)
                    Restore();
            };
#endif
        }

        static void Restore()
        {
            if (copy == null)
                return;
            if (QualitySettings.renderPipeline == copy)
                QualitySettings.renderPipeline = original;
            if (Application.isPlaying)
                Object.Destroy(copy);
            else
                Object.DestroyImmediate(copy);
            copy = null;
        }
    }
}
