using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Quests;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Runs Blackpine Forest: footprints, ice, sled, traps, gondola, the wolves that live there and the two events of a raid
    // (ForestEventPlan, see ForestDirector.Events). Creates itself in that scene. Before the player and the enemies move it
    // decides who falls, sits or is caught; after them it puts everybody who is held back in his place.
    [DefaultExecutionOrder(-60)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed partial class ForestDirector : MonoBehaviour
    {
        const float PackFirst = 2f, PackAgain = 8f;

        static ForestDirector current;
        public static ForestDirector Current => current;

        // an event begins (true) or ends (false) at a place, for the minimap
        public event System.Action<ForestEvent, Vector3, bool> Changed;

        ExtractionZone[] exits = new ExtractionZone[0];
        ExtractionZone gondolaExit;
        LakeIce ice;
        SledRide sled;
        ForestTraps traps;
        ForestGondola gondola;
        EventLoot loot;
        System.Random random;
        float nextHud, nextPack = PackFirst;
        int packSize;
        bool ready, over, inCabin, packOut;

        // one line under the clock: who is on the player's trail, or when the gondola goes
        public string HudLine { get; private set; } = "";
        public bool HudAlarm { get; private set; }
        public LakeIce Ice => ice;
        public SledRide Sled => sled;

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
            if (map == null || map.Id != ForestPlan.MapId || Cheats.ArenaSession.Active)
                return;
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<ForestDirector>() != null)
                return;
            var go = new GameObject("Forest Director");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<ForestDirector>();
        }

        // Static, so the quests may still ask when the director is gone.
        static bool OnSled() => current != null && current.sled != null && current.sled.Riding;

        static bool InGondola() => current != null && current.InCabin;

        // Stays true while the raid ends with it.
        bool InCabin => over ? inCabin : gondolaExit != null && gondolaExit.PlayerInside && gondolaExit.IsOpen;

        void Awake()
        {
            current = this;
            QuestRaidDirector.OnSledNow = OnSled;
            QuestRaidDirector.InGondolaNow = InGondola;
            ForestBodies.Clear();
            BurningFires.Clear();
            foreach (Vector3 fire in ForestLayout.Fires)
                BurningFires.Add(fire);
        }

        void Start()
        {
            int seed = RaidVariants.LastSeed;
            random = new System.Random(seed ^ 0x5E17);
            packSize = 4 + random.Next(2);
            loot = new EventLoot(transform);
            exits = FindObjectsByType<ExtractionZone>();
            foreach (ExtractionZone exit in exits)
                if (exit.Rule == ExitRule.Gondola)
                    gondolaExit = exit;

            // the fires that are only there in some raids
            var fires = new List<Transform>();
            ForestModels.InScene("Forest_Campfire", Vector3.zero, ForestPlan.Half * 1.5f, fires);
            foreach (Transform fire in fires)
                if (!BurningFires.Near(fire.position, 1f))
                    BurningFires.Add(fire.position);

            ForestPuffs.Begin(transform);
            var tracks = new GameObject("Snow Tracks");
            tracks.transform.SetParent(transform, false);
            tracks.AddComponent<SnowTracks>();
            ice = LakeIce.Create(transform, seed);
            sled = SledRide.Create(transform);
            traps = ForestTraps.Create(transform);
            gondola = ForestGondola.Create(transform);

            RaidClock clock = RaidEscalation.Current != null ? RaidEscalation.Current.Clock : null;
            PlanEvents(seed, clock != null ? clock.Duration : 1200f);
            // without the models there is nothing to ask for again and again
            packOut = WolfContent.Load() == null;
            ready = true;
        }

        void OnDestroy()
        {
            EndEvents();
            if (current != this)
                return;
            current = null;
            ForestBodies.Clear();
            BurningFires.Clear();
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
            ice.Tick(dt, player);
            sled.Tick(dt, player);
            traps.Tick(dt, player);
            gondola.Tick(now, RaidEscalation.ExitsForced, player.transform.position);
            LetPackOut();
            TickEventClock(now);
            TickEvents(dt, player);
            if (Time.time >= nextHud)
            {
                nextHud = Time.time + 0.25f;
                WriteHud(now);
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
            sled.Sit();
            ForestBodies.Pin();
        }

        // The raid is over, whatever was going on: nobody stays in the water, on the sled or in a trap.
        void Finish()
        {
            if (over)
                return;
            // the exit still knows who stood in it when it ended the raid
            inCabin = InCabin;
            over = true;
            ice.Rescue();
            sled.Stop();
            ForestBodies.Clear();
            HudLine = "";
            HudAlarm = false;
        }

        // The pack that lives here comes out of its den, as soon as the player does not see it, and walks its rounds.
        void LetPackOut()
        {
            if (packOut || Time.timeSinceLevelLoad < nextPack)
                return;
            nextPack = Time.timeSinceLevelLoad + PackAgain;
            WolfPack pack = WolfPack.Spawn(ForestModels.Ground(ForestLayout.WolfHome), packSize, false);
            if (pack == null)
                return;
            packOut = true;
            var way = new List<Vector3>();
            foreach (Vector2[] round in ForestLayout.WolfPaths)
                foreach (Vector2 at in round)
                    way.Add(ForestModels.Ground(at));
            pack.Walk(way);
        }

        void WriteHud(float now)
        {
            SnowTracks tracks = SnowTracks.Current;
            HudAlarm = tracks != null && tracks.Hunted;
            if (HudAlarm)
                HudLine = "HUNTERS ON YOUR TRAIL";
            else if (tracks != null && tracks.ShakenOff)
                HudLine = "TRAIL LOST";
            else if (RaidEscalation.ExitsForced || gondolaExit == null)
                HudLine = "";
            else
            {
                float wait = ExitRules.GondolaWait(ExitRules.GondolaFirst, now);
                // it stands there, but its exit is still held back (the player started near it, RaidSpawns)
                if (wait <= 0f && !gondolaExit.IsOpen)
                    HudLine = gondolaExit.Status.ToUpperInvariant();
                else
                    HudLine = wait <= 0f ? "GONDOLA LEAVES " + ExitRules.Clock(ExitRules.GondolaLeaves(ExitRules.GondolaFirst, now)) : wait < 30f ? "GONDOLA IN " + ExitRules.Clock(wait) : "";
            }
        }
    }
}
