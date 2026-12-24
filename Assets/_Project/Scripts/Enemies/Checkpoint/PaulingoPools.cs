using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Enemies
{
    // Which places burn, as plain C#: never more than ten, and never one that closes the player in. A pool that would do
    // that burns out at once instead of staying.
    public sealed class PaulingoPools
    {
        public const int Most = 10;
        // so far from where he stands the player has to be able to walk without a flame
        public const float Free = 8f;
        const float Cell = 0.5f, Body = 0.45f;
        const int Half = 18, Side = 2 * Half + 1;

        public struct Pool
        {
            public Vector3 At;
            public float Radius, Born, Until;
        }

        readonly Pool[] pools = new Pool[Most];
        readonly bool[] seen = new bool[Side * Side];
        readonly Queue<int> open = new Queue<int>();

        public Pool this[int i] => pools[i];

        public bool Burns(int i, float now) => now < pools[i].Until;

        public int Count(float now)
        {
            int n = 0;
            for (int i = 0; i < Most; i++)
                if (Burns(i, now))
                    n++;
            return n;
        }

        // The place it burns in from now on (an old one goes out for it when all are taken), or -1: not here.
        public int Add(Vector3 at, float radius, float seconds, float now, Vector3 player, in PaulingoArena arena)
        {
            int free = 0;
            for (int i = 0; i < Most; i++)
            {
                if (!Burns(i, now))
                {
                    free = i;
                    break;
                }
                if (pools[i].Until < pools[free].Until)
                    free = i;
            }
            Pool before = pools[free];
            pools[free] = new Pool { At = at, Radius = radius, Born = now, Until = now + seconds };
            if (WayOut(player, now, arena))
                return free;
            pools[free] = before;
            return -1;
        }

        // The flame that hurts here, or -1.
        public int At(Vector3 point, float now)
        {
            for (int i = 0; i < Most; i++)
                if (Burns(i, now) && BossMath.FlatDistance(pools[i].At, point) <= pools[i].Radius)
                    return i;
            return -1;
        }

        public void PutOut(int i) => pools[i].Until = float.NegativeInfinity;

        // Water: everything that reaches into this circle.
        public void PutOut(Vector3 at, float radius, float now, List<int> gone = null)
        {
            for (int i = 0; i < Most; i++)
            {
                if (!Burns(i, now) || BossMath.FlatDistance(pools[i].At, at) > radius + pools[i].Radius * 0.5f)
                    continue;
                PutOut(i);
                gone?.Add(i);
            }
        }

        public void Clear()
        {
            for (int i = 0; i < Most; i++)
                PutOut(i);
        }

        // Can the player walk away from where he is without going through a fire he is not already standing in? Searched
        // on a grid round him; what lies outside the plaza does not count as a way.
        public bool WayOut(Vector3 player, float now, in PaulingoArena arena)
        {
            // the edge of the plaza is a wall for whoever is on it, and none for somebody beyond it
            bool edge = arena.Inside(player, Body);
            System.Array.Clear(seen, 0, seen.Length);
            open.Clear();
            int start = Half * Side + Half;
            seen[start] = true;
            open.Enqueue(start);
            while (open.Count > 0)
            {
                int cell = open.Dequeue();
                int x = cell % Side - Half, z = cell / Side - Half;
                Vector3 at = player + new Vector3(x * Cell, 0f, z * Cell);
                if (new Vector2(x, z).magnitude * Cell >= Free)
                    return true;
                for (int d = 0; d < 4; d++)
                {
                    int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), nz = z + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (Mathf.Abs(nx) > Half || Mathf.Abs(nz) > Half)
                        continue;
                    int to = (nz + Half) * Side + nx + Half;
                    if (seen[to])
                        continue;
                    Vector3 there = player + new Vector3(nx * Cell, 0f, nz * Cell);
                    if (edge && !arena.Inside(there, Body) || Blocked(at, there, player, now))
                        continue;
                    seen[to] = true;
                    open.Enqueue(to);
                }
            }
            return false;
        }

        // Fire he stands in may be left, but only outwards, and no other one may be entered.
        bool Blocked(Vector3 from, Vector3 to, Vector3 player, float now)
        {
            for (int i = 0; i < Most; i++)
            {
                if (!Burns(i, now))
                    continue;
                float reach = pools[i].Radius + Body, there = BossMath.FlatDistance(pools[i].At, to);
                if (there > reach)
                    continue;
                if (BossMath.FlatDistance(pools[i].At, player) > reach || BossMath.FlatDistance(pools[i].At, from) > reach)
                    return true;
            }
            return false;
        }
    }

    // How many of the crew may come, besides the men every boss gets on a hard map (BossGuards.Reserve).
    public sealed class PaulingoCrew
    {
        public const int MostAlive = 3, MostPerFight = 8, PerCall = 2;

        public int Came { get; private set; }

        public int Room(int alive) => Mathf.Clamp(Mathf.Min(MostAlive - alive, MostPerFight - Came), 0, PerCall);

        // One more is here. False: he may not come.
        public bool Take(int alive)
        {
            if (Room(alive) <= 0)
                return false;
            Came++;
            return true;
        }

        // The fight was broken off: the next one counts anew.
        public void Reset() => Came = 0;
    }

    // The line of petrol, as plain C#: a point every half metre, wet at first, then lit in one place, and the fire runs
    // along it both ways. Also the burning steps he leaves in the third phase.
    public sealed class PaulingoLine
    {
        public const int Longest = 96;

        readonly List<Vector3> points = new List<Vector3>(Longest);
        readonly List<float> lights = new List<float>(Longest), outAt = new List<float>(Longest);

        bool runs;
        float stays;

        public IReadOnlyList<Vector3> Points => points;
        public int Count => points.Count;
        public bool Lit { get; private set; }

        public bool Add(Vector3 at)
        {
            if (points.Count >= Longest)
                return false;
            // a fire that already runs along the line comes on to the new end too
            float lit = runs && points.Count > 0 ? lights[points.Count - 1] + PaulingoMath.LineStep / PaulingoMath.FireRuns : float.PositiveInfinity;
            points.Add(at);
            lights.Add(lit);
            outAt.Add(lit + stays);
            return true;
        }

        public void Clear()
        {
            points.Clear();
            lights.Clear();
            outAt.Clear();
            Lit = runs = false;
        }

        // From this place (metres along the line) in both directions, beginning at a moment that may be still to come.
        public void Ignite(float metre, float when, float burns)
        {
            Lit = runs = true;
            stays = burns;
            for (int i = 0; i < points.Count; i++)
                Light(i, when + Mathf.Abs(i * PaulingoMath.LineStep - metre) / PaulingoMath.FireRuns, burns);
        }

        // A single point: the burning steps.
        public void Light(int i, float when, float burns)
        {
            Lit = true;
            if (when >= lights[i])
                return;
            lights[i] = when;
            outAt[i] = when + burns;
        }

        public bool Burns(int i, float now) => now >= lights[i] && now < outAt[i];
        public bool Wet(int i, float now) => now < lights[i];
        public float Left(int i, float now) => outAt[i] - now;
        // the fire has come to his end of the line
        public bool ReachedEnd(float now) => points.Count > 0 && now >= lights[points.Count - 1];

        public bool Over(float now)
        {
            for (int i = 0; i < points.Count; i++)
                if (now < outAt[i])
                    return false;
            return true;
        }

        public bool Hits(Vector3 at, float now, float half)
        {
            for (int i = 0; i < points.Count; i++)
                if (Burns(i, now) && BossMath.FlatDistance(points[i], at) <= half)
                    return true;
            return false;
        }

        public void PutOut(Vector3 at, float radius)
        {
            for (int i = 0; i < points.Count; i++)
                if (BossMath.FlatDistance(points[i], at) <= radius)
                    lights[i] = outAt[i] = float.NegativeInfinity;
        }
    }

    public enum WaterState { Ready, Open, Empty }

    // One hydrant: shot open it runs for a while, then it has to fill up again.
    public sealed class PaulingoWater
    {
        float opened = float.NegativeInfinity;

        public WaterState State(float now) =>
            now < opened + PaulingoMath.WaterSeconds ? WaterState.Open : now < opened + PaulingoMath.WaterSeconds + PaulingoMath.WaterPause ? WaterState.Empty : WaterState.Ready;

        public bool Open(float now)
        {
            if (State(now) != WaterState.Ready)
                return false;
            opened = now;
            return true;
        }

        public float Age(float now) => now - opened;
        public void Reset() => opened = float.NegativeInfinity;
    }
}
