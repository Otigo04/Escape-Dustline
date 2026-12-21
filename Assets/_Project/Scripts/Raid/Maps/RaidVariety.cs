using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Content of a map that only shows up in some raids: an enemy camp, a roadblock, a stash, a wrecked convoy with its
    // loot. The layouts tag containers, props and squads with a variant id; the builder puts each variant's things under
    // one RaidVariantMark, and RaidVariants rolls at raid start which variants stay. Variants of the same group exclude
    // each other: exactly one of them is picked, by their chances as weights.
    public sealed class MapVariant
    {
        public readonly string Id;
        public readonly float Chance;
        public readonly string Group;

        public MapVariant(string id, float chance, string group = null)
        {
            Id = id;
            Chance = chance;
            Group = group;
        }
    }

    public static class RaidVariety
    {
        // The ids of the variants that are in this raid. Same seed, same raid.
        public static HashSet<string> Roll(IReadOnlyList<MapVariant> variants, int seed)
        {
            var random = new System.Random(seed);
            var active = new HashSet<string>();
            var groups = new Dictionary<string, List<MapVariant>>();
            foreach (MapVariant v in variants)
            {
                if (string.IsNullOrEmpty(v.Group))
                {
                    if (random.NextDouble() < v.Chance)
                        active.Add(v.Id);
                    continue;
                }

                if (!groups.TryGetValue(v.Group, out List<MapVariant> list))
                    groups[v.Group] = list = new List<MapVariant>();
                list.Add(v);
            }

            // in the order the groups first appear, so the roll does not depend on dictionary order
            var seen = new HashSet<string>();
            foreach (MapVariant v in variants)
            {
                if (string.IsNullOrEmpty(v.Group) || !seen.Add(v.Group))
                    continue;
                List<MapVariant> list = groups[v.Group];
                float total = 0f;
                foreach (MapVariant g in list)
                    total += Mathf.Max(0f, g.Chance);
                double pick = random.NextDouble() * total;
                foreach (MapVariant g in list)
                {
                    pick -= Mathf.Max(0f, g.Chance);
                    if (pick < 0 || g == list[list.Count - 1])
                    {
                        active.Add(g.Id);
                        break;
                    }
                }
            }

            return active;
        }

        // The small containers (an ammo can, a footlocker, a scrap pile) hold little and never roll the zone's bonus
        // table: more containers on the maps should mostly mean more small finds, not more of the best loot.
        public static readonly string[] SmallContainers = { "AmmoCan", "Footlocker", "ScrapPile" };

        public static bool IsSmall(string model) => System.Array.IndexOf(SmallContainers, model) >= 0;

        public static int BonusTier(string model, int zoneTier) => IsSmall(model) ? 0 : zoneTier;
    }
}
