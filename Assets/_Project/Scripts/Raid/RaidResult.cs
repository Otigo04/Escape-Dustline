using System.Collections.Generic;
using Dustline.Loot;

namespace Dustline.Raid
{
    // What the raid brought home (Extracted) or what was lost (Died).
    public sealed class RaidResult
    {
        public RaidResult(RaidState outcome, IReadOnlyList<ItemStack> items, int itemsNotStored, int kills = 0, int xpEarned = 0, int itemsLost = 0)
        {
            Outcome = outcome;
            Items = items;
            ItemsNotStored = itemsNotStored;
            ItemsLost = itemsLost;
            Kills = kills;
            XpEarned = xpEarned;
        }

        public int Kills { get; }

        // Sell value of the loot brought home, the safe container included.
        public int LootValue { get; set; }
        // This raid beat the best one so far (RaidShowMath.UpdateRecords).
        public bool LootRecord { get; set; }
        public bool KillRecord { get; set; }
        // Where the XP bar stood before the raid's XP.
        public int LevelBefore { get; set; } = 1;
        public int XpBefore { get; set; }

        // What a death did to the worn gear. Null after an extraction, in the tutorial and in the arena.
        public Profile.GearLossReport Gear { get; set; }

        // What the contract and the wanted boss paid, a line each.
        public List<string> Notes { get; } = new List<string>();

        // Experience the player got for the raid (already added to the profile).
        public int XpEarned { get; }

        public RaidState Outcome { get; }

        // Everything that was in the raid inventory at the end.
        public IReadOnlyList<ItemStack> Items { get; }

        // Items that did not fit into storage (only after extraction). They stay in the backpack.
        public int ItemsNotStored { get; }

        // The part of those that was left behind. Always 0 since the backpack keeps everything (RaidManager.EndRaid).
        public int ItemsLost { get; }
    }
}
