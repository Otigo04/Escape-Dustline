using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Hub
{
    // The footpaths of the camp as a grid problem, free of scene code so it can be tested.
    //
    // Every door (the cell in front of a building, a tent, the signpost) is joined to the root (the camp fire, or the
    // front of the home tent without one). The network grows like Prim's tree: each round, one search starts from every
    // cell that already is a path, and the door closest to the network is joined along its cheapest way. New paths
    // therefore branch off the nearest existing one instead of running beside it. Afterwards a few short cuts are added
    // between doors that are close as the crow flies but far apart along the tree, so neighbors get a direct way.
    //
    // Costs: a step costs 1 (diagonal 1.41, never past a corner of something built), next to a footprint a little more
    // (paths keep off the walls), along the edge of the plot more again (the fence stands there).
    public static class CampPaths
    {
        public class Settings
        {
            public float WallCost = 0.9f;
            public float EdgeCost = 2f;
            // Short cuts: only between doors this close (meters) ...
            public float ShortcutRange = 10f;
            // ... whose way along the network is longer than Detour x their own way plus DetourSlack.
            public float Detour = 1.8f;
            public float DetourSlack = 3f;
            public int MaxShortcuts = 3;
        }

        public class Result
        {
            public int Width;
            public int Depth;
            // Cells that are part of a path, index x + z * Width.
            public bool[] Path;
            // Every joined piece as a line of cells: from a door to where it meets the network, short cuts door to door.
            public readonly List<List<Vector2Int>> Branches = new List<List<Vector2Int>>();
            // Doors that could not be reached (walled in by decorations).
            public readonly List<Vector2Int> Unreached = new List<Vector2Int>();
            public int Shortcuts;
            // The first so many branches are the wide main ways between fire, quarters, home and gate.
            public int MainBranches;

            public bool IsPath(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < Width && c.y < Depth && Path[c.x + c.y * Width];
        }

        // Something on the plot, for Plan: its id ("" for a fixed structure), cells and quarter turns.
        public struct Thing
        {
            public string Id;
            public RectInt Rect;
            public int Rotation;
            // gets a door the paths lead to
            public bool HasDoor;
        }

        public const string CampfireId = "campfire";

        // Everything the camp's paths need from what stands on the plot: the footprints, a door for every building,
        // tent and fixed structure, and the root: the camp fire with a small plaza around it, or without a fire the
        // door of home (the first fixed structure with a door).
        // hubs: the points of the quarters (the market first). They and the fixed structures are joined first, by wide main
        // ways, and without a camp fire of the player's own the market is the root.
        public static CampPathShape.Input Plan(int width, int depth, IReadOnlyList<Thing> things, Settings settings = null, IReadOnlyList<RectInt> around = null,
            IReadOnlyList<Vector2> hubs = null)
        {
            var input = new CampPathShape.Input { Width = width, Depth = depth };
            foreach (Thing t in things)
                input.Footprints.Add(t.Rect);
            // the camp's own things are walked around, but the trodden earth may run up to them
            var blocked = new List<RectInt>(input.Footprints);
            if (around != null)
                blocked.AddRange(around);
            input.Blocked = Rasterize(width, depth, blocked);

            var roots = new List<Vector2Int>();
            foreach (Thing t in things)
            {
                if (t.Id != CampfireId)
                    continue;
                Vector2 c = t.Rect.center;
                input.Plaza = c;
                for (int x = Mathf.FloorToInt(c.x - 2f); x <= Mathf.CeilToInt(c.x + 2f); x++)
                    for (int z = Mathf.FloorToInt(c.y - 2f); z <= Mathf.CeilToInt(c.y + 2f); z++)
                        if (Vector2.Distance(new Vector2(x + 0.5f, z + 0.5f), c) <= 1.6f && Free(new Vector2Int(x, z), width, depth, input.Blocked))
                            roots.Add(new Vector2Int(x, z));
                break;
            }

            var main = new List<Vector2Int>();
            if (hubs != null)
            {
                // a quarter can be built over: its point is the nearest cell one can still walk to
                bool[] open = Reachable(width, depth, input.Blocked, HomeDoor);
                foreach (Vector2 hub in hubs)
                {
                    Vector2Int? cell = Nearest(hub, width, depth, open);
                    if (!cell.HasValue)
                        continue;
                    if (roots.Count == 0)
                        roots.Add(cell.Value);
                    else if (!main.Contains(cell.Value))
                        main.Add(cell.Value);
                }
            }

            foreach (Thing t in things)
            {
                if (!t.HasDoor)
                    continue;
                Vector2Int? door = DoorCell(t.Rect, t.Rotation, width, depth, input.Blocked);
                if (!door.HasValue)
                    continue;
                input.Doors.Add(door.Value);
                if (hubs != null && string.IsNullOrEmpty(t.Id) && !main.Contains(door.Value))
                    main.Add(door.Value);
                if (roots.Count == 0)
                    roots.Add(door.Value);
            }

            Result network = Build(width, depth, input.Blocked, roots, input.Doors, settings, main);
            input.Branches.AddRange(network.Branches);
            input.MainBranches = network.MainBranches;
            input.Network = network;
            return input;
        }

        // The cell in front of the player's tent. Nothing can be built there, so every way in the camp can start from it.
        public static Vector2Int HomeDoor
        {
            get
            {
                foreach (HubLayout.Structure s in HubLayout.Structures)
                    if (s.Place == HubPlace.Elder)
                    {
                        RectInt r = HubLayout.FootprintOf(s);
                        return new Vector2Int(r.xMin + r.width / 2, r.yMin - 1);
                    }
                return Vector2Int.zero;
            }
        }

        // The free cells one can walk to from here. Sideways steps are enough: a diagonal one never passes a corner.
        public static bool[] Reachable(int width, int depth, bool[] blocked, Vector2Int from)
        {
            var reached = new bool[width * depth];
            if (!Free(from, width, depth, blocked))
                return reached;

            var queue = new int[width * depth];
            int head = 0, tail = 0;
            queue[tail++] = from.x + from.y * width;
            reached[queue[0]] = true;
            while (head < tail)
            {
                int i = queue[head++], x = i % width, z = i / width;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + Steps[k].x, nz = z + Steps[k].y, n = nx + nz * width;
                    if (nx < 0 || nz < 0 || nx >= width || nz >= depth || blocked[n] || reached[n])
                        continue;
                    reached[n] = true;
                    queue[tail++] = n;
                }
            }
            return reached;
        }

        static Vector2Int? Nearest(Vector2 point, int width, int depth, bool[] cells)
        {
            Vector2Int? best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < cells.Length; i++)
            {
                if (!cells[i])
                    continue;
                float d = (new Vector2(i % width + 0.5f, i / width + 0.5f) - point).sqrMagnitude;
                if (d >= bestDistance)
                    continue;
                bestDistance = d;
                best = new Vector2Int(i % width, i / width);
            }
            return best;
        }

        // The cell right in front of a footprint, free or not.
        public static Vector2Int FrontCell(RectInt rect, int rotation)
        {
            switch (((rotation % 4) + 4) % 4)
            {
                case 1: return new Vector2Int(rect.xMin - 1, rect.yMin + rect.height / 2);
                case 2: return new Vector2Int(rect.xMin + rect.width / 2, rect.yMax);
                case 3: return new Vector2Int(rect.xMax, rect.yMin + rect.height / 2);
                default: return new Vector2Int(rect.xMin + rect.width / 2, rect.yMin - 1);
            }
        }

        static readonly Vector2Int[] Steps =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
        };

        // The cell in front of a footprint, where its door is. rotation is in quarter turns like PlacedObject.rotation:
        // 0 opens toward -z (the camera), 1 toward -x, 2 toward +z, 3 toward +x. If that cell is off the plot or taken,
        // the nearest free cell around the footprint is used; null if the footprint is closed in on every side.
        public static Vector2Int? DoorCell(RectInt rect, int rotation, int width, int depth, bool[] blocked)
        {
            Vector2Int ideal = FrontCell(rect, rotation);
            if (Free(ideal, width, depth, blocked))
                return ideal;

            Vector2Int? best = null;
            float bestDistance = float.MaxValue;
            for (int x = rect.xMin - 1; x <= rect.xMax; x++)
                for (int z = rect.yMin - 1; z <= rect.yMax; z++)
                {
                    bool ring = x == rect.xMin - 1 || x == rect.xMax || z == rect.yMin - 1 || z == rect.yMax;
                    bool corner = (x == rect.xMin - 1 || x == rect.xMax) && (z == rect.yMin - 1 || z == rect.yMax);
                    var cell = new Vector2Int(x, z);
                    if (!ring || corner || !Free(cell, width, depth, blocked))
                        continue;

                    float d = (cell - ideal).sqrMagnitude;
                    if (d < bestDistance)
                    {
                        bestDistance = d;
                        best = cell;
                    }
                }

            return best;
        }

        static bool Free(Vector2Int c, int width, int depth, bool[] blocked) =>
            c.x >= 0 && c.y >= 0 && c.x < width && c.y < depth && !blocked[c.x + c.y * width];

        // Marks the footprints on a grid of width x depth cells.
        public static bool[] Rasterize(int width, int depth, IEnumerable<RectInt> footprints)
        {
            var blocked = new bool[width * depth];
            foreach (RectInt r in footprints)
                for (int x = Mathf.Max(0, r.xMin); x < Mathf.Min(width, r.xMax); x++)
                    for (int z = Mathf.Max(0, r.yMin); z < Mathf.Min(depth, r.yMax); z++)
                        blocked[x + z * width] = true;
            return blocked;
        }

        // Joins every door to the root. rootCells are where the network starts (the free cells around the fire), main is
        // joined before the doors.
        public static Result Build(int width, int depth, bool[] blocked, IReadOnlyList<Vector2Int> rootCells, IReadOnlyList<Vector2Int> doors, Settings settings = null,
            IReadOnlyList<Vector2Int> main = null)
        {
            settings ??= new Settings();
            var result = new Result { Width = width, Depth = depth, Path = new bool[width * depth] };
            var grid = new Grid(width, depth, blocked, settings);

            foreach (Vector2Int c in rootCells)
                if (Free(c, width, depth, blocked))
                    result.Path[c.x + c.y * width] = true;

            if (main != null && main.Count > 0)
            {
                var ways = new List<Vector2Int>();
                foreach (Vector2Int c in main)
                    if (Free(c, width, depth, blocked) && !result.IsPath(c))
                        ways.Add(c);
                Join(result, grid, ways, null);
                result.MainBranches = result.Branches.Count;
            }

            var open = new List<Vector2Int>();
            foreach (Vector2Int door in doors)
            {
                if (!Free(door, width, depth, blocked))
                    result.Unreached.Add(door);
                else if (!open.Contains(door))
                    open.Add(door);
            }

            // no root to grow from: the first door starts the network
            bool any = false;
            foreach (bool p in result.Path)
                any |= p;
            if (!any && open.Count > 0)
            {
                result.Path[open[0].x + open[0].y * width] = true;
                open.RemoveAt(0);
            }

            var joined = new List<Vector2Int>();
            Join(result, grid, open, joined);
            result.Unreached.AddRange(open);

            AddShortcuts(result, grid, joined, settings);
            return result;
        }

        // Joins the cells one after the other, always the closest to the network first. What cannot be reached stays in open.
        static void Join(Result result, Grid grid, List<Vector2Int> open, List<Vector2Int> joined)
        {
            int width = result.Width;
            var waiting = new bool[result.Path.Length];
            foreach (Vector2Int door in open)
                waiting[door.x + door.y * width] = true;
            while (open.Count > 0)
            {
                // the first door the search settles is the one closest to the network
                int reached = grid.Search(result.Path, waiting);
                int pick = reached < 0 ? -1 : open.IndexOf(new Vector2Int(reached % width, reached / width));
                if (pick < 0)
                    break;

                List<Vector2Int> branch = grid.Trace(open[pick]);
                foreach (Vector2Int c in branch)
                    result.Path[c.x + c.y * width] = true;
                result.Branches.Add(branch);
                waiting[reached] = false;
                joined?.Add(open[pick]);
                open.RemoveAt(pick);
            }
        }

        static void AddShortcuts(Result result, Grid grid, List<Vector2Int> doors, Settings settings)
        {
            var candidates = new List<(float straight, int a, int b)>();
            for (int i = 0; i < doors.Count; i++)
                for (int j = i + 1; j < doors.Count; j++)
                {
                    float straight = Vector2Int.Distance(doors[i], doors[j]);
                    if (straight > settings.ShortcutRange)
                        continue;
                    candidates.Add((straight, i, j));
                }

            candidates.Sort((x, y) => x.straight.CompareTo(y.straight));
            foreach ((float _, int a, int b) in candidates)
            {
                if (result.Shortcuts >= settings.MaxShortcuts)
                    break;

                // way along the paths as they are now (earlier short cuts count)
                float along = grid.AlongNetwork(result.Path, doors[a], doors[b]);
                grid.Search(doors[a], doors[b]);
                float direct = grid.Distance(doors[b]);
                if (float.IsInfinity(direct) || along <= settings.Detour * direct + settings.DetourSlack)
                    continue;

                List<Vector2Int> cut = grid.Trace(doors[b]);
                foreach (Vector2Int c in cut)
                    result.Path[c.x + c.y * result.Width] = true;
                result.Branches.Add(cut);
                result.Shortcuts++;
            }
        }

        // Dijkstra on the cell grid with the costs above. Sources are cells at distance 0.
        class Grid
        {
            readonly int width, depth;
            readonly bool[] blocked;
            readonly float[] stepCost;
            readonly float[] distance;
            readonly int[] parent;
            readonly Heap heap = new Heap();

            public Grid(int width, int depth, bool[] blocked, Settings settings)
            {
                this.width = width;
                this.depth = depth;
                this.blocked = blocked;
                stepCost = new float[width * depth];
                distance = new float[width * depth];
                parent = new int[width * depth];

                for (int x = 0; x < width; x++)
                    for (int z = 0; z < depth; z++)
                    {
                        float cost = 1f;
                        if (x == 0 || z == 0 || x == width - 1 || z == depth - 1)
                            cost += settings.EdgeCost;
                        foreach (Vector2Int s in Steps)
                        {
                            int nx = x + s.x, nz = z + s.y;
                            if (nx >= 0 && nz >= 0 && nx < width && nz < depth && blocked[nx + nz * width])
                            {
                                cost += settings.WallCost;
                                break;
                            }
                        }
                        stepCost[x + z * width] = cost;
                    }
            }

            // From every source cell until the first target cell is settled; returns its index or -1.
            public int Search(bool[] sources, bool[] targets) => Run(sources, null, null, targets, -1);

            // From one cell until another is settled.
            public void Search(Vector2Int from, Vector2Int to) => Run(null, from, null, null, to.x + to.y * width);

            int Run(bool[] sourceMask, Vector2Int? sourceCell, bool[] onlyOn, bool[] targets, int target)
            {
                heap.Clear();
                for (int i = 0; i < distance.Length; i++)
                {
                    distance[i] = float.PositiveInfinity;
                    parent[i] = -1;
                    if (sourceMask != null && sourceMask[i])
                    {
                        distance[i] = 0f;
                        heap.Push(0f, i);
                    }
                }

                if (sourceCell.HasValue)
                {
                    int i = sourceCell.Value.x + sourceCell.Value.y * width;
                    distance[i] = 0f;
                    heap.Push(0f, i);
                }

                while (heap.Count > 0)
                {
                    heap.Pop(out float d, out int i);
                    if (d > distance[i])
                        continue;
                    if (i == target || (targets != null && targets[i]))
                        return i;

                    int x = i % width, z = i / width;
                    for (int k = 0; k < Steps.Length; k++)
                    {
                        Vector2Int s = Steps[k];
                        int nx = x + s.x, nz = z + s.y;
                        if (nx < 0 || nz < 0 || nx >= width || nz >= depth)
                            continue;
                        int n = nx + nz * width;
                        if (blocked[n] || (onlyOn != null && !onlyOn[n]))
                            continue;

                        bool diagonal = k >= 4;
                        // no squeezing past a corner of something built
                        if (diagonal && (blocked[x + s.x + z * width] || blocked[x + (z + s.y) * width]))
                            continue;

                        float nd = d + (onlyOn != null ? 1f : stepCost[n]) * (diagonal ? 1.4142f : 1f);
                        if (nd < distance[n])
                        {
                            distance[n] = nd;
                            parent[n] = i;
                            heap.Push(nd, n);
                        }
                    }
                }

                return -1;
            }

            public float Distance(Vector2Int c) => distance[c.x + c.y * width];

            // The cells from c back to the source it was reached from (both included).
            public List<Vector2Int> Trace(Vector2Int c)
            {
                var cells = new List<Vector2Int>();
                int i = c.x + c.y * width;
                while (i >= 0)
                {
                    cells.Add(new Vector2Int(i % width, i / width));
                    i = parent[i];
                }
                return cells;
            }

            public float AlongNetwork(bool[] path, Vector2Int a, Vector2Int b)
            {
                Run(null, a, path, null, b.x + b.y * width);
                return distance[b.x + b.y * width];
            }
        }

        // A plain binary min-heap of (key, value).
        class Heap
        {
            readonly List<float> keys = new List<float>();
            readonly List<int> values = new List<int>();

            public int Count => keys.Count;

            public void Clear()
            {
                keys.Clear();
                values.Clear();
            }

            public void Push(float key, int value)
            {
                keys.Add(key);
                values.Add(value);
                int i = keys.Count - 1;
                while (i > 0)
                {
                    int up = (i - 1) / 2;
                    if (keys[up] <= keys[i])
                        break;
                    Swap(i, up);
                    i = up;
                }
            }

            public void Pop(out float key, out int value)
            {
                key = keys[0];
                value = values[0];
                int last = keys.Count - 1;
                keys[0] = keys[last];
                values[0] = values[last];
                keys.RemoveAt(last);
                values.RemoveAt(last);
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, m = i;
                    if (l < keys.Count && keys[l] < keys[m]) m = l;
                    if (r < keys.Count && keys[r] < keys[m]) m = r;
                    if (m == i)
                        break;
                    Swap(i, m);
                    i = m;
                }
            }

            void Swap(int a, int b)
            {
                (keys[a], keys[b]) = (keys[b], keys[a]);
                (values[a], values[b]) = (values[b], values[a]);
            }
        }
    }
}
