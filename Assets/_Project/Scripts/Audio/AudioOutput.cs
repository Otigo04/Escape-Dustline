using UnityEngine;

namespace Dustline.Audio
{
    // Sits on the audio listener: Unity hands it the finished mix on the audio thread.
    [RequireComponent(typeof(AudioListener))]
    public sealed class AudioOutput : MonoBehaviour
    {
        readonly OutputLimiter limiter = new OutputLimiter();

        // The start of the game: logo and first music go straight to the output, their files are loud enough. A script in the
        // sound path is held by the clean-up of the memory and the first loading screen is full of it. See OutputLimiter.
        public static bool Direct { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => Direct = false;

        void Awake()
        {
            ReadRate(false);
            enabled = !Direct;
        }

        // Called by the AudioService, also while this component is off.
        public void Follow()
        {
            // the first moments of a map still clean up
            if (UI.LoadingScreen.Showing)
                quietUntil = Time.unscaledTime + 0.7f;
            limiter.Muted = Time.unscaledTime < quietUntil;
            if (enabled == !Direct)
                return;
            if (!Direct)
                limiter.StartSoft();
            last = 0;
            enabled = !Direct;
        }

        void OnEnable() => AudioSettings.OnAudioConfigurationChanged += ReadRate;
        void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= ReadRate;

        // another output (headphones) may run at another rate
        void ReadRate(bool deviceChanged) => limiter.SetSampleRate(AudioSettings.outputSampleRate);

        // The longest wait between two blocks since the last reset, in ms. Far above the length of a block the sound card ran
        // dry, which is heard as a crackle.
        public static double LongestGap;
        long last;
        float quietUntil;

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
