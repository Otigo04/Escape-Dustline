using System;
using UnityEngine;

namespace Dustline.Loot
{
    // The raid inventory of the player. 8 slots to start with (GDD).
    // Pickups go through Collect, so the HUD can react to what was taken or turned down.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class PlayerInventory : MonoBehaviour
    {
        [SerializeField, Min(1)] int capacity = 8;

        Inventory inventory;

        public Inventory Inventory => inventory ??= new Inventory(capacity);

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
        public int Collect(ItemDefinition item, int count)
        {
            int leftover = Inventory.Add(item, count);
            int taken = count - leftover;

            if (taken > 0)
                Collected?.Invoke(item, taken);
            else if (count > 0)
                NoRoom?.Invoke(item);

            return leftover;
        }
    }
}
