using System.Collections.Generic;
using Dustline.Loot;

namespace Dustline.Raid
{
    // What the raid brought home (Extracted) or what was lost (Died).
    public sealed class RaidResult
    {
        public RaidResult(RaidState outcome, IReadOnlyList<ItemStack> items, int itemsNotStored, int kills = 0, int xpEarned = 0)
        {
            Outcome = outcome;
            Items = items;
            ItemsNotStored = itemsNotStored;
            Kills = kills;
            XpEarned = xpEarned;
        }

        public int Kills { get; }

        // Experience the player got for the raid (already added to the profile).
        public int XpEarned { get; }

        public RaidState Outcome { get; }

        // Everything that was in the raid inventory at the end.
        public IReadOnlyList<ItemStack> Items { get; }

        // Items that did not fit into storage (only after extraction).
        public int ItemsNotStored { get; }
    }
}
