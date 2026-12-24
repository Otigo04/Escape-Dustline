using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Quests;
using UnityEngine;

namespace Dustline.Economy
{
    // Goods an accepted quest wants handed in turn up more often while they are missing. There are sixty kinds of goods and a
    // raid finds a handful, so without this a single quest could hang for dozens of raids (tools/economy/sim/quests.js).
    public static class LootWishes
    {
        // chance that a crate or body holds one more thing: a piece a quest is waiting for. About one in a raid.
        public const float CrateChance = 0.12f, BodyChance = 0.05f;

        // What the open quests still miss, counting storage, backpack and safe container. Never null.
        public static List<ItemDefinition> Current()
        {
            var wanted = new List<ItemDefinition>();
            QuestBook book = QuestRuntime.Current;
            ItemCatalog items = book != null ? Resources.Load<ItemCatalog>("ItemCatalog") : null;
            if (items == null)
                return wanted;

            foreach (QuestDef quest in book.Journal(QuestStatus.Active))
                foreach (QuestObjective o in book.Objectives(quest))
                    if (o.kind == QuestKinds.HandIn && items.TryGet(o.item, out ItemDefinition item) && Findable(item)
                        && !wanted.Contains(item) && book.World.Owned(o.item) < o.count)
                        wanted.Add(item);
            return wanted;
        }

        // Goods no trader sells. Material is everywhere, quest items have places of their own, trophies belong to their boss.
        public static bool Findable(ItemDefinition item) =>
            item != null && item.BuyPrice <= 0 && !item.IsEquipment && LootLevels.Graded(item) && !item.HasTag(ItemTag.Trophy);

        // Epic goods from the third loot level, legendary ones from the fourth: never on the first maps.
        public static bool Fits(ItemDefinition item, LootLevel level) => item.Rarity < Rarity.Epic || level.Number >= (int)item.Rarity;

        public static bool TryRoll(IReadOnlyList<ItemDefinition> wanted, LootLevel level, LootSource source, System.Random random, out ItemStack stack)
        {
            stack = default;
            if (wanted == null || wanted.Count == 0 || level == null)
                return false;
            if (random.NextDouble() >= (source == LootSource.Crate ? CrateChance : BodyChance))
                return false;
            ItemDefinition item = wanted[random.Next(wanted.Count)];
            if (!Fits(item, level))
                return false;
            stack = new ItemStack(item, 1);
            return true;
        }
    }
}
