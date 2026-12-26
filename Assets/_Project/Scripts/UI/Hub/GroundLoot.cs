using System.Collections.Generic;
using Dustline.Loot;
using Dustline.World;
using UnityEngine;

namespace Dustline.UI
{
    // The pickups lying around the player, shown as a grid on the right side of the inventory screen.
    // While the screen is open they are taken out of the world; what is left in the grid is put back when it closes.
    public static class GroundLoot
    {
        public const float Range = 4.5f;

        public static int NearbyCount(Vector3 position)
        {
            int n = 0;
            foreach (LootPickup pickup in Object.FindObjectsByType<LootPickup>())
                if (InRange(pickup, position))
                    n++;
            return n;
        }

        // Moves the nearby pickups into a grid that gets as many rows as it needs. Past the most the rest stays where it is.
        public static GridInventory Gather(Vector3 position)
        {
            var grid = new GridInventory(ContainerLoot.Columns, ContainerLoot.Rows);
            foreach (LootPickup pickup in Object.FindObjectsByType<LootPickup>())
            {
                if (!InRange(pickup, position))
                    continue;
                while (!grid.CanFit(pickup.Item, pickup.Count) && grid.Height < InventoryWindow.OtherRowsMost)
                    grid.Resize(grid.Width, grid.Height + 1);
                if (!grid.CanFit(pickup.Item, pickup.Count))
                    continue;

                grid.Add(new ItemStack(pickup.Item, pickup.Count, pickup.Wear));
                pickup.gameObject.SetActive(false);
                Object.Destroy(pickup.gameObject);
            }

            return grid;
        }

        // Drops what is left back into the world, in front of the player.
        public static void Scatter(GridInventory grid, Transform player)
        {
            int i = 0;
            foreach (ItemStack stack in grid.TakeAll())
            {
                float angle = i++ * 55f - 80f;
                Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * player.forward;
                Vector3 position = player.position + direction * RoomTowards(player, direction, 1.4f);
                LootPickup dropped = LootPickup.SpawnDropped(stack.Item, stack.Count, position);
                if (dropped != null)
                    dropped.Wear = stack.Wear;
            }
        }

        // How far something can be dropped this way: it stays on the player's side of a wall, where he can pick it up again.
        static float RoomTowards(Transform player, Vector3 direction, float distance)
        {
            const float body = 0.25f;
            foreach (RaycastHit hit in Physics.RaycastAll(player.position, direction, distance + body, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<Combat.Health>() == null)
                    distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - body));
            return distance;
        }

        static bool InRange(LootPickup pickup, Vector3 position)
        {
            if (pickup == null || pickup.Item == null || !pickup.isActiveAndEnabled)
                return false;

            Vector3 offset = pickup.transform.position - position;
            offset.y = 0f;
            return offset.sqrMagnitude <= Range * Range && Storeys.Same(pickup.transform.position.y, Storeys.FeetOf(position))
                && pickup.ReachableFrom(position);
        }
    }
}
