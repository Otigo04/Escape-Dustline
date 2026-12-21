using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Hub
{
    // Lets parts of different flat colors share one mesh: all colors of the camp lie in one small texture, a part's
    // colour becomes a texture coordinate. The material is a white copy of the part's own one, so smoothness, shader and
    // shadows stay as they are, and tints (build preview) and the see-through ghosts work as before.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CampPalette
    {
        public const int Size = 32;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        static Texture2D texture;
        static readonly Dictionary<Color32, int> cells = new Dictionary<Color32, int>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        public static int ColorCount => cells.Count;

        // A plain opaque color without texture and glow. Everything else keeps its own material.
        public static bool Fits(Material m) =>
            m.HasProperty(BaseColorId) && m.HasProperty(BaseMapId) && m.GetTexture(BaseMapId) == null && !m.IsKeywordEnabled("_EMISSION")
            && m.GetColor(BaseColorId).a > 0.99f;

        // The shared material for a part and where its color lies. False when the palette is full.
        public static bool TryGet(Material source, out Material material, out Vector2 uv)
        {
            material = null;
            uv = default;
            if (!Fits(source) || !TryCell(source.GetColor(BaseColorId), out int cell))
                return false;

            uv = new Vector2((cell % Size + 0.5f) / Size, (cell / Size + 0.5f) / Size);
            string key = KeyOf(source);
            if (!materials.TryGetValue(key, out material) || material == null)
            {
                material = new Material(source) { name = "Camp Palette", hideFlags = HideFlags.DontSave };
                material.SetColor(BaseColorId, Color.white);
                material.SetTexture(BaseMapId, texture);
                materials[key] = material;
            }

            return true;
        }

        // The look apart from the color.
        static string KeyOf(Material m)
        {
            string smooth = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString("F2") : "-";
            string metal = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic").ToString("F2") : "-";
            string cull = m.HasProperty("_Cull") ? m.GetFloat("_Cull").ToString("F0") : "-";
            return $"{(m.shader != null ? m.shader.GetEntityId().ToString() : "0")}|{smooth}|{metal}|{cull}|{m.renderQueue}";
        }

        static bool TryCell(Color color, out int cell)
        {
            // a new texture (first use, or the old one went with a scene) starts empty
            if (texture == null)
            {
                texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "Camp Palette", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                foreach (KeyValuePair<Color32, int> known in cells)
                    texture.SetPixel(known.Value % Size, known.Value / Size, known.Key);
                texture.Apply(false);
                foreach (Material m in materials.Values)
                    if (m != null)
                        m.SetTexture(BaseMapId, texture);
            }

            Color32 key = color;
            key.a = 255;
            if (cells.TryGetValue(key, out cell))
                return true;
            if (cells.Count >= Size * Size)
                return false;

            cell = cells.Count;
            cells[key] = cell;
            texture.SetPixel(cell % Size, cell / Size, key);
            texture.Apply(false);
            return true;
        }
    }
}
