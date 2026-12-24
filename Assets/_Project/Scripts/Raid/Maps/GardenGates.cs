using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Finds garden corners in the Suburbs that are fenced in all round and opens them: the fence piece between such a
    // corner and the open ground is taken out, the gap is the gate. Works on a grid, so it holds whatever the seed puts up.
    public static class GardenGates
    {
        const float Cell = 0.5f;
        // half the width of who walks here (NavMesh agent)
        const float Body = 0.5f;
        // smaller pockets (between a hedge and a wall) need no gate
        public const float SmallestGarden = 6f;

        // Takes out fence pieces until no closed corner is left. Returns how many gates it made.
        public static int Open(List<PropSpot> spots, List<PropSpot> others)
        {
            int gates = 0;
            for (int round = 0; round < 40; round++)
            {
                int[] region = Regions(spots, others, out List<int> sizes, out int open);
                int best = -1;
                float bestScore = float.MaxValue;
                for (int i = 0; i < spots.Count; i++)
                {
                    if (!IsFence(spots[i].Piece) || Mathf.Abs(spots[i].Position.z - SuburbsLayout.FenceZ) < 2f)
                        continue;
                    Vector3 out_ = Quaternion.Euler(0f, spots[i].Yaw, 0f) * Vector3.forward;
                    int a = Beside(region, spots[i].Position, out_), b = Beside(region, spots[i].Position, -out_);
                    if (a == b || (a != open && b != open))
                        continue;
                    int closed = a == open ? b : a;
                    if (closed < 0 || sizes[closed] * Cell * Cell < SmallestGarden)
                        continue;
                    // rather in a side or back fence than towards the street
                    float score = NearStreet(spots[i].Position) ? 1f : 0f;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        best = i;
                    }
                }

                if (best < 0)
                    break;
                spots.RemoveAt(best);
                gates++;
            }

            return gates;
        }

        // The size in square meters of every closed corner that is left, biggest first.
        public static List<float> ClosedGardens(List<PropSpot> spots, List<PropSpot> others)
        {
            Regions(spots, others, out List<int> sizes, out int open);
            var closed = new List<float>();
            for (int i = 0; i < sizes.Count; i++)
                if (i != open && sizes[i] * Cell * Cell >= SmallestGarden)
                    closed.Add(sizes[i] * Cell * Cell);
            closed.Sort((a, b) => b.CompareTo(a));
            return closed;
        }

        static bool IsFence(string piece) => piece.StartsWith("Fence") || piece == "Hedge" || piece.StartsWith("Wall_");

        static bool NearStreet(Vector3 p)
        {
            foreach (SuburbsLayout.Road road in SuburbsLayout.Roads)
                if (road.DistanceTo(new Vector2(p.x, p.z)) < road.OuterHalfWidth + 1f)
                    return true;
            return false;
        }

        static int Count => Mathf.RoundToInt(SuburbsLayout.Half * 2f / Cell);

        // the region just beyond a fence piece, -1 if nothing free lies there
        static int Beside(int[] region, Vector3 p, Vector3 direction)
        {
            for (float d = 0.6f; d < 2f; d += 0.25f)
            {
                int cell = CellAt(p + direction * d);
                if (cell >= 0 && region[cell] >= 0)
                    return region[cell];
            }
            return -1;
        }

        static int CellAt(Vector3 p)
        {
            int x = Mathf.FloorToInt((p.x + SuburbsLayout.Half) / Cell), z = Mathf.FloorToInt((p.z + SuburbsLayout.Half) / Cell);
            return x < 0 || z < 0 || x >= Count || z >= Count ? -1 : z * Count + x;
        }

        // Numbers the connected free areas; `open` is the one the player starts in. -1: solid.
        static int[] Regions(List<PropSpot> spots, List<PropSpot> others, out List<int> sizes, out int open)
        {
            int n = Count;
            var region = new int[n * n];
            for (int i = 0; i < region.Length; i++)
                region[i] = -2;

            foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
                Fill(region, plot.Center, plot.Yaw, plot.HouseSize.x, plot.HouseSize.y);
            foreach (SuburbsLayout.Building b in SuburbsLayout.Buildings)
                Fill(region, b.Center, b.Yaw, b.LocalSize.x, b.LocalSize.y);
            foreach (SuburbsLayout.Blocker b in SuburbsLayout.Blockers)
                Fill(region, new Vector3(b.Area.center.x, 0f, b.Area.center.y), 0f, b.Area.width, b.Area.height);
            foreach (List<PropSpot> list in new[] { spots, others })
                foreach (PropSpot spot in list)
                {
                    SuburbsKit.Piece piece = SuburbsKit.Props[spot.Piece];
                    if (!piece.Solid)
                        continue;
                    // of a tree only the trunk stands in the way
                    bool tree = spot.Piece == "Tree_Leaf" || spot.Piece == "Tree_Pine";
                    Fill(region, spot.Position, spot.Yaw, tree ? 0.4f : piece.Size.x * spot.Stretch, tree ? 0.4f : piece.Size.z);
                }

            sizes = new List<int>();
            var queue = new Queue<int>();
            for (int i = 0; i < region.Length; i++)
            {
                if (region[i] != -2)
                    continue;
                int id = sizes.Count, size = 0;
                region[i] = id;
                queue.Enqueue(i);
                while (queue.Count > 0)
                {
                    int cell = queue.Dequeue(), x = cell % n, z = cell / n;
                    size++;
                    if (x > 0) Visit(cell - 1);
                    if (x < n - 1) Visit(cell + 1);
                    if (z > 0) Visit(cell - n);
                    if (z < n - 1) Visit(cell + n);
                }
                sizes.Add(size);

                void Visit(int cell)
                {
                    if (region[cell] != -2)
                        return;
                    region[cell] = id;
                    queue.Enqueue(cell);
                }
            }

            open = region[CellAt(SuburbsLayout.PlayerStart)];
            return region;
        }

        // marks a turned rectangle, grown by the body, as solid
        static void Fill(int[] region, Vector3 center, float yaw, float width, float depth)
        {
            float hx = width * 0.5f + Body, hz = depth * 0.5f + Body, reach = Mathf.Sqrt(hx * hx + hz * hz);
            Quaternion toLocal = Quaternion.Euler(0f, -yaw, 0f);
            for (float x = center.x - reach; x <= center.x + reach; x += Cell)
            for (float z = center.z - reach; z <= center.z + reach; z += Cell)
            {
                int cell = CellAt(new Vector3(x, 0f, z));
                if (cell < 0)
                    continue;
                var middle = new Vector3((cell % Count + 0.5f) * Cell - SuburbsLayout.Half, 0f, (cell / Count + 0.5f) * Cell - SuburbsLayout.Half);
                Vector3 local = toLocal * (middle - new Vector3(center.x, 0f, center.z));
                if (Mathf.Abs(local.x) < hx && Mathf.Abs(local.z) < hz)
                    region[cell] = -1;
            }
        }
    }
}
