using UnityEngine;

namespace Dustline.Raid
{
    public enum BlastState { Buried, Counting, Open }

    // The four charges of Kestrel Quarry as plain numbers. Every raid has its own order: the first goes off after 150 s, the
    // others every 150 s. A blasting box fires one early, its turn in the plan is then empty. Two planned charges never
    // count at the same time, also not when the raid clock jumps.
    public sealed class BlastClock
    {
        public const float First = 150f, Every = 150f;
        public const float WarnSeconds = 15f, BoxSeconds = 8f;
        public const int Horns = 3;
        // from one bang to the next planned warning
        public const float Between = 6f;

        readonly int[] order;
        readonly BlastState[] states;
        readonly float[] left, warn;
        float quiet = Between;

        public BlastClock(int seed, int count)
        {
            order = new int[count];
            states = new BlastState[count];
            left = new float[count];
            warn = new float[count];
            var random = new System.Random(seed ^ 0x3B1A);
            for (int i = 0; i < count; i++)
            {
                int k = random.Next(i + 1);
                order[i] = order[k];
                order[k] = i;
            }
        }

        public int Count => order.Length;
        public int Opened { get; private set; }
        // the charge whose turn is n-th
        public int InTurn(int n) => order[n];
        public BlastState State(int charge) => states[charge];
        // seconds until it goes off, while it counts
        public float Left(int charge) => left[charge];
        public float Warning(int charge) => warn[charge];
        public static float DueAt(int turn) => First + Every * turn;

        // The counting charge that goes off next, -1 = none.
        public int Counting
        {
            get
            {
                int next = -1;
                for (int i = 0; i < states.Length; i++)
                    if (states[i] == BlastState.Counting && (next < 0 || left[i] < left[next]))
                        next = i;
                return next;
            }
        }

        // False when it counts already or is gone.
        public bool Light(int charge, float seconds)
        {
            if (charge < 0 || charge >= states.Length || states[charge] != BlastState.Buried)
                return false;
            states[charge] = BlastState.Counting;
            left[charge] = warn[charge] = Mathf.Max(0.1f, seconds);
            return true;
        }

        // hold: a planned charge waits (an event runs where it would go off). Returns the charges that go off now, one bit each.
        public int Tick(float elapsed, float dt, bool hold)
        {
            int fired = 0;
            quiet += dt;
            for (int i = 0; i < states.Length; i++)
            {
                if (states[i] != BlastState.Counting)
                    continue;
                left[i] -= dt;
                if (left[i] > 0f)
                    continue;
                left[i] = 0f;
                states[i] = BlastState.Open;
                Opened++;
                fired |= 1 << i;
                quiet = 0f;
            }

            if (!hold && quiet >= Between && Counting < 0)
                for (int turn = 0; turn < order.Length && elapsed >= DueAt(turn); turn++)
                    if (Light(order[turn], WarnSeconds))
                        break;
            return fired;
        }

        // Seconds until the next planned warning begins, infinity when none is left.
        public float NextIn(float elapsed)
        {
            for (int turn = 0; turn < order.Length; turn++)
                if (states[order[turn]] == BlastState.Buried)
                    return Mathf.Max(0f, DueAt(turn) - elapsed);
            return float.PositiveInfinity;
        }

        // How often the horn has sounded: at once, after a third and after two thirds of the warning.
        public static int HornsBy(float left, float warning) =>
            warning <= 0f ? 0 : Mathf.Clamp(1 + Mathf.FloorToInt((1f - left / warning) * Horns + 0.0001f), 1, Horns);

        // Is a body with its feet at this height inside a blast? Only on the storeys the way touches, and on the way itself.
        public static bool Reaches(Vector3 center, float radius, int levelLow, int levelHigh, Vector3 body, float feet)
        {
            float dx = body.x - center.x, dz = body.z - center.z;
            return dx * dx + dz * dz <= radius * radius &&
                   feet > levelLow * World.Storeys.Height - World.Storeys.SameWithin && feet < levelHigh * World.Storeys.Height + World.Storeys.SameWithin;
        }
    }
}
