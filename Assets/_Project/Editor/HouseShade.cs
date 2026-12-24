using System.Linq;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Tells a placed building its rooms, so that a room the player cannot see into stays dark.
    static class HouseShade
    {
        public static void Rooms(GameObject building, string map, string id)
        {
            var cutaway = building.GetComponent<BuildingCutaway>();
            if (cutaway != null)
                cutaway.SetRooms(HouseRooms.In(map, id).Select(r => new RoomArea(r.Centre, r.Size, r.Yaw, r.Door.Position)).ToArray());
        }
    }
}
