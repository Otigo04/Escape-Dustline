using UnityEngine;

namespace Dustline.Raid
{
    // Lowers the floor slab of a placed kit building, and what lies on it, to MapFloor.Top (see MapFloor). Run on the
    // fresh instance, before its meshes are merged. Returns how many parts moved.
    public static class BuildingFloors
    {
        // The furniture in the room (center, yaw, size) is lifted onto the floor.
        public static int Lower(GameObject building, Vector3 center, float yaw, Vector2 size)
        {
            Quaternion toLocal = Quaternion.Euler(0f, -yaw, 0f);
            int moved = 0;
            float baseY = building.transform.position.y;
            foreach (MeshRenderer renderer in building.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.name.StartsWith("COL_"))
                    continue;
                Bounds b = renderer.bounds;
                float drop = MapFloor.DropFor(renderer.name, b.min.y - baseY, b.max.y - baseY);
                if (drop == 0f && InRoom(renderer.name, b, toLocal * (b.center - center), size))
                    drop = -MapFloor.LiftFor(b.min.y - baseY);
                if (Mathf.Abs(drop) < 1e-4f)
                    continue;
                renderer.transform.position += Vector3.down * drop;
                moved++;
            }

            return moved;
        }

        // furniture: it stands in the room, not in or on a wall
        static bool InRoom(string name, Bounds b, Vector3 local, Vector2 size) =>
            !name.StartsWith("Floor") && !name.StartsWith("Wall") && !name.StartsWith("Door") && !name.StartsWith("Deco_Roof") &&
            !name.StartsWith("Deco_Window") && !name.StartsWith("Deco_Plinth") &&
            Mathf.Abs(local.x) < size.x * 0.5f - 0.2f && Mathf.Abs(local.z) < size.y * 0.5f - 0.2f;

        // Puts a container (or any placed piece) on the floor: some models reach a little below their origin (feet,
        // bevels), so the lowest renderer decides. Outside it then stands 2 cm proud of the grass, inside on the floor.
        public static void Seat(GameObject piece, float floor)
        {
            float bottom = float.MaxValue;
            foreach (Renderer r in piece.GetComponentsInChildren<Renderer>(true))
                if (!r.name.StartsWith("COL_"))
                    bottom = Mathf.Min(bottom, r.bounds.min.y);
            if (bottom < float.MaxValue)
                piece.transform.position += Vector3.up * (floor - bottom);
        }
    }
}
