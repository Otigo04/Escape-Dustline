using Dustline.Enemies;
using Dustline.Raid;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Audio
{
    // Loops the music and the background bed and fades between them. Two sources per layer, the idle one takes the
    // next track. Files that do not exist yet stay silent.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class MusicPlayer : MonoBehaviour
    {
        const float FadeSeconds = 2.5f;
        // the music stays under the shots and steps
        const float MusicLevel = 0.35f;
        const float AmbienceLevel = 0.8f;

        static float volume = 0.7f;

        sealed class Layer
        {
            public AudioSource[] Sources;
            public int Active;
            public string Playing;
            public NoRepeatPicker Picker = new NoRepeatPicker();
        }

        readonly System.Random random = new System.Random();
        SoundLibrary library;
        Layer music, ambience;
        float nextCheck;

        public string Track => music?.Playing;

        // Player setting "Music" (0..1), for the music and the background bed.
        public static void SetVolume(float value) => volume = Mathf.Clamp01(value);

        public void Use(SoundLibrary sounds)
        {
            library = sounds;
            music = NewLayer();
            ambience = NewLayer();
        }

        Layer NewLayer()
        {
            var layer = new Layer { Sources = new AudioSource[2] };
            for (int i = 0; i < 2; i++)
            {
                AudioSource a = gameObject.AddComponent<AudioSource>();
                a.playOnAwake = false;
                a.loop = true;
                a.spatialBlend = 0f;
                a.priority = 0;
                a.volume = 0f;
                layer.Sources[i] = a;
            }

            return layer;
        }

        void Update()
        {
            if (library == null)
                return;

            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + 0.5f;
                string scene = SceneManager.GetActiveScene().name;
                float darkness = DayNightCycle.CurrentDarkness;
                MusicMood mood = MusicDirector.Mood(scene, Time.time - RangedEnemy.PlayerEngagedAt, Time.time - RangedEnemy.BossEngagedAt, darkness);
                while (mood != MusicMood.None && !Has(MusicDirector.TrackId(mood)))
                    mood = MusicDirector.Fallback(mood);
                Switch(music, MusicDirector.TrackId(mood));
                Switch(ambience, MusicDirector.Ambience(scene, darkness));
            }

            Fade(music, volume * MusicLevel);
            Fade(ambience, volume * AmbienceLevel);
        }

        bool Has(string id)
        {
            SoundLibrary.Entry entry = library.Find(id);
            return entry != null && entry.clips.Length > 0;
        }

        void Switch(Layer layer, string id)
        {
            if (id != null && !Has(id))
                id = null;
            if (layer.Playing == id)
                return;

            layer.Playing = id;
            layer.Active = 1 - layer.Active;
            AudioSource next = layer.Sources[layer.Active];
            next.Stop();
            next.clip = null;
            if (id == null)
                return;

            AudioClip[] clips = library.Find(id).clips;
            next.clip = clips[layer.Picker.Next(clips.Length, random)];
            next.volume = 0f;
            next.Play();
        }

        static void Fade(Layer layer, float level)
        {
            float step = Time.unscaledDeltaTime / FadeSeconds;
            for (int i = 0; i < 2; i++)
            {
                AudioSource a = layer.Sources[i];
                if (a.clip == null)
                    continue;
                a.volume = Mathf.MoveTowards(a.volume, i == layer.Active ? level : 0f, step);
                if (i != layer.Active && a.volume <= 0f)
                {
                    a.Stop();
                    a.clip = null;
                }
            }
        }
    }
}
