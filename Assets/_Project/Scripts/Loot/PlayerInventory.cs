using UnityEngine;

namespace Dustline.Loot
{
    // The raid inventory of the player. 8 slots to start with (GDD).
    public class PlayerInventory : MonoBehaviour
    {
        [SerializeField, Min(1)] int capacity = 8;

        Inventory inventory;

        public Inventory Inventory => inventory ??= new Inventory(capacity);
    }
}
