using UnityEngine;

namespace Dustline.Loot
{
    // How big the inventory grid is with and without a backpack.
    public static class Loadout
    {
        public static readonly Vector2Int Pockets = new Vector2Int(5, 3);

        public static Vector2Int SizeFor(ItemDefinition backpack) =>
            backpack != null && backpack.CarrySize.x > 0 && backpack.CarrySize.y > 0 ? backpack.CarrySize : Pockets;
    }
}
