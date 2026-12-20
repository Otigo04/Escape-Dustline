using System;
using UnityEngine;

namespace Dustline.Loot
{
    // The raid inventory of the player: the grid of the backpack (or just the pockets). In a raid it is a copy of what was
    // packed at home; it is written back when the raid ends. Pickups go through Collect, so the HUD can react.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class PlayerInventory : MonoBehaviour
    {
        GridInventory inventory;

        public GridInventory Inventory => inventory ??= new GridInventory(Loadout.Pockets.x, Loadout.Pockets.y);

        // The player's inventory in the current scene, or null.
        public static PlayerInventory Instance { get; private set; }

        // Item and amount that were actually taken.
        public event Action<ItemDefinition, int> Collected;

        // Item that did not fit at all.
        public event Action<ItemDefinition> NoRoom;

        void OnEnable() => Instance = this;

        void OnDisable()
        {
            if (Instance == this)
                Instance = null;
        }

        // Returns the amount that did not fit.
        public int Collect(ItemDefinition item, int count, float wear = 0f)
        {
            int leftover = Inventory.Add(new ItemStack(item, count, wear));
            int taken = count - leftover;

            if (taken > 0)
                Collected?.Invoke(item, taken);
            else if (count > 0)
                NoRoom?.Invoke(item);

            return leftover;
        }
    }
}
