using UnityEngine;

namespace Dustline.Loot
{
    // The six rarity tiers from the GDD. The order is the tier number minus one.
    public enum Rarity
    {
        Common,
        Uncommon,
        Rare,
        Epic,
        Legendary,
        Unique
    }

    public static class RarityColors
    {
        // Gray, green, blue, purple, gold, red (GDD colors).
        static readonly Color[] colors =
        {
            new Color(0.62f, 0.62f, 0.62f),
            new Color(0.30f, 0.80f, 0.30f),
            new Color(0.25f, 0.50f, 0.95f),
            new Color(0.65f, 0.30f, 0.85f),
            new Color(1.00f, 0.78f, 0.20f),
            new Color(0.90f, 0.20f, 0.20f)
        };

        public static Color Get(Rarity rarity)
        {
            int index = (int)rarity;
            return index >= 0 && index < colors.Length ? colors[index] : Color.white;
        }
    }
}
