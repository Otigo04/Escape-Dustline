using System;
using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Loot;
using Dustline.Profile;

namespace Dustline.Save
{
    // The lasting perks (Profile.Perks) and every number they change. Windows and services ask here, so what is shown is what
    // is paid or waited.
    public partial class GameState
    {
        readonly List<string> perks = new List<string>();
        public IReadOnlyList<string> OwnedPerks => perks;
        public bool HasPerk(string id) => perks.Contains(id);

        // False if the perk is unknown or owned already.
        public bool GrantPerk(string id)
        {
            if (Perks.Get(id) == null || HasPerk(id))
                return false;
            perks.Add(id);
            ApplyBuildingLevels();
            RaiseChanged();
            return true;
        }

        // Before the storage is filled: it has to be big enough for every saved place. Unknown ids of a newer version stay.
        void RestorePerks(List<string> saved)
        {
            if (saved == null)
                return;
            foreach (string id in saved)
                if (!string.IsNullOrEmpty(id) && !HasPerk(id))
                    perks.Add(id);
        }

        int ExtraStorageColumns => HasPerk(Perks.Shelves) ? Perks.StorageColumns : 0;

        // What an XP reward really gives this player.
        // The perk and the general extra of the control panel (Economy.LootControl) add up.
        public int XpGain(int xp)
        {
            int percent = (HasPerk(Perks.Xp) ? Perks.XpPercent : 0) + (Economy.LootControl.Current != null ? Economy.LootControl.Current.ExtraXpPercent : 0);
            return xp > 0 && percent > 0 ? (int)Math.Min(int.MaxValue, ((long)xp * (100 + percent) + 99) / 100) : xp;
        }

        // How long the upgrade to a level takes in this camp.
        public long UpgradeSeconds(int level)
        {
            long seconds = BuildingLevels.Seconds(level);
            return HasPerk(Perks.Builder) ? (long)Math.Round(seconds * Perks.UpgradeTime) : seconds;
        }

        // Share of the recipe time a forge of this level needs.
        public float CraftTimeFactor(int forgeLevel)
        {
            float factor = BuildingLevels.CraftTimeFactor(forgeLevel);
            return HasPerk(Perks.Forge) ? Math.Max(Perks.CraftTimeFloor, factor * Perks.CraftTime) : factor;
        }

        public string BuildingEffect(string id, int level) => BuildingLevels.Effect(id, level, CraftTimeFactor(level), ExtraStorageColumns);

        public int RepairCost(ItemDefinition item, float wear)
        {
            int cost = GearWear.RepairCost(item, wear);
            return cost > 0 && HasPerk(Perks.Repair) ? Math.Max(1, (int)Math.Ceiling(cost * Perks.RepairCost)) : cost;
        }

        int PerkSellPermille => HasPerk(Perks.Trader) ? Perks.SellPermille : 0;
        // What traders pay on top, in permille: renown and perk together.
        public int SellBonus => Math.Min(Perks.SellPermilleLimit, Renown.SellBonus + PerkSellPermille);

        public int DailyExtraPercent => HasPerk(Perks.Gift) ? Perks.DailyCoinsPercent : 0;
    }
}
