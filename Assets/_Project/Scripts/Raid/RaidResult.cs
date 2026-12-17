using System.Collections.Generic;
using Dustline.Loot;

namespace Dustline.Raid
{
    // What the raid brought home (Extracted) or what was lost (Died).
    public sealed class RaidResult
    {
        public RaidResult(RaidState outcome, IReadOnlyList<ItemStack> items, int itemsNotStored)
        {
            Outcome = outcome;
            Items = items;
            ItemsNotStored = itemsNotStored;
        }

        public RaidState Outcome { get; }

        // Everything that was in the raid inventory at the end.
        public IReadOnlyList<ItemStack> Items { get; }

        // Items that did not fit into storage (only after extraction).
        public int ItemsNotStored { get; }
    }
}
