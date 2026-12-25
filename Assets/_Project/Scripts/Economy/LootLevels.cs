using System;
using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Raid;

namespace Dustline.Economy
{
    public enum LootSource
    {
        Crate,
        // a fallen enemy
        Body,
        // a boss body: nothing is thinned out, only what is too good for the map is swapped
        Boss,
        // a crate behind a locked door (Raid/Keys): half as much is thinned out, and good things stay more often
        Locked,
        // somebody who was at home in a house (Raid/Indoors): there are many of them, so they carry little
        Home
    }

    // How rich a map is. The loot tables are shared by all maps; what a map really gives is decided here.
    public sealed class LootLevel
    {
        public int Number;
        // the text on the map screen
        public string Text;
        // chance that a rolled stack really lies in a crate or a body; ammunition is spared by half
        public float Crate, Body;
        // chance that a found piece of gear, a valuable or a barter good of this rarity (Common to Unique) stays what it is.
        // 0 = this rarity does not exist on the map. What fails turns into a bit of material.
        public float[] Rarity;
        // factor on the XP of kills, bosses and the extraction (RaidRewards)
        public float Xp;

        public float Chance(Rarity rarity) => Rarity[Math.Min((int)rarity, Rarity.Length - 1)];
        public bool Allows(Rarity rarity) => Chance(rarity) > 0f;
    }

    // Loot by map progression (feedback 0.6.1: legendary guns on the first map, too much loot everywhere). A map gets its level
    // from the player level that opens it, or from RaidMap.LootLevel. Numbers: docs/analyse-progression.md, tools/economy/sim/real.js
    // (which reads the table below, so keep one level per line).
    public static class LootLevels
    {
        // for maps that are harder than their place in the order: the best the raids give
        public const int VeryHard = 7;

        // Boss bodies keep rare things this many times as often as crates, as far as the map has them at all.
        public const float BossLuck = 2f;
        // The same for the crates of a locked room.
        public const float LockedLuck = 1.5f;

        // What lies on the body of somebody at home, of what other bodies hold.
        public const float HomeShare = 0.4f;

        static readonly LootLevel[] all =
        {
            new LootLevel { Number = 1, Crate = 0.55f, Body = 0.50f, Xp = 1.0f, Rarity = new[] { 1f, 0.50f, 0.10f, 0.00f, 0.00f, 0.00f }, Text = "Common, a little uncommon" },
            new LootLevel { Number = 2, Crate = 0.55f, Body = 0.50f, Xp = 1.2f, Rarity = new[] { 1f, 0.70f, 0.20f, 0.00f, 0.00f, 0.00f }, Text = "Common to rare" },
            new LootLevel { Number = 3, Crate = 0.58f, Body = 0.50f, Xp = 1.6f, Rarity = new[] { 1f, 0.85f, 0.32f, 0.04f, 0.00f, 0.00f }, Text = "Uncommon to rare" },
            new LootLevel { Number = 4, Crate = 0.60f, Body = 0.52f, Xp = 2.0f, Rarity = new[] { 1f, 1.00f, 0.45f, 0.10f, 0.00f, 0.05f }, Text = "Rare, the odd epic" },
            new LootLevel { Number = 5, Crate = 0.65f, Body = 0.55f, Xp = 2.8f, Rarity = new[] { 1f, 1.00f, 0.60f, 0.20f, 0.02f, 0.20f }, Text = "Rare to epic" },
            new LootLevel { Number = 6, Crate = 0.70f, Body = 0.60f, Xp = 3.6f, Rarity = new[] { 1f, 1.00f, 0.80f, 0.32f, 0.08f, 0.50f }, Text = "Epic, rarely legendary" },
            new LootLevel { Number = 7, Crate = 0.80f, Body = 0.65f, Xp = 4.4f, Rarity = new[] { 1f, 1.00f, 1.00f, 0.50f, 0.20f, 1.00f }, Text = "Epic to legendary" },
        };

        // player level that opens a map -> loot level
        static readonly int[] from = { 1, 4, 10, 14, 17, 22 };

