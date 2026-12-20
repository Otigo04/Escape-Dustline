using System.Collections.Generic;
using Dustline.Loot;

namespace Dustline.Raid
{
    // How much experience a raid gives. Pure numbers, so it can be tested and balanced in one place.
    // Playtest 2026-12-19: levelling was far too fast, the numbers went down to a third.
    // MVP check P0-3 (2026-12-20): with the level gates that left an hour without a level-up after the tutorial,
    // so kills, extraction and loot give more again (sell value of the extracted items / 15).
    public static class RaidRewards
    {
        public const int XpPerKill = 12;
        public const int XpExtractBonus = 50;
        public const int XpSurviveConsolation = 3;
        public const int LootValueDivisor = 15;

        public static int Xp(RaidState outcome, int kills, IEnumerable<ItemStack> items)
        {
            int xp = kills * XpPerKill;
            if (outcome != RaidState.Extracted)
                return xp + XpSurviveConsolation;

            long lootValue = 0;
            if (items != null)
                foreach (ItemStack stack in items)
                    if (!stack.IsEmpty)
                        lootValue += (long)stack.Item.SellValue * stack.Count;

            return xp + XpExtractBonus + (int)System.Math.Min(lootValue / LootValueDivisor, 100000);
        }
    }
}
