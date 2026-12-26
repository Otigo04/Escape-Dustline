using Dustline.Combat;
using Dustline.Fx;
using Dustline.Loot;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Runs the two events of a raid in Valeria (ValeriaDirector) or the Suburbs (SuburbsDirector): when they start, that
    // there is never more than one, the banner, the line under the raid clock and the marks on both maps. Creates itself in
    // those scenes. Nothing here ever makes an enemy, some events only call those that are there anyway.
    // Before the player and the enemies move it decides who is hit.
    [DefaultExecutionOrder(-60)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public abstract class PlaceDirector : MonoBehaviour
    {
        const float RaidSeconds = 900f, HudEvery = 0.2f, AfterExit = 6f;

        static PlaceDirector current;
        public static PlaceDirector Current => current;

        // an event begins (true) or ends (false) at a place
        public event System.Action<int, Vector3, bool> Changed;

        PlaceEvent[] events = new PlaceEvent[0];
        Vector3[] places = new Vector3[0];
        PlannedPlaceEvent[] plan = new PlannedPlaceEvent[0];
        ExtractionZone[] exits = new ExtractionZone[0];
        CheckpointAgenda agenda;
        EventLoot loot;
        int active = -1;
        float nextHud;
        bool ready, over;

        protected abstract PlaceEvent[] Make();
        protected abstract PlannedPlaceEvent[] Roll(int seed, float duration);
        protected abstract string Banner(int kind);
        protected abstract string Icon(int kind);
        public abstract string MapLabel(int kind);

        public int Count => events.Length;
        public System.Collections.Generic.IReadOnlyList<PlannedPlaceEvent> Plan => plan;
        public bool Busy => active >= 0;
        public bool IsRunning(int kind) => active == kind && kind >= 0;
        // Where it happens, or happened last. Zero: it did not happen yet.
        public Vector3 PlaceOf(int kind) => kind < places.Length ? places[kind] : Vector3.zero;
        // one line under the clock: what runs, and for how long
        public string HudLine { get; private set; } = "";
        public bool HudAlarm { get; private set; }
        public int Seed { get; private set; }
        public Health PlayerNow => RaidManager.Instance != null ? RaidManager.Instance.Player : null;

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
            bool valeria = map != null && map.Id == ValeriaEventPlan.MapId, suburbs = map != null && map.Id == SuburbsEventPlan.MapId;
            // events do not go over the line yet
            if (!valeria && !suburbs || Cheats.ArenaSession.Active || Coop.CoopSession.InRaid)
                return;
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<PlaceDirector>() != null)
                return;
            var go = new GameObject(valeria ? "Valeria Director" : "Suburbs Director");
            SceneManager.MoveGameObjectToScene(go, scene);
            if (valeria)
                go.AddComponent<ValeriaDirector>();
            else
                go.AddComponent<SuburbsDirector>();
        }

        void Awake() => current = this;

        void Start()
        {
            Seed = RaidVariants.LastSeed;
            loot = new EventLoot(transform);
            exits = FindObjectsByType<ExtractionZone>();
            QuarryPuffs.Begin(transform);
            RaidClock clock = RaidEscalation.Current != null ? RaidEscalation.Current.Clock : null;
            float duration = clock != null ? clock.Duration : RaidSeconds;
            events = Make();
            places = new Vector3[events.Length];
            plan = Roll(Seed, duration);
            agenda = PlaceEventPlan.Agenda(plan, duration);
            ready = true;
        }

        void OnDestroy()
        {
            foreach (PlaceEvent one in events)
                one.Destroy();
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

            TickAgenda(RaidEscalation.Elapsed);
            for (int i = 0; i < events.Length; i++)
                events[i].Tick(dt, manager.Player);
            Follow();
            if (Time.time < nextHud)
                return;
            nextHud = Time.time + HudEvery;
            HudLine = Busy ? events[active].Hud : "";
            HudAlarm = Busy && events[active].HudAlarm;
        }

        void Finish()
        {
            if (over)
                return;
            over = true;
            foreach (PlaceEvent one in events)
                one.Stop();
            active = -1;
            HudLine = "";
            HudAlarm = false;
        }

        void TickAgenda(float now)
        {
            // the storm is enough of an event
            if (RaidEscalation.ExitsForced)
                return;
            bool leaving = AtExit();
            if (leaving)
                agenda.Hold(now, AfterExit);
            int i = agenda.Next(now, leaving || Busy);
            if (i < 0)
                return;
            if (!events[plan[i].Kind].Possible)
                plan[i] = new PlannedPlaceEvent(Other(), plan[i].At);
            // the unasked supply plane is still in the air, or its smoke
            bool plane = FindAnyObjectByType<SupplyPlane>() != null;
            int kind = plan[i].Kind;
            if (!plane)
                Force(kind);
            // a cheat may have used it up already: then it is not tried again and again
            if (IsRunning(kind) || !plane && places[kind] != Vector3.zero)
                agenda.Started(i);
            else
                agenda.Failed(i, now);
        }

        // The next one that is not planned already.
        int Other()
        {
            int kind = 0;
            while (kind < events.Length - 1 && (!events[kind].Possible || IsPlanned(kind)))
                kind++;
            return kind;
        }

        bool IsPlanned(int kind)
        {
            foreach (PlannedPlaceEvent one in plan)
                if (one.Kind == kind)
                    return true;
            return false;
        }

        bool AtExit()
        {
            foreach (ExtractionZone exit in exits)
                if (exit != null && exit.PlayerInside)
                    return true;
            return false;
        }

        // Starts an event now, planned or not (cheats, tests). Does nothing while one is running, or when it is used up.
        public void Force(int kind)
        {
            RaidManager manager = RaidManager.Instance;
            if (!ready || over || Busy || manager == null || manager.Player == null || !events[kind].Begin(manager.Player))
                return;
            active = kind;
            places[kind] = events[kind].Place;
            RaidEscalation.AnnounceEvent(Banner(kind), Icon(kind));
            Changed?.Invoke(kind, places[kind], true);
        }

        // An event may move, and ends when it says so.
        void Follow()
        {
            if (!Busy)
                return;
            int kind = active;
            places[kind] = events[kind].Place;
            if (events[kind].Running)
                return;
            active = -1;
            agenda.Ended(RaidEscalation.Elapsed);
            Changed?.Invoke(kind, places[kind], false);
        }

        public Vector3 BesideOf(int kind) => QuarryModels.Stand(events[kind].Beside, 5f, out Vector3 at) ? at : events[kind].Beside;

        // ---------- what the events share ----------

        // A supply crate with what such a crate always holds, nothing on top. Null when the map has none to copy.
        public LootContainer Crate(Vector3 at, float yaw, Transform parent = null)
        {
            LootContainer box = loot.Make(EventLoot.Crate, at, Quaternion.Euler(0f, yaw, 0f), parent);
            if (box == null)
                return null;
            box.SetBonus(null, 0, 0);
            MakeRoom(at, 1.2f);
            return box;
        }

        // Nobody ends up inside something that appears here.
        public static void MakeRoom(Vector3 at, float radius)
        {
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead || !World.Storeys.Same(QuarryModels.Feet(body), at.y))
                    continue;
                Vector3 away = body.transform.position - at;
                away.y = 0f;
                if (away.sqrMagnitude < radius * radius)
                    KnockbackReceiver.Throw(body.gameObject, (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back) * 8f);
            }
        }

        // A crate nobody has opened is gone, one that is open stays.
        public static void TakeBack(LootContainer box)
        {
            if (box == null || box.IsOpened)
                return;
            QuarryPuffs.Burst(box.transform.position, 0.6f, QuarryPuffs.Dust, 8);
            Destroy(box.gameObject);
        }
    }
}
