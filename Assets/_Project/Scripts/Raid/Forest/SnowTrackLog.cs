using UnityEngine;

namespace Dustline.Raid
{
    // The memory of the snow: at most 500 footprints, the oldest make room. Plain numbers, SnowTracks draws them. The
    // player, the stag and all others have a part of their own, so a crowd never walks the player's trail away.
    public sealed class SnowTrackLog
    {
        public const int PlayerPart = 240, StagPart = 60, OtherPart = 200;
        public const int Most = PlayerPart + StagPart + OtherPart;
        public const float LifeSeconds = 75f;
        // the trail of the event is not blown away and waits longer
        public const float StagSeconds = 240f;
        // closer than this to the newest print the trail is at its end
        public const float EndReach = 1.5f;

        public struct Print
        {
            public float X, Z, Yaw, Depth, Born, Life;
            public TrackKind Kind;
            public bool Left, Used;
        }

        readonly Print[] prints = new Print[Most];
        readonly int[] heads = new int[3];
        readonly bool[] left = new bool[System.Enum.GetValues(typeof(TrackKind)).Length];

        // Seconds a new print lasts at most; short in the snowstorm.
        public float LongestLife { get; set; } = float.PositiveInfinity;

        public ref readonly Print this[int slot] => ref prints[slot];

        static int PartOf(TrackKind kind) => kind == TrackKind.Player ? 0 : kind == TrackKind.Stag ? 1 : 2;

        static int First(int part) => part == 0 ? 0 : part == 1 ? PlayerPart : PlayerPart + StagPart;

        static int Size(int part) => part == 0 ? PlayerPart : part == 1 ? StagPart : OtherPart;

        // Walking (0.5) lasts 75 s, running (1) presses deeper and lasts longer.
        public static float LifeOf(TrackKind kind, float depth) =>
            kind == TrackKind.Stag ? StagSeconds : LifeSeconds * Mathf.Lerp(0.7f, 1.3f, Mathf.Clamp01(depth));

        // Returns the slot that was written.
        public int Add(float x, float z, float yaw, TrackKind kind, float depth, float now)
        {
            int part = PartOf(kind);
            int slot = First(part) + heads[part];
            heads[part] = (heads[part] + 1) % Size(part);
            float life = LifeOf(kind, depth);
            left[(int)kind] = !left[(int)kind];
            prints[slot] = new Print
            {
                X = x, Z = z, Yaw = yaw, Depth = Mathf.Clamp01(depth), Born = now, Kind = kind, Left = left[(int)kind], Used = true,
                Life = kind == TrackKind.Stag ? life : Mathf.Min(life, LongestLife)
            };
            return slot;
        }

        public bool IsAlive(int slot, float now) => prints[slot].Used && now - prints[slot].Born < prints[slot].Life;

        // 1 fresh, 0 gone; holds for a while and then fades.
        public float Strength(int slot, float now)
        {
            if (!IsAlive(slot, now))
                return 0f;
            float left01 = 1f - (now - prints[slot].Born) / prints[slot].Life;
            return Mathf.Sqrt(left01) * Mathf.Lerp(0.6f, 1f, prints[slot].Depth);
        }

        // Wind: whatever lies there is gone in this many seconds.
        public void Blow(float seconds, float now)
        {
            for (int i = 0; i < Most; i++)
                if (prints[i].Used && prints[i].Kind != TrackKind.Stag)
                    prints[i].Life = Mathf.Min(prints[i].Life, now - prints[i].Born + seconds);
        }

        public void Forget(TrackKind kind)
        {
            for (int i = 0; i < Most; i++)
                if (prints[i].Used && prints[i].Kind == kind)
                    prints[i].Used = false;
        }

        // The newest print of this kind within the radius that is younger than `after`. The newest one near by is always
        // further along the way, and the times only grow: whoever follows cannot walk in circles.
        public int Newest(float x, float z, TrackKind kind, float radius, float after, float now)
        {
            int part = PartOf(kind), end = First(part) + Size(part), best = -1;
            float bestBorn = after;
            for (int i = First(part); i < end; i++)
            {
                if (prints[i].Born <= bestBorn || prints[i].Kind != kind || !IsAlive(i, now))
                    continue;
                float dx = prints[i].X - x, dz = prints[i].Z - z;
                if (dx * dx + dz * dz > radius * radius)
                    continue;
                best = i;
                bestBorn = prints[i].Born;
            }
            return best;
        }

        // The living print nearest to a point, -1 without any.
        public int Nearest(float x, float z, TrackKind kind, float now)
        {
            int part = PartOf(kind), end = First(part) + Size(part), best = -1;
            float bestSqr = float.PositiveInfinity;
            for (int i = First(part); i < end; i++)
            {
                if (prints[i].Kind != kind || !IsAlive(i, now))
                    continue;
                float sqr = Sqr(i, x, z);
                if (sqr >= bestSqr)
                    continue;
                best = i;
                bestSqr = sqr;
            }
            return best;
        }

        public float Sqr(int slot, float x, float z)
        {
            float dx = prints[slot].X - x, dz = prints[slot].Z - z;
            return dx * dx + dz * dz;
        }

        // Where to go next on the trail. False without one, and at its end.
        public bool TryFollow(float x, float z, TrackKind kind, float radius, float now, out int slot)
        {
            slot = Newest(x, z, kind, radius, float.NegativeInfinity, now);
            return slot >= 0 && Sqr(slot, x, z) > EndReach * EndReach;
        }
    }
}
