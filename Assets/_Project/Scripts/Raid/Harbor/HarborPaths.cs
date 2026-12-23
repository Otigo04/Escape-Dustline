using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Player;
using Dustline.Quests;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // The machinery of Rust Harbor: boats, harpoons, water cannons, fish nets, the great tank, the lamp of the lighthouse and
    // the water that swallows enemies. Creates itself in that scene and drives them all. Nothing here ever makes an enemy or
    // calls one. Before the player and the enemies move it decides who sets off; after them it puts the driver where his boat
    // is, so neither a roll nor a shove nor an open backpack brings him out of it.
    [DefaultExecutionOrder(-60)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HarborPaths : MonoBehaviour
    {
        // somebody put him elsewhere (cheats): let him be there
        const float LetGo = 6f;
        const float ThingsEvery = 0.08f;

        static HarborPaths current;
        public static HarborPaths Current => current;

        // The player is in a boat, or getting in or out.
        public static bool Travelling => current != null && current.travel != null;

        // what hurts somebody right now, true still while his death is told
        internal static HarborCause Cause { get; set; }
        // what the quests ask, also in the moment the raid ends
        static readonly HashSet<string> landed = new HashSet<string>();
        static bool tankBurst;

        readonly List<HarborGun> guns = new List<HarborGun>();
        readonly List<FishNet> nets = new List<FishNet>();
        readonly HarborShots shots = new HarborShots();
        readonly RoofThings things = new RoofThings();
        HarborBoats boats;
        GreatTank tank;
        LighthouseLamp lamp;
        BoatRide travel;
        Health traveller;
        PlayerController controller;
        DodgeAbility dodge;
        // where he was put last
        Vector3 put;
        float nextThings;
        bool ready, over;

        public HarborBoats Boats => boats;
        public IReadOnlyList<HarborGun> Guns => guns;
        public IReadOnlyList<FishNet> Nets => nets;

        // ---------- life ----------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            current = null;
            Forget();
        }

        static void Forget()
        {
            Cause = HarborCause.None;
            landed.Clear();
            tankBurst = false;
        }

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
            if (scene.name != HarborPlan.SceneName || Cheats.ArenaSession.Active)
                return;
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<HarborPaths>() != null)
                return;
            var go = new GameObject("Harbor Paths");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<HarborPaths>();
        }

        void Awake()
        {
            current = this;
            ForestBodies.Clear();
            Forget();
            HarborSplash.Begin(transform);
            // static, so they still answer when the raid ends
            QuestRaidDirector.OnBoatNow = () => HarborBoats.Riding;
            QuestRaidDirector.BoatLandedNow = landed.Contains;
            QuestRaidDirector.HarpoonKillNow = () => Cause == HarborCause.Harpoon;
            QuestRaidDirector.DrownedNow = () => Cause == HarborCause.Water;
            QuestRaidDirector.FishNetKillNow = () => Cause == HarborCause.FishNet;
            QuestRaidDirector.TankBurstNow = () => tankBurst;
            QuestRaidDirector.LampLitNow = () => LighthouseLamp.Lit;
            // before anybody asks whether it burns
            lamp = LighthouseLamp.Create(transform, things);
        }

        void Start()
        {
            boats = new HarborBoats(transform);
            HarborBoats.Landed += OnLanded;
            foreach ((Vector3 at, float yaw) in HarborPlan.Harpoons)
                guns.Add(HarpoonGun.Create(transform, at, yaw, things));
            foreach ((Vector3 at, float yaw) in HarborPlan.WaterCannons)
                guns.Add(WaterCannon.Create(transform, at, yaw, things));
            foreach (Vector3 at in HarborPlan.FishNets)
            {
                FishNet net = FishNet.Create(transform, at);
                nets.Add(net);
                shots.Add(net);
            }
            tank = GreatTank.Create(transform, new EventLoot(transform));
            ready = true;
        }

        void OnDestroy()
        {
            Release();
            shots.Release();
            HarborBoats.Landed -= OnLanded;
            boats?.Close();
            HarborSplash.Close(transform);
            if (current != this)
                return;
            current = null;
            Cause = HarborCause.None;
            QuestRaidDirector.OnBoatNow = null;
            QuestRaidDirector.BoatLandedNow = null;
            QuestRaidDirector.HarpoonKillNow = null;
            QuestRaidDirector.DrownedNow = null;
            QuestRaidDirector.FishNetKillNow = null;
            QuestRaidDirector.TankBurstNow = null;
            QuestRaidDirector.LampLitNow = null;
            ForestBodies.Clear();
            HazardParts.Release();
            BorderLight.Release();
        }

        static void OnLanded(string landing) => landed.Add(landing);

        // ---------- every frame ----------

        void Update()
        {
            RaidManager manager = RaidManager.Instance;
            if (!ready || manager == null || manager.Player == null)
                return;
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;
            Health player = manager.Player;
            bool running = manager.State == RaidState.Running && !manager.TutorialRun;
            bool free = running && travel == null && Free(player);
            Vector3 feet = player.transform.position;
            feet.y = QuarryModels.Feet(player);

            // also after the end: the boat runs out with whoever sits in it
            BoatRide begun = boats.Tick(dt, player, feet, free);
            if (travel != null)
                Advance(dt);
            else if (begun != null)
                Begin(begun, player);
            HarborSplash.Tick(dt);
            tank.Tick(dt);
            tankBurst |= tank.Broken;
            if (!running)
            {
                Finish();
                return;
            }

            shots.Watch(player);
            foreach (HarborGun gun in guns)
                gun.Tick(dt, player, free && travel == null);
            foreach (FishNet net in nets)
                net.Tick(dt, player);
            lamp.Tick(dt, player);
            if (Time.time >= nextThings)
            {
                nextThings = Time.time + ThingsEvery;
                things.Tick();
            }
        }

        void LateUpdate()
        {
            Sit();
            foreach (HarborGun gun in guns)
                gun.Late();
        }

        void Finish()
        {
            if (over)
                return;
            over = true;
            foreach (HarborGun gun in guns)
                gun.Stop();
            shots.Release();
        }

        // ---------- the way over the water ----------

        bool Free(Health player)
        {
            if (controller == null)
            {
                player.TryGetComponent(out controller);
                player.TryGetComponent(out dodge);
            }
            return controller != null && controller.enabled && controller.InputEnabled && !controller.Carried && !player.IsDead && (dodge == null || !dodge.IsDodging) &&
                   !ForestBodies.IsHeld(player.transform);
        }

        void Begin(BoatRide begun, Health player)
        {
            travel = begun;
            traveller = player;
            put = player.transform.position;
            controller.Carried = true;
            travel.Begun(player);
        }

        void Advance(float dt)
        {
            if (traveller == null || (traveller.transform.position - put).sqrMagnitude > LetGo * LetGo)
            {
                Release();
                return;
            }
            bool goesOn = travel.Advance(dt);
            Sit();
            if (!goesOn)
                Release();
        }

        // Once before and once after everybody moved.
        void Sit()
        {
            if (travel == null || traveller == null || (traveller.transform.position - put).sqrMagnitude > LetGo * LetGo)
                return;
            Vector3 at = travel.Feet + Vector3.up * (ForestBodies.Middle * traveller.transform.lossyScale.y + 0.02f);
            ForestBodies.Move(traveller.transform, at);
            put = at;
        }

        void Release()
        {
            travel?.Over();
            if (travel != null && controller != null)
                controller.Carried = false;
            travel = null;
            traveller = null;
        }
    }
}
