using Dustline.Combat;
using Dustline.Quests;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Runs the two events of a raid in Old Tungelheim (OldTownEventPlan, see OldTownDirector.Events), the tram of the exit
    // Last Line and the line under the raid clock. Creates itself in that scene. The ways, the clock and its doors are not
    // its business (TownClock, OldTownPaths). Nothing here ever makes an enemy: cleared stays cleared.
    // Before the player and the enemies move it decides who is carried and hit.
    [DefaultExecutionOrder(-60)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed partial class OldTownDirector : MonoBehaviour
    {
        public static readonly Color Dust = new Color(0.62f, 0.58f, 0.52f, 0.6f);

        static OldTownDirector current;
        public static OldTownDirector Current => current;

        // an event begins (true) or ends (false) at a place, for the minimap
        public event System.Action<OldTownEvent, Vector3, bool> Changed;

        ExtractionZone[] exits = new ExtractionZone[0];
        LastLine lastLine;
        EventLoot loot;
        System.Random random;
        float nextHud;
        bool ready, over;

        // one line under the clock: what is about to end. The town clock has its own place (TownClockBadge).
        public string HudLine { get; private set; } = "";
        public bool HudAlarm { get; private set; }
        // somebody waits for the tram of the exit in the tunnel: the track is taken, the ghost tram stays away
        public bool LastLineCalled => lastLine != null && lastLine.Called;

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
            if (map == null || map.Id != OldTownPlan.MapId || Cheats.ArenaSession.Active)
                return;
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<OldTownDirector>() != null)
                return;
            var go = new GameObject("Old Town Director");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<OldTownDirector>();
        }

        // Static, so the quests may still ask when the director is gone.
        static bool RodeTram() => current != null && current.tram != null && current.tram.Rode;

        void Awake()
        {
            current = this;
            QuestRaidDirector.RodeTramNow = RodeTram;
        }

        void Start()
        {
            int seed = RaidVariants.LastSeed;
            random = new System.Random(seed ^ 0x2F17);
            loot = new EventLoot(transform);
            exits = FindObjectsByType<ExtractionZone>();
            ExtractionZone called = null;
            foreach (ExtractionZone exit in exits)
                if (exit.Rule == ExitRule.CallIn)
                    called = exit;

            QuarryPuffs.Begin(transform);
            lastLine = new LastLine(transform, called);
            RaidClock clock = RaidEscalation.Current != null ? RaidEscalation.Current.Clock : null;
            PlanEvents(seed, clock != null ? clock.Duration : 1320f);
            ready = true;
        }

        void OnDestroy()
        {
            EndEvents();
            if (current != this)
                return;
            current = null;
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
            lastLine.Tick(dt);
            TickEventClock(RaidEscalation.Elapsed, player);
            TickEvents(dt, player);
            if (Time.time >= nextHud)
            {
                nextHud = Time.time + 0.2f;
                WriteHud();
            }
        }

        void LateUpdate()
        {
            if (ready && !over)
                tram.Late(Time.deltaTime);
        }

        // The raid is over, whatever was going on: everything stands still.
        void Finish()
        {
            if (over)
                return;
            over = true;
            StopEvents();
            HudLine = "";
            HudAlarm = false;
        }

        // ---------- the line under the clock ----------

        void WriteHud()
        {
            HudAlarm = tram.Riding && tram.Stands && tram.LeavesIn < 5f;
            HudLine = Line(tram.Stands ? tram.LeavesIn : 0f, opera.Left, lights.Left);
        }

        // The most urgent thing first.
        public static string Line(float tramLeaves, float curtain, float power)
        {
            if (tramLeaves > 0f)
                return "TRAM LEAVES " + ExitRules.Clock(tramLeaves);
            if (curtain > 0f)
                return "CURTAIN FALLS " + ExitRules.Clock(curtain);
            return power > 0f ? "POWER OFF " + ExitRules.Clock(power) : "";
        }
    }
}
