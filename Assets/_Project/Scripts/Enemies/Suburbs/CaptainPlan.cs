using UnityEngine;

namespace Dustline.Enemies
{
    public enum CaptainMove { None, Fan, Mortar, Dash, Rally }

    // What the Block Captain does next, as plain C#. A soldier: he keeps his distance and changes his position. His answer
    // to a player who stands behind a bin or in the open is the mortar, which follows him in steps; his answer to one who
    // stands and shoots is a quick dash to the side and a wide volley with gaps. At 60 % he calls his guard, where bosses
    // do that (Calls); where not, the mortar speaks at once and more often. At 25 % he stops waiting between the attacks.
    public sealed class CaptainPlan
    {
        public const float FanWarn = 0.8f, FanLock = 0.25f, MortarCall = 0.7f, RallyWarn = 1.2f;
        public const float FanDegrees = 54f;
        // the second volley fills the gaps of the first
        public const float FanAgain = 0.45f;
        public const float FanReach = 13f;
        // factor on a bullet of his rifle: few of them can hit, those count
        public const float FanDamage = 1.75f;
        // every shell marks where the player is and lands this much later: a dodge in time gets out of it, whoever keeps walking
        // is out of all that follow (measured in the game: standing 4 of 5 hit, dodging and walking on none)
        public const float ShellEvery = 0.55f, ShellWarn = 1.15f, ShellRadius = 2.3f;
        public const float DashSpeed = 9f, DashSeconds = 0.42f;

        static readonly int[] bullets = { 7, 8, 9 };
        static readonly int[] shells = { 3, 4, 5 };
        static readonly float[] fanEvery = { 6.5f, 5.5f, 4f };
        static readonly float[] mortarEvery = { 11f, 9f, 7f };
        static readonly float[] dashEvery = { 4.5f, 3.5f, 2.5f };

        float nextFan, nextMortar, nextDash;
        bool begun, enraged;

        // Set when a phase begins: do men come to him on this map, and if not, does he make up for it himself?
        public bool Calls, Furious;
        const float FuriousEvery = 0.8f;

        public static int Bullets(int phase) => bullets[Mathf.Clamp(phase, 0, 2)];
        public static int Shells(int phase) => shells[Mathf.Clamp(phase, 0, 2)];
        public static float WeaponPace(int phase) => phase >= 2 ? 1.35f : phase == 1 ? 1.15f : 1f;
        public static float WalkPace(int phase) => phase >= 2 ? 1.25f : 1.1f;

        // clear: he sees the player and nothing solid stands in the way. underFire: the player hit him a moment ago.
        public CaptainMove Next(float now, int phase, float distance, bool clear, bool underFire)
        {
            if (!begun)
            {
                begun = true;
                nextFan = now + 2f;
                nextMortar = now + 4.5f;
            }
            if (phase > 0 && !enraged)
            {
                if (Calls)
                    return CaptainMove.Rally;
                enraged = true;
                if (Furious)
                    nextMortar = Mathf.Min(nextMortar, now + 0.8f);
            }
            // over a wall as well: cover is no place to rest
            if (now >= nextMortar)
                return CaptainMove.Mortar;
            if (clear && now >= nextFan && distance <= FanReach)
                return CaptainMove.Fan;
            if (clear && underFire && now >= nextDash)
                return CaptainMove.Dash;
            return CaptainMove.None;
        }

        public void Done(CaptainMove move, float now, int phase)
        {
            int p = Mathf.Clamp(phase, 0, 2);
            float pace = p > 0 && Furious ? FuriousEvery : 1f;
            switch (move)
            {
                case CaptainMove.Fan: nextFan = now + fanEvery[p] * pace; break;
                case CaptainMove.Mortar: nextMortar = now + mortarEvery[p] * pace; break;
                case CaptainMove.Dash:
                    nextDash = now + dashEvery[p];
                    // out of the line of fire, and straight back at the player
                    nextFan = Mathf.Min(nextFan, now + 0.6f);
                    break;
                case CaptainMove.Rally: enraged = true; break;
            }
        }

        // The second volley sits in the gaps of the first: half a gap further round.
        public static float HalfGap(int count) => count > 1 ? FanDegrees / (count - 1) * 0.5f : 0f;
    }
}
