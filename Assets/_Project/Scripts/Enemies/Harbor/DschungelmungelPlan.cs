using UnityEngine;

namespace Dustline.Enemies
{
    public enum MungelAttack { None, Coconuts, Stampede, Swing, Drum, Roots, Peels, Whip, Green, Monsoon, King }

    // What The Dschungelmungel knows about the fight when he picks his next attack.
    public struct MungelSight
    {
        public float Distance;
        // share of his health that is gone
        public float Missing;
        // it rains: only what leaves the islands between the streams alone
        public bool Rains;
        // peels still lie about
        public bool Peels;
        // there are trees to swing from
        public bool HasLianas;
    }

    // What The Dschungelmungel does next, as plain C#. He opens with coconuts. The whip and the bushes come with the second
    // phase, the rain and the giant vine with the third, the vine once in a fight. Nothing ever comes twice in a row and two of
    // the big ones never follow each other. He gets faster and hits harder with every bit of health he loses, his warnings
    // never get shorter.
    public sealed class DschungelmungelPlan
    {
        // at or below this share of his health
        public static readonly float[] Phases = { 0.66f, 0.33f };

        public const float MostTempo = 0.3f, MostPower = 0.25f;

        public static float Tempo(float missing) => 1f + MostTempo * Mathf.Clamp01(missing);
        public static float Power(float missing) => 1f + MostPower * Mathf.Clamp01(missing);

        static readonly float[] Breathers = { 1.3f, 1.1f, 0.9f };

        public static float Breather(int phase, float missing) => Breathers[Mathf.Clamp(phase, 0, 2)] / Tempo(missing);

        public static int Nuts(int phase) => 3 + Mathf.Clamp(phase, 0, 2);
        public static int Charges(int phase) => phase >= 2 ? 3 : 1;

        public const float NutsMin = 2.5f, RootsMax = 13f, WhipMax = 8.5f, PeelsMax = 12f;
        const float FirstAttack = 0.8f, Retry = 2.5f;

        readonly System.Random random;
        readonly MungelAttack[] ready = new MungelAttack[16];
        readonly float[] next = new float[(int)MungelAttack.King + 1];
        float nextAny;
        int count;
        bool begun, afterBig, crowned;

        public DschungelmungelPlan(int seed) => random = new System.Random(seed);

        public MungelAttack Last { get; private set; }

        // The player left and may come back: the fight begins like the first time.
        public void Reset()
        {
            begun = afterBig = crowned = false;
            Last = MungelAttack.None;
        }

        public static bool IsBig(MungelAttack attack) => attack is MungelAttack.Swing or MungelAttack.Drum or MungelAttack.Green or MungelAttack.Monsoon or MungelAttack.King;

        // Leaves the islands between the streams alone.
        public static bool InRain(MungelAttack attack) => attack is MungelAttack.Coconuts or MungelAttack.Stampede;

        public static bool Knows(MungelAttack attack, int phase) => attack switch
        {
            MungelAttack.None => false,
            MungelAttack.Whip or MungelAttack.Green => phase >= 1,
            MungelAttack.Monsoon or MungelAttack.King => phase >= 2,
            _ => true
        };

