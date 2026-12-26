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
        // Player level needed to expand to this rank. 0 = use TraderLevelGates (the built-in table).
        public int minLevel;
    }

    // Player level each trader rank asks for (docs/analyse-progression.md, F2), so levels matter and the best
    // goods do not arrive in the first week. Index 0 is rank 1 (always open); new traders without an entry have no gate.
    public static class TraderLevelGates
    {
        static readonly System.Collections.Generic.Dictionary<string, int[]> Table = new System.Collections.Generic.Dictionary<string, int[]>
        {
            { "weapon_dealer", new[] { 0, 5, 12, 20, 30 } },
            { "armor_dealer", new[] { 0, 5, 13, 22 } },
            { "quartermaster", new[] { 0, 2, 6, 12 } },
            { "scrap_dealer", new[] { 0, 2, 5, 10 } },
        };

        // rank is 1-based (the level of the post the player expands to)
        public static int For(string traderId, int rank)
        {
            if (traderId == null || !Table.TryGetValue(traderId, out int[] levels))
                return 0;
            int index = rank - 1;
            return index >= 0 && index < levels.Length ? levels[index] : 0;
        }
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

        // the restock the shelves were last filled at, and what was bought since (TraderRestock)
        public long restock;
        // the last time the owner of the server filled them (TraderShelves)
        public long mark;
        public System.Collections.Generic.List<SoldDeal> sold = new System.Collections.Generic.List<SoldDeal>();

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

        // Player level the next rank asks for, 0 if none (or at the top).
        public static int RequiredLevel(GameState state, TraderStock stock)
        {
            TraderRank next = Next(state, stock);
            if (next == null)
                return 0;
            return next.minLevel > 0 ? next.minLevel : TraderLevelGates.For(stock.Id, state.Trader(stock.Id).level + 1);
        }

        public static bool LevelMet(GameState state, TraderStock stock) => state.Profile.Level >= RequiredLevel(state, stock);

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
                default: done = quest.item != null ? state.CountOwned(quest.item) : 0; break;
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

        // Everything the next level asks for is there: player level, quests done, coins and materials in the camp.
        public static bool CanExpand(GameState state, TraderStock stock)
        {
            TraderRank next = Next(state, stock);
            if (next == null || state.Wallet.Coins < next.coins || !LevelMet(state, stock))
                return false;

            foreach (Quest quest in next.quests)
                if (Done(state, stock, quest) < quest.count)
                    return false;

            foreach (Ingredient material in next.materials)
                if (state.CountOwned(material.item) < Needed(next, material.item))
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
                {
                    state.TakeOwned(quest.item, quest.count);
                    Pass.Progress.HandIn(quest.item, quest.count);
                }
            foreach (Ingredient material in next.materials)
                state.TakeOwned(material.item, material.count);
            state.Wallet.TrySpend(Economy.Currency.Coins, next.coins);
            // a trader level is the story quest of the season pass
            Pass.Progress.Emit("quest_story");
            state.NotifyStatsChanged();
            return true;
        }
    }
}
