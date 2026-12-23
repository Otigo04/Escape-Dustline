using System;

namespace Dustline.Audio
{
    // Lifts the whole mix and holds the peaks below full scale, so many shots at once get dense instead of distorted. The
    // sound files are quiet on purpose (a shot peaks at -13 dB); without this a phone speaker plays far below its limit.
    // Pure, AudioOutput feeds it.
    public sealed class OutputLimiter
    {
        public const float Boost = 4f;       // +12 dB
        public const float Ceiling = 0.89f;  // -1 dB
        const double ReleaseSeconds = 0.12;

        float gain = 1f;
        float release = 0.0002f;

        public void SetSampleRate(int rate)
        {
            if (rate > 0)
                release = (float)(1.0 - Math.Exp(-1.0 / (ReleaseSeconds * rate)));
        }

        // Interleaved samples. The gain drops at once and comes back slowly, equal on all channels.
        public void Process(float[] data, int channels)
        {
            if (channels < 1)
                return;
            for (int i = 0; i + channels <= data.Length; i += channels)
            {
                float peak = 0f;
                for (int c = 0; c < channels; c++)
                    peak = Math.Max(peak, Math.Abs(data[i + c]));
                peak *= Boost;

                gain += (1f - gain) * release;
                if (peak * gain > Ceiling)
                    gain = Ceiling / peak;
                for (int c = 0; c < channels; c++)
                    data[i + c] *= Boost * gain;
            }
        }
    }
}