        public MungelAttack Next(float now, int phase, in MungelSight sight)
        {
            if (!begun)
            {
                begun = true;
                nextAny = now + FirstAttack;
                for (int i = 0; i < next.Length; i++)
                    next[i] = now;
            }
            if (now < nextAny)
                return MungelAttack.None;
            if (Last == MungelAttack.None && sight.Distance >= NutsMin)
                return MungelAttack.Coconuts;

            if (!sight.Rains && !afterBig)
            {
                if (!crowned && Ready(MungelAttack.King, phase, now))
                    return MungelAttack.King;
                if (Ready(MungelAttack.Monsoon, phase, now))
                    return MungelAttack.Monsoon;
                if (Ready(MungelAttack.Green, phase, now))
                    return MungelAttack.Green;
            }

            count = 0;
            float far = sight.Distance;
            for (MungelAttack attack = MungelAttack.Coconuts; attack <= MungelAttack.Whip; attack++)
            {
                if (!Ready(attack, phase, now) || sight.Rains && !InRain(attack) || afterBig && IsBig(attack))
                    continue;
                bool fits = attack switch
                {
                    MungelAttack.Coconuts => far >= NutsMin,
                    MungelAttack.Swing => sight.HasLianas,
                    MungelAttack.Roots => far <= RootsMax,
                    MungelAttack.Peels => far <= PeelsMax && !sight.Peels,
                    MungelAttack.Whip => far <= WhipMax,
                    _ => true
                };
                if (!fits)
                    continue;
                Offer(attack);
                // peels on the ground are an invitation
                if (attack == MungelAttack.Stampede && sight.Peels)
                    Offer(attack);
            }
            return count == 0 ? MungelAttack.None : ready[random.Next(count)];
        }

        bool Ready(MungelAttack attack, int phase, float now) => attack != Last && Knows(attack, phase) && now >= next[(int)attack];

        void Offer(MungelAttack attack) => ready[count++] = attack;

        // He was stopped before anything happened.
        public void Broken(MungelAttack attack, float now, int phase, float missing)
        {
            if (attack == MungelAttack.None)
                return;
            nextAny = now + Breather(phase, missing);
            next[(int)attack] = now + Retry;
        }

        // rest: how long nothing new begins on top of the ordinary breather.
        public void Done(MungelAttack attack, float now, int phase, float missing, float rest = 0f)
        {
            if (attack == MungelAttack.None)
                return;
            Last = attack;
            afterBig = IsBig(attack);
            crowned |= attack == MungelAttack.King;
            nextAny = now + Mathf.Max(rest, Breather(phase, missing));
            next[(int)attack] = now + Every(attack) / Tempo(missing);
        }

        public static float Every(MungelAttack attack) => attack switch
        {
            MungelAttack.Coconuts => 4f,
            MungelAttack.Stampede => 8f,
            MungelAttack.Swing => 17f,
            MungelAttack.Drum => 16f,
            MungelAttack.Roots => 10f,
            MungelAttack.Peels => 20f,
            MungelAttack.Whip => 11f,
            MungelAttack.Green => 26f,
            _ => 32f
        };
    }

    // Captain Peanut calls out what comes. In the last phase he sometimes says something else, for fun. Only the words lie:
    // what is on the ground is always true. Never two lies in a row, so he stays worth listening to.
    public sealed class ParrotTongue
    {
        public const float LieChance = 0.3f;
        public const int LiesFrom = 2;

        readonly System.Random random;

        public ParrotTongue(int seed) => random = new System.Random(seed);

        public bool Lied { get; private set; }

        public string Say(MungelAttack attack, int phase)
        {
            bool lies = phase >= LiesFrom && !Lied && attack != MungelAttack.King && random.NextDouble() < LieChance;
            Lied = lies;
            if (!lies)
                return Truth(attack);
            int other = 1 + random.Next((int)MungelAttack.King - 2);
            // the numbers go on behind the true one
            return Truth((MungelAttack)(other >= (int)attack ? other + 1 : other));
        }

        public static string Truth(MungelAttack attack) => attack switch
        {
            MungelAttack.Coconuts => "COCONUTS!",
            MungelAttack.Stampede => "HERE HE COMES!",
            MungelAttack.Swing => "UP! UP! UP!",
            MungelAttack.Drum => "BOOM! BOOM!",
            MungelAttack.Roots => "MIND THE FLOWERS!",
            MungelAttack.Peels => "WHOOPS!",
            MungelAttack.Whip => "RAAAK! BEHIND YOU!",
            MungelAttack.Green => "WHERE IS HE? WHERE IS HE?",
            MungelAttack.Monsoon => "RAINY SEASON!",
            MungelAttack.King => "ALL HAIL! ALL HAIL!",
            _ => ""
        };
    }
}
