using Dustline.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Runs the three events of a raid at Rust Harbor (HarborEventPlan, see HarborDirector.Events), the boats of its two
    // exits (HarborDirector.Exits) and the line under the raid clock. Creates itself in that scene. Boats, guns, nets, the
    // great tank and the lamp are not its business (HarborPaths). Nothing here ever makes an enemy or sends one anywhere:
    // cleared stays cleared.
    // Before the player and the enemies move it decides who is hit.
    [DefaultExecutionOrder(-60)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed partial class HarborDirector : MonoBehaviour
    {
        const float RaidSeconds = 22f * 60f, HudEvery = 0.2f, HudUrgent = 10f;

        static HarborDirector current;
        public static HarborDirector Current => current;

        // an event begins (true) or ends (false) at a place
        public event System.Action<HarborEvent, Vector3, bool> Changed;

        ExtractionZone[] exits = new ExtractionZone[0];
        ExitBoat pilot, submarine;
        EventLoot loot;
        HarborLanding landing;
        float nextHud;
        bool ready, over;

        // one line under the clock: what runs, and for how long
        public string HudLine { get; private set; } = "";
        public bool HudAlarm { get; private set; }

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
            if (map == null || map.Id != HarborPlan.MapId || Cheats.ArenaSession.Active)
                return;
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<HarborDirector>() != null)
                return;
            var go = new GameObject("Harbor Director");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<HarborDirector>();
        }

        void Awake() => current = this;

        void Start()
        {
            int seed = RaidVariants.LastSeed;
            loot = new EventLoot(transform);
            landing = new HarborLanding();
            exits = FindObjectsByType<ExtractionZone>();
            QuarryPuffs.Begin(transform);
            HarborSpray.Thin(transform);
            HarborSpray.Begin(transform);
            if (FindAnyObjectByType<HarborMovers>() == null)
                gameObject.AddComponent<HarborMovers>();
            foreach (ExtractionZone exit in exits)
            {
                if (exit.Rule == ExitRule.Lamp)
                    pilot = ExitBoat.Pilot(transform, exit);
                if (exit.Rule == ExitRule.CallIn)
                    submarine = ExitBoat.Submarine(transform, exit);
            }
            RaidClock clock = RaidEscalation.Current != null ? RaidEscalation.Current.Clock : null;
            PlanEvents(seed, clock != null ? clock.Duration : RaidSeconds);
            ready = true;
        }

        void OnDestroy()
        {
            EndEvents();
            if (current != this)
                return;
            current = null;
            HarborTraffic.Clear();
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

            pilot?.Tick(dt);
            submarine?.Tick(dt);
            TickEventClock(RaidEscalation.Elapsed);
            TickEvents(dt, manager.Player);
            if (Time.time < nextHud)
                return;
            nextHud = Time.time + HudEvery;
            WriteHud();
        }

        // The raid is over, whatever was going on: everything stands still and no warning stays on the ground.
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
            HudAlarm = false;
            if (whale.Running)
                HudLine = Line("SHE SURFACES ", whale.NextIn);
            else if (liner.Running)
            {
                HudLine = liner.Moored ? Line("LINER LEAVES ", liner.Left) : Line("LINER ARRIVES ", liner.ArrivesIn);
                HudAlarm = liner.Moored && liner.Left <= HudUrgent;
            }
            else if (spout.Running)
                HudLine = Line("WATERSPOUT ", spout.Left);
            else if (barge.Running)
            {
                HudLine = barge.Saved ? "FIRE IS OUT" : barge.Left > 0f ? Line("FIRE BARGE ", barge.Left) + "  FIRE " + Mathf.CeilToInt(barge.Fire * 100f) + "%" : "";
                HudAlarm = !barge.Saved && barge.Left > 0f && barge.Left <= HudUrgent;
            }
            else if (shore.Running)
                HudLine = Line("SHORE LEAVE ", shore.Left);
            else
                HudLine = Line("BLOOM ", bloom.Left);
        }

        public static string Line(string what, float left) => left > 0f ? what + ExitRules.Clock(left) : "";
    }
}
