using System.Collections.Generic;
using System.Globalization;
using Dustline.Economy;
using Dustline.Loot;

namespace Dustline.Store
{
    // The chance of every single thing in a crate, from the same weights Crates.Pick draws with. Crystals can be bought, so
    // the stores want the odds shown before the crate is opened.
    public static class CrateOdds
    {
        // For one draw that gives at least this rarity, most likely first. The chances add up to 1.
        public static List<(CrateDrop drop, float chance)> PerReward(CrateType crate, Rarity atLeast)
        {
            float total = 0f;
            foreach (CrateDrop d in crate.Drops)
                if (d.Rarity >= atLeast)
                    total += d.Weight;

            var odds = new List<(CrateDrop drop, float chance)>();
            foreach (CrateDrop d in crate.Drops)
                if (d.Rarity >= atLeast && total > 0f)
                    odds.Add((d, d.Weight / total));
            odds.Sort((a, b) => b.chance.CompareTo(a.chance));
            return odds;
        }

        // small chances keep two digits, so nothing is ever shown as 0 %
        public static string Percent(float chance) =>
            (chance * 100f).ToString(chance < 0.01f ? "0.00" : "0.0", CultureInfo.InvariantCulture) + "%";
    }
}
