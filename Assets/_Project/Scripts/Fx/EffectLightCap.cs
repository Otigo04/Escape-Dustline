using Dustline.Profile;

namespace Dustline.Fx
{
    // Decides which effect gets one of the few pooled effect lights (FxHost). Each real point light costs every lit pixel
    // it reaches on a phone (URP Forward, phone test: a fight with 5 flashes at once lagged). So: at most Max lights at
    // once, a free slot first, else a bigger event takes the light from the smallest one that is running; a smaller or
    // equal event while all are busy gets no light (its particles still show). Pure, so it can be tested.
    public sealed class EffectLightCap
    {
        readonly float[] ends;
        readonly FxLightKind[] kinds;

        public EffectLightCap(int slots)
        {
            ends = new float[slots];
            kinds = new FxLightKind[slots];
        }

        public int Slots => ends.Length;

        // how many slots may be used (0..Slots), from the graphics level
        int max;
        public int Max
        {
            get => max;
            set => max = value < 0 ? 0 : value > ends.Length ? ends.Length : value;
        }

        public int ActiveCount(float now)
        {
            int n = 0;
            for (int i = 0; i < max; i++)
                if (ends[i] > now)
                    n++;
            return n;
        }

        // The slot this light should use, or -1 for no light.
        public int Acquire(FxLightKind kind, float now, float duration)
        {
            int victim = -1;
            for (int i = 0; i < max; i++)
            {
                if (ends[i] <= now)
                {
                    victim = i;
                    break;
                }

                // replace the smallest running light, the one closest to its end among equals
                if (kinds[i] < kind && (victim < 0 || kinds[i] < kinds[victim] || (kinds[i] == kinds[victim] && ends[i] < ends[victim])))
                    victim = i;
            }

            if (victim < 0)
                return -1;
            ends[victim] = now + duration;
            kinds[victim] = kind;
            return victim;
        }

        // A slot that ended early (its light faded out or got switched off).
        public void Release(int slot, float now)
        {
            if (slot >= 0 && slot < ends.Length && ends[slot] > now)
                ends[slot] = now;
        }
    }
}
