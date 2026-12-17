using System.Collections.Generic;
using Dustline.Loot;

namespace Dustline.Raid
{
    // How much experience a raid gives. Pure numbers, so it can be tested and balanced in one place.
    public static class RaidRewards
    {
        public const int XpPerKill = 15;
        public const int XpExtractBonus = 40;
        public const int XpSurviveConsolation = 10;
        public const int LootValueDivisor = 10;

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
