using System.Collections.Generic;
using Dustline.Raid;
using UnityEngine;
using Box = Dustline.Raid.DepotCheck.Box;

namespace Dustline.Tests
{
    // Walks through the rooms of one house of Checkpoint Zero or Rust Harbor on a 10 cm grid, in the space of the model,
    // around everything the layout puts there: walls, furniture, scenes and containers. HouseWalk does the same for the
    // houses that have a HousePlan.
    public sealed class RoomsWalk
    {
        // the NavMesh keeps 0.5 from everything and rounds to its cells; before a container there have to be 0.25 m more
        public const float Agent = 0.65f, Stand = 0.72f, StandOff = 0.75f;
        const float Cell = 0.1f, Around = 1.6f;

        readonly Rect area;
        readonly float yaw;
        readonly Vector2 center;
        readonly List<Box> solids = new List<Box>(), crates = new List<Box>();
        readonly HashSet<Vector2Int> reached = new HashSet<Vector2Int>();

        // starts: before the doors, x and z from the middle of the house
        public RoomsWalk(Vector2 center, float yaw, Vector2 size, IEnumerable<Box> standing, IEnumerable<Box> containers, IEnumerable<Vector2> starts)
        {
            this.center = center;
            this.yaw = yaw;
            area = new Rect(size * -0.5f - Vector2.one * Around, size + Vector2.one * (Around * 2f));
            float reach = area.size.magnitude * 0.5f;
            foreach (Box b in standing)
                // over a low step or a rug one walks
                if (b.Height > 0.2f && (b.Center - center).magnitude < reach + b.Reach)
                    solids.Add(b);
            foreach (Box b in containers)
                if ((b.Center - center).magnitude < reach + b.Reach)
                    crates.Add(b);

            var open = new Queue<Vector2Int>();
            foreach (Vector2 s in starts)
                if (Free(CellOf(s)) && reached.Add(CellOf(s)))
                    open.Enqueue(CellOf(s));
            while (open.Count > 0)
            {
                Vector2Int c = open.Dequeue();
                foreach (Vector2Int step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    if (!reached.Contains(c + step) && Free(c + step))
                    {
                        reached.Add(c + step);
                        open.Enqueue(c + step);
                    }
            }
        }

        static Vector2Int CellOf(Vector2 p) => new Vector2Int(Mathf.RoundToInt(p.x / Cell), Mathf.RoundToInt(p.y / Cell));

        Vector2 World(Vector2 local) => center + DepotLayout.Turn(local, yaw);
        Vector2 Local(Vector2 world) => DepotLayout.Turn(world - center, -yaw);

        bool Free(Vector2Int c)
        {
            Vector2 p = (Vector2)c * Cell;
            return area.Contains(p) && Clear(World(p), Agent, solids) && Clear(World(p), Agent, crates);
        }

        static bool Clear(Vector2 p, float radius, List<Box> boxes)
        {
            foreach (Box b in boxes)
                if (b.Distance(p) < radius)
                    return false;
            return true;
        }

        // the square metres of a room one can stand on
        public float FloorIn(Rect room)
        {
            int n = 0;
            foreach (Vector2Int c in reached)
                if (room.Contains((Vector2)c * Cell))
                    n++;
            return n * Cell * Cell;
        }

        // The containers in the house before which nobody can stand. The lid opens to +z.
        public IEnumerable<string> Closed(Vector2 size)
        {
            foreach (Box b in crates)
            {
                Vector2 at = Local(b.Center);
                if (Mathf.Abs(at.x) > size.x * 0.5f || Mathf.Abs(at.y) > size.y * 0.5f)
                    continue;
                Vector2 stand = b.Center + DepotLayout.Turn(new Vector2(0f, b.Half.y + StandOff), b.Yaw);
                Vector2 local = Local(stand);
                bool any = false;
                foreach (Vector2Int c in reached)
                    any |= ((Vector2)c * Cell - local).magnitude < 0.15f && Clear(World((Vector2)c * Cell), Stand, solids);
                if (!any)
                    yield return $"{b.Name} at ({at.x:0.00}, {at.y:0.00}), one would stand at ({local.x:0.00}, {local.y:0.00})";
            }
        }
    }
}
