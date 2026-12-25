using System.Collections.Generic;
using System.Linq;
using Dustline.Enemies;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Economy
{
    // What a container really gives: opens it many times with the code of the game. For the loot control panel and its tests.
    public sealed class LootPreview
    {
        public const int Rolls = 1500;

        // per opening
        public float Things, Worth;
        // chance that at least one piece of gear, valuable or barter good of this rarity is inside
        public readonly float[] Rarities = new float[6];
        // chance that at least one is inside, the most frequent first
        public List<(ItemDefinition item, float chance)> Items = new List<(ItemDefinition, float)>();

        public static LootSource SourceOf(LootGroup group)
        {
            switch (group)
            {
                case LootGroup.Locked: return LootSource.Locked;
                case LootGroup.Bodies: return LootSource.Body;
                case LootGroup.Home: return LootSource.Home;
                case LootGroup.Bosses: return LootSource.Boss;
                default: return LootSource.Crate;
            }
        }

        // odds null: without the control panel.
        public static LootPreview Of(ContainerDefinition box, LootGroup group, LootLevel level, LootOdds odds, int rolls = Rolls)
        {
            var preview = new LootPreview();
            LootBonus bonus = box.Bonus;
            // the crates of an event have the best table on top (Raid.EventLoot)
            EnemyContent content = group == LootGroup.Event ? EnemyContent.Load() : null;
            if (content != null)
                bonus = new LootBonus(content.LootFor(EnemyTier.Champion), 1, 2);
            var seen = new Dictionary<ItemDefinition, int>();
            var here = new HashSet<ItemDefinition>();
            for (int seed = 0; seed < rolls; seed++)
            {
                here.Clear();
                foreach (GridInventory.Entry e in ContainerLoot.Roll(box.Table, box.MinItems, box.MaxItems, new System.Random(seed * 7919 + 17), box.Guaranteed, bonus,
                    level: level, source: SourceOf(group), odds: odds).Items)
                {
                    preview.Things++;
                    preview.Worth += e.Item.SellValue * e.Count;
                    here.Add(e.Item);
                }
                for (int r = 0; r < 6; r++)
                    if (here.Any(i => (int)i.Rarity == r && LootLevels.Graded(i)))
                        preview.Rarities[r]++;
                foreach (ItemDefinition item in here)
                    seen[item] = seen.TryGetValue(item, out int n) ? n + 1 : 1;
            }
            preview.Things /= rolls;
            preview.Worth /= rolls;
            for (int r = 0; r < 6; r++)
                preview.Rarities[r] /= rolls;
            preview.Items = seen.OrderByDescending(s => s.Value).ThenBy(s => s.Key.Id, System.StringComparer.Ordinal).Select(s => (s.Key, s.Value / (float)rolls)).ToList();
            return preview;
        }
    }
}
