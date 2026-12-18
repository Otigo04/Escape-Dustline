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
            color.postExposure.Override(-0.1f);
            color.contrast.Override(22f);
            color.saturation.Override(4f);

            var balance = profile.Add<WhiteBalance>();
            balance.temperature.Override(8f);
            balance.tint.Override(-2f);

            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.22f);
            bloom.scatter.Override(0.6f);

            var vignette = profile.Add<Vignette>();
            vignette.intensity.Override(0.32f);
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
                sun.color = new Color(1f, 0.86f, 0.66f);
                sun.intensity = 1.5f;
                sun.shadowStrength = 1f;
                // low sun from the upper right: long shadows fall to the lower left of the screen (camera yaw 45)
                sun.transform.rotation = Quaternion.Euler(48f, 285f, 0f);
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            // cool teal shadows against the warm sun
            RenderSettings.ambientSkyColor = new Color(0.36f, 0.49f, 0.53f);
            RenderSettings.ambientEquatorColor = new Color(0.31f, 0.35f, 0.33f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.15f, 0.12f);
        }
    }
}
