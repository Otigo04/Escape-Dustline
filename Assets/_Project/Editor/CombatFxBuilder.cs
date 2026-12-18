using System.IO;
using Dustline.Fx;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Paints the textures of the combat effects and builds their materials (additive and alpha-blended particle materials of the
    // URP) into Resources/Fx/FxAssets.asset. Run once, and again after changing the look: Dustline > Build Combat FX Assets.
    public static class CombatFxBuilder
    {
        const string TextureFolder = "Assets/_Project/Art/Fx/Textures";
        const string ResourcesFolder = "Assets/_Project/Resources/Fx";

        [MenuItem("Dustline/Build Combat FX Assets")]
        public static void Build()
        {
            Directory.CreateDirectory(TextureFolder);
            Directory.CreateDirectory(ResourcesFolder);

            Texture2D glow = Paint("fx_glow", 128, 128, (u, v) => Gaussian(Radius(u, v), 0.34f) * Edge(Radius(u, v)));
            Texture2D star = Paint("fx_star", 128, 128, Star);
            Texture2D spark = Paint("fx_spark", 32, 32, (u, v) => Gaussian(Radius(u, v), 0.45f) * Edge(Radius(u, v)));
            Texture2D smoke = Paint("fx_smoke", 128, 128, Smoke);
            Texture2D ring = Paint("fx_ring", 128, 128, (u, v) =>
            {
                float r = Radius(u, v);
                float band = Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.09f, 2f));
                return band * Edge(r);
            });
            Texture2D beam = Paint("fx_beam", 32, 32, (u, v) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(v * 2f - 1f)), 1.4f));

            AssetDatabase.Refresh();
            foreach (string name in new[] { "fx_glow", "fx_star", "fx_spark", "fx_smoke", "fx_ring", "fx_beam" })
                ConfigureTexture(name, name == "fx_beam");

            var assets = AssetDatabase.LoadAssetAtPath<FxAssets>(ResourcesFolder + "/FxAssets.asset");
            if (assets == null)
            {
                assets = ScriptableObject.CreateInstance<FxAssets>();
                AssetDatabase.CreateAsset(assets, ResourcesFolder + "/FxAssets.asset");
            }

            assets.glow = Material("Fx_Glow", Load("fx_glow"), additive: true);
            assets.star = Material("Fx_Star", Load("fx_star"), additive: true);
            assets.spark = Material("Fx_Spark", Load("fx_spark"), additive: true);
            assets.smoke = Material("Fx_Smoke", Load("fx_smoke"), additive: false);
            assets.ring = Material("Fx_Ring", Load("fx_ring"), additive: true);
            assets.beam = Material("Fx_Beam", Load("fx_beam"), additive: true);
            assets.solid = SolidMaterial("Fx_Solid");
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();
            Debug.Log("Combat FX assets built.");
        }

        static Texture2D Load(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/" + name + ".png");

        static Texture2D Paint(string name, int width, int height, System.Func<float, float, float> alpha)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha((x + 0.5f) / width, (y + 0.5f) / height)));

            texture.SetPixels(pixels);
            File.WriteAllBytes(TextureFolder + "/" + name + ".png", texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            return null;
        }

        static void ConfigureTexture(string name, bool repeatU)
        {
            string path = TextureFolder + "/" + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = repeatU ? TextureWrapMode.Clamp : TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }

        // A material of the URP particle shader. Additive: bright light that adds up. Otherwise: ordinary alpha blending.
        static Material Material(string name, Texture2D texture, bool additive)
        {
            string path = ResourcesFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetFloat("_SrcBlend", 5f);                         // SrcAlpha
            material.SetFloat("_DstBlend", additive ? 1f : 10f);         // One / OneMinusSrcAlpha
            material.SetFloat("_SrcBlendAlpha", 1f);
            material.SetFloat("_DstBlendAlpha", additive ? 1f : 10f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = 3000;
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material SolidMaterial(string name)
        {
            string path = ResourcesFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_ZWrite", 1f);
            material.SetFloat("_Cull", 2f);
            EditorUtility.SetDirty(material);
            return material;
        }

        // ----- painting helpers (u, v in 0..1) -----

        static float Radius(float u, float v) => Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;

        static float Gaussian(float r, float sigma) => Mathf.Exp(-(r * r) / (2f * sigma * sigma));

        // fades to zero at the border of the texture, so no square edge shows
        static float Edge(float r) => Mathf.Clamp01((1f - r) * 4f);

        // a bright core with four long spikes and four short diagonal ones
        static float Star(float u, float v)
        {
            float x = (u - 0.5f) * 2f, y = (v - 0.5f) * 2f;
            float r = Mathf.Sqrt(x * x + y * y);
            float core = Gaussian(r, 0.16f);
            float spikeH = Mathf.Exp(-Mathf.Abs(y) * 22f) * Mathf.Clamp01(1f - Mathf.Abs(x));
            float spikeV = Mathf.Exp(-Mathf.Abs(x) * 22f) * Mathf.Clamp01(1f - Mathf.Abs(y));
            float dx = (x + y) * 0.7071f, dy = (x - y) * 0.7071f;
            float diagA = Mathf.Exp(-Mathf.Abs(dy) * 26f) * Mathf.Clamp01(1f - Mathf.Abs(dx) * 1.5f) * 0.5f;
            float diagB = Mathf.Exp(-Mathf.Abs(dx) * 26f) * Mathf.Clamp01(1f - Mathf.Abs(dy) * 1.5f) * 0.5f;
            float halo = Gaussian(r, 0.3f) * 0.35f;
            return Mathf.Clamp01(core * 1.2f + spikeH + spikeV + diagA + diagB + halo) * Edge(r);
        }

        // a soft puff with a ragged edge (value noise)
        static float Smoke(float u, float v)
        {
            float x = (u - 0.5f) * 2f, y = (v - 0.5f) * 2f;
            float r = Mathf.Sqrt(x * x + y * y);
            float n = 0.5f * Noise(u * 4f, v * 4f) + 0.3f * Noise(u * 9f + 3.1f, v * 9f + 1.7f) + 0.2f * Noise(u * 18f + 7.7f, v * 18f + 2.3f);
            float body = Mathf.Clamp01(1f - r * (0.85f + 0.5f * (n - 0.5f)));
            return Mathf.SmoothStep(0f, 1f, body) * Edge(r) * (0.55f + 0.45f * n);
        }

        static float Noise(float x, float y)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi;
            float a = Hash(xi, yi), b = Hash(xi + 1, yi), c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
            float sx = xf * xf * (3f - 2f * xf), sy = yf * yf * (3f - 2f * yf);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        static float Hash(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }
    }
}
