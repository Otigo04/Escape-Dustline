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
            // where a container stands in it: x, the way it faces, z. Free floor in front of it. Null: no room for one
            public readonly Vector3? Spot;

            public Room(RoomKind kind, float xMin, float zMin, float xMax, float zMax, float doorX, float doorZ, float doorWidth, float doorYaw, bool lockable = false, Vector3? spot = null)
            {
                Kind = kind;
                Area = Rect.MinMaxRect(xMin, zMin, xMax, zMax);
                DoorX = doorX;
                DoorZ = doorZ;
                DoorWidth = doorWidth;
                DoorYaw = doorYaw;
                Lockable = lockable;
                Spot = spot;
            }
        }

        // What stands in the way inside: a box on the floor, its middle, its size and how high it goes.
        public readonly struct Solid
        {
            public readonly float X, Z, SizeX, SizeZ, Height;

            public Solid(float x, float z, float sizeX, float sizeZ, float height)
            {
                X = x;
                Z = z;
                SizeX = sizeX;
                SizeZ = sizeZ;
                Height = height;
            }
        }

        // A straight flight of stairs to the floor above: the middle of it across, where its foot and its head are, how wide.
        public readonly struct Flight
        {
            public readonly float X, Foot, Head, Width;

            public Flight(float x, float foot, float head, float width)
            {
                X = x;
                Foot = foot;
                Head = head;
                Width = width;
            }
        }

        public readonly Room[] Rooms;
        // the inner walls and the furniture one cannot walk through, not the outer walls
        public readonly Solid[] Solids;

        // the floor above, Storeys.Height higher, null: there is none. Its first room is the landing the flight leads to
        public readonly HousePlan Upper;
        // from here to Upper
        public readonly Flight Stair;
        // this is the floor above of another plan
        public bool IsUpper { get; private set; }

        public HousePlan(Room[] rooms, float[] solids, Flight stair, Room[] upperRooms, float[] upperSolids) : this(rooms, solids)
        {
            Stair = stair;
            Upper = new HousePlan(upperRooms, upperSolids) { IsUpper = true };
        }

        // solids: five numbers each (x, z, size x, size z, height)
        public HousePlan(Room[] rooms, float[] solids)
        {
            Rooms = rooms;
            Solids = new Solid[solids.Length / 5];
            for (int i = 0; i < Solids.Length; i++)
                Solids[i] = new Solid(solids[i * 5], solids[i * 5 + 1], solids[i * 5 + 2], solids[i * 5 + 3], solids[i * 5 + 4]);
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    // The plans themselves are in HousePlans.Data.cs, written by tools/blender/kit2/rooms.py.
    public static partial class HousePlans
    {
        static readonly Dictionary<string, HousePlan> byModel = new Dictionary<string, HousePlan>();

        public static HousePlan Of(string model) => model != null && byModel.TryGetValue(model, out HousePlan plan) ? plan : null;
        public static IEnumerable<string> Models => byModel.Keys;
    }
}
