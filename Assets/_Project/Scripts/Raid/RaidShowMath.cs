using System;
using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Profile;

namespace Dustline.Raid
{
    // The numbers behind the raid result show: personal records, when each item appears, how the XP bar runs.
    // No UI here, so it can be tested.
    public static class RaidShowMath
    {
        // ----- records -----

        // Writes the bests of a finished raid into the statistics. Loot only counts when it came home.
        // The first value ever is no record: there was nothing to beat.
        public static (bool loot, bool kills) UpdateRecords(PlayerStats stats, bool extracted, int lootValue, int kills)
        {
            bool loot = extracted && lootValue > stats.bestLootValue;
            bool loudLoot = loot && stats.bestLootValue > 0;
            if (loot)
                stats.bestLootValue = lootValue;

            bool more = kills > stats.bestKills;
            bool loudKills = more && stats.bestKills > 0;
            if (more)
                stats.bestKills = kills;
            return (loudLoot, loudKills);
        }

        // ----- items -----

        public const float FirstItem = 0.45f;
        const float SlowStep = 0.16f;
        const float AllItems = 2.4f;
        const float RareHold = 0.35f;

        // The best comes last: by rarity, then by value.
        public static void SortForShow(List<ItemStack> stacks) => stacks.Sort((a, b) =>
        {
            int byRarity = a.Item.Rarity.CompareTo(b.Item.Rarity);
            return byRarity != 0 ? byRarity : ((long)a.Item.SellValue * a.Count).CompareTo((long)b.Item.SellValue * b.Count);
        });

        // Seconds after the start at which each item shows up. Many items come faster; before an epic one or better
        // there is a short breath.
        public static float[] Times(IReadOnlyList<Rarity> rarities)
        {
            var times = new float[rarities.Count];
            float step = rarities.Count > 0 ? Math.Min(SlowStep, AllItems / rarities.Count) : 0f;
            float t = FirstItem;
            for (int i = 0; i < times.Length; i++)
            {
                if (rarities[i] >= Rarity.Epic)
                    t += RareHold;
                times[i] = t;
                t += step;
            }
            return times;
        }

        // ----- XP bar -----

        // Level, XP in it and what it needs, after `gained` XP from the given start.
        public static (int level, int xp, int toNext) XpAt(int startLevel, int startXp, int gained)
        {
            int level = startLevel;
            long xp = (long)startXp + gained;
            while (level < PlayerProfile.MaxLevel && xp >= PlayerProfile.XpForLevel(level))
            {
                xp -= PlayerProfile.XpForLevel(level);
                level++;
            }
            return level >= PlayerProfile.MaxLevel ? (level, 0, 0) : (level, (int)xp, PlayerProfile.XpForLevel(level));
        }
    }
}
