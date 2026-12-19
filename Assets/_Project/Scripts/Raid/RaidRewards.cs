using System.Collections.Generic;
using Dustline.Loot;

namespace Dustline.Raid
{
    // How much experience a raid gives. Pure numbers, so it can be tested and balanced in one place.
    // Playtest 2026-12-19: levelling was far too fast, the numbers are about a third of what they were.
    public static class RaidRewards
    {
        public const int XpPerKill = 5;
        public const int XpExtractBonus = 15;
        public const int XpSurviveConsolation = 3;
        public const int LootValueDivisor = 30;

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
