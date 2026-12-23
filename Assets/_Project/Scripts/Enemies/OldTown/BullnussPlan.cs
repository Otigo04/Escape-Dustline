using UnityEngine;

namespace Dustline.Enemies
{
    public enum BullnussAttack { None, Rush, Nut, Carousel, Nutcracker, HardShell, Bell, Doorman, Stampede, ShellShot }

    // What The Bullnuss knows about the fight when he picks his next attack.
    public struct BullnussSight
    {
        public float Distance;
        // the player runs round something
        public bool Circling;
        // a standing column is between them
        public bool Hidden;
        // the iron shells are still on his shoulders
        public bool Shells;
    }

    // What The Bullnuss does next, as plain C#. He opens with the rush, and falls for a column again and again. Whoever runs
    // round one gets what does not care about columns: the leap, the carousel, the nut. From 65 % on he throws people out
    // and rings the fallen bell. From 30 % on the shells fly off his shoulders and the festival starts. Nothing ever comes
    // twice in a row, and he never calls for help.
    public sealed class BullnussPlan
    {
        // at or below this share of his health
        public static readonly float[] Phases = { 0.65f, 0.3f };

        static readonly float[] Breathers = { 1f, 0.75f, 0.55f };
        // times his ordinary walk; lighter without the shells
        static readonly float[] Paces = { 1.05f, 1.15f, 1.2f };
        const float Bare = 1.2f;

        public static float Breather(int phase) => Breathers[Mathf.Clamp(phase, 0, 2)];
        public static float Pace(int phase, bool shells) => Paces[Mathf.Clamp(phase, 0, 2)] * (shells ? 1f : Bare);

        public const float RushMax = 22f, NutMin = 2.5f, NutMax = 15f, CarouselMin = 2.5f, CarouselMax = 11f, CrackerMax = 18f, ShellMax = 14f, DoormanReach = 3f;
        const float RushEvery = 3f, NutEvery = 4f, CarouselEvery = 10f, CrackerEvery = 3.5f, ShellEvery = 15f, BellEvery = 24f, DoormanEvery = 7f, StampedeEvery = 20f;
        const float FirstAttack = 0.8f, Retry = 3f;

        readonly System.Random random;
        readonly BullnussAttack[] ready = new BullnussAttack[8];
        readonly float[] next = new float[(int)BullnussAttack.ShellShot + 1];
        float nextAny;
        int count;
        bool begun;

        public BullnussPlan(int seed) => random = new System.Random(seed);

        public BullnussAttack Last { get; private set; }

        // The player left and may come back: the fight begins like the first time.
        public void Reset()
        {
            begun = false;
            Last = BullnussAttack.None;
        }

        public BullnussAttack Next(float now, int phase, in BullnussSight sight)
        {
            if (!begun)
            {
                begun = true;
                nextAny = now + FirstAttack;
                for (int i = 0; i < next.Length; i++)
                    next[i] = now;
            }
            if (now < nextAny)
                return BullnussAttack.None;

            // the big ones first
            if (phase >= 2 && sight.Shells && Ready(BullnussAttack.ShellShot, now))
                return BullnussAttack.ShellShot;
            if (phase >= 2 && Last != BullnussAttack.Rush && Ready(BullnussAttack.Stampede, now))
                return BullnussAttack.Stampede;
            if (phase >= 1 && Ready(BullnussAttack.Bell, now))
                return BullnussAttack.Bell;
            if (phase >= 1 && sight.Distance <= DoormanReach && Ready(BullnussAttack.Doorman, now))
                return BullnussAttack.Doorman;

            float far = sight.Distance;
            count = 0;
            bool rush = !sight.Circling && far <= RushMax && Last != BullnussAttack.Stampede && Ready(BullnussAttack.Rush, now);
            if (rush && Last == BullnussAttack.None)
                return BullnussAttack.Rush;
            if (rush)
            {
                Offer(BullnussAttack.Rush);
                // a column in front of his nose: he does not learn
                if (sight.Hidden)
                    Offer(BullnussAttack.Rush);
            }
            if (far >= NutMin && far <= NutMax && (!sight.Hidden || sight.Circling) && Ready(BullnussAttack.Nut, now))
                Offer(BullnussAttack.Nut);
            if (far >= CarouselMin && far <= CarouselMax && Ready(BullnussAttack.Carousel, now))
                Offer(BullnussAttack.Carousel);
            if (far <= CrackerMax && Ready(BullnussAttack.Nutcracker, now))
                Offer(BullnussAttack.Nutcracker);
            if (sight.Shells && !sight.Circling && far <= ShellMax && Ready(BullnussAttack.HardShell, now))
                Offer(BullnussAttack.HardShell);
            return count == 0 ? BullnussAttack.None : ready[random.Next(count)];
        }

        bool Ready(BullnussAttack attack, float now) => attack != Last && now >= next[(int)attack];

        void Offer(BullnussAttack attack) => ready[count++] = attack;

        // He was stopped before anything happened.
        public void Broken(BullnussAttack attack, float now, int phase)
        {
            if (attack == BullnussAttack.None)
                return;
            nextAny = now + Breather(phase);
            next[(int)attack] = now + Retry;
        }

        // rest: how long nothing new begins on top of the ordinary breather (the player was just thrown).
        public void Done(BullnussAttack attack, float now, int phase, float rest = 0f)
        {
            if (attack == BullnussAttack.None)
                return;
            Last = attack;
            nextAny = now + Mathf.Max(rest, Breather(phase));
            next[(int)attack] = now + Every(attack);
        }

        static float Every(BullnussAttack attack) => attack switch
        {
            BullnussAttack.Rush => RushEvery,
            BullnussAttack.Nut => NutEvery,
            BullnussAttack.Carousel => CarouselEvery,
            BullnussAttack.Nutcracker => CrackerEvery,
            BullnussAttack.HardShell => ShellEvery,
            BullnussAttack.Bell => BellEvery,
            BullnussAttack.Doorman => DoormanEvery,
            BullnussAttack.Stampede => StampedeEvery,
            // once is all there is
            _ => float.PositiveInfinity
        };
    }
}
