using System.Collections.Generic;
using Dustline.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Runs the three events of a raid at Checkpoint Zero (CheckpointEventPlan, see CheckpointDirector.Events), the boat of
    // the call exit, the lamps of the Border House and the line under the raid clock. Creates itself in that scene. The
    // border itself (searchlights, alarm, mines, belt, visa) is not its business (BorderPaths). Nothing here ever makes an
    // enemy or sends one anywhere: cleared stays cleared.
    // Before the player and the enemies move it decides who is hit.
    [DefaultExecutionOrder(-60)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed partial class CheckpointDirector : MonoBehaviour
    {
        const float RaidSeconds = 24f * 60f, HudEvery = 0.2f, HudUrgent = 10f, HouseWithin = 9f;

        static CheckpointDirector current;
        public static CheckpointDirector Current => current;

        // an event begins (true) or ends (false) at a place
        public event System.Action<CheckpointEvent, Vector3, bool> Changed;

        ExtractionZone[] exits = new ExtractionZone[0];
        ExtractionZone house;
        Renderer[] houseGreen = new Renderer[0], houseRed = new Renderer[0];
        RiverBoat boat;
        EventLoot loot;
        CheckpointLanding landing;
        System.Random random;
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
            if (map == null || map.Id != CheckpointPlan.MapId || Cheats.ArenaSession.Active)
                return;
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<CheckpointDirector>() != null)
                return;
            var go = new GameObject("Checkpoint Director");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<CheckpointDirector>();
        }

        void Awake() => current = this;

        void Start()
        {
            int seed = RaidVariants.LastSeed;
            random = new System.Random(seed ^ 0x4C1D);
            loot = new EventLoot(transform);
            landing = new CheckpointLanding();
            exits = FindObjectsByType<ExtractionZone>();
            ExtractionZone called = null;
            foreach (ExtractionZone exit in exits)
            {
                if (exit.Rule == ExitRule.CallIn)
                    called = exit;
                if (exit.Rule == ExitRule.Visa)
                    house = exit;
            }
            QuarryPuffs.Begin(transform);
            boat = new RiverBoat(transform, called);
            Vector3 at = CheckpointLayout.FindLandmark("border_house").Center;
            houseGreen = QuarryModels.Lamps("Light_Green", at, HouseWithin);
            houseRed = QuarryModels.Lamps("Light_Red", at, HouseWithin);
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
            boat.Tick(dt);
            TickEventClock(RaidEscalation.Elapsed);
            TickEvents(dt, player);
            if (Time.time < nextHud)
                return;
            nextHud = Time.time + HudEvery;
            bool open = house != null && house.IsOpen;
            QuarryModels.Switch(houseGreen, open);
            QuarryModels.Switch(houseRed, !open);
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
            float left;
            string what;
            if (border.Running)
                (what, left) = ("BORDER CLOSES ", border.Left);
            else if (tank.Running)
                (what, left) = ("TANK ROLLS ", tank.StartsIn);
            else if (balloon.Running)
                (what, left) = ("BALLOON LANDS ", balloon.LandsIn);
            else if (luggage.Running)
            {
                HudLine = Bags(luggage.BagsLeft);
                HudAlarm = false;
                return;
            }
            else if (fireworks.Running)
                (what, left) = ("FIREWORKS ", fireworks.Left);
            else
                (what, left) = ("LIGHTNING ", storm.Left);
            HudLine = Line(what, left);
            HudAlarm = left > 0f && left <= HudUrgent && (border.Running || tank.Running);
        }

        public static string Line(string what, float left) => left > 0f ? what + ExitRules.Clock(left) : "";

        public static string Bags(int left) => left > 1 ? left + " BAGS LEFT" : left == 1 ? "LAST BAG" : "";
    }

    // The boat of the call exit: comes down the river while somebody waits for it and drifts off when he leaves. Only a
    // picture without colliders: the exit alone decides, and the player stays where he stands.
    public sealed class RiverBoat
    {
        // off the western bank, in from beyond the northern edge
        public const float LaneX = 53.4f, FromZ = 108f;

        readonly ExtractionZone exit;
        readonly Transform boat;
        readonly float toZ;
        float u, nextRun;

        public RiverBoat(Transform parent, ExtractionZone exit)
        {
            this.exit = exit;
            if (exit == null)
                return;
            toZ = exit.transform.position.z;
            // its bow is +z, it comes downstream towards -z
            var from = new Vector3(LaneX, 0f, FromZ);
            boat = CheckpointModels.Make(CheckpointContent.RiverBoat, parent, from, 180f);
            if (boat == null)
            {
                boat = QuarryModels.Empty("River Boat", parent, from);
                HazardParts.Box(boat, "Hull", new Vector3(0f, 0.1f, 0f), new Vector3(2.4f, 0.8f, 6f), CheckpointModels.Petrol);
                HazardParts.Box(boat, "Cabin", new Vector3(0f, 1.2f, 1f), new Vector3(1.8f, 1.4f, 2f), CheckpointModels.Concrete);
                HazardParts.Box(boat, "Lamp", new Vector3(0f, 2.05f, 0.4f), new Vector3(0.3f, 0.3f, 0.3f), CheckpointModels.Amber, true);
            }
            boat.gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            if (boat == null)
                return;
            bool called = exit.PlayerInside && exit.IsOpen;
            if (called && Time.time >= nextRun)
            {
                nextRun = Time.time + 3f;
                CheckpointSounds.Play(CheckpointSounds.BoatRun, exit.transform.position, 0.8f, 1.3f);
            }
            // there a little before the time is up
            u = Mathf.MoveTowards(u, called ? 1f : 0f, dt / Mathf.Max(1f, exit.HoldSeconds * 0.85f));
            if (boat.gameObject.activeSelf != u > 0f)
                boat.gameObject.SetActive(u > 0f);
            if (u > 0f)
                boat.SetPositionAndRotation(new Vector3(LaneX, Mathf.Sin(Time.time * 1.7f) * 0.06f, Mathf.Lerp(FromZ, toZ, 1f - (1f - u) * (1f - u))), Quaternion.Euler(0f, 180f, Mathf.Sin(Time.time * 1.3f) * 1.5f));
        }
    }
}
