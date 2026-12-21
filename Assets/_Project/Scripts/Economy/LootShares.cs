using System.Collections.Generic;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Economy
{
    // Mixes the economy's goods (barter goods, valuables) into a loot table (spec section 13): they make up the table's
    // share of the total weight, split by rarity, and goods with a tag the spot prefers come PreferFactor times as often.
    public static class LootShares
    {
        public const float PreferFactor = 3f;

        // The table's entries without the old gear entries (ids in gear), plus the given gear: each piece gets its percent of
        // the table's ordinary weight (without gear and economy goods). Runs before Mix.
        public static LootEntry[] WithGear(IReadOnlyList<LootEntry> current, ICollection<string> own, ICollection<string> gear,
            IReadOnlyList<(ItemDefinition item, int percent)> additions)
        {
            var result = new List<LootEntry>();
            float ordinary = 0f;
            foreach (LootEntry entry in current)
            {
                if (entry.item != null && gear.Contains(entry.item.Id))
                    continue;
                result.Add(entry);
                if (entry.item != null && !own.Contains(entry.item.Id))
                    ordinary += Mathf.Max(0f, entry.weight);
            }

            foreach (var (item, percent) in additions)
                if (item != null && percent > 0 && ordinary > 0f)
                    result.Add(new LootEntry { item = item, weight = ordinary * percent / 100f, minCount = 1, maxCount = 1 });
            return result.ToArray();
        }

        // The table's entries without the old economy entries (items in own), plus the new ones.
        public static LootEntry[] Mix(IReadOnlyList<LootEntry> current, ICollection<string> own, IReadOnlyList<ItemDefinition> goods,
            EconomyContent.Share share)
        {
            var result = new List<LootEntry>();
            float kept = 0f;
            foreach (LootEntry entry in current)
            {
                if (entry.item != null && own.Contains(entry.item.Id))
                    continue;
                result.Add(entry);
                kept += Mathf.Max(0f, entry.weight);
            }

            float percent = Mathf.Clamp(share.Percent, 0, 95);
            if (kept <= 0f || percent <= 0f)
                return result.ToArray();

            // trophies never come from crates, and rarities without weight are left out
            var pool = new List<ItemDefinition>();
            var perRarity = new Dictionary<Rarity, int>();
            foreach (ItemDefinition item in goods)
            {
                if (item == null || item.HasTag(ItemTag.Trophy) || RarityWeight(share, item.Rarity) <= 0f)
                    continue;
                pool.Add(item);
                perRarity[item.Rarity] = perRarity.TryGetValue(item.Rarity, out int n) ? n + 1 : 1;
            }

            var raw = new float[pool.Count];
            float rawTotal = 0f;
            for (int i = 0; i < pool.Count; i++)
            {
                ItemDefinition item = pool[i];
                raw[i] = RarityWeight(share, item.Rarity) / perRarity[item.Rarity] * ((item.Tags & share.Prefer) != 0 ? PreferFactor : 1f);
                rawTotal += raw[i];
            }

            if (rawTotal <= 0f)
                return result.ToArray();

            float target = kept * percent / (100f - percent);
            for (int i = 0; i < pool.Count; i++)
            {
                ItemDefinition item = pool[i];
                // cheap stackable things come in small piles
                int max = item.Rarity == Rarity.Common && item.MaxStack > 1 ? Mathf.Min(3, item.MaxStack) : 1;
                result.Add(new LootEntry { item = item, weight = raw[i] / rawTotal * target, minCount = 1, maxCount = max });
            }

            return result.ToArray();
        }

        // Share of the table's weight that the items in own take, from 0 to 1.
        public static float ShareOf(IReadOnlyList<LootEntry> entries, ICollection<string> own)
        {
            float all = 0f, mine = 0f;
            foreach (LootEntry entry in entries)
            {
                if (entry.item == null || entry.weight <= 0f)
                    continue;
                all += entry.weight;
                if (own.Contains(entry.item.Id))
                    mine += entry.weight;
            }
            return all > 0f ? mine / all : 0f;
        }

        static float RarityWeight(EconomyContent.Share share, Rarity rarity)
        {
            int i = (int)rarity;
            return share.RarityWeights != null && i >= 0 && i < share.RarityWeights.Length ? share.RarityWeights[i] : 0f;
        }
    }
}
