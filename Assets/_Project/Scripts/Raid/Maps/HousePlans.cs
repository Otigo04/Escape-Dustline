using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The floor plan of one building model, in its own space: x across, z towards the front door (+z), the middle at (0, 0).
    public sealed class HousePlan
    {
        public sealed class Room
        {
            public readonly RoomKind Kind;
            public readonly Rect Area;
            // the middle of the opening it is entered by, and the way through it into the room (0 = +z, 90 = +x)
            public readonly float DoorX, DoorZ, DoorWidth, DoorYaw;
            public readonly bool Lockable;

            public Room(RoomKind kind, float xMin, float zMin, float xMax, float zMax, float doorX, float doorZ, float doorWidth, float doorYaw, bool lockable = false)
            {
                Kind = kind;
                Area = Rect.MinMaxRect(xMin, zMin, xMax, zMax);
                DoorX = doorX;
                DoorZ = doorZ;
                DoorWidth = doorWidth;
                DoorYaw = doorYaw;
                Lockable = lockable;
            }
        }

        public readonly Room[] Rooms;

        public HousePlan(params Room[] rooms)
        {
            Rooms = rooms;
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HousePlans
    {
        static readonly Dictionary<string, HousePlan> byModel = new Dictionary<string, HousePlan>();

        static HousePlans()
        {
            // Townhouse 7 x 9: hall and living room in front, kitchen, storeroom behind
            for (int palette = 0; palette < SuburbsKit.Palettes; palette++)
                byModel["House_Townhouse_" + palette] = new HousePlan(
                    new HousePlan.Room(RoomKind.Living, -3.25f, -0.6f, 3.25f, 4.25f, 0f, 4.5f, 1.8f, 180f),
                    new HousePlan.Room(RoomKind.Kitchen, -3.25f, -4.25f, 0.6f, -0.7f, -1f, -0.65f, 1.3f, 180f),
                    new HousePlan.Room(RoomKind.Storeroom, 0.7f, -4.25f, 3.25f, -0.7f, 2f, -0.65f, 1.3f, 180f, true));
        }

        public static HousePlan Of(string model) => model != null && byModel.TryGetValue(model, out HousePlan plan) ? plan : null;
        public static IEnumerable<string> Models => byModel.Keys;
    }
}
