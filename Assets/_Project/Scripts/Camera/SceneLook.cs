using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Dustline.CameraRig
{
    // The overall look of every scene: warm sun, richer colors, soft contrast and a light vignette.
    // Created automatically after a scene loads, so scenes need no setup. Values live here, in one place.
    public static class SceneLook
    {
        const string VolumeName = "Scene Look Volume";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Apply()
        {
            Camera cam = Camera.main;
            if (cam == null)
                return;

            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;

            if (GameObject.Find(VolumeName) == null)
                CreateVolume();

            TuneLight();
        }

        static void CreateVolume()
        {
            var go = new GameObject(VolumeName);
            Volume volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;

            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Scene Look";

            var tone = profile.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.Neutral);

            var color = profile.Add<ColorAdjustments>();
            color.postExposure.Override(0.05f);
            color.contrast.Override(18f);
            color.saturation.Override(18f);

            var balance = profile.Add<WhiteBalance>();
            balance.temperature.Override(3f);
            balance.tint.Override(-2f);

            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.22f);
            bloom.scatter.Override(0.6f);

            var vignette = profile.Add<Vignette>();
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.5f);

            volume.sharedProfile = profile;
        }

        static void TuneLight()
        {
            Light sun = RenderSettings.sun;
            if (sun == null)
            {
                foreach (Light l in Object.FindObjectsByType<Light>())
                {
                    if (l.type == LightType.Directional)
                    {
                        sun = l;
                        break;
                    }
                }
            }

            if (sun != null)
            {
                sun.color = new Color(1f, 0.95f, 0.87f);
                sun.intensity = 1.35f;
                sun.shadowStrength = 0.85f;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.6f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.45f, 0.4f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.26f, 0.22f);
        }
    }
}
