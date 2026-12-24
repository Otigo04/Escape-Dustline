using UnityEngine;

namespace Dustline.Audio
{
    // Sits on the audio listener: Unity hands it the finished mix on the audio thread.
    [RequireComponent(typeof(AudioListener))]
    public sealed class AudioOutput : MonoBehaviour
    {
        readonly OutputLimiter limiter = new OutputLimiter();

        void Awake() => ReadRate(false);
        void OnEnable() => AudioSettings.OnAudioConfigurationChanged += ReadRate;
        void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= ReadRate;

        // another output (headphones) may run at another rate
        void ReadRate(bool deviceChanged) => limiter.SetSampleRate(AudioSettings.outputSampleRate);

        // The longest wait between two blocks since the last reset, in ms. Far above the length of a block the sound card ran
        // dry, which is heard as a crackle.
        public static double LongestGap;
        long last;

        void OnAudioFilterRead(float[] data, int channels)
        {
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            if (last != 0)
                LongestGap = System.Math.Max(LongestGap, (now - last) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
            last = now;
            limiter.Process(data, channels);
        }
    }
}
