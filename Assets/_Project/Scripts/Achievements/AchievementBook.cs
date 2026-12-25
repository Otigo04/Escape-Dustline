using System;
using System.Collections.Generic;
using Dustline.Economy;
using Dustline.Save;

namespace Dustline.Achievements
{
    // What a claim paid. Any is false: nothing was waiting.
    public struct AchievementReward
    {
        public int Tiers;
        public int Coins;
        public int Crystals;
        public bool Any => Tiers > 0;
    }

    // One real raid as the achievements count it (not the tutorial, not the arena). Plain data, so tests build it by hand.
    public struct AchievementRaid
    {
        public string Map;
        // null: not known
        public string Exit;
        public bool Extracted, Night, VeryHard;
        public int Kills, Bosses, Loot, Doors;
    }

    // The achievements of one save: what is reached, what is paid. Plain C#, holds nothing itself: everything stands in the
    // GameState, so it can be made anew at any time.
    public readonly struct AchievementBook
    {
        readonly GameState state;

        SavedAchievements Save => state.AchievementsSave;

        public AchievementBook(GameState state) => this.state = state;

        // ----- reading -----

        public int Value(Achievement a) => a.Value(state);

        // How many tiers are reached.
        public int Reached(Achievement a)
        {
            int value = Value(a), tier = 0;
            while (tier < a.Tiers && value >= a.Goals[tier])
                tier++;
            return tier;
        }

        public bool Claimed(Achievement a, int tier) => Save.claimed.Contains(Key(a, tier));

        // The tier the player works on or can claim: the first one that is not paid, a.Tiers when all are.
        public int Open(Achievement a)
        {
            int tier = 0;
            while (tier < a.Tiers && Claimed(a, tier))
                tier++;
            return tier;
        }

        public AchievementReward Ready(Achievement a)
        {
            var reward = new AchievementReward();
            int reached = Reached(a);
            for (int tier = 0; tier < reached; tier++)
                if (!Claimed(a, tier))
                {
                    reward.Tiers++;
                    reward.Coins += a.Coins(tier);
                    reward.Crystals += a.CrystalsAt(tier);
                }
            return reward;
        }

        // Tiers with a reward waiting, in one group or in all.
        public int Waiting(AchievementGroup? group = null)
        {
            int n = 0;
            foreach (Achievement a in AchievementList.All)
                if (group == null || a.Group == group)
                    n += Ready(a).Tiers;
            return n;
        }

        // ----- rewards -----

        // Pays every reached tier that was not paid before. Written down as paid before the money moves: the windows look at the
        // save on every change of the wallet, also in the middle of this. Both are in the same save file, so whatever
        // happens to the app, either both are kept or none.
        public AchievementReward Claim(params Achievement[] list)
        {
            var sum = new AchievementReward();
            foreach (Achievement a in list)
            {
                AchievementReward ready = Ready(a);
                if (!ready.Any)
                    continue;
                int reached = Reached(a);
                for (int tier = 0; tier < reached; tier++)
                    if (!Claimed(a, tier))
                        Save.claimed.Add(Key(a, tier));
                sum.Tiers += ready.Tiers;
                sum.Coins += ready.Coins;
                sum.Crystals += ready.Crystals;
            }

            if (!sum.Any)
                return sum;
            state.Wallet.Add(Currency.Coins, sum.Coins);
            state.Wallet.Add(Currency.Crystals, sum.Crystals);
            state.NotifyStatsChanged();
            return sum;
        }

        public AchievementReward ClaimAll() => Claim(AchievementList.All);

        // ----- counting -----

        public void RaidEnded(AchievementRaid raid)
        {
            SavedAchievements save = Save;
            save.doorsOpened += Math.Max(0, raid.Doors);
            if (raid.Bosses >= 2)
                save.doubleBosses++;
            if (!raid.Extracted)
                return;

            // every death breaks the row, also a raid that was left (GameState.ResolveAbandonedRaid)
            if (save.deathsSeen != state.Stats.deaths)
                save.streak = 0;
            save.deathsSeen = state.Stats.deaths;
            save.streak++;
            save.bestStreak = Math.Max(save.bestStreak, save.streak);

            if (raid.Night)
                save.nightRuns++;
            if (raid.VeryHard)
                save.hardRuns++;
            if (raid.Bosses > 0)
                save.bossRuns++;
            if (raid.Kills == 0 && raid.Loot >= AchievementList.QuietLoot)
                save.quietRuns++;
            Enter(save.maps, raid.Map);
            if (!string.IsNullOrEmpty(raid.Exit))
                Enter(save.exits, raid.Map + ":" + raid.Exit);
        }

        static void Enter(List<string> list, string id)
        {
            if (!string.IsNullOrEmpty(id) && !list.Contains(id))
                list.Add(id);
        }

        public void Crafted() => Save.craftJobs++;

        public void Sold(int coins) => Save.soldCoins = (int)Math.Min(int.MaxValue, (long)Save.soldCoins + Math.Max(0, coins));

        // ----- telling -----

        // One line about everything reached since the last time, null if there is nothing new. Many at once (an older save, a
        // great raid) are one line as well.
        public string TakeNews()
        {
            int n = 0;
            string name = null;
            foreach (Achievement a in AchievementList.All)
            {
                int reached = Reached(a);
                bool fresh = false;
                for (int tier = 0; tier < reached; tier++)
                {
                    string key = Key(a, tier);
                    if (Save.told.Contains(key))
                        continue;
                    Save.told.Add(key);
                    if (Claimed(a, tier))
                        continue;
                    fresh = true;
                    n++;
                }
                if (fresh)
                    name = a.TierName(reached - 1);
            }
            return n == 0 ? null : n == 1 ? $"Achievement: {name}. Your reward is waiting" : $"{n} achievements reached. Claim them on the Character screen";
        }

        static string Key(Achievement a, int tier) => a.Id + ":" + (tier + 1);
    }
}
