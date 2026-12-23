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

        void OnAudioFilterRead(float[] data, int channels) => limiter.Process(data, channels);
    }
}
