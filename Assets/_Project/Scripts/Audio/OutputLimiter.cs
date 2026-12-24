using System;

namespace Dustline.Audio
{
    // Lifts the whole mix and holds the peaks below full scale, so many shots at once get dense instead of distorted. The
    // sound files are quiet on purpose (a shot peaks at -13 dB); without this a phone speaker plays far below its limit.
    // It hears a peak 3 ms before it plays it and turns down in a smooth ramp: a gain that jumps is heard as a pop.
    // Pure, AudioOutput feeds it. All memory is taken once, Process runs on the audio thread.
    public sealed class OutputLimiter
    {
        public const float Boost = 4f;       // +12 dB
        public const float Ceiling = 0.89f;  // -1 dB
        const double ReleaseSeconds = 0.12;
        const double LookaheadSeconds = 0.003;
        const int MaxWindow = 600, MaxChannels = 8;

        readonly float[] delayed = new float[MaxWindow * MaxChannels];
        readonly float[] gains = new float[MaxWindow];
        // the smallest gain of the window: a queue that only holds what can still become the smallest
        readonly float[] lowValue = new float[MaxWindow];
        readonly long[] lowAt = new long[MaxWindow];

        volatile int wantedRate = 48000;
        int rate, window, at, channelsNow, lowHead, lowCount;
        long frame;
        double sum;
        float gain, release;

        // Frames between a sound going in and coming out.
        public int Delay => Window(wantedRate) - 1;

        static int Window(int hertz) => Math.Min(MaxWindow, Math.Max(2, (int)(hertz * LookaheadSeconds)));

        public void SetSampleRate(int hertz)
        {
            if (hertz > 0)
                wantedRate = hertz;
        }

        void Reset(int hertz, int channels)
        {
            rate = hertz;
            channelsNow = channels;
            window = Window(hertz);
            release = (float)(1.0 - Math.Exp(-1.0 / (ReleaseSeconds * hertz)));
            Array.Clear(delayed, 0, delayed.Length);
            for (int i = 0; i < gains.Length; i++)
                gains[i] = 1f;
            sum = window;
            gain = 1f;
            at = lowHead = lowCount = 0;
            frame = 0;
        }

        // Interleaved samples, the gain is equal on all channels.
        public void Process(float[] data, int channels)
        {
            if (channels < 1 || channels > MaxChannels)
                return;
            if (rate != wantedRate || channelsNow != channels)
                Reset(wantedRate, channels);

            for (int i = 0; i + channels <= data.Length; i += channels, frame++)
            {
                float peak = 0f;
                for (int c = 0; c < channels; c++)
                    peak = Math.Max(peak, Math.Abs(data[i + c]));
                peak *= Boost;
                float need = peak > Ceiling ? Ceiling / peak : 1f;

                if (lowCount > 0 && lowAt[lowHead] <= frame - window)
                {
                    lowHead = (lowHead + 1) % window;
                    lowCount--;
                }

                while (lowCount > 0 && lowValue[(lowHead + lowCount - 1) % window] >= need)
                    lowCount--;
                int tail = (lowHead + lowCount++) % window;
                lowValue[tail] = need;
                lowAt[tail] = frame;

                // down at once, back slowly; the average over the window makes a ramp of it that is done when the peak plays
                gain = Math.Min(lowValue[lowHead], gain + (1f - gain) * release);
                sum += gain - gains[at];
                gains[at] = gain;
                float smooth = (float)(sum / window) * Boost;

                int next = (at + 1) % window;
                for (int c = 0; c < channels; c++)
                {
                    delayed[at * channels + c] = data[i + c];
                    data[i + c] = delayed[next * channels + c] * smooth;
                }

                at = next;
            }
        }
    }
}
