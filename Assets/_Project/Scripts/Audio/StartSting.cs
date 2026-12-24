using System.Collections;
using Dustline.Save;
using Dustline.UI;
using UnityEngine;

namespace Dustline.Audio
{
    // The music hit behind the first loading screen, right after the logo of the studio. Goes when the camp is there and
    // its own music comes in. Plays without the output boost (AudioOutput.Direct), its file is 12 dB louder for that.
    public sealed class StartSting : MonoBehaviour
    {
        public const string Id = "sting_start";
        const float FadeSeconds = 2.5f;

        public static void Play()
        {
            if (!Begin())
                AudioOutput.Direct = false;
        }

        void OnDestroy() => AudioOutput.Direct = false;

        static bool Begin()
        {
            AudioService service = AudioService.Instance;
            SoundLibrary.Entry entry = service != null ? service.Find(Id) : null;
            if (entry == null || entry.clips.Length == 0 || entry.clips[0] == null)
                return false;
            float volume = GameSession.Current != null ? GameSession.Current.Settings.musicVolume : 0.7f;
            if (volume <= 0.001f)
                return false;

            AudioOutput.Direct = true;
            var go = new GameObject("Start Sting");
            DontDestroyOnLoad(go);
            var source = go.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            source.clip = entry.clips[0];
            source.volume = volume;
            source.Play();
            go.AddComponent<StartSting>().StartCoroutine(Leave(source, volume));
            return true;
        }

        static IEnumerator Leave(AudioSource source, float volume)
        {
            yield return null;
            while (LoadingScreen.Showing && source.isPlaying)
                yield return null;
            for (float t = 0f; t < FadeSeconds && source.isPlaying; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                source.volume = volume * (1f - t / FadeSeconds);
                yield return null;
            }

            Destroy(source.gameObject);
        }
    }
}
