using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;
using Dustline.Profile;

namespace Dustline.Cheats
{
    // The plain rules behind "give item", "set level" and the item list of the cheat menu (tested in EditMode).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CheatGive
    {
        public const int MaxAmount = 9999;

        // How many to give: at least 1, at most MaxAmount. Equipment comes one piece at a time, at most 20 pieces.
        public static int Clamp(ItemDefinition item, int amount)
        {
            int n = Math.Max(1, Math.Min(MaxAmount, amount));
            if (item != null && item.IsEquipment)
                n = Math.Min(n, 20);
            return n;
        }

        // Gives up to amount into the grid. Returns how many fit.
        public static int GiveInto(GridInventory grid, ItemDefinition item, int amount)
        {
            if (grid == null || item == null)
                return 0;

            int n = Clamp(item, amount);
            int left = grid.Add(item, n);
            return n - left;
        }

        // XP still missing from the current state to reach the given level (0 if already there).
        public static int XpToReach(PlayerProfile profile, int level)
        {
            level = Math.Max(1, Math.Min(PlayerProfile.MaxLevel, level));
            if (profile == null || profile.Level >= level)
                return 0;

            long need = profile.XpToNext - profile.Xp;
            for (int l = profile.Level + 1; l < level; l++)
                need += PlayerProfile.XpForLevel(l);
            return (int)Math.Min(need, int.MaxValue);
        }

        // The tabs of the item list. "All" first.
        public static readonly string[] Groups = { "All", "Weapons", "Ammo", "Grenades", "Armor", "Backpacks", "Healing", "Barter", "Keys", "Other" };

        public static string GroupOf(ItemDefinition item)
        {
            if (item == null)
                return "Other";
            if (item.EquipSlot == EquipSlot.Weapon || WeaponFit.IsAttachment(item.EquipSlot))
                return "Weapons";
            if (item.EquipSlot == EquipSlot.Backpack)
                return "Backpacks";
            if (item.IsEquipment)
                return "Armor";
            if (item.AmmoType != AmmoType.None || item.Category == ItemCategory.Ammo)
                return "Ammo";
            if (item.Grenade != null || item.Category == ItemCategory.Throwable)
                return "Grenades";
            if (item.HealAmount > 0 || item.Category == ItemCategory.Consumable)
                return "Healing";
            if (item.Category == ItemCategory.Barter || item.Category == ItemCategory.Valuable)
                return "Barter";
            if (item.Category == ItemCategory.Key)
                return "Keys";
            return "Other";
        }

        // Items of a group whose name or id contains the search text (case ignored), sorted by group then name.
        public static List<ItemDefinition> Filter(IEnumerable<ItemDefinition> items, string group, string search)
        {
            var list = new List<ItemDefinition>();
            if (items == null)
                return list;

            string s = (search ?? string.Empty).Trim();
            foreach (ItemDefinition item in items)
            {
                if (item == null)
                    continue;
                if (!string.IsNullOrEmpty(group) && group != "All" && GroupOf(item) != group)
                    continue;
                if (s.Length > 0 && (item.DisplayName ?? string.Empty).IndexOf(s, StringComparison.OrdinalIgnoreCase) < 0
                    && item.Id.IndexOf(s, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                list.Add(item);
            }

            list.Sort((a, b) =>
            {
                int g = Array.IndexOf(Groups, GroupOf(a)).CompareTo(Array.IndexOf(Groups, GroupOf(b)));
                return g != 0 ? g : string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
            });
            return list;
        }
    }
}
