using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Player;
using Dustline.Quests;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // The machinery of the border of Checkpoint Zero: searchlights, alarm, gate, wall guns, mines, luggage belt, raft,
    // escape line and visa desks. Creates itself in that scene and drives them all. Nothing here ever makes an enemy or
    // calls one. Before the player and the enemies move it decides who sets off; after them it puts the traveller where the
    // way has him, so neither a roll nor a shove nor an open backpack brings him off it.
    [DefaultExecutionOrder(-60)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class BorderPaths : MonoBehaviour
    {
        // somebody put him elsewhere (cheats): let him be there
        const float LetGo = 6f;
        const float ThingsEvery = 0.08f;
        const float SwitchSeconds = 1.5f, SwitchOff = 90f;
        const string HintLight = "KEEP OUT OF THE LIGHT";

        static BorderPaths current;
        public static BorderPaths Current => current;

        // The player is on the escape line or on the raft right now.
        public static bool Travelling => current != null && current.travel != null;

        // what the quests ask, also in the moment the raid ends
        static bool alarmRang, beltRidden, lineCrossed, gunKill;

        readonly List<Searchlight> lights = new List<Searchlight>();
        readonly List<WallTurret> turrets = new List<WallTurret>();
        readonly List<WallGun> guns = new List<WallGun>();
        readonly List<VisaDesk> desks = new List<VisaDesk>();
        readonly SpotMeter meter = new SpotMeter();
        readonly BorderShots shots = new BorderShots();
        readonly RoofThings things = new RoofThings();
        BorderAlarm alarm;
        BorderGate gate;
        BorderMines mines;
        LuggageBelt belt;
        RopeRaft raft;
        EscapeLine line;
        SeenBar bar;
        HoldSpot control;
        Transform controlDesk;
        RaidManager watched;
        ExtractionZone[] exits = new ExtractionZone[0];
        OldTownTravel travel;
        Health traveller;
        PlayerController controller;
        DodgeAbility dodge;
        // where he was put last
        Vector3 put;
        float nextThings, lastX;
        bool ready, over, wasLit, hinted;

        public IReadOnlyList<Searchlight> Lights => lights;
        public IReadOnlyList<WallTurret> Turrets => turrets;
        public IReadOnlyList<WallGun> Guns => guns;

        // ---------- life ----------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            current = null;
            alarmRang = beltRidden = lineCrossed = gunKill = false;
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
            if (scene.name != CheckpointPlan.SceneName || Cheats.ArenaSession.Active)
                return;
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<BorderPaths>() != null)
                return;
            var go = new GameObject("Border Paths");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<BorderPaths>();
        }

        void Awake()
        {
            current = this;
            NoiseBus.Clear();
            ForestBodies.Clear();
            VisaDesk.Forget();
            alarmRang = beltRidden = lineCrossed = gunKill = false;
            // static, so they still answer when the raid ends, and in a raid without any alarm too
            QuestRaidDirector.VisaStampedNow = () => VisaDesk.Granted;
            QuestRaidDirector.BeltRiddenNow = () => beltRidden;
            QuestRaidDirector.AlarmRaisedNow = () => alarmRang;
            QuestRaidDirector.ZeroLineCrossedNow = () => lineCrossed;
            QuestRaidDirector.WallGunKillNow = () => gunKill;
        }

        void Start()
        {
            exits = FindObjectsByType<ExtractionZone>();
            watched = RaidManager.Instance;
            if (watched != null)
                watched.EnemyDied += OnEnemyDied;

            alarm = BorderAlarm.Create(transform, things);
            alarm.Changed += OnAlarm;
            gate = BorderGate.Create(transform);
            foreach (CheckpointPlan.Searchlight data in CheckpointPlan.Searchlights)
            {
                Searchlight light = Searchlight.Create(transform, data, things);
                lights.Add(light);
                shots.Add(light);
            }
            foreach (Vector3 at in CheckpointPlan.WallTurrets)
            {
                WallTurret turret = WallTurret.Create(transform, at, things);
                turrets.Add(turret);
                shots.Add(turret);
            }
            foreach ((Vector3 at, float yaw) in CheckpointPlan.MannedGuns)
                guns.Add(WallGun.Create(transform, at, yaw, things));
            foreach (Vector3 at in CheckpointPlan.VisaDesks)
                desks.Add(VisaDesk.Create(transform, at, things));
            belt = LuggageBelt.Create(transform);
            raft = RopeRaft.Create(transform);
            line = new EscapeLine(transform, things, shots);
            bar = new SeenBar(transform);
            MakeControl();
            // last: they lie where nothing else stands
            Physics.SyncTransforms();
            mines = new BorderMines(transform, RaidVariants.LastSeed, shots);
            ready = true;
        }

        // The switch in the control room of The Eye that puts out all the lights: before its console, or beside the desk.
        void MakeControl()
        {
            Vector3 middle = CheckpointPlan.Eye + Vector3.up * World.Storeys.Height, at = middle + new Vector3(3.6f, 0f, -2.6f);
            var found = new List<Transform>();
            ForestModels.InScene("Room_EyeControl", middle, CheckpointPlan.EyeRadius, found);
            if (found.Count > 0)
                // the free lane before its levers
                at = found[0].position + found[0].forward * 0.1f - found[0].right * 0.3f;
            if (QuarryModels.Stand(new Vector3(at.x, middle.y, at.z), 3f, out Vector3 free))
                at = free;
            at.y = middle.y;
            controlDesk = QuarryModels.Empty("Light Switch", transform, at);
            control = new HoldSpot(controlDesk, at, 1.25f, SwitchSeconds, "LIGHTS OUT FOR 90 S");
            things.Add(controlDesk);
        }

        void OnDestroy()
        {
            Release();
            shots.Release();
            mines?.Close();
            if (alarm != null)
                alarm.Changed -= OnAlarm;
            if (watched != null)
                watched.EnemyDied -= OnEnemyDied;
            if (current != this)
                return;
            current = null;
            NoiseBus.Clear();
            ForestBodies.Clear();
            HazardParts.Release();
            BorderLight.Release();
        }

        static void OnAlarm(bool rings) => alarmRang |= rings;

        // Told before the kill counts for the quests.
        void OnEnemyDied(RangedEnemy enemy, bool byPlayer)
        {
            gunKill = false;
            if (!byPlayer || enemy == null || !enemy.TryGetComponent(out Health body))
                return;
            foreach (WallGun gun in guns)
                gunKill |= gun.Killed(body);
        }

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
            bool free = running && Free(player);
            Vector3 feet = player.transform.position;
            feet.y = QuarryModels.Feet(player);

            // also after the end: whoever is on a way comes to its end
            OldTownTravel across = raft.Tick(dt, player, feet, free && travel == null);
            if (travel != null)
                Advance(dt);
            else if (across != null)
                Begin(across, player);
            belt.Tick(dt, player, running, travel != null);
            if (!running)
            {
                Finish();
                return;
            }

            shots.Watch(player);
            alarm.Tick(dt, player.transform.position);
            gate.Tick(dt, alarm.Ringing);
            TickLights(dt, player);
            foreach (WallTurret turret in turrets)
                turret.Tick(dt, player, alarm.Ringing);
            mines.Tick(dt, player);
            foreach (WallGun gun in guns)
                gun.Tick(dt, player, free && travel == null, shots);
            foreach (VisaDesk desk in desks)
                desk.Tick(dt, player);
            if (control.Tick(dt, player, !alarm.Silenced))
                LightsOut();
            if (travel == null)
                Offer(dt, player, feet, free);
            Notice(player.transform.position);
            if (Time.time >= nextThings)
            {
                nextThings = Time.time + ThingsEvery;
                things.Tick();
            }
        }

        void LateUpdate()
        {
            Sit();
            foreach (WallGun gun in guns)
                gun.Late();
        }

        void TickLights(float dt, Health player)
        {
            bool lit = false;
            foreach (Searchlight light in lights)
                lit |= light.Tick(dt, player, !alarm.Silenced, alarm.Ringing);
            lit &= travel == null;
            if (lit && !wasLit)
            {
                BorderSounds.Play(BorderSounds.Spotted, player.transform.position, 0.6f);
                if (!hinted)
                {
                    hinted = true;
                    Fx.BarkBubbles.Show(player.transform, 2.2f, HintLight, CheckpointModels.Amber, true);
                }
            }
            wasLit = lit;
            // while it rings or rests nobody counts
            if (!alarm.CanRaise)
                meter.Clear();
            else if (meter.Tick(dt, lit))
                alarm.Raise(player.transform.position);
            bar.Show(player.transform.position, meter.Share);
        }

        void LightsOut()
        {
            alarm.Silence(SwitchOff);
            BorderSounds.Play(BorderSounds.Switch, controlDesk.position);
            BorderSounds.PlayFlat(BorderSounds.AllClear, 0.8f);
            RaidEscalation.Announce("THE EYE IS BLIND. NO LIGHTS AND NO ALARM FOR " + Mathf.RoundToInt(SwitchOff) + " SECONDS");
        }

        // What the quests want to know.
        void Notice(Vector3 at)
        {
            beltRidden |= belt.Ridden;
            // over the white line on foot, from west to east
            Rect bridge = CheckpointPlan.Bridge;
            if (travel == null && lastX < CheckpointPlan.ZeroLineX && at.x >= CheckpointPlan.ZeroLineX && at.x - lastX < 2f && at.z > bridge.yMin && at.z < bridge.yMax)
                lineCrossed = true;
            lastX = at.x;
        }

        // The raid is over: nothing shoots, rings or counts any more.
        void Finish()
        {
            if (over)
                return;
            over = true;
            alarm.Stop();
            meter.Clear();
            bar.Show(Vector3.zero, 0f);
            foreach (WallGun gun in guns)
                gun.Stop();
            foreach (WallTurret turret in turrets)
                turret.Tick(0.01f, RaidManager.Instance.Player, false);
            shots.Release();
        }

        // ---------- ways ----------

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

        void Offer(float dt, Health player, Vector3 feet, bool free)
        {
            // nobody who does not walk sets off: this is also what a pinch and an open window look like
            if (line.Asked(dt, feet, free && !controller.Carried ? controller.MoveDirection : Vector3.zero, InOpenExit()))
                Begin(line.Begin(feet, player), player);
        }

        bool InOpenExit()
        {
            foreach (ExtractionZone exit in exits)
                if (exit != null && exit.PlayerInside && exit.IsOpen)
                    return true;
            return false;
        }

        void Begin(OldTownTravel begun, Health player)
        {
            if (begun == null)
                return;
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
            if (traveller.IsDead && !(travel is OldTownFall))
            {
                OldTownTravel fallen = travel.Fallen();
                if (fallen != travel)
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
            if ((traveller.transform.position - put).sqrMagnitude > LetGo * LetGo)
                return;
            Vector3 at = travel.Feet + Vector3.up * (ForestBodies.Middle * traveller.transform.lossyScale.y + 0.02f);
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
