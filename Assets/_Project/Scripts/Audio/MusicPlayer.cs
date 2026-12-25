using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Raid;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Audio
{
    // Plays the music and the background bed and fades between them. What fits is decided by the MusicDirector. Files that
    // do not exist yet stay silent.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class MusicPlayer : MonoBehaviour
    {
        // As heard, the output boost is already taken off below.
        const float AmbienceLevel = 1.6f;
        const float CheckSeconds = 0.1f;
        // a moved slider is followed within a quarter of a second
        const float VolumeSpeed = 4f;

        static float volume = 0.7f;

        readonly System.Random random = new System.Random();
        SoundLibrary library;
        Layer music, ambience;
        float nextCheck, shownVolume;
        string scene;
        MusicMood mood;
        bool newScene;
        string bed;

        public string Track => music?.Track;

        // Player setting "Music" (0..1), for the music and the background bed.
        public static void SetVolume(float value) => volume = Mathf.Clamp01(value);

        public void Use(SoundLibrary sounds)
        {
            library = sounds;
            shownVolume = volume;
            music = new Layer(gameObject, 4, random);
            ambience = new Layer(gameObject, 2, random);
            scene = SceneManager.GetActiveScene().name;
            SceneManager.activeSceneChanged += OnSceneChanged;
        }

        void OnDestroy() => SceneManager.activeSceneChanged -= OnSceneChanged;

        // Another map starts with a track of its own, also if the mood stays the same.
        void OnSceneChanged(Scene from, Scene to)
        {
            scene = to.name;
            music.Forget();
            newScene = true;
            nextCheck = 0f;
        }

        void Update()
        {
            if (library == null)
                return;

            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + CheckSeconds;
                Check();
            }

            // a loading hitch must not swallow a fade
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            shownVolume = Mathf.MoveTowards(shownVolume, volume, VolumeSpeed * dt);
            music.Run(dt, shownVolume);
            ambience.Run(dt, shownVolume);
        }

        void Check()
        {
            float darkness = DayNightCycle.CurrentDarkness;
            MusicMood wanted = MusicDirector.Mood(scene, Time.time - RangedEnemy.PlayerEngagedAt, Time.time - RangedEnemy.BossEngagedAt, darkness, ExtractionZone.AnySignalling);
            if (wanted != mood || newScene)
            {
                newScene = false;
                float fade = MusicDirector.FadeSeconds(mood, wanted);
                mood = wanted;
                MusicMood found = wanted;
                List<AudioClip> clips = Clips(found);
                while (clips.Count == 0 && found != MusicMood.None)
                    clips = Clips(found = MusicDirector.Fallback(found));
                music.Switch(MusicDirector.TrackId(found), clips, MusicDirector.Level(wanted) / OutputLimiter.Boost, MusicDirector.Resumes(found), fade);
            }

            string wantedBed = MusicDirector.Ambience(scene, darkness);
            if (wantedBed != bed)
            {
                bed = wantedBed;
                var clips = new List<AudioClip>();
                AddAll(clips, bed);
                ambience.Switch(bed, clips, AmbienceLevel / OutputLimiter.Boost, false, MusicDirector.MoodFade);
            }
        }

        // The tracks that may play now: the map's own set, or all of the mood.
        List<AudioClip> Clips(MusicMood of)
        {
            var clips = new List<AudioClip>();
            IReadOnlyList<string> set = MusicDirector.MapSet(of, scene);
            if (set != null)
                foreach (string track in set)
                {
                    SoundLibrary.Entry entry = library.Find(SoundLibrary.IdFromFileName(track));
                    if (entry == null)
                        continue;
                    foreach (AudioClip clip in entry.clips)
                        if (clip != null && clip.name == track)
                            clips.Add(clip);
                }

            if (clips.Count == 0)
                AddAll(clips, MusicDirector.TrackId(of));
            return clips;
        }

        void AddAll(List<AudioClip> clips, string id)
        {
            SoundLibrary.Entry entry = library.Find(id);
            if (entry == null)
                return;
            foreach (AudioClip clip in entry.clips)
                if (clip != null)
                    clips.Add(clip);
        }

        sealed class Voice
        {
            public AudioSource Source;
            // what it plays for; null = it only fades out and is then free
            public string Key;
            public bool Keep, Started, Paused;
            public float Mix, Gain;
        }

        // One kind of background (music or bed). One voice is heard, the others fade out or wait paused.
        sealed class Layer
        {
            readonly Voice[] voices;
            readonly System.Random random;
            readonly TrackPicker picker = new TrackPicker();
            readonly List<string> names = new List<string>();
            List<AudioClip> clips;
            Voice active;
            string key;
            bool keep;
            float level, fade = MusicDirector.MoodFade;

            public string Track { get; private set; }

            public Layer(GameObject owner, int count, System.Random random)
            {
                this.random = random;
                voices = new Voice[count];
                for (int i = 0; i < count; i++)
                {
                    AudioSource a = owner.AddComponent<AudioSource>();
                    a.playOnAwake = false;
                    a.spatialBlend = 0f;
                    a.priority = 0;
                    a.volume = 0f;
                    voices[i] = new Voice { Source = a };
                }
            }

            public void Forget()
            {
                foreach (Voice v in voices)
                    v.Key = null;
            }

            public void Switch(string id, List<AudioClip> set, float loudness, bool resumes, float seconds)
            {
                key = id;
                clips = set;
                level = loudness;
                keep = resumes;
                fade = seconds;
                active = null;
                Track = null;
                if (id == null || set.Count == 0)
                    return;

                names.Clear();
                foreach (AudioClip clip in set)
                    names.Add(clip.name);

                // still fading out or waiting: go on where it is
                foreach (Voice v in voices)
                {
                    if (v.Key != id || v.Source.clip == null)
                        continue;
                    if (v.Paused)
                    {
                        v.Paused = false;
                        v.Source.UnPause();
                    }

                    v.Gain = level * MusicDirector.Trim(v.Source.clip.name);
                    active = v;
                    Track = v.Source.clip.name;
                    return;
                }

                StartNext();
            }

            void StartNext()
            {
                Track = picker.Next(names, random);
                Voice v = FreeVoice();
                v.Source.Stop();
                v.Source.clip = clips[names.IndexOf(Track)];
                v.Source.loop = clips.Count == 1;
                v.Source.volume = 0f;
                v.Key = key;
                v.Keep = keep;
                v.Started = v.Paused = false;
                v.Mix = 0f;
                v.Gain = level * MusicDirector.Trim(Track);
                v.Source.Play();
                active = v;
            }

            // An empty voice, or the one that is missed least: the quietest, first those nobody comes back to.
            Voice FreeVoice()
            {
                Voice best = null;
                float bestCost = float.MaxValue;
                foreach (Voice v in voices)
                {
                    float cost = v.Source.clip == null ? -1f : v.Mix + (v.Paused ? 0.01f : 0f);
                    if (cost >= bestCost)
                        continue;
                    best = v;
                    bestCost = cost;
                }

                return best;
            }

            public void Run(float dt, float volume)
            {
                // streamed files need a moment to load: the old track holds until the new one is really running
                if (active != null && !active.Started)
                    active.Started = active.Source.isPlaying && active.Source.time > 0f;
                bool ready = active == null || active.Started;

                float step = dt / fade;
                for (int i = 0; i < voices.Length; i++)
                {
                    Voice v = voices[i];
                    if (v.Source.clip == null)
                        continue;

                    if (ready && !v.Paused)
                        v.Mix = Mathf.MoveTowards(v.Mix, v == active ? 1f : 0f, step);
                    v.Source.volume = MusicDirector.FadeGain(v.Mix) * v.Gain * volume;
                    if (v == active || v.Mix > 0f || !ready)
                        continue;

                    if (v.Key != null && v.Keep && v.Started)
                    {
                        if (!v.Paused)
                            v.Source.Pause();
                        v.Paused = true;
                    }
                    else
                    {
                        v.Source.Stop();
                        v.Source.clip = null;
                        v.Key = null;
                        v.Paused = false;
                    }
                }

                if (active == null || !active.Started)
                    return;
                AudioSource a = active.Source;
                if (a.loop ? a.isPlaying : !MusicDirector.NextIsDue(a.time, a.clip.length, a.isPlaying))
                    return;
                active.Key = null;
                fade = MusicDirector.TrackFade;
                StartNext();
            }
        }
    }
}
