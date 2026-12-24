using UnityEngine;

namespace Dustline.Raid
{
    // One room of a building in the world, between its walls: a rectangle on the floor turned by yaw, and its door.
    [System.Serializable]
    public struct RoomArea
    {
        // on the floor
        public Vector3 centre;
        public Vector2 size;
        public float yaw;
        public Vector3 door;

        public RoomArea(Vector3 roomCentre, Vector2 roomSize, float roomYaw, Vector3 roomDoor)
        {
            centre = roomCentre;
            size = roomSize;
            yaw = roomYaw;
            door = roomDoor;
        }

        public bool Contains(Vector3 point, float margin = 0f) =>
            point.y > centre.y - 1f && point.y < centre.y + 3f && CutawayMath.Inside(centre, yaw, size, point, margin);
    }
}
