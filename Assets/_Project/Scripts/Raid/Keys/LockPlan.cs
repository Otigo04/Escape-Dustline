using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // A locked room in the world: its ground and the doors into it, all of them opened by the same key.
    public sealed class LockPlace
    {
        public Vector3 Centre;
        // along the room's own x and z (Yaw)
        public Vector2 Size;
        public float Yaw;
        // Position: middle of the opening on the floor. Yaw: the way through it into the room
        public readonly List<RoomDoor> Doors = new List<RoomDoor>();
        // built by KeyDirector, not part of the map
        public bool Hut;

        public bool Contains(Vector3 p, float margin = 0f)
        {
            Vector2 local = HouseRooms.ToLocal(new Vector2(p.x - Centre.x, p.z - Centre.z), Yaw);
            return Mathf.Abs(local.x) <= Size.x * 0.5f + margin && Mathf.Abs(local.y) <= Size.y * 0.5f + margin && Mathf.Abs(p.y - Centre.y) < 3f;
        }

        // a point of the room, seen from its middle
        public Vector3 At(float x, float z)
        {
            Vector2 turned = HouseRooms.ToWorld(new Vector2(x, z), Yaw);
            return Centre + new Vector3(turned.x, 0f, turned.y);
        }
    }

    // Finds the ground and the doors of the locked rooms in the layouts, so a house that is moved takes its lock along.
    // Widths are what the layouts know; the director measures the real opening (KeyDirector.Measure).
    public static class LockPlan
    {
        // the hut: inside, and how thick its walls are
        public const float HutWidth = 3.4f, HutDepth = 3f, HutWall = 0.3f, HutHeight = 2.9f, HutDoor = 1.5f;
        // free ground it needs around its walls, so nobody has to squeeze past, and before its door
        public const float HutRoom = 1.1f;

        // The places to try, the best one first: a room that can be locked, then the whole house; the spots of a hut.
        public static List<LockPlace> Of(LockedRoom room)
        {
            var list = new List<LockPlace>();
            if (room.IsHut)
            {
                foreach (Vector3 spot in room.Huts)
                    list.Add(Hut(room.Map, spot));
                return list;
            }

            if (room.Room != null)
            {
                LockPlace own = room.Map == SignalPlan.MapId ? SignalLayout.LockOf(room.Building, room.Room) : null;
                if (own != null)
                    list.Add(own);
                return list;
            }

            if (room.InnerRoom)
                foreach (HouseRoom inner in HouseRooms.In(room.Map, room.Building))
                    if (inner.Lockable)
                    {
                        var place = new LockPlace { Centre = inner.Centre, Size = inner.Size, Yaw = inner.Yaw };
                        place.Doors.Add(inner.Door);
                        list.Add(place);
                    }
            LockPlace house = House(room.Map, room.Building);
            if (house != null)
                list.Add(house);
            return list;
        }

        // Ground where a hut may be put up when the raid starts: nothing else is set down there before.
        public static bool KeptForHut(string map, Vector2 at, float radius)
        {
            foreach (LockedRoom room in KeyPlan.On(map))
                if (room.IsHut)
                    foreach (Vector3 spot in room.Huts)
                        if (Vector2.Distance(at, new Vector2(spot.x, spot.z)) < HutKept + radius)
                            return true;
            return false;
        }

        // from its middle to the corner of the ground it needs
        const float HutKept = 4.2f;

        public static LockPlace Hut(string map, Vector3 spot)
        {
            float ground = map == "quarry" ? QuarryLayout.On(spot.x, spot.z).y : map == "oldtown" ? OldTownLayout.At(spot.x, spot.z).y : 0f;
            // the spot looks out of the door, the room's own +z leads in
            var place = new LockPlace { Hut = true, Centre = new Vector3(spot.x, ground, spot.z), Size = new Vector2(HutWidth, HutDepth), Yaw = Mathf.Repeat(spot.y + 180f, 360f) };
            place.Doors.Add(new RoomDoor(place.At(0f, -HutDepth * 0.5f - HutWall * 0.5f), HutDoor, place.Yaw));
            return place;
        }

        static LockPlace House(string map, string id)
        {
            switch (map)
            {
                case "valeria":
                {
                    ValeriaLayout.Structure s = System.Array.Find(ValeriaLayout.Structures, b => b.Id == id);
                    if (s == null || !s.Enterable)
                        return null;
                    LockPlace place = Box(s.Center, s.Size, s.Yaw);
                    if (s.Piece == ValeriaPiece.Landmark)
                        Front(place, 0f, WidthOf(s.Kind));
                    else
                        foreach (SuburbsLayout.HouseDoor d in SuburbsLayout.DoorsOf(s.House))
                            Front(place, d.X, d.Width);
                    return place;
                }
                case "suburbs":
                {
                    SuburbsLayout.Building b = System.Array.Find(SuburbsLayout.Buildings, x => x.Id == id);
                    if (b != null && b.Enterable)
                    {
                        LockPlace place = Box(b.Center, b.LocalSize, b.Yaw);
                        Front(place, 0f, WidthOf(b.Kind));
                        return place;
                    }
                    foreach (SuburbsLayout.Plot p in SuburbsLayout.Plots)
                        if (p.Id == id)
                        {
                            LockPlace place = Box(p.Center, p.HouseSize, p.Yaw);
                            foreach (SuburbsLayout.HouseDoor d in SuburbsLayout.DoorsOf(p.House))
                                Front(place, d.X, d.Width);
                            return place;
                        }
                    return null;
                }
                case "fields":
                {
                    HarvestLayout.Structure s = System.Array.Find(HarvestLayout.Structures, b => b.Id == id);
                    if (s == null || !s.Enterable)
                        return null;
                    LockPlace place = Box(s.Center, s.Size, s.Yaw);
                    float width = s.Model == "Barn" ? WidthOf(BuildingKind.Barn) : s.DoorWidth;
                    foreach (Vector2 door in s.LocalDoors)
                        Local(place, door, width);
                    return place;
                }
                case "industrial":
                {
                    IndustrialLayout.Building b = System.Array.Find(IndustrialLayout.Buildings, x => x.Id == id);
                    if (b == null)
                        return null;
                    LockPlace place = Box(new Vector3(b.Footprint.center.x, 0f, b.Footprint.center.y), b.Footprint.size, 0f);
                    Vector2 half = b.Footprint.size * 0.5f, middle = b.Footprint.center;
                    foreach (IndustrialLayout.Opening o in b.Doors)
                        Local(place, o.Side == DoorSide.North ? new Vector2(o.At - middle.x, half.y) : o.Side == DoorSide.South ? new Vector2(o.At - middle.x, -half.y)
                            : o.Side == DoorSide.East ? new Vector2(half.x, o.At - middle.y) : new Vector2(-half.x, o.At - middle.y), o.Width);
                    return place;
                }
                case "depot":
                {
                    DepotLayout.Structure s = System.Array.Find(DepotLayout.Structures, b => b.Id == id);
                    if (s == null || !s.Enterable)
                        return null;
                    LockPlace place = Box(s.Center + Vector3.up * s.Floor, s.Size, s.Yaw);
                    foreach (DepotLayout.Opening o in s.Doors)
                        Local(place, o.At, o.Width);
                    return place;
                }
                case "forest":
                {
                    ForestLayout.Structure s = System.Array.Find(ForestLayout.Structures, b => b.Id == id);
                    if (s == null || !s.Enterable)
                        return null;
                    LockPlace house = Box(s.Center, s.Walls.size, s.Yaw);
                    house.Centre = house.At(s.Walls.center.x, s.Walls.center.y);
                    foreach (ForestLayout.Opening o in s.Doors)
                        Local(house, o.At - s.Walls.center, o.Width);
                    return house;
                }
                case "harbor":
                {
                    HarborLayout.Landmark m = HarborLayout.FindLandmark(id);
                    if (m == null)
                        return null;
                    LockPlace place = Box(m.Center, m.Size, m.Yaw);
                    foreach (HarborLayout.Door d in HarborLayout.Doors)
                        if (d.House == id)
                            Inwards(place, d.At, d.Out);
                    return place;
                }
                case "checkpoint":
                {
                    CheckpointLayout.Landmark m = CheckpointLayout.FindLandmark(id);
                    if (m == null)
                        return null;
                    Rect room = CheckpointLayout.RoomOf(m);
                    LockPlace place = Box(m.Center, room.size, m.Yaw);
                    place.Centre = place.At(room.center.x, room.center.y);
                    foreach (CheckpointLayout.Door d in CheckpointLayout.Doors)
                        if (d.House == id)
                            Inwards(place, d.At, d.Out);
                    return place;
                }
                case "mine": return id == "powder_store" ? PowderStore() : null;
                default: return null;
            }
        }

        // The powder store of Hollow Mine is a chamber at the end of a tunnel. Its door stands across the tunnel, one step
        // before the chamber opens; the room is turned so that its +z runs along the tunnel.
        static LockPlace PowderStore()
        {
            MinePlan.Chamber chamber = MinePlan.Of(MineZone.PowderStore);
            MinePlan.Tunnel tunnel = System.Array.Find(MinePlan.Tunnels, t => t.Id == "bones_powder");
            Vector2 into = (chamber.Center - tunnel.Points[tunnel.Points.Length - 2]).normalized;
            float half = Mathf.Max(chamber.Radius.x, chamber.Radius.y) + 0.4f;
            LockPlace place = Box(new Vector3(chamber.Center.x, 0f, chamber.Center.y), Vector2.one * half * 2f, Mathf.Atan2(into.x, into.y) * Mathf.Rad2Deg);
            place.Doors.Add(new RoomDoor(place.At(0f, -half), tunnel.Width, place.Yaw));
            return place;
        }

        // the openings of the landmarks (tools/blender/kit2/buildings.py)
        static float WidthOf(BuildingKind kind) => kind == BuildingKind.Barn ? 3.5f : 2f;

        // The harbor and the checkpoint do not know how wide their doors are.
        const float Unknown = 1.8f;

        static LockPlace Box(Vector3 centre, Vector2 size, float yaw) => new LockPlace { Centre = centre, Size = size, Yaw = yaw };

        static void Front(LockPlace place, float x, float width) => Local(place, new Vector2(x, place.Size.y * 0.5f), width);

        // A door in one of the four walls, seen from the middle of the room. The wall it is nearest to says which way is in.
        static void Local(LockPlace place, Vector2 at, float width)
        {
            Vector2 half = place.Size * 0.5f;
            bool side = half.x - Mathf.Abs(at.x) < half.y - Mathf.Abs(at.y);
            float yaw = side ? at.x > 0f ? 270f : 90f : at.y > 0f ? 180f : 0f;
            place.Doors.Add(new RoomDoor(place.At(at.x, at.y), width, Mathf.Repeat(place.Yaw + yaw, 360f)));
        }

        static void Inwards(LockPlace place, Vector2 at, Vector2 outwards) =>
            place.Doors.Add(new RoomDoor(new Vector3(at.x, place.Centre.y, at.y), Unknown, Mathf.Repeat(Mathf.Atan2(-outwards.x, -outwards.y) * Mathf.Rad2Deg, 360f)));
    }
}
