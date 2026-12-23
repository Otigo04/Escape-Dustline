using UnityEngine;

namespace Dustline.Enemies
{
    public enum PaulingoAttack { None, Molotov, Round, Crew, Fuse, SmokeSack, HoldUp, Getaway, Ring, BurningMan, LastCall }

    // What Paulingo knows about the fight when he picks his next attack.
    public struct PaulingoSight
    {
        public float Distance;
        // share of his health that is gone
        public float Missing;
        // the ring of fire is still closing: only what does not add to it
        public bool RingRuns;
        // there is a road for the car
        public bool HasLane;
        // so many of the crew may still come
        public int CrewRoom;
    }

    // What Paulingo does next, as plain C#. He opens with a bottle, and the bottle stays what he does most. The Crew comes
    // from the start, the car opens the second phase, the fire on himself the third. Nothing ever comes twice in a row, and
    // two of the big ones never follow each other. On top of the phases he gets faster and hits harder with every bit of
    // health he loses (Tempo, Power). His warnings never get shorter.
    public sealed class PaulingoPlan
    {
        // at or below this share of his health
        public static readonly float[] Phases = { 0.65f, 0.3f };

        // ----- the less he has, the stronger he is -----

        public const float MostTempo = 0.35f, MostPower = 0.3f;

        public static float Tempo(float missing) => 1f + MostTempo * Mathf.Clamp01(missing);
        public static float Power(float missing) => 1f + MostPower * Mathf.Clamp01(missing);

        static readonly float[] Breathers = { 1.2f, 1f, 0.8f };

        public static float Breather(int phase, float missing) => Breathers[Mathf.Clamp(phase, 0, 2)] / Tempo(missing);

        // one bottle after the other out of the same attack; from the second phase on he holds two
        public static int Molotovs(int phase) => phase >= 1 ? 2 : 1;
        public static int RoundBottles(int phase) => phase >= 1 ? 5 : 3;

        // ----- the choice -----

        public const float MolotovMin = 2f, RoundMin = 3f, RoundMax = 17f, FuseMax = 13f, SackMax = 17f, HoldUpMax = 8f;
        const float FirstAttack = 0.7f, FirstCrew = 7f, Retry = 2.5f;
        // his own bottle just went up in his hand: he does not hold up the next one at once
        public const float OnceBurnt = 7f;

        readonly System.Random random;
        readonly PaulingoAttack[] ready = new PaulingoAttack[16];
        readonly float[] next = new float[(int)PaulingoAttack.LastCall + 1];
        float nextAny;
        int count;
        bool begun, afterBig;

        public PaulingoPlan(int seed) => random = new System.Random(seed);

        public PaulingoAttack Last { get; private set; }

        // The player left and may come back: the fight begins like the first time.
        public void Reset()
        {
            begun = afterBig = false;
            Last = PaulingoAttack.None;
        }

        public static bool IsBig(PaulingoAttack attack) => attack is PaulingoAttack.Getaway or PaulingoAttack.Ring or PaulingoAttack.BurningMan or PaulingoAttack.LastCall;

        public static bool Knows(PaulingoAttack attack, int phase) => attack switch
        {
            PaulingoAttack.None => false,
            // the sack is burnt by then
            PaulingoAttack.SmokeSack => phase < 2,
            PaulingoAttack.Getaway or PaulingoAttack.Ring => phase >= 1,
            PaulingoAttack.BurningMan or PaulingoAttack.LastCall => phase >= 2,
            _ => true
        };

        public PaulingoAttack Next(float now, int phase, in PaulingoSight sight)
        {
            if (!begun)
            {
                begun = true;
                nextAny = now + FirstAttack;
                for (int i = 0; i < next.Length; i++)
                    next[i] = now;
                next[(int)PaulingoAttack.Crew] = now + FirstCrew;
            }
            if (now < nextAny)
                return PaulingoAttack.None;
            if (Last == PaulingoAttack.None && sight.Distance >= MolotovMin)
                return PaulingoAttack.Molotov;

            if (!afterBig && !sight.RingRuns)
            {
                if (sight.HasLane && Ready(PaulingoAttack.Getaway, phase, now))
                    return PaulingoAttack.Getaway;
                if (Ready(PaulingoAttack.BurningMan, phase, now))
                    return PaulingoAttack.BurningMan;
                if (Ready(PaulingoAttack.Ring, phase, now))
                    return PaulingoAttack.Ring;
                if (Ready(PaulingoAttack.LastCall, phase, now))
                    return PaulingoAttack.LastCall;
            }

            float far = sight.Distance;
            count = 0;
            if (far >= MolotovMin && Ready(PaulingoAttack.Molotov, phase, now))
            {
                Offer(PaulingoAttack.Molotov);
                Offer(PaulingoAttack.Molotov);
            }
            if (far <= HoldUpMax && Ready(PaulingoAttack.HoldUp, phase, now))
                Offer(PaulingoAttack.HoldUp);
            if (!sight.RingRuns)
            {
                if (far >= RoundMin && far <= RoundMax && Ready(PaulingoAttack.Round, phase, now))
                    Offer(PaulingoAttack.Round);
                if (sight.CrewRoom > 0 && Ready(PaulingoAttack.Crew, phase, now))
                    Offer(PaulingoAttack.Crew);
                if (far <= FuseMax && Ready(PaulingoAttack.Fuse, phase, now))
                    Offer(PaulingoAttack.Fuse);
                if (far <= SackMax && Ready(PaulingoAttack.SmokeSack, phase, now))
                    Offer(PaulingoAttack.SmokeSack);
            }
            return count == 0 ? PaulingoAttack.None : ready[random.Next(count)];
        }

        bool Ready(PaulingoAttack attack, int phase, float now) => attack != Last && Knows(attack, phase) && now >= next[(int)attack];

        void Offer(PaulingoAttack attack) => ready[count++] = attack;

        // He was stopped before anything happened.
        public void Broken(PaulingoAttack attack, float now, int phase, float missing)
        {
            if (attack == PaulingoAttack.None)
                return;
            nextAny = now + Breather(phase, missing);
            next[(int)attack] = now + Retry;
        }

        // rest: how long nothing new begins on top of the ordinary breather.
        public void Done(PaulingoAttack attack, float now, int phase, float missing, float rest = 0f)
        {
            if (attack == PaulingoAttack.None)
                return;
            Last = attack;
            afterBig = IsBig(attack);
            nextAny = now + Mathf.Max(rest, Breather(phase, missing));
            next[(int)attack] = now + Every(attack) / Tempo(missing);
        }

        // The bottle was shot out of his hand.
        public void Burnt(float now)
        {
            foreach (PaulingoAttack attack in new[] { PaulingoAttack.Molotov, PaulingoAttack.Round })
                next[(int)attack] = Mathf.Max(next[(int)attack], now + OnceBurnt);
        }

        public static float Every(PaulingoAttack attack) => attack switch
        {
            PaulingoAttack.Molotov => 2.4f,
            PaulingoAttack.Round => 6f,
            PaulingoAttack.Crew => 18f,
            PaulingoAttack.Fuse => 15f,
            PaulingoAttack.SmokeSack => 13f,
            PaulingoAttack.HoldUp => 7f,
            PaulingoAttack.Getaway => 42f,
            PaulingoAttack.Ring => 34f,
            PaulingoAttack.BurningMan => 24f,
            _ => 20f
        };
    }
}
