using System.Collections.Generic;
using Dustline.Loot;

namespace Dustline.Economy
{
    // Boss trophies (spec section 18): the first win always drops the trophy, every later win only with RepeatChance.
    public static class BossTrophies
    {
        public const float RepeatChance = 0.25f;

        public static float Chance(string trophyId, IReadOnlyCollection<string> dropped, float repeat = RepeatChance)
        {
            if (dropped != null)
                foreach (string id in dropped)
                    if (id == trophyId)
                        return repeat;
            return 1f;
        }

        // Rolls the trophy of a boss body. Returns the entry to add to the body's guaranteed loot (weight 1), or false.
        // The roll counts as dropped right away, so the next win is a repeat even if this one never leaves the raid.
        public static bool Roll(ItemDefinition trophy, IReadOnlyCollection<string> dropped, System.Random random, out LootEntry entry,
            float repeat = RepeatChance)
        {
            entry = default;
            if (trophy == null || random.NextDouble() >= Chance(trophy.Id, dropped, repeat))
                return false;

            entry = new LootEntry { item = trophy, weight = 1f, minCount = 1, maxCount = 1 };
            return true;
        }
    }
}
