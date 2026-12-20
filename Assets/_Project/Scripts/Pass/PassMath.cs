using System;
using System.Collections.Generic;

namespace Dustline.Pass
{
    // The pure numbers of the pass (spec P5): tier from SP, overflow, daily cap, catch-up, the daily and weekly draw.
    public static class PassMath
    {
        // Tiers reached with this many SP (0 .. tier count).
        public static int TierFor(PassPack pack, int sp)
        {
            int sum = 0, tier = 0;
            foreach (PassTier t in pack.season_pass.tiers)
            {
                sum += t.sp;
                if (sp < sum)
                    break;
                tier++;
            }
            return tier;
        }

        // SP needed for the start of a tier (tier 1 = 0).
        public static int SpAtTierStart(PassPack pack, int tier)
        {
            int sum = 0;
            for (int i = 0; i < tier - 1 && i < pack.season_pass.tiers.Count; i++)
                sum += pack.season_pass.tiers[i].sp;
            return sum;
        }

        // Overflow levels reached after the last tier (0 .. max).
        public static int OverflowFor(PassPack pack, int sp)
        {
            PassOverflow o = pack.season_pass.overflow;
            int over = sp - pack.SpToFinish;
            if (over <= 0 || o.every_sp <= 0)
                return 0;
            return Math.Min(o.max, over / o.every_sp);
        }

        // The highest SP that still counts: the last tier plus all overflow levels.
        public static int MaxSp(PassPack pack) => pack.SpToFinish + Math.Max(0, pack.season_pass.overflow.max) * Math.Max(0, pack.season_pass.overflow.every_sp);

        // Behind the linear plan by more than behind_tiers: day-capped SP count with the catch-up multiplier.
        public static bool IsBehind(PassPack pack, int tier, int dayIndex)
        {
            float expected = dayIndex / (float)pack.Days * pack.TierCount;
            return expected - tier > pack.season_pass.sp.catchup.behind_tiers;
        }

        // How much of a day-capped gain counts: never above the cap, the cap and the gain grow with catch-up.
        public static int CappedGain(int amount, int dayDone, int cap, float mult)
        {
            int gain = (int)Math.Round(amount * mult);
            int room = (int)Math.Round(cap * mult) - dayDone;
            return Math.Max(0, Math.Min(gain, room));
        }

        // A stable hash (FNV-1a), the same on every device, so all players draw the same challenges without a server.
        public static uint Hash(string text)
        {
            uint h = 2166136261;
            foreach (char c in text)
            {
                h ^= c;
                h *= 16777619;
            }
            return h;
        }

        // Draws n ids from the pool, deterministic for the seed. Ids in avoid are only used if the pool runs out.
        public static List<PassChallenge> Draw(IList<PassChallenge> pool, int n, string seed, ICollection<string> avoid)
        {
            var fresh = new List<PassChallenge>();
            var used = new List<PassChallenge>();
            foreach (PassChallenge c in pool)
                (avoid != null && avoid.Contains(c.id) ? used : fresh).Add(c);

            uint state = Hash(seed) | 1u;
            Shuffle(fresh, ref state);
            Shuffle(used, ref state);
            fresh.AddRange(used);
            if (fresh.Count > n)
                fresh.RemoveRange(n, fresh.Count - n);
            return fresh;
        }

        static void Shuffle(List<PassChallenge> list, ref uint state)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                // xorshift32
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                int j = (int)(state % (uint)(i + 1));
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
