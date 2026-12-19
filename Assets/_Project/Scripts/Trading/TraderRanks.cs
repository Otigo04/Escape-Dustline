using System;
using Dustline.Crafting;
using Dustline.Loot;
using Dustline.Save;

namespace Dustline.Trading
{
    // What has to be done before a trader's post can be expanded.
    public enum QuestKind
    {
        Extract,
        SearchCrates,
        DefeatEnemies,
        DefeatRaiders,
        DefeatBoss,
        HandIn,
        SearchBodies,
        ThrowGrenades,
        // count is coins: the value of the loot brought home from raids
        LootValue
    }

    [Serializable]
    public class Quest
    {
        public QuestKind kind;
        // HandIn only: what the trader wants, taken from the storage on the expansion
        public ItemDefinition item;
        public int count = 1;
    }

    // One level of a trader: the goods it adds and what it takes to get there (nothing for the first level).
    [Serializable]
    public class TraderRank
    {
        // the name of the level and what the trader says about the job
        public string title = "";
        [UnityEngine.TextArea] public string story = "";
        public ItemDefinition[] items = Array.Empty<ItemDefinition>();
        public Quest[] quests = Array.Empty<Quest>();
        public int coins;
        public Ingredient[] materials = Array.Empty<Ingredient>();
    }

    // Where the player stands with one trader. Quests count from the last level up, so the old numbers are kept.
    [Serializable]
    public class TraderProgress
    {
        public string id;
        public int level = 1;
        public int baseExtractions;
        public int baseSearched;
        public int baseKills;
        public int baseRaiders;
        public int baseBosses;
        public int baseBodies;
        public int baseGrenades;
        public int baseLootValue;

        public void CountFrom(Profile.PlayerStats stats)
        {
            baseExtractions = stats.extractions;
            baseSearched = stats.containersSearched;
            baseKills = stats.Kills;
            baseRaiders = stats.raiderKills;
            baseBosses = stats.bossKills;
            baseBodies = stats.bodiesSearched;
            baseGrenades = stats.grenadesThrown;
            baseLootValue = stats.lootValue;
        }
    }

    public static class TraderService
    {
        // The next level, or null at the top.
        public static TraderRank Next(GameState state, TraderStock stock)
        {
            int level = state.Trader(stock.Id).level;
            return level < stock.Ranks.Length ? stock.Ranks[level] : null;
        }

        public static int Done(GameState state, TraderStock stock, Quest quest)
        {
            TraderProgress from = state.Trader(stock.Id);
            var stats = state.Stats;
            int done;
            switch (quest.kind)
            {
                case QuestKind.Extract: done = stats.extractions - from.baseExtractions; break;
                case QuestKind.SearchCrates: done = stats.containersSearched - from.baseSearched; break;
                case QuestKind.DefeatEnemies: done = stats.Kills - from.baseKills; break;
                case QuestKind.DefeatRaiders: done = stats.raiderKills - from.baseRaiders; break;
                case QuestKind.DefeatBoss: done = stats.bossKills - from.baseBosses; break;
                case QuestKind.SearchBodies: done = stats.bodiesSearched - from.baseBodies; break;
                case QuestKind.ThrowGrenades: done = stats.grenadesThrown - from.baseGrenades; break;
                case QuestKind.LootValue: done = stats.lootValue - from.baseLootValue; break;
                default: done = quest.item != null ? state.Storage.CountOf(quest.item) : 0; break;
            }

            return Math.Max(0, Math.Min(done, quest.count));
        }

        public static string Describe(Quest quest)
        {
            switch (quest.kind)
            {
                case QuestKind.Extract: return "Extract from raids";
                case QuestKind.SearchCrates: return "Search crates";
                case QuestKind.DefeatEnemies: return "Defeat enemies";
                case QuestKind.DefeatRaiders: return "Defeat raiders";
                case QuestKind.DefeatBoss: return "Defeat the Warlord";
                case QuestKind.SearchBodies: return "Search bodies";
                case QuestKind.ThrowGrenades: return "Throw grenades";
                case QuestKind.LootValue: return "Bring home loot worth (coins)";
                default: return "Hand in " + (quest.item != null ? quest.item.DisplayName : "goods");
            }
        }

        // Everything the next level asks for is there: quests done, coins and materials in the camp.
        public static bool CanExpand(GameState state, TraderStock stock)
        {
            TraderRank next = Next(state, stock);
            if (next == null || state.Wallet.Coins < next.coins)
                return false;

            foreach (Quest quest in next.quests)
                if (Done(state, stock, quest) < quest.count)
                    return false;

            foreach (Ingredient material in next.materials)
                if (state.Storage.CountOf(material.item) < Needed(next, material.item))
                    return false;

            return true;
        }

        // materials and goods to hand in can be the same item
        static int Needed(TraderRank rank, ItemDefinition item)
        {
            int n = 0;
            foreach (Ingredient material in rank.materials)
                if (material.item == item)
                    n += material.count;
            foreach (Quest quest in rank.quests)
                if (quest.kind == QuestKind.HandIn && quest.item == item)
                    n += quest.count;
            return n;
        }

        public static bool Expand(GameState state, TraderStock stock)
        {
            if (!CanExpand(state, stock))
                return false;

            TraderRank next = Next(state, stock);
            TraderProgress progress = state.Trader(stock.Id);
            progress.level++;
            progress.CountFrom(state.Stats);

            foreach (Quest quest in next.quests)
                if (quest.kind == QuestKind.HandIn && quest.item != null)
                    state.Storage.Remove(quest.item, quest.count);
            foreach (Ingredient material in next.materials)
                state.Storage.Remove(material.item, material.count);
            state.Wallet.TrySpend(Economy.Currency.Coins, next.coins);
            state.NotifyStatsChanged();
            return true;
        }
    }
}
