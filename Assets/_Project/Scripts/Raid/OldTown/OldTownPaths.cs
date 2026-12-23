using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Player;
using Dustline.Quests;
using Dustline.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // The ways of Old Tungelheim that are not walked: roof jumps, zip lines, awnings and the stairs to the tunnel. Runs the
    // ghost tram, the hour doors and the clock as well. Creates itself in that scene. Before the player and the enemies move
    // it decides who sets off; after them it puts the traveller where the way has him, so neither a roll nor a shove nor an
    // open backpack brings him off it.
    [DefaultExecutionOrder(-60)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class OldTownPaths : MonoBehaviour
    {
        // somebody put him elsewhere (cheats): let him be there
        const float LetGo = 6f;
        const float ThingsEvery = 0.08f;
        // nothing flies from the town into the tunnel
        const float WallZ = -OldTownPlan.Half - 20f;

        static OldTownPaths current;
        public static OldTownPaths Current => current;

        // The player is in a jump, on a cable or on the dark part of a stair right now.
        public static bool Travelling => current != null && current.travel != null;

        readonly List<OldTownWay> ways = new List<OldTownWay>();
        readonly RoofThings things = new RoofThings();
        HourDoor[] doors = new HourDoor[0];
        ExtractionZone[] exits = new ExtractionZone[0];
        GhostTram tram;
        TownClock clock;
        PigeonFlock pigeons;
        AudioReverbZone hall;
        OldTownTravel travel;
        Health traveller;
        PlayerController controller;
        DodgeAbility dodge;
        // where he was put last
        Vector3 put;
        float nextThings;
        bool ready, over;

        public IReadOnlyList<HourDoor> Doors => doors;
        public GhostTram Tram => tram;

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
            if (scene.name != OldTownPlan.SceneName || Cheats.ArenaSession.Active)
                return;
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<OldTownPaths>() != null)
                return;
            var go = new GameObject("Old Town Paths");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<OldTownPaths>();
        }

        // Static, so the quests may still ask when the raid ends.
        static bool OnRoof()
        {
            RaidManager manager = RaidManager.Instance;
            return current != null && !Travelling && manager != null && manager.Player != null && QuarryModels.Feet(manager.Player) > OldTownPlan.RoofLevel - 0.8f;
        }

        static int BellsHeard() => TownClock.Current != null ? TownClock.Current.Strikes : 0;

        void Awake()
        {
            current = this;
            NoiseBus.Clear();
            NoiseBus.Split(WallZ);
            ForestBodies.Clear();
            QuestRaidDirector.OnRoofNow = OnRoof;
            QuestRaidDirector.BellsHeardNow = BellsHeard;
            clock = gameObject.AddComponent<TownClock>();
            clock.Struck += OnStruck;
        }

        void Start()
        {
            exits = FindObjectsByType<ExtractionZone>();
            foreach (OldTownPlan.Link link in OldTownPlan.Links)
                switch (link.Kind)
                {
                    case OldTownPlan.LinkKind.Jump:
                        ways.Add(new RoofJump(transform, things, link.From, link.To));
                        ways.Add(new RoofJump(transform, things, link.To, link.From));
                        break;
                    case OldTownPlan.LinkKind.Zipline:
                        ways.Add(new ZipCable(transform, things, link.From, link.To));
                        break;
                    case OldTownPlan.LinkKind.Awning:
                        ways.Add(new AwningDrop(transform, things, link.From, link.To));
                        break;
                }
            TunnelFade fade = TunnelFade.Create(transform);
            foreach (OldTownPlan.TunnelStair stair in OldTownPlan.Stairs)
            {
                TunnelStairs.Create(transform, stair, fade, out TunnelStairs down, out TunnelStairs up);
                ways.Add(down);
                ways.Add(up);
            }

            var loot = new EventLoot(transform);
            doors = new HourDoor[OldTownLayout.HourVaults.Length];
            for (int i = 0; i < doors.Length; i++)
                doors[i] = new HourDoor(transform, i, loot);
            tram = new GhostTram(transform);
            pigeons = PigeonFlock.Create(transform);
            MakeTunnel();
            ready = true;
        }

        // The hall of the tunnel, and a wall in no man's land that stops every bullet between the two worlds.
        void MakeTunnel()
        {
            var middle = new Vector3(OldTownPlan.Tunnel.center.x, 0f, OldTownPlan.Tunnel.center.y);
            hall = QuarryModels.Empty("Tunnel Hall", transform, middle).gameObject.AddComponent<AudioReverbZone>();
            hall.minDistance = 90f;
            hall.maxDistance = 100f;
            hall.reverbPreset = AudioReverbPreset.StoneCorridor;
            hall.enabled = false;
            OldTownPathParts.Rail(transform, "Tunnel Wall", new Vector3(0f, 10f, WallZ), new Vector3(400f, 40f, 0.5f), 0f);
        }

        void OnDestroy()
        {
            Release();
            if (current != this)
                return;
            current = null;
            // the bell must not ring on into the next raid
            NoiseBus.Clear();
            ForestBodies.Clear();
            HazardParts.Release();
        }

        void OnStruck(int stroke)
        {
            if (!clock.Ringing || !ready)
                return;
            RaidManager manager = RaidManager.Instance;
            if (manager != null && manager.Player != null && !OldTownPlan.InTunnel(manager.Player.transform.position))
                pigeons.FlyUp(manager.Player.transform.position);
            RaidEscalation.Announce(stroke == 1 ? "THE CLOCK STRIKES. NOBODY HEARS YOU WHILE IT RINGS" : "THE CLOCK STRIKES. AN HOUR DOOR IS OPEN");
        }

        // ---------- every frame ----------

        void Update()
        {
            RaidManager manager = RaidManager.Instance;
            if (!ready || manager == null || manager.Player == null)
                return;
            float dt = Time.deltaTime;
            Health player = manager.Player;
            if (dt > 0f && travel != null)
                Advance(dt);
            if (manager.State != RaidState.Running)
            {
                Finish();
                return;
            }
            if (manager.TutorialRun || dt <= 0f)
                return;

            if (travel == null)
                Offer(dt, player);
            bool below = OldTownPlan.InTunnel(player.transform.position);
            if (hall.enabled != below)
                hall.enabled = below;
            OldTownDirector director = OldTownDirector.Current;
            tram.Tick(dt, player, below, director != null && director.LastLineCalled);
            foreach (HourDoor door in doors)
                door.Tick(dt, clock, player);
            if (Time.time >= nextThings)
            {
                nextThings = Time.time + ThingsEvery;
                things.Tick();
            }
        }

        void LateUpdate() => Sit();

        // The raid is over: nothing runs over anybody any more. Whoever is on a way comes down first.
        void Finish()
        {
            if (over)
                return;
            over = true;
            tram.Stop();
        }

        void Offer(float dt, Health player)
        {
            if (controller == null)
            {
                player.TryGetComponent(out controller);
                player.TryGetComponent(out dodge);
            }
            bool free = controller != null && controller.enabled && controller.InputEnabled && !controller.Carried && !player.IsDead &&
                        (dodge == null || !dodge.IsDodging) && !ForestBodies.IsHeld(player.transform);
            Vector3 feet = player.transform.position;
            feet.y = QuarryModels.Feet(player);
            // nobody who does not walk sets off: this is also what a pinch and an open window look like
            Vector3 move = free ? controller.MoveDirection : Vector3.zero;
            bool hesitate = InOpenExit();
            OldTownWay asked = null;
            foreach (OldTownWay way in ways)
                if (way.Asked(dt, feet, move, hesitate))
                    asked = way;
            if (asked == null)
                return;
            OldTownTravel begun = asked.Begin(feet, player);
            if (begun == null)
                return;
            travel = begun;
            traveller = player;
            put = player.transform.position;
            controller.Carried = true;
            travel.Begun(player);
        }

        bool InOpenExit()
        {
            foreach (ExtractionZone exit in exits)
                if (exit != null && exit.PlayerInside && exit.IsOpen)
                    return true;
            return false;
        }

        void Advance(float dt)
        {
            if (traveller == null)
            {
                Release();
                return;
            }
            // carried off by somebody else
            if ((traveller.transform.position - put).sqrMagnitude > LetGo * LetGo)
            {
                Release();
                return;
            }
            if (traveller.IsDead)
            {
                OldTownTravel fallen = travel.Fallen();
                if (fallen != travel && !(travel is OldTownFall))
                {
                    travel.Over();
                    travel = fallen;
                }
            }
            bool goesOn = travel.Advance(dt);
            Sit();
            if (!goesOn)
                Release();
        }

        // Once before and once after everybody moved.
        void Sit()
        {
            if (travel == null || traveller == null)
                return;
            Vector3 at = travel.Feet + Vector3.up * (ForestBodies.Middle * traveller.transform.lossyScale.y + 0.02f);
            if ((traveller.transform.position - put).sqrMagnitude > LetGo * LetGo)
                return;
            ForestBodies.Move(traveller.transform, at);
            put = at;
        }

        void Release()
        {
            travel?.Over();
            travel = null;
            traveller = null;
            if (controller != null)
                controller.Carried = false;
        }
    }
}