        public static IReadOnlyList<LootLevel> All => all;
        public static LootLevel Get(int number) => all[Math.Max(1, Math.Min(number, all.Length)) - 1];

        public static LootLevel For(int unlockLevel)
        {
            int number = 1;
            for (int i = 0; i < from.Length; i++)
                if (unlockLevel >= from[i])
                    number = i + 1;
            return Get(number);
        }

        // Null for scenes that are no raid map (tutorial, cheat arena): nothing is changed there.
        public static LootLevel For(RaidMap map) => map == null ? null : map.LootLevel > 0 ? Get(map.LootLevel) : For(map.UnlockLevel);

        public static LootLevel Current => For(RaidMaps.ForScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name));

        // Only things that are worth something by their rarity. Material, medicine, food, ammunition and quest items never change.
        public static bool Graded(ItemDefinition item) =>
            item.IsEquipment || item.Category == ItemCategory.Equipment || item.Category == ItemCategory.Valuable
            || item.Category == ItemCategory.Barter || item.Category == ItemCategory.Component || item.Category == ItemCategory.Blueprint;

        // Brings a rolled container down to the map's level: swaps what is too good, then leaves stacks out. The first sure
        // stacks of a boss body (its guaranteed loot) are only swapped when the map does not have their rarity.
        public static void Apply(List<ItemStack> rolled, LootLevel level, LootSource source, int sure, LootTable table, Random random, LootOdds odds = null)
        {
            if (level == null || rolled.Count == 0)
                return;

            var kept = new List<ItemStack>(rolled.Count);
            for (int i = 0; i < rolled.Count; i++)
            {
                ItemStack stack = rolled[i];
                if (stack.IsEmpty)
                    continue;
                if (stack.Item.Category == ItemCategory.Quest || stack.Item.Category == ItemCategory.Key || stack.Item.HasTag(ItemTag.Trophy))
                {
                    kept.Add(stack);
                    continue;
                }

                if (source != LootSource.Boss)
                {
                    float stays = source == LootSource.Crate ? level.Crate : source == LootSource.Locked ? (1f + level.Crate) * 0.5f : source == LootSource.Home ? level.Body * HomeShare : level.Body;
                    stays = Math.Min(1f, stays * (odds?.Fill ?? 1f));
                    if (stack.Item.Category == ItemCategory.Ammo)
                        stays = (1f + stays) * 0.5f;
                    if (random.NextDouble() >= stays)
                        continue;
                }

                if (Graded(stack.Item))
                {
                    float chance = level.Chance(stack.Item.Rarity);
                    if (source == LootSource.Boss)
                        chance = i < sure && chance > 0f ? 1f : chance * BossLuck;
                    else if (source == LootSource.Locked)
                        chance *= LockedLuck;
                    chance *= odds?.Luck ?? 1f;
                    if (random.NextDouble() >= chance)
                    {
                        if (TryMaterial(table, random, out ItemStack material))
                            kept.Add(material);
                        continue;
                    }
                }
                kept.Add(stack);
            }

            // a crate is worth the walk: at least a handful of material (a body may be empty)
            if (kept.Count == 0 && (source == LootSource.Crate || source == LootSource.Locked) && TryMaterial(table, random, out ItemStack rest))
                kept.Add(rest);
            rolled.Clear();
            rolled.AddRange(kept);
        }

        // A bit of a material this table holds, by weight.
        static bool TryMaterial(LootTable table, Random random, out ItemStack stack)
        {
            stack = default;
            if (table == null)
                return false;

            float total = 0f;
            foreach (LootEntry e in table.Entries)
                if (e.item != null && e.weight > 0f && e.item.Category == ItemCategory.Material)
                    total += e.weight;
            if (total <= 0f)
                return false;

            float target = (float)random.NextDouble() * total;
            foreach (LootEntry e in table.Entries)
            {
                if (e.item == null || e.weight <= 0f || e.item.Category != ItemCategory.Material)
                    continue;
                stack = new ItemStack(e.item, random.Next(1, 3));
                target -= e.weight;
                if (target < 0f)
                    break;
            }
            return !stack.IsEmpty;
        }
    }
}
