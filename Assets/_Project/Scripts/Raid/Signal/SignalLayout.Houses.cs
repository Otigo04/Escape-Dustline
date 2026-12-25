using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;
using Member = Dustline.Raid.SuburbsLayout.Member;

namespace Dustline.Raid
{
    // The inside of the big houses of Signal Mountain: which rooms have a lock and who keeps watch. The walls, doors and flights
    // are in the models (tools/blender/signalkit/houses.py, hotel.py), the numbers here repeat them: change both.
    public static partial class SignalLayout
    {
        // A room behind one door that a key can open. Its house, the storey in it (0 = ground floor) and its walls, seen from the
        // middle of the house.
        public readonly struct LockRoom
        {
            public readonly string House, Id;
            public readonly int Storey;
            // between the inner faces of its walls
            public readonly Rect Area;
            // the middle of the door in its wall; yaw leads into the room
            public readonly Vector2 Door;
            public readonly float Width, Yaw;

            public LockRoom(string house, string id, int storey, Rect area, float doorX, float doorZ, float width, float yaw)
            {
                House = house;
                Id = id;
                Storey = storey;
                Area = area;
                Door = new Vector2(doorX, doorZ);
                Width = width;
                Yaw = yaw;
            }

            public Vector3 At(Vector2 local)
            {
                Building b = HouseOf(House);
                return b.Position + new Vector3(local.x, Storey * World.Storeys.Height, local.y);
            }
        }

        public static readonly LockRoom[] LockRooms =
        {
            new LockRoom("broadcasting", "newsroom_safe", 1, Rect.MinMaxRect(2.1f, 3.9f, 12.6f, 7.6f), 5f, 3.8f, 1.5f, 0f),
            new LockRoom("broadcasting", "director", 2, Rect.MinMaxRect(-12.6f, -7.6f, -4.7f, -1.3f), -4.6f, -3f, 1.5f, 270f),
            new LockRoom("broadcasting", "record_vault", 2, Rect.MinMaxRect(2.15f, 3.95f, 12.6f, 7.6f), 5f, 3.8f, 1.5f, 0f),
            new LockRoom("hotel", "kitchen_store", 0, Rect.MinMaxRect(-13.6f, 0.9f, -9.6f, 6.6f), -9.5f, 3.4f, 1.4f, 270f),
            new LockRoom("hotel", "hotel_safe", 0, Rect.MinMaxRect(5.4f, 3.2f, 13.6f, 6.6f), 7.2f, 3.1f, 1.5f, 0f),
            new LockRoom("hotel", "room_207", 2, Rect.MinMaxRect(-7.7f, -6.6f, -2.1f, -1.6f), -4.4f, -1.5f, 1.5f, 180f),
        };

        public static Building HouseOf(string id) => System.Array.Find(Buildings, b => b.Id == id);

        // The ground and the door of a locked room, null without it.
        public static LockPlace LockOf(string house, string room)
        {
            foreach (LockRoom r in LockRooms)
            {
                if (r.House != house || r.Id != room)
                    continue;
                var place = new LockPlace { Centre = r.At(r.Area.center), Size = r.Area.size };
                place.Doors.Add(new RoomDoor(r.At(r.Door), r.Width, r.Yaw));
                return place;
            }
            return null;
        }

        // ----- guards -----

        public sealed class Squad
        {
            public readonly string Id;
            // on its floor
            public readonly Vector3 Position;
            public readonly Member[] Members;
            public SquadRoutine Routine { get; private set; } = SquadRoutine.Guard;
            public Vector3[] Waypoints { get; private set; } = new Vector3[0];

            public Squad(string id, Vector3 position, params Member[] members)
            {
                Id = id;
                Position = position;
                Members = members;
            }

            // x and z pairs on the floor it stands on
            public Squad Patrol(params float[] xz)
            {
                Routine = SquadRoutine.Patrol;
                Waypoints = new Vector3[xz.Length / 2];
                for (int i = 0; i < Waypoints.Length; i++)
                    Waypoints[i] = new Vector3(xz[i * 2], Position.y, xz[i * 2 + 1]);
                return this;
            }
        }

        static Member M(string prefab, int count = 1) => new Member(prefab, count);

        // A place in a house, seen from its middle.
        public static Vector3 In(string house, float x, float z, int storey = 0) => HouseOf(house).Position + new Vector3(x, storey * World.Storeys.Height, z);

        // two posts before the house, then a crew on every storey, the strongest one before the vault
        // (made when asked for: which file's fields come first is not certain, and these need Buildings)
        static Squad[] squads;
        public static Squad[] Squads => squads ??= new[]
        {
            new Squad("bh_gate", In("broadcasting", 0f, -12.6f), M(EnemyRoster.Rifleman), M(EnemyRoster.Shotgunner)),
            new Squad("bh_west", In("broadcasting", -16f, 1f), M(EnemyRoster.Stormer), M(EnemyRoster.Rifleman)),
            new Squad("bh_hall", In("broadcasting", -1.6f, .6f), M(EnemyRoster.Shotgunner), M(EnemyRoster.Rifleman), M(EnemyRoster.Medic)),
            new Squad("bh_newsroom", In("broadcasting", 3.4f, 2.2f, 1), M(EnemyRoster.MachineGunner), M(EnemyRoster.Rifleman), M(EnemyRoster.Grenadier)),
            new Squad("bh_studio", In("broadcasting", -2.2f, 3f, 2), M(EnemyRoster.Captain), M(EnemyRoster.Stormer), M(EnemyRoster.Tank)),
            // Hotel Longwave: one passage on every upper floor, and somebody at each end of it
            new Squad("hl_porch", In("hotel", 1f, -10.6f), M(EnemyRoster.Rifleman), M(EnemyRoster.Stormer)),
            new Squad("hl_lobby", In("hotel", 1.6f, -.8f), M(EnemyRoster.Shotgunner), M(EnemyRoster.Medic), M(EnemyRoster.Rifleman)),
            new Squad("hl_rooms", In("hotel", 1f, 1.6f, 1), M(EnemyRoster.Stormer), M(EnemyRoster.Grenadier)).Patrol(-60f, 108.2f, -76f, 108.2f),
            new Squad("hl_suite", In("hotel", 1f, 1.6f, 2), M(EnemyRoster.Captain), M(EnemyRoster.MachineGunner), M(EnemyRoster.Shotgunner)),
        };
    }
}
