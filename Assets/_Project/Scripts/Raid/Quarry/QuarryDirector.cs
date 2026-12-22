using Dustline.Combat;
using Dustline.Quests;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Runs Kestrel Quarry: the blasts and their boxes, the ropeway, the crusher, the loose rocks, the falcons and the two
    // events of a raid (QuarryEventPlan, see QuarryDirector.Events). Creates itself in that scene. Before the player and the
    // enemies move it decides who is carried and hit; after them it puts the rider back into his bucket.
    [DefaultExecutionOrder(-60)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed partial class QuarryDirector : MonoBehaviour
    {
        static QuarryDirector current;
        public static QuarryDirector Current => current;

        // an event begins (true) or ends (false) at a place, for the minimap
        public event System.Action<QuarryEvent, Vector3, bool> Changed;

        ExtractionZone[] exits = new ExtractionZone[0];
        QuarryBlasts blasts;
        BlastBox[] boxes;
        OreRopeway ropeway;
        StoneCrusher crusher;
        LooseRocks rocks;
        Kestrels falcons;
        StoneTruck stoneTruck;
        EventLoot loot;
        System.Random random;
        float nextHud;
        bool ready, over;

        // one line under the clock: the countdown of a blast, or when the water comes back
        public string HudLine { get; private set; } = "";
        public bool HudAlarm { get; private set; }
        public QuarryBlasts Blasts => blasts;
        public OreRopeway Ropeway => ropeway;
        public StoneCrusher Crusher => crusher;
        public Kestrels Falcons => falcons;

        // ---------- life ----------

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
            RaidMap map = RaidMaps.ForScene(scene.name);
            if (map == null || map.Id != QuarryPlan.MapId || Cheats.ArenaSession.Active)
                return;
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<QuarryDirector>() != null)
                return;
            var go = new GameObject("Quarry Director");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<QuarryDirector>();
        }

        // Static, so the quests may still ask when the director is gone. Both also answer while the raid ends.
        static bool OnRopeway() => current != null && current.ropeway != null && current.ropeway.Riding;

        static int BlastsOpened() => QuarryBlasts.Current != null ? QuarryBlasts.Current.Opened : 0;

        void Awake()
        {
            current = this;
            QuestRaidDirector.OnRopewayNow = OnRopeway;
            QuestRaidDirector.BlastsOpenedNow = BlastsOpened;
            ForestBodies.Clear();
        }

        void Start()
        {
            int seed = RaidVariants.LastSeed;
            random = new System.Random(seed ^ 0x4B1D);
            loot = new EventLoot(transform);
            exits = FindObjectsByType<ExtractionZone>();
            ExtractionZone called = null;
            foreach (ExtractionZone exit in exits)
                if (exit.Rule == ExitRule.CallIn)
                    called = exit;

            QuarryPuffs.Begin(transform);
            blasts = QuarryBlasts.Create(transform, seed);
            boxes = new BlastBox[QuarryLayout.BlastBoxes.Length];
            for (int i = 0; i < boxes.Length; i++)
                boxes[i] = BlastBox.Create(transform, QuarryLayout.BlastBoxes[i]);
            ropeway = OreRopeway.Create(transform);
            crusher = StoneCrusher.Create(transform);
            rocks = LooseRocks.Create(transform);
            falcons = Kestrels.Create(transform, seed, loot);
            stoneTruck = new StoneTruck(transform, called);

            RaidClock clock = RaidEscalation.Current != null ? RaidEscalation.Current.Clock : null;
            PlanEvents(seed, clock != null ? clock.Duration : 1200f);
            ready = true;
        }

        void OnDestroy()
        {
            EndEvents();
            if (current != this)
                return;
            current = null;
            ForestBodies.Clear();
            HazardParts.Release();
        }

        // ---------- every frame ----------

        void Update()
        {
            RaidManager manager = RaidManager.Instance;
            if (!ready || manager == null || manager.Player == null)
                return;
            if (manager.State != RaidState.Running)
            {
                Finish();
                return;
            }
            float dt = Time.deltaTime;
            if (manager.TutorialRun || dt <= 0f)
                return;

            Health player = manager.Player;
            float now = RaidEscalation.Elapsed;
            ropeway.Tick(dt, player);
            blasts.Tick(now, dt, EventHoldsBlasts(), player);
            foreach (BlastBox box in boxes)
                box.Tick(dt, player, blasts);
            crusher.Tick(dt, player);
            rocks.Tick(dt);
            falcons.Tick(dt, player);
            stoneTruck.Tick(dt);
            TickEventClock(now);
            TickEvents(dt);
            if (Time.time >= nextHud)
            {
                nextHud = Time.time + 0.2f;
                WriteHud(player);
            }
        }

        void LateUpdate()
        {
            if (!ready || over)
                return;
            RaidManager manager = RaidManager.Instance;
            // it may have ended in this frame
            if (manager != null && manager.State != RaidState.Running)
            {
                Finish();
                return;
            }
            ropeway.Sit();
        }

        // The raid is over, whatever was going on: everything stands still, nothing goes off any more.
        void Finish()
        {
            if (over)
                return;
            over = true;
            ropeway.Stop();
            blasts.Stop();
            crusher.Stop();
            StopEvents();
            HudLine = "";
            HudAlarm = false;
        }

        void WriteHud(Health player)
        {
            string line = blasts.Line(player, out bool alarm);
            HudAlarm = alarm;
            HudLine = line != "" ? line : lake.Line;
        }
    }
}
