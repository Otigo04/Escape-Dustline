using Dustline.Profile;
using UnityEngine;

namespace Dustline.Raid
{
    // Fog over the picture: the sheet of the dust storm (Dustline/HarvestDust) in pale grey, clear around the player.
    public sealed class HazeSheet
    {
        static readonly int NoiseId = Shader.PropertyToID("_Noise"), LightId = Shader.PropertyToID("_Light"), DarkId = Shader.PropertyToID("_Dark");
        static readonly int ShapeId = Shader.PropertyToID("_Shape"), WindId = Shader.PropertyToID("_Wind"), ViewId = Shader.PropertyToID("_View"), HeroId = Shader.PropertyToID("_Hero");
        static readonly Color Lit = new Color(0.9f, 0.93f, 0.94f), Shade = new Color(0.7f, 0.75f, 0.79f);
        static readonly Vector2 Wind = new Vector2(0.86f, 0.51f);
        const float Height = 5f, Front = 1000f;

        readonly Material material;
        readonly Texture2D noise;
        readonly MeshRenderer sheet;
        float drift;

        public bool Works => sheet != null;

        public HazeSheet(Transform parent)
        {
            HarvestContent content = HarvestContent.Load();
            Shader shader = content != null && content.dust != null ? content.dust.shader : Shader.Find("Dustline/HarvestDust");
            if (shader == null || !shader.isSupported)
                return;
            material = new Material(shader) { name = "Fog (runtime)" };
            noise = Whiteout.MakeNoise(64);
            material.SetTexture(NoiseId, noise);
            sheet = HazardParts.Quad(parent, "Fog Sheet", material);
            sheet.enabled = false;
        }

        // sight: from there on nobody sees anybody. It thickens around that distance and is full a little behind it.
        public void Show(Camera eye, Vector3 hero, float haze, float sight, float dt)
        {
            if (sheet == null)
                return;
            sheet.enabled = haze > 0.01f && eye != null;
            if (!sheet.enabled)
                return;
            Transform view = eye.transform;
            float high = eye.orthographicSize * 2.1f;
            sheet.transform.SetPositionAndRotation(view.position + view.forward * (eye.nearClipPlane + 0.35f), view.rotation);
            sheet.transform.localScale = new Vector3(high * eye.aspect, high, 1f);
            drift += dt * 0.9f;
            // the ground lies at any height (Signal Mountain), the shader measures from zero: carried along the view
            Vector3 ahead = view.forward;
            float along = ahead.y < -0.05f ? hero.y / ahead.y : 0f;
            var centre = new Vector2(hero.x - ahead.x * along, hero.z - ahead.z * along);
            material.SetVector(ShapeId, new Vector4(Height, Front, haze, drift));
            material.SetVector(WindId, new Vector4(Wind.x, Wind.y, 0f, 0f));
            material.SetVector(ViewId, ahead);
            material.SetVector(HeroId, new Vector4(centre.x, centre.y, sight * 0.55f, sight * 1.25f));
            Color light = RenderSettings.ambientSkyColor.linear * 1.9f;
            Light sun = RenderSettings.sun;
            if (sun != null)
                light += sun.color.linear * (sun.intensity * 0.55f);
            float bright = Mathf.Clamp(light.maxColorComponent, 0.12f, 0.86f);
            material.SetColor(LightId, Lit * bright);
            material.SetColor(DarkId, Shade * bright);
        }

        public void Destroy()
        {
            Object.Destroy(material);
            Object.Destroy(noise);
        }
    }
}
