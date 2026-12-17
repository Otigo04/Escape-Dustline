using UnityEngine;

namespace Dustline.Profile
{
    // Fixed color choices for skin and hair, so every combination looks good together.
    public static class CharacterPalette
    {
        public static readonly Color[] SkinTones =
        {
            new Color(0.98f, 0.82f, 0.70f),
            new Color(0.91f, 0.72f, 0.56f),
            new Color(0.77f, 0.56f, 0.40f),
            new Color(0.58f, 0.39f, 0.27f),
            new Color(0.40f, 0.26f, 0.18f)
        };

        public static readonly Color[] HairColors =
        {
            new Color(0.12f, 0.10f, 0.09f),
            new Color(0.35f, 0.22f, 0.12f),
            new Color(0.72f, 0.52f, 0.24f),
            new Color(0.88f, 0.76f, 0.46f),
            new Color(0.62f, 0.20f, 0.14f),
            new Color(0.78f, 0.78f, 0.80f),
            new Color(0.25f, 0.45f, 0.85f),
            new Color(0.80f, 0.30f, 0.60f)
        };

        public static Color Skin(int index) => SkinTones[Mathf.Clamp(index, 0, SkinTones.Length - 1)];
        public static Color Hair(int index) => HairColors[Mathf.Clamp(index, 0, HairColors.Length - 1)];
    }
}
