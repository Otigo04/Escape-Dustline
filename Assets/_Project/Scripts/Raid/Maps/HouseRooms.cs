using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    public enum RoomKind
    {
        Hall, Living, Kitchen, Bedroom, Bathroom, Storeroom, SalesRoom, Office, Workshop, Garage, Barn, Nave, Classroom, Gym, Bar, Ward
    }

    // One room of a building on a map, in the world: a rectangle turned by Yaw, and the door it is entered by.
    public sealed class HouseRoom
    {
        // RaidMap.Id, and the id of the building in the layout of that map
        public readonly string Map, Building;
        // counts up within the building, stays the same between builds
        public readonly int Index;
        public readonly RoomKind Kind;
        // on the floor of the room
        public readonly Vector3 Centre;
        // along the room's own x and z (Yaw)
        public readonly Vector2 Size;
        public readonly float Yaw;
        public readonly RoomDoor Door;
        // one door only, no quest place in it and no way out through it: it may be locked
        public readonly bool Lockable;

        public HouseRoom(string map, string building, int index, RoomKind kind, Vector3 centre, Vector2 size, float yaw, RoomDoor door, bool lockable)
        {
            Map = map;
            Building = building;
            Index = index;
            Kind = kind;
            Centre = centre;
            Size = size;
            Yaw = yaw;
            Door = door;
            Lockable = lockable;
        }

        public string Id => $"{Building}_{Index}";
        public float Floor => Centre.y;

        // on the plan, whatever the height; margin grows the room (negative: well inside)
        public bool Contains(Vector3 p, float margin = 0f)
        {
            Vector2 local = HouseRooms.ToLocal(new Vector2(p.x - Centre.x, p.z - Centre.z), Yaw);
            return Mathf.Abs(local.x) <= Size.x * 0.5f + margin && Mathf.Abs(local.y) <= Size.y * 0.5f + margin;
        }
    }

    // The opening a room is entered by: its middle on the floor, its width, and the way one walks through it into the room.
    public readonly struct RoomDoor
    {
        public readonly Vector3 Position;
        public readonly float Width, Yaw;

        public RoomDoor(Vector3 position, float width, float yaw)
        {
            Position = position;
            Width = width;
            Yaw = yaw;
        }
    }

    // Which rooms the buildings of a map have. The floor plans belong to the models (HousePlans, written from
    // tools/blender/kit2/rooms.py together with the walls); here they are set down where the layouts put the buildings.
    // Used by the locked doors, by whoever looks for a place to stand indoors, and by the checks.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HouseRooms
    {
        static readonly HouseRoom[] None = new HouseRoom[0];
        static readonly Dictionary<string, HouseRoom[]> byMap = new Dictionary<string, HouseRoom[]>();

        // every room of a map (RaidMap.Id), empty for a map without plans
        public static IReadOnlyList<HouseRoom> Of(string map)
        {
            if (string.IsNullOrEmpty(map))
                return None;
            if (!byMap.TryGetValue(map, out HouseRoom[] rooms))
                byMap[map] = rooms = Build(map);
            return rooms;
        }

        public static List<HouseRoom> In(string map, string building)
        {
            var list = new List<HouseRoom>();
            foreach (HouseRoom r in Of(map))
                if (r.Building == building)
                    list.Add(r);
            return list;
        }

        // the room a point lies in, null outside and in buildings without a plan
        public static HouseRoom At(string map, Vector3 p)
        {
            foreach (HouseRoom r in Of(map))
                if (Mathf.Abs(p.y - r.Floor) < 2.4f && r.Contains(p))
                    return r;
            return null;
        }

        static HouseRoom[] Build(string map)
        {
            var list = new List<HouseRoom>();
            switch (map)
            {
                case "valeria":
                    foreach (ValeriaLayout.Structure s in ValeriaLayout.Structures)
                        if (s.Enterable)
                            Add(list, map, s.Id, s.Model, s.Center, s.Yaw);
                    break;
                case "suburbs":
                    foreach (SuburbsLayout.Building b in SuburbsLayout.Buildings)
                        if (b.Enterable)
                            Add(list, map, b.Id, SuburbsKit.LandmarkModel(b.Kind), b.Center, b.Yaw);
                    foreach (SuburbsLayout.Plot p in SuburbsLayout.Plots)
                        Add(list, map, p.Id, SuburbsKit.HouseModel(p.House, p.Palette), p.Center, p.Yaw);
                    break;
            }
            return list.ToArray();
        }

        static void Add(List<HouseRoom> list, string map, string building, string model, Vector3 centre, float yaw)
        {
            HousePlan plan = HousePlans.Of(model);
            if (plan == null)
                return;
            for (int i = 0; i < plan.Rooms.Length; i++)
            {
                HousePlan.Room r = plan.Rooms[i];
                var door = new RoomDoor(Set(r.DoorX, r.DoorZ, centre, yaw), r.DoorWidth, Mathf.Repeat(yaw + r.DoorYaw, 360f));
                list.Add(new HouseRoom(map, building, i, r.Kind, Set(r.Area.center.x, r.Area.center.y, centre, yaw), r.Area.size, yaw, door, r.Lockable));
            }
        }

        static Vector3 Set(float x, float z, Vector3 centre, float yaw)
        {
            Vector2 turned = ToWorld(new Vector2(x, z), yaw);
            return new Vector3(centre.x + turned.x, centre.y + MapFloor.Top, centre.z + turned.y);
        }

        // Quaternion.Euler(0, yaw, 0) on the plan, without the engine
        public static Vector2 ToWorld(Vector2 local, float yaw)
        {
            float r = yaw * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(local.x * c + local.y * s, local.y * c - local.x * s);
        }

        public static Vector2 ToLocal(Vector2 world, float yaw) => ToWorld(world, -yaw);
    }
}
