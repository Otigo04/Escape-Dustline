using System.Collections.Generic;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Tests
{
    // Walks through a floor plan on a 10 cm grid, in the space of the model: from every door that leads outside, with a
    // body of the given radius, between the inner walls, the furniture and the containers.
    public sealed class HouseWalk
    {
        const float Cell = 0.1f;
        readonly HousePlan plan;
        readonly float radius;
        readonly Rect inside;
        readonly List<HousePlan.Solid> extra = new List<HousePlan.Solid>();
        readonly HashSet<Vector2Int> reached = new HashSet<Vector2Int>();

        public HouseWalk(HousePlan plan, float radius, IEnumerable<HousePlan.Solid> containers = null)
        {
            this.plan = plan;
            this.radius = radius;
            if (containers != null)
                extra.AddRange(containers);
            inside = plan.Rooms[0].Area;
            foreach (HousePlan.Room r in plan.Rooms)
                inside = Rect.MinMaxRect(Mathf.Min(inside.xMin, r.Area.xMin), Mathf.Min(inside.yMin, r.Area.yMin), Mathf.Max(inside.xMax, r.Area.xMax), Mathf.Max(inside.yMax, r.Area.yMax));
            Walk();
        }

        // the doors that lead outside: no room lies before them
        public static List<HousePlan.Room> FrontDoors(HousePlan plan)
        {
            var list = new List<HousePlan.Room>();
            // upstairs one comes from the flight onto the landing
            if (plan.IsUpper)
            {
                list.Add(plan.Rooms[0]);
                return list;
            }
            foreach (HousePlan.Room r in plan.Rooms)
            {
                Vector2 before = new Vector2(r.DoorX, r.DoorZ) - In(r.DoorYaw) * 0.6f;
                if (!System.Array.Exists(plan.Rooms, o => o.Area.Contains(before)))
                    list.Add(r);
            }
            return list;
        }

        public static Vector2 In(float yaw) => HouseRooms.ToWorld(Vector2.up, yaw);

        public bool Free(Vector2 p)
        {
            if (p.x < inside.xMin + radius || p.x > inside.xMax - radius || p.y < inside.yMin + radius || p.y > inside.yMax - radius)
                return false;
            // in a room or in an opening between two (the inner walls are 12 cm thick), not beside a wing of the house
            if (!System.Array.Exists(plan.Rooms, r => Rect.MinMaxRect(r.Area.xMin - 0.08f, r.Area.yMin - 0.08f, r.Area.xMax + 0.08f, r.Area.yMax + 0.08f).Contains(p)))
                return false;
            foreach (HousePlan.Solid s in plan.Solids)
                if (Hits(s, p))
                    return false;
            foreach (HousePlan.Solid s in extra)
                if (Hits(s, p))
                    return false;
            return true;
        }

        bool Hits(HousePlan.Solid s, Vector2 p) => Hits(s, p, radius);

        static bool Hits(HousePlan.Solid s, Vector2 p, float radius)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(p.x - s.X) - s.SizeX * 0.5f), dz = Mathf.Max(0f, Mathf.Abs(p.y - s.Z) - s.SizeZ * 0.5f);
            return dx * dx + dz * dz < radius * radius;
        }

        static Vector2Int CellOf(Vector2 p) => new Vector2Int(Mathf.RoundToInt(p.x / Cell), Mathf.RoundToInt(p.y / Cell));

        void Walk()
        {
            var open = new Queue<Vector2Int>();
            foreach (HousePlan.Room r in FrontDoors(plan))
                // the first free place behind the door
                for (float d = 0.2f; d < 1.6f; d += Cell)
                {
                    Vector2Int c = CellOf(new Vector2(r.DoorX, r.DoorZ) + In(r.DoorYaw) * d);
                    if (!Free((Vector2)c * Cell))
                        continue;
                    if (reached.Add(c))
                        open.Enqueue(c);
                    break;
                }
            while (open.Count > 0)
            {
                Vector2Int c = open.Dequeue();
                foreach (Vector2Int step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    if (!reached.Contains(c + step) && Free((Vector2)(c + step) * Cell))
                    {
                        reached.Add(c + step);
                        open.Enqueue(c + step);
                    }
            }
        }

        // whether one gets to within reach of a point
        public bool Reaches(Vector2 p, float reach)
        {
            foreach (Vector2Int c in reached)
                if (((Vector2)c * Cell - p).sqrMagnitude <= reach * reach)
                    return true;
            return false;
        }

        // The leaves of the front doors as they stand open into the house: two halves, one at each side of the opening
        // (tools/blender/kit2/houses.py: door). Enemies walk through them, the player does not.
        public static List<HousePlan.Solid> Leaves(HousePlan plan)
        {
            var list = new List<HousePlan.Solid>();
            foreach (HousePlan.Room r in FrontDoors(plan))
                if (!plan.IsUpper && Mathf.Abs(Mathf.DeltaAngle(r.DoorYaw, 180f)) < 1f && r.DoorWidth < 2.5f)
                    foreach (float side in new[] { -1f, 1f })
                        list.Add(new HousePlan.Solid(r.DoorX + side * (r.DoorWidth * 0.5f - 0.05f), r.Area.yMax - r.DoorWidth * 0.25f, 0.08f, r.DoorWidth * 0.5f, 2.2f));
            return list;
        }

        // the place one gets to that is nearest to a point, like NavMesh.SamplePosition; free: how much room it needs around it
        public bool Nearest(Vector2 p, float within, float free, out Vector2 at)
        {
            at = p;
            float best = within * within;
            bool any = false;
            foreach (Vector2Int c in reached)
            {
                float d = ((Vector2)c * Cell - p).sqrMagnitude;
                if (d > best || !Roomy((Vector2)c * Cell, free))
                    continue;
                best = d;
                at = (Vector2)c * Cell;
                any = true;
            }
            return any;
        }

        // away from the walls and the furniture; the containers do not count, one stands right before them
        bool Roomy(Vector2 p, float free)
        {
            if (p.x < inside.xMin + free || p.x > inside.xMax - free || p.y < inside.yMin + free || p.y > inside.yMax - free)
                return false;
            foreach (HousePlan.Solid s in plan.Solids)
                if (Hits(s, p, free))
                    return false;
            return true;
        }

        // the square metres of a room one can stand on
        public float FloorIn(HousePlan.Room room)
        {
            int n = 0;
            foreach (Vector2Int c in reached)
                if (room.Area.Contains((Vector2)c * Cell))
                    n++;
            return n * Cell * Cell;
        }
    }
}
