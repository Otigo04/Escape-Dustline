using System;

namespace Dustline.Pass
{
    // One thing that happened in the game, as the pass (and later quests) count it.
    public struct ProgressEvent
    {
        public string Name;
        public int Count;
        // item tags and category names (handin_tag, handin_cat)
        public string[] Tags;
        // loot value of an extraction (raid_extract_value)
        public int Value;

        public bool HasTag(string tag)
        {
            if (Tags == null || string.IsNullOrEmpty(tag))
                return false;
            foreach (string t in Tags)
                if (string.Equals(t, tag, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }
    }

    // The progress bus (spec 3.3): game systems emit events, the pass listens. The pass knows no game system.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Progress
    {
        public static event Action<ProgressEvent> Emitted;

        public static void Emit(string name, int count = 1, int value = 0, string[] tags = null)
        {
            if (count <= 0 && value <= 0)
                return;
            Emitted?.Invoke(new ProgressEvent { Name = name, Count = count, Value = value, Tags = tags });
        }

        // Items given to a trader (sold or handed in for a quest): counts by catalog tag and by category.
        public static void HandIn(Loot.ItemDefinition item, int count)
        {
            if (item == null || count <= 0)
                return;

            var tags = new System.Collections.Generic.List<string> { item.Category.ToString() };
            foreach (Loot.ItemTag tag in Enum.GetValues(typeof(Loot.ItemTag)))
                if (tag != Loot.ItemTag.None && item.HasTag(tag))
                    tags.Add(tag.ToString());
            string[] all = tags.ToArray();
            Emit("handin_tag", count, 0, all);
            Emit("handin_cat", count, 0, all);
        }

        // The end of a raid, credited once (spec section 10: progress counts when the raid is over).
        public static void RaidEnded(bool extracted, int kills, int bossKills, System.Collections.Generic.IEnumerable<Loot.ItemStack> loot, bool night)
        {
            long lootValue = 0;
            if (loot != null)
                foreach (Loot.ItemStack stack in loot)
                    if (stack.Item != null)
                        lootValue += (long)stack.Item.SellValue * stack.Count;

            if (extracted)
            {
                Emit("raid_extract");
                Emit("raid_extract_value", 1, (int)Math.Min(lootValue, int.MaxValue));
                if (night)
                    Emit("raid_extract_night");
            }
            else
                Emit("raid_death");

            Emit("kill", kills);
            Emit("boss_kill", bossKills);
        }
    }
}
