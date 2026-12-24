using System.Collections.Generic;
using Dustline.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Audio
{
    // Plays every sound effect: a pool of 16 voices with priorities, random variations without repeats, small random
    // pitch and level changes per play, 3D placement around a listener that sits on the player (the camera is high
    // above, so distances are measured from the character the player looks at), short ducking of footsteps under
    // shots, timed sequences (reloads) and the footstep / bullet fly-by trackers.
    // Created on first use, survives scene changes. No allocations per play.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class AudioService : MonoBehaviour
    {
        public const int VoiceCount = 16;
        public const float DefaultSfxVolume = 0.7f;

        static AudioService instance;
        static float sfxVolume = DefaultSfxVolume;
        static bool sfxEnabled = true;

        SoundLibrary library;
        AudioSource[] sources;
        readonly List<VoiceLimiter.Voice> voices = new List<VoiceLimiter.Voice>(VoiceCount);
        readonly Dictionary<SoundLibrary.Entry, NoRepeatPicker> pickers = new Dictionary<SoundLibrary.Entry, NoRepeatPicker>();
        readonly RateLimiter rate = new RateLimiter();
        readonly Ducker footstepDuck = new Ducker();
        readonly System.Random random = new System.Random();
        AnimationCurve[] rolloffs;
        AnimationCurve farRolloff;

        Transform listener;
        float nextListenerScan;
        Transform player;
        float nextPlayerSearch;

        struct Scheduled
        {
            public SoundLibrary.Entry Entry;
            public float At;
            public Transform Follow;
            public Vector3 Position;
            public float Volume;
        }

        readonly List<Scheduled> queue = new List<Scheduled>(32);

        public FootstepTracker Footsteps { get; private set; }
        public FlybyTracker Flybys { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        // Exists from the first scene on: footsteps and UI ticks need it before anything else asks for a sound.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => _ = Instance;

        public static AudioService Instance
        {
            get
            {
                if (instance == null && Application.isPlaying)
                {
                    var go = new GameObject("Audio Service");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<AudioService>();
                }

                return instance;
            }
        }

        public static bool Exists => instance != null;

        // Player setting "Effects" (0..1). The master volume is AudioListener.volume (SettingsApplier).
        public static float SfxVolume => sfxVolume;

        public static void SetSfxVolume(float volume, bool enabled = true)
        {
            sfxVolume = Mathf.Clamp01(volume);
            sfxEnabled = enabled;
        }

        public SoundLibrary Library => library;
        public Transform Listener => listener;

        AudioOutput output;

        // ---------- setup ----------

        void Awake()
        {
            library = Resources.Load<SoundLibrary>(SoundLibrary.ResourcePath);
            if (library == null)
                Debug.LogWarning("Audio: no SoundLibrary in Resources/Audio. Run Dustline > Audio > Rebuild Sound Library.");

            sources = new AudioSource[VoiceCount];
            for (int i = 0; i < VoiceCount; i++)
            {
                var go = new GameObject("Voice " + i);
                go.transform.SetParent(transform, false);
                AudioSource a = go.AddComponent<AudioSource>();
                a.playOnAwake = false;
                a.loop = false;
                a.dopplerLevel = 0f;
                a.spread = 40f;
                a.rolloffMode = AudioRolloffMode.Custom;
                sources[i] = a;
                voices.Add(default);
            }

            int categories = System.Enum.GetValues(typeof(SoundCategory)).Length;
            rolloffs = new AnimationCurve[categories];
            for (int i = 0; i < categories; i++)
            {
                CategoryMix mix = CategoryMix.For((SoundCategory)i);
                rolloffs[i] = CategoryMix.Rolloff(mix.MinDistance, mix.MaxDistance);
            }

            farRolloff = CategoryMix.Rolloff(12f, 70f);

            var listenerObject = new GameObject("Audio Listener (player)");
            listenerObject.transform.SetParent(transform, false);
            listenerObject.AddComponent<AudioListener>();
            output = listenerObject.AddComponent<AudioOutput>();
            listener = listenerObject.transform;

            Footsteps = new FootstepTracker(this);
            Flybys = new FlybyTracker(this);
            gameObject.AddComponent<MusicPlayer>().Use(library);
            SceneManager.sceneLoaded += OnSceneLoaded;
            UiSounds.Hook();
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (instance == this)
                instance = null;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            nextListenerScan = 0f;
            player = null;
            rate.Clear();
            queue.Clear();
            Footsteps.Clear();
            Flybys.Clear();
            SurfaceMap.Invalidate();
            UiSounds.Hook();
        }

        // ---------- playing ----------

        public SoundLibrary.Entry Find(string id) => library != null ? library.Find(id) : null;

        // Plays a sound at a world position. Returns false if it was dropped (unknown id, rate limit, no voice, muted).
        public bool Play(string id, Vector3 position, float volume = 1f, float pitch = 1f, float minInterval = 0.03f) =>
            Play(Find(id), position, volume, pitch, minInterval, false, false);

        // Plays without position (UI, the player's own body).
        public bool PlayFlat(string id, float volume = 1f, float pitch = 1f, float minInterval = 0.03f) =>
            Play(Find(id), Vector3.zero, volume, pitch, minInterval, true, false);

        public bool Play(SoundLibrary.Entry entry, Vector3 position, float volume, float pitch, float minInterval, bool flat, bool far)
        {
            if (entry == null || entry.clips == null || entry.clips.Length == 0 || !sfxEnabled || sfxVolume <= 0.001f)
                return false;

            float now = Time.unscaledTime;
            if (minInterval > 0f && !rate.Allow(entry.GetHashCode(), now, minInterval))
                return false;

            CategoryMix mix = CategoryMix.For(entry.category);
            flat |= entry.category == SoundCategory.UI || mix.SpatialBlend <= 0f;

            // sounds placed on the camera itself (hub shows, banners) are meant flat
            Camera cam = Camera.main;
            if (!flat && cam != null && (position - cam.transform.position).sqrMagnitude < 0.25f)
                flat = true;

            float maxDistance = far ? 70f : mix.MaxDistance;
            if (!flat && listener != null && (position - listener.position).sqrMagnitude > maxDistance * maxDistance)
                return false;

            float gain = volume * mix.Volume * sfxVolume;
            if (entry.category == SoundCategory.Footsteps)
                gain *= footstepDuck.Gain(now);
            gain *= Mathf.Pow(10f, (float)(random.NextDouble() * 3.0 - 1.5) / 20f); // +-1.5 dB
            if (gain <= 0.002f)
                return false;

            int index = VoiceLimiter.Choose(voices, mix.Priority, (int)entry.category, mix.MaxVoices);
            if (index < 0)
                return false;

            if (!pickers.TryGetValue(entry, out NoRepeatPicker picker))
                pickers[entry] = picker = new NoRepeatPicker();
            AudioClip clip = entry.clips[picker.Next(entry.clips.Length, random)];
            if (clip == null)
                return false;

            AudioSource source = sources[index];
            source.Stop();
            source.clip = clip;
            source.volume = Mathf.Clamp01(gain);
            source.pitch = pitch * (0.97f + (float)random.NextDouble() * 0.06f); // +-3 %
            source.priority = 128 - mix.Priority;
            if (flat)
            {
                source.spatialBlend = 0f;
                source.transform.localPosition = Vector3.zero;
            }
            else
            {
                source.spatialBlend = mix.SpatialBlend;
                source.minDistance = far ? 12f : mix.MinDistance;
                source.maxDistance = maxDistance;
                source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, far ? farRolloff : rolloffs[(int)entry.category]);
                source.transform.position = position;
            }

            source.Play();
            voices[index] = new VoiceLimiter.Voice { Busy = true, Priority = mix.Priority, StartTime = now, Category = (int)entry.category };

            if (entry.category == SoundCategory.Weapons && (entry.id.StartsWith("shot_", System.StringComparison.Ordinal) || entry.id.StartsWith("explosion", System.StringComparison.Ordinal)))
                footstepDuck.Trigger(now, 0.3f, 0.45f);
            return true;
        }

        // Plays id after delay seconds, at the follow transform's position then (or at position if follow is null).
        public void Schedule(string id, float delay, Vector3 position, Transform follow = null, float volume = 1f)
        {
            SoundLibrary.Entry entry = Find(id);
            if (entry == null)
                return;
            if (queue.Count >= 48)
                queue.RemoveAt(0);
            queue.Add(new Scheduled { Entry = entry, At = Time.time + delay, Follow = follow, Position = position, Volume = volume });
        }

        public void CancelScheduled(Transform follow)
        {
            for (int i = queue.Count - 1; i >= 0; i--)
                if (queue[i].Follow == follow)
                    queue.RemoveAt(i);
        }

        // Distance from the listener (player) to a point; large if there is no listener yet.
        public float DistanceToListener(Vector3 position) => listener != null ? Vector3.Distance(listener.position, position) : 999f;

        public int BusyVoices
        {
            get
            {
                int n = 0;
                for (int i = 0; i < voices.Count; i++)
                    if (voices[i].Busy)
                        n++;
                return n;
            }
        }

        public Transform Player => player;

        // ---------- per frame ----------

        void Update()
        {
            output.Follow();
            for (int i = 0; i < VoiceCount; i++)
            {
                if (voices[i].Busy && !sources[i].isPlaying)
                {
                    VoiceLimiter.Voice v = voices[i];
                    v.Busy = false;
                    voices[i] = v;
                }
            }

            float t = Time.time;
            for (int i = queue.Count - 1; i >= 0; i--)
            {
                Scheduled s = queue[i];
                if (t < s.At)
                    continue;
                queue.RemoveAt(i);
                Vector3 p = s.Follow != null ? s.Follow.position : s.Position;
                Play(s.Entry, p, s.Volume, 1f, 0f, false, false);
            }

            FindPlayer();
            Footsteps.Update(Time.deltaTime);
            Flybys.Update();
            UiSounds.Poll();
        }

        void LateUpdate()
        {
            MoveListener();
        }

        void FindPlayer()
        {
            if (player != null && Time.unscaledTime < nextPlayerSearch)
                return;
            nextPlayerSearch = Time.unscaledTime + 0.5f;
            player = null;
            IReadOnlyList<Health> all = Health.Active;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && all[i].Team == Team.Player && !all[i].IsDead)
                {
                    player = all[i].transform;
                    break;
                }
            }
        }

        // The listener stands on the player (or where the camera looks at the ground) and faces the camera's way, so
        // left on screen is left in the ears.
        void MoveListener()
        {
            if (Time.unscaledTime >= nextListenerScan)
            {
                nextListenerScan = Time.unscaledTime + 2f;
                AudioListener own = listener.GetComponent<AudioListener>();
                foreach (AudioListener other in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                    if (other != own && other.enabled)
                        other.enabled = false;
            }

            Camera cam = Camera.main;
            Vector3 position;
            if (player != null)
            {
                position = player.position + Vector3.up * 1.2f;
            }
            else if (cam != null)
            {
                Transform c = cam.transform;
                position = c.position;
                if (c.forward.y < -0.05f)
                {
                    float d = (c.position.y - 0f) / -c.forward.y;
                    position = c.position + c.forward * Mathf.Min(d, 60f) + Vector3.up * 1.2f;
                }
            }
            else
            {
                return;
            }

            Vector3 forward = cam != null ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up) : Vector3.forward;
            if (forward.sqrMagnitude < 0.0001f && cam != null)
                forward = Vector3.ProjectOnPlane(cam.transform.up, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.forward;
            listener.SetPositionAndRotation(position, Quaternion.LookRotation(forward.normalized, Vector3.up));
        }

        void OnApplicationPause(bool paused) => AudioListener.pause = paused;
    }
}
