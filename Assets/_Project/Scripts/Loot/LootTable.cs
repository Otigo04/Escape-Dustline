using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Loot
{
    [Serializable]
    public struct LootEntry
    {
        public ItemDefinition item;
        [Min(0f)] public float weight;
        [Min(1)] public int minCount;
        [Min(1)] public int maxCount;
    }

    // Weighted drop list. The weights carry the rarity shares (GDD: 47/25/15/8/4/1 %), tuned per table.
    [CreateAssetMenu(menuName = "Dustline/Loot Table", fileName = "LootTable")]
    public class LootTable : ScriptableObject
    {
        [SerializeField] LootEntry[] entries = Array.Empty<LootEntry>();
        [SerializeField, Min(0)] int minRolls = 1;
        [SerializeField, Min(0)] int maxRolls = 2;

        public IReadOnlyList<LootEntry> Entries => entries;
        public int MinRolls => Mathf.Max(0, minRolls);
        public int MaxRolls => Mathf.Max(MinRolls, maxRolls);

        public static LootTable CreateRuntime(LootEntry[] entries, int minRolls, int maxRolls)
        {
            var table = CreateInstance<LootTable>();
            table.entries = entries;
            table.minRolls = minRolls;
            table.maxRolls = maxRolls;
            return table;
        }

        // Picks one entry. selector01 chooses the entry by weight, count01 chooses the amount. Both are in [0, 1].
        // byRarity: factors on the weights (Economy.LootControl), null for none.
        public bool TryPick(float selector01, float count01, out ItemStack stack, float[] byRarity = null)
        {
            stack = default;

            float total = 0f;
            foreach (LootEntry entry in entries)
                if (IsValid(entry))
                    total += WeightOf(entry, byRarity);

            if (total <= 0f)
                return false;

            float target = Mathf.Clamp01(selector01) * total;
            float cumulative = 0f;
            LootEntry chosen = default;
            bool found = false;

            foreach (LootEntry entry in entries)
            {
                if (!IsValid(entry) || WeightOf(entry, byRarity) <= 0f)
                    continue;

                chosen = entry;
                found = true;
                cumulative += WeightOf(entry, byRarity);
                if (target < cumulative)
                    break;
            }

            if (!found)
                return false;

            int min = Mathf.Max(1, chosen.minCount);
            int max = Mathf.Max(min, chosen.maxCount);
            int count = Mathf.Min(max, min + Mathf.FloorToInt(Mathf.Clamp01(count01) * (max - min + 1)));

            stack = new ItemStack(chosen.item, count);
            return true;
        }

        // Rolls the whole table and appends the results.
        public void Roll(System.Random random, List<ItemStack> results, float[] byRarity = null)
        {
            int rolls = random.Next(MinRolls, MaxRolls + 1);
            for (int i = 0; i < rolls; i++)
            {
                if (TryPick((float)random.NextDouble(), (float)random.NextDouble(), out ItemStack stack, byRarity))
                    results.Add(stack);
            }
        }

        static float WeightOf(in LootEntry entry, float[] byRarity) =>
            byRarity == null ? entry.weight : entry.weight * byRarity[Mathf.Min((int)entry.item.Rarity, byRarity.Length - 1)];

        static bool IsValid(LootEntry entry) => entry.item != null && entry.weight > 0f;
    }
}
