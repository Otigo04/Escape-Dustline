using System.Collections.Generic;
using System.Linq;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Runs Signal Mountain: the three transmitters and what each one gives the mountain, the loudspeakers with their voice, the
    // searchlights. Creates itself in that scene and works on the machines SignalBuilder placed.
    [DefaultExecutionOrder(-60)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class SignalDirector : MonoBehaviour
    {
        public const float ShutSeconds = 4f, ShutRadius = 1.6f, ShutNoise = 30f;
        const float SpeakerHealth = 35f, ShotCheck = 0.4f, FoundWithin = 0.6f;
        static readonly Color VoiceColor = new Color(1f, 0.42f, 0.32f);

        sealed class Speaker
        {
            public Transform Root;
            public Vector3 Ground;
            public Renderer[] Lamp;
            public bool Dead;
        }

        sealed class Transmitter
        {
            public SignalZone Zone;
            public HoldSpot Hold;
            public Renderer[] Valves, OnMast;
        }

        static SignalDirector current;
        public static SignalDirector Current => current;

        // a transmitter went off the air, for quests; all three: the studio opens
        public event System.Action<SignalZone> WentOff;
        public event System.Action StudioOpened;

        readonly List<Speaker> speakers = new List<Speaker>();
        readonly List<SignalLamp> lamps = new List<SignalLamp>();
        readonly List<Transmitter> transmitters = new List<Transmitter>();
        readonly SignalVoice voice = new SignalVoice();
        float nextShotCheck, lastShotCheck, lineUntil;
        string line = "";
        bool over;

        public SignalTransmitters State { get; } = new SignalTransmitters();
        // the minimap shows nothing but noise
        public bool Jams => !over && State.Jams;
        public string HudLine { get; private set; } = "";
        public bool HudAlarm => false;
        public int SpeakersAlive => speakers.Count(s => !s.Dead);
        public IReadOnlyList<SignalLamp> Lamps => lamps;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Create(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Create(scene);

        static void Create(Scene scene)
        {
            if (scene.name != SignalPlan.SceneName || Cheats.ArenaSession.Active || FindAnyObjectByType<RaidManager>() == null || current != null)
                return;
            var go = new GameObject("Signal Director");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<SignalDirector>();
        }

        void Awake() => current = this;

        void Start()
        {
            GameObject machines = GameObject.Find("Signal Machines");
            var placed = new List<Transform>();
            if (machines != null)
                foreach (Transform t in machines.transform)
                    placed.Add(t);

            Transform Of(SignalLayout.Spot spot) => placed.Find(t => t.name == spot.Piece && (t.position - spot.Position).sqrMagnitude < FoundWithin * FoundWithin);

            foreach (SignalLayout.Spot spot in SignalLayout.Props)
            {
                Transform root = spot.Piece == "Loudspeaker" || spot.Piece == "Searchlight" ? Of(spot) : null;
                if (root == null)
                    continue;
                if (spot.Piece == "Searchlight")
                {
                    SignalLamp lamp = SignalLamp.Add(root, spot);
                    if (lamp != null)
                        lamps.Add(lamp);
                    continue;
                }
                var speaker = new Speaker { Root = root, Ground = spot.Position, Lamp = Renderers(root, "Light_OnAir") };
                var prop = root.gameObject.AddComponent<Destructible>();
                prop.Configure(DestructibleKind.Wood, SpeakerHealth, Visual(root), new Color(0.5f, 0.55f, 0.6f), 0.16f);
                prop.Broken += _ => Silence(speaker);
                speakers.Add(speaker);
            }

            GameObject mast = GameObject.Find("mast");
            for (int i = 0; i < SignalPlan.Transmitters.Length; i++)
            {
                SignalZone zone = SignalPlan.Transmitters[i];
                Transform root = Of(SignalTransmitters.SpotOf(zone));
                transmitters.Add(new Transmitter
                {
                    Zone = zone,
                    Hold = new HoldSpot(QuarryModels.Empty("Shut Down " + zone, transform, SignalTransmitters.StandOf(zone)), SignalTransmitters.StandOf(zone), ShutRadius, ShutSeconds, "SHUT IT DOWN"),
                    Valves = Renderers(root, "Light_Valves"),
                    OnMast = Renderers(mast != null ? mast.transform : null, "Light_Transmitter_" + (i + 1)),
                });
            }
        }

        static Renderer[] Renderers(Transform root, string part)
        {
            Transform found = root != null ? HazardParts.Find(root, part) : null;
            return found != null ? found.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
        }

        // All that is seen of a machine under one object, so it can be crushed without its collider.
        static Transform Visual(Transform root)
        {
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.parent, false);
            visual.position = root.position;
            foreach (Transform child in root.Cast<Transform>().ToArray())
                if (!child.name.StartsWith("COL_"))
                    child.SetParent(visual, true);
            visual.SetParent(root, true);
            return visual;
        }

        void OnDestroy()
        {
            if (current != this)
                return;
            current = null;
            BorderLight.Release();
        }

        void Update()
        {
            RaidManager manager = RaidManager.Instance;
            if (manager == null || manager.Player == null)
                return;
            if (manager.State != RaidState.Running)
            {
                over = true;
                HudLine = "";
                return;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            Health player = manager.Player;
            foreach (Transmitter t in transmitters)
                if (t.Hold.Tick(dt, player, !State.IsOff(t.Zone)))
                    Shut(t);
            foreach (SignalLamp lamp in lamps)
                if (lamp.Tick(dt, player, State.Searchlights))
                {
                    BorderSounds.Play(BorderSounds.Spotted, player.transform.position);
                    // the light calls by itself, a loudspeaker or not
                    Call(player.transform.position);
                    Report(SignalNews.Caught, player.transform.position);
                }
            Listen(player);
            HudLine = Time.time < lineUntil ? line : State.StudioOpen ? "" : $"Transmitters {State.Off}/{SignalPlan.Transmitters.Length}";
        }

        void Shut(Transmitter t)
        {
            if (!State.Shut(t.Zone))
                return;
            QuarryModels.Switch(t.Valves, false);
            QuarryModels.Switch(t.OnMast, false);
            Vector3 at = SignalTransmitters.StandOf(t.Zone);
            BorderSounds.Play(BorderSounds.AllClear, at);
            CombatFx.Sparkle(at + Vector3.up * 1.6f);
            NoiseBus.Emit(at, ShutNoise);
            Report(SignalNews.OffAir, at);
            WentOff?.Invoke(t.Zone);
            if (!State.StudioOpen)
                return;
            Report(SignalNews.Studio, SignalPlan.Of(SignalZone.Studio).Ground);
            StudioOpened?.Invoke();
        }

        void Silence(Speaker speaker)
        {
            speaker.Dead = true;
            QuarryModels.Switch(speaker.Lamp, false);
            BorderSounds.Play(BorderSounds.LampBreak, speaker.Ground + Vector3.up * 4f);
            Report(SignalNews.SpeakerDown, speaker.Ground);
        }

        // Shots of the player near a loudspeaker. A silenced weapon does not carry to it.
        void Listen(Health player)
        {
            if (Time.time < nextShotCheck)
                return;
            nextShotCheck = Time.time + ShotCheck;
            Vector3 here = player.transform.position;
            bool heard = NoiseBus.Heard(here + Vector3.right * (NoiseBus.EnemyShot + 2f), lastShotCheck, out Vector3 at);
            lastShotCheck = Time.time;
            at.y = here.y;
            if (heard && (at - here).sqrMagnitude < 4f)
                Report(SignalNews.Shots, here);
        }

        Speaker Nearest(Vector3 at)
        {
            Speaker best = null;
            float far = SignalVoice.Reach * SignalVoice.Reach;
            foreach (Speaker s in speakers)
            {
                Vector3 d = s.Ground - at;
                d.y = 0f;
                if (s.Dead || d.sqrMagnitude >= far)
                    continue;
                far = d.sqrMagnitude;
                best = s;
            }
            return best;
        }

        // Read out by the nearest loudspeaker, if one is left there; then the squads around the place go and look.
        void Report(SignalNews news, Vector3 at)
        {
            Speaker speaker = Nearest(at);
            bool everywhere = news == SignalNews.OffAir || news == SignalNews.Studio;
            if (speaker == null && !everywhere)
                return;
            string words = voice.Say(news, at, Time.time);
            if (words == null)
                return;
            line = words;
            lineUntil = Time.time + 5f;
            if (speaker != null)
                BarkBubbles.Show(speaker.Root, 5.6f, words, VoiceColor, true);
            if (news == SignalNews.Shots)
                Call(at);
        }

        static void Call(Vector3 at)
        {
            foreach (SquadBrain squad in SquadBrain.All)
            {
                if (squad == null || squad.Stays)
                    continue;
                Vector3 d = squad.Home - at;
                d.y = 0f;
                if (d.sqrMagnitude < SignalVoice.Calls * SignalVoice.Calls)
                    squad.SendTo(at);
            }
        }
    }
}
