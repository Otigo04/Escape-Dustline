using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Loot
{
    // Storage in the base for the slice. Lives only as long as the game runs; a save file comes later.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SessionStash
    {
        // Placeholder size, the real storage size comes with the Storage building.
        public const int Capacity = 100;

        public static Inventory Storage { get; private set; } = new Inventory(Capacity);

        // Puts stacks into storage. Returns how many items did not fit.
        public static int Deposit(IEnumerable<ItemStack> stacks)
        {
            int lost = 0;
            foreach (ItemStack stack in stacks)
                lost += Storage.Add(stack.Item, stack.Count);
            return lost;
        }

        public static void Reset()
        {
            Storage = new Inventory(Capacity);
        }

        // Keeps the stash empty on every play-mode start, even without a domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnLoad() => Reset();
    }
}
