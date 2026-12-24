using Dustline.Loot;
using UnityEngine;

namespace Dustline.Raid
{
    // What the locked rooms are filled with: the container prefabs and the tier tables (Resources/Keys/KeyContent.asset,
    // written by Dustline > Build Keys). Without it the doors work, but nothing extra stands behind them.
    public sealed class KeyContent : ScriptableObject
    {
        public const string ResourcePath = "Keys/KeyContent";

        public GameObject[] containers = new GameObject[0];
        // Loot_Tier1 and so on
        public LootTable[] tiers = new LootTable[0];

        public static KeyContent Load() => Resources.Load<KeyContent>(ResourcePath);

        // "ArmoredCrate"; null when it is not in the list
        public GameObject Container(string kind)
        {
            foreach (GameObject prefab in containers)
                if (prefab != null && prefab.name == "Container_" + kind)
                    return prefab;
            return null;
        }

        public LootTable Tier(int number) => number >= 1 && number <= tiers.Length ? tiers[number - 1] : null;
    }
}
