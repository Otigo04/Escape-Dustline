using Dustline.Raid;
using UnityEngine;

namespace Dustline.Audio
{
    // What a loud exit (call-in) sounds like while the player holds it: a flare goes up, then a siren runs until he is out,
    // walks off or dies. A voice of its own, because the effects of the AudioService cannot be stopped or looped.
    // Follows the setting "Effects". Put on the exit by ExtractionZone when it is held for the first time.
    public sealed class ExitSiren : MonoBehaviour
    {
        public const string Siren = "shift_siren", Flare = "season_flare";
        // deeper than the sirens of the camps and the Industrial Zone, which are the same recording
        const float Pitch = 0.88f, Level = 0.6f;
        const float FadeIn = 0.35f, FadeOut = 0.6f;

        ExtractionZone exit;
        AudioSource source;
        float mix;
        bool called;

        public static ExitSiren On(ExtractionZone zone)
        {
            var siren = zone.gameObject.AddComponent<ExitSiren>();
            siren.exit = zone;
            return siren;
        }

        void Start()
        {
            AudioService service = AudioService.Instance;
            SoundLibrary.Entry entry = service != null ? service.Find(Siren) : null;
            if (entry == null || entry.clips.Length == 0 || entry.clips[0] == null)
                return;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            // flat: whoever hears it stands in it
            source.spatialBlend = 0f;
            source.priority = 10;
            source.pitch = Pitch;
            source.volume = 0f;
            source.clip = entry.clips[0];
        }

        // How far the siren is faded in after dt seconds, 0 to 1.
        public static float Fade(float mix, bool on, float dt) => Mathf.MoveTowards(mix, on ? 1f : 0f, dt / (on ? FadeIn : FadeOut));

        void Update()
        {
            bool now = exit != null && exit.IsSignalling;
            if (now && !called)
                Sfx.PlayFlat(Flare, 0.9f);
            called = now;
            if (source == null)
                return;

            // silent behind an open window too, the raid stands still there
            mix = Fade(mix, now && Time.timeScale > 0f, Mathf.Min(Time.unscaledDeltaTime, 0.1f));
            source.volume = mix * Level * AudioService.SfxVolume;
            if (mix > 0f && !source.isPlaying)
                source.Play();
            else if (mix <= 0f && source.isPlaying)
                source.Stop();
        }

        void OnDisable()
        {
            mix = 0f;
            if (source != null)
                source.Stop();
        }
    }
}
