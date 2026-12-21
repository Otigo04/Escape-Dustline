using Dustline.Raid;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Lowers the floor slab of a placed kit building, and what lies on it, to MapFloor.Top (see MapFloor). Run on the
    // fresh instance, before its meshes are merged. Returns how many parts moved.
    public static class BuildingFloors
    {
        public static int Lower(GameObject building)
        {
            int moved = 0;
            float baseY = building.transform.position.y;
            foreach (MeshRenderer renderer in building.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.name.StartsWith("COL_"))
                    continue;
                Bounds b = renderer.bounds;
                float drop = MapFloor.DropFor(renderer.name, b.min.y - baseY, b.max.y - baseY);
                if (drop <= 0f)
                    continue;
                renderer.transform.position += Vector3.down * drop;
                moved++;
            }

            return moved;
        }

        // Puts a container (or any placed piece) on the floor: some models reach a little below their origin (feet,
        // bevels), so the lowest renderer decides. Outside it then stands 2 cm proud of the grass, inside on the floor.
        public static void Seat(GameObject piece, float floor)
        {
            float bottom = float.MaxValue;
            foreach (Renderer r in piece.GetComponentsInChildren<Renderer>(true))
                bottom = Mathf.Min(bottom, r.bounds.min.y);
            if (bottom < float.MaxValue)
                piece.transform.position += Vector3.up * (floor - bottom);
        }
    }
}
