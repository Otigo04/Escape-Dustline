using System.Collections.Generic;
using Dustline.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Runs Hollow Mine: the lift and the two or three events of a raid (MineEventPlan). Creates itself in that scene. Moves
    // before the player and the enemies, so whoever the train or a rock hits is hit where he stood.
    [DefaultExecutionOrder(-60)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class MineDirector : MonoBehaviour
    {
        // an event that finds no place right now tries again a little later
        const float TryAgain = 20f;
        const float HudEvery = 0.2f, RailsNear = 3f;
        static readonly int KindCount = System.Enum.GetValues(typeof(MineEvent)).Length;

        static MineDirector current;
        public static MineDirector Current => current;

        // an event begins (true) or ends (false) at a place, for the minimap
        public event System.Action<MineEvent, Vector3, bool> Changed;

        readonly bool[] running = new bool[KindCount];
        readonly Vector3[] places = new Vector3[KindCount];
        // where one can stand and look at it ("go there")
        readonly Vector3[] beside = new Vector3[KindCount];
        ExtractionZone[] exits = new ExtractionZone[0];
        PlannedMineEvent[] plan = new PlannedMineEvent[0];
        float[] due = new float[0];
        CaveIn cave;
        GhostTrain train;
        CrystalSong song;
        LampsOut lamps;
        MineLift lift;
        EventLoot loot;
        System.Random random;
        float nextHud;
        int shownSecond = -1;
        MineEvent shownKind;
        bool ready, over;

        // one line under the clock: what is falling or rolling at him, or how long an event lasts
        public string HudLine { get; private set; } = "";
        public bool HudAlarm { get; private set; }
        public IReadOnlyList<PlannedMineEvent> Plan => plan;
        public bool IsRunning(MineEvent kind) => running[(int)kind];
        // Where it happens, or happened last. Zero: it did not happen yet.
        public Vector3 PlaceOf(MineEvent kind) => places[(int)kind];
        public Vector3 BesideOf(MineEvent kind) => beside[(int)kind];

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
            if (map == null || map.Id != MinePlan.MapId || Cheats.ArenaSession.Active)
                return;
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<MineDirector>() != null)
                return;
            var go = new GameObject("Mine Director");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<MineDirector>();
        }

        void Awake() => current = this;

        void Start()
        {
            int seed = RaidVariants.LastSeed;
            random = new System.Random(seed ^ 0x5E21);
            loot = new EventLoot(transform);
            exits = FindObjectsByType<ExtractionZone>();
            QuarryPuffs.Begin(transform);
            cave = new CaveIn(transform);
            train = new GhostTrain(transform);
            song = new CrystalSong(transform);
            lamps = new LampsOut();
            lift = new MineLift(transform, LiftExit());

            RaidClock clock = RaidEscalation.Current != null ? RaidEscalation.Current.Clock : null;
            plan = MineEventPlan.Roll(seed, clock != null ? clock.Duration : 1200f);
            due = new float[plan.Length];
            for (int i = 0; i < plan.Length; i++)
                due[i] = plan[i].At;
            ready = true;
        }

        // The loud exit next to the lift.
        ExtractionZone LiftExit()
        {
            ExtractionZone best = null;
            foreach (ExtractionZone exit in exits)
                if (exit.Rule == ExitRule.CallIn && (best == null || MineModels.Flat(exit.transform.position, MinePlan.Lift) < MineModels.Flat(best.transform.position, MinePlan.Lift)))
                    best = exit;
            return best;
        }

        void OnDestroy()
        {
            lamps?.Stop();
            song?.Stop();
            cave?.Destroy();
            train?.Destroy();
            if (current != this)
                return;
            current = null;
            HazardParts.Release();
        }

        // ---------- every frame ----------

        void Update()
        {
            RaidManager manager = RaidManager.Instance;
            if (!ready || over || manager == null || manager.Player == null)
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
            lift.Tick(dt);
            TickPlan(RaidEscalation.Elapsed, player);
            TickEvents(dt, player);
            if (Time.time >= nextHud)
            {
                nextHud = Time.time + HudEvery;
                WriteHud(player);
            }
        }

        // The raid is over, whatever was going on: nothing falls or rolls any more, and the light is back.
        void Finish()
        {
            over = true;
            cave.Stop();
            train.Stop();
            song.Stop();
            lamps.Stop();
            for (int i = 0; i < running.Length; i++)
                End((MineEvent)i);
            HudLine = "";
            HudAlarm = false;
        }

        // ---------- events ----------

        void TickPlan(float now, Health player)
        {
            for (int i = 0; i < plan.Length; i++)
            {
                if (now < due[i])
                    continue;
                // not at an exit, not two at once, and nobody loses his light in the fight with the Lampman
                due[i] = HazardMath.StartAt(due[i], now, AtExit() || AnyRunning() || MineModels.Flat(player.transform.position, MinePlan.BossHome) < MinePlan.BossLeash);
                if (now < due[i])
                    continue;
                Force(plan[i].Kind);
                due[i] = running[(int)plan[i].Kind] ? float.PositiveInfinity : now + TryAgain;
            }
        }

        bool AtExit()
        {
            foreach (ExtractionZone exit in exits)
                if (exit != null && exit.PlayerInside)
                    return true;
            return false;
        }

        bool AnyRunning()
        {
            foreach (bool on in running)
                if (on)
                    return true;
            return false;
        }

        // Starts an event now, planned or not, also beside another one (cheats, tests). Does nothing while the same one is
        // running, or when it finds no place.
        public void Force(MineEvent kind)
        {
            RaidManager manager = RaidManager.Instance;
            if (!ready || over || running[(int)kind] || manager == null || manager.Player == null || !Begin(kind, manager.Player.transform.position))
                return;
            running[(int)kind] = true;
            RaidEscalation.AnnounceEvent(MineEventPlan.Banner(kind), EventIcons.Of(kind));
            Changed?.Invoke(kind, places[(int)kind], true);
        }

        bool Begin(MineEvent kind, Vector3 player)
        {
            switch (kind)
            {
                case MineEvent.CaveIn:
                    if (!cave.Begin(player, random, exits))
                        return false;
                    Put(kind, cave.Place, cave.Beside);
                    return true;
                case MineEvent.GhostTrain:
                    if (!train.Begin())
                        return false;
                    Put(kind, train.Place, GhostTrain.Stand);
                    return true;
                case MineEvent.CrystalSong:
                    if (!song.Begin(random, loot))
                        return false;
                    Vector3 stand = song.Place + new Vector3(0f, 0f, 3f);
                    Put(kind, song.Place, QuarryModels.Stand(stand, 2f, out Vector3 at) ? at : song.Place);
                    return true;
                default:
                    lamps.Begin();
                    // it is everywhere
                    Put(kind, player, player);
                    return true;
            }
        }

        void Put(MineEvent kind, Vector3 at, Vector3 stand)
        {
            places[(int)kind] = at;
            beside[(int)kind] = stand;
        }

        void End(MineEvent kind)
        {
            if (!running[(int)kind])
                return;
            running[(int)kind] = false;
            Changed?.Invoke(kind, places[(int)kind], false);
        }

        void TickEvents(float dt, Health player)
        {
            cave.Tick(dt, loot);
            if (!cave.Running)
                End(MineEvent.CaveIn);
            train.Tick(dt, loot);
            if (train.Running)
                places[(int)MineEvent.GhostTrain] = train.Place;
            else
                End(MineEvent.GhostTrain);
            // also afterwards: the crystal may still be there
            song.Tick(dt, player);
            if (!song.Running)
                End(MineEvent.CrystalSong);
            lamps.Tick(dt);
            if (!lamps.Running)
                End(MineEvent.LampsOut);
        }

        // ---------- the line under the clock ----------

        void WriteHud(Health player)
        {
            Vector3 at = player.transform.position;
            if (cave.Threatens(at))
                Line(MineEvent.CaveIn, cave.Left, true);
            else if (train.Running && GhostCourse.Beside(at.x, at.z) < RailsNear)
                Line(MineEvent.GhostTrain, 0f, true);
            else if (lamps.Running)
                Line(MineEvent.LampsOut, lamps.Left, false);
            else if (song.Running)
                Line(MineEvent.CrystalSong, song.Left, false);
            else
            {
                HudLine = "";
                HudAlarm = false;
                shownSecond = -1;
            }
        }

        // written anew only when the second changes
        void Line(MineEvent kind, float left, bool alarm)
        {
            HudAlarm = alarm;
            int second = Mathf.CeilToInt(left);
            if (second == shownSecond && kind == shownKind)
                return;
            shownSecond = second;
            shownKind = kind;
            HudLine = Words(kind, second);
        }

        public static string Words(MineEvent kind, int seconds)
        {
            switch (kind)
            {
                case MineEvent.CaveIn: return seconds > 0 ? $"Cave-in in {seconds}, get out of the red" : "Cave-in, get out of the red";
                case MineEvent.GhostTrain: return "Ghost train, get off the rails";
                case MineEvent.CrystalSong: return $"Singing crystals {ExitRules.Clock(seconds)}";
                default: return $"Lamps back in {ExitRules.Clock(seconds)}";
            }
        }
    }
}
