using UnityEngine;

namespace Dustline.World
{
    // The rules of buildings with storeys as plain functions, testable without a scene.
    public static class StoreyMath
    {
        // height over the lower storey at which the player counts as up, and as down again (a stair does not flicker)
        public const float UpAt = 2.4f;
        public const float DownAt = 1.6f;
        const float Epsilon = 1e-3f;

        public static int NextFloor(int current, float feetY)
        {
            int floor = Mathf.Clamp(current, 0, Storeys.MaxFloor);
            while (floor < Storeys.MaxFloor && feetY >= floor * Storeys.Height + UpAt - Epsilon)
                floor++;
            while (floor > 0 && feetY <= (floor - 1) * Storeys.Height + DownAt + Epsilon)
                floor--;
            return floor;
        }

        // Is this part of a building switched off? Only when the player stands inside or the building covers him:
        // then the roof and every storey above him go.
        public static bool Hidden(int partFloor, bool roof, int playerFloor, bool inside, bool blocking) =>
            (inside || blocking) && (roof || partFloor > playerFloor);

        public static bool Contains(Rect footprint, float margin, Vector3 point) =>
            point.x >= footprint.xMin - margin && point.x <= footprint.xMax + margin &&
            point.z >= footprint.yMin - margin && point.z <= footprint.yMax + margin;
    }
}
