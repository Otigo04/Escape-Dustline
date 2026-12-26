using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Player;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Coop
{
    // One raid that several devices play together. Who decides what (plan 7):
    // - each device: its own player, whether something hits them, their own shots
    // - the host: enemies, crates, props, the clock
    // Every device builds the same map from the same seed; the checksum of its things proves it before anybody may move.
    // Partial: Players, Enemies, Things.
    [DefaultExecutionOrder(-50)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed partial class CoopRaid : MonoBehaviour
    {
        // everything a map places by itself stands by then
        const float SettleAfter = 0.5f;
        const int SettleFrames = 10;
        // nobody waits longer than this for a slow device
        public const float Patience = 45f;
        const float ClockEvery = 5f;
        // side by side at the start, not inside of each other
        const float StartApart = 1.3f;

        public static CoopRaid Current { get; private set; }
        // the raid stands still until everybody is there
        public static bool Waiting => Current != null && !Current.Running;
        // the host is out already, but the raid goes on for the others
        public static bool GoesOn => Current != null && CoopSession.IsHost && Current.FriendsInside > 0;

        public bool Running { get; private set; }
        public int Things => things != null ? things.Count : 0;
        public uint Checksum => things != null ? things.Checksum : 0;
        // the words for the player: what to wait for, what happened
        public event Action<string> Said;

        readonly CoopWriter w = new CoopWriter();
        readonly Dictionary<int, uint> sums = new Dictionary<int, uint>();
        readonly HashSet<int> inside = new HashSet<int>();
        RaidManager manager;
        CoopCatalog catalog;
        RaidThings things;
        float born, nextClock, nextReady;
        int frames;
        bool settled, lineLost;

        static bool Host => CoopSession.IsHost;
        static int Me => CoopSession.Me;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!CoopSession.InRaid)
                return;
            RaidMap map = RaidMaps.ForScene(scene.name);
            var raid = FindAnyObjectByType<RaidManager>();
            if (map == null || map.Id != CoopSession.Raid.map || raid == null)
            {
                // back in the camp by any way: this raid is over
                if (scene.name == Core.SceneNames.Base)
                    CoopSession.EndRaid();
                return;
            }
            var go = new GameObject("Co-op Raid");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<CoopRaid>().manager = raid;
        }

        void Awake()
        {
            Current = this;
            born = Time.realtimeSinceStartup;
            RangedEnemy.Hold = true;
        }

        void Start()
        {
            catalog = new CoopCatalog(Resources.Load<ItemCatalog>("ItemCatalog"), EnemyContent.Load());
            CoopSession.Heard += OnHeard;
            CoopSession.Sending += TellPlace;
            CoopSession.Changed += OnSeats;
            CoopSession.Over += OnOver;
            manager.Ended += OnEnded;
            StartPlayers();
            StartEnemies();
            CoopHud.Show(this);
            Freeze(true);
        }

        void OnDestroy()
        {
            CoopSession.Heard -= OnHeard;
            CoopSession.Sending -= TellPlace;
            CoopSession.Changed -= OnSeats;
            CoopSession.Over -= OnOver;
            if (manager != null)
                manager.Ended -= OnEnded;
            StopPlayers();
            StopEnemies();
            StopThings();
            RangedEnemy.Hold = false;
            if (Current == this)
                Current = null;
        }

        void Say(string words) => Said?.Invoke(words);

        void Send(int to, CoopKind kind, CoopWriter message = null)
        {
            // what has happened waits for the line, where somebody stands does not
            if (CoopSession.InGroup && (CoopSession.Line.Up || !CoopOutbox.Fleeting(kind)))
                CoopSession.Outbox.Add(to, kind, message);
        }

        void All(CoopKind kind, CoopWriter message = null) => Send(CoopOp.Others, kind, message);

        // seat -> its clock
        readonly Dictionary<int, CoopTiming> timings = new Dictionary<int, CoopTiming>();

        CoopTiming TimingOf(int seat)
        {
            if (!timings.TryGetValue(seat, out CoopTiming timing))
                timings[seat] = timing = new CoopTiming();
            return timing;
        }

        // The stamp stands at the end of a message. Version 0.7.2 (build 15) sends none: then the arrival has to do.
        float Moment(int from, CoopReader r) =>
            TimingOf(from).Take(r.Left >= 2 ? r.UShort() : CoopTiming.Stamp(Time.unscaledTime), Time.unscaledTime);

        void Update()
        {
            frames++;
            if (!settled)
            {
                if (frames >= SettleFrames && Time.realtimeSinceStartup - born >= SettleAfter && !UI.LoadingScreen.Showing)
                    Settle();
                return;
            }
            WatchLine();
            if (!Running && Host)
                Gather();
            if (!Running && !Host && Time.realtimeSinceStartup >= nextReady)
                SayReady();

            TickPlayers();
            TickEnemies();
            if (Running)
                TickThings();
            if (Running && Host && Time.time >= nextClock)
            {
                nextClock = Time.time + ClockEvery;
                All(CoopKind.Clock, w.Clear().Float(RaidEscalation.Elapsed));
                TellAllEnemies();
            }
        }

        // ----- the start -----

        // The map is complete: number its things, tell the host. Nothing has moved until now.
        void Settle()
        {
            settled = true;
            things = CountThings();
            Debug.Log($"[Coop] seat {Me}: {things.Count} things, checksum {things.Checksum:x8}, {things.Twins} twins, seed {CoopSession.Raid.seed}");
#if UNITY_EDITOR
            System.IO.File.WriteAllText($"{System.IO.Path.GetTempPath()}dustline-coop-world-{Me}.txt", things.Listing());
#endif
            if (things.Twins > 0)
                Debug.LogWarning($"[Coop] {things.Twins} things nobody can tell apart");
            SettleThings();
            SettleEnemies();
            StepAside();
            inside.Add(Me);
            if (Host)
                sums[Me] = things.Checksum;
            else
                SayReady();
            SendLook(CoopOp.Others);
        }

        void SayReady()
        {
            nextReady = Time.realtimeSinceStartup + 3f;
            All(CoopKind.Ready, w.Clear().Int((int)things.Checksum));
        }

        // Host: everybody here, or the patience is over.
        void Gather()
        {
            CoopRoster seats = CoopSession.Roster;
            bool all = true;
            if (seats != null)
                foreach (CoopSeat seat in seats.players)
                    all &= sums.ContainsKey(seat.slot);
            if (!all && Time.realtimeSinceStartup - born < Patience)
                return;
            Run();
            foreach (int slot in new List<int>(inside))
                if (slot != Me)
                    SendWorld(slot);
        }

        void OnReady(int from, uint sum)
        {
            // every device shows itself to the one that is new
            if (settled)
                SendLook(from);
            if (!Host || !settled)
                return;
            if (sum != things.Checksum)
            {
                Debug.LogWarning($"[Coop] seat {from} has another world: {sum:x8} instead of {things.Checksum:x8}");
                sums[from] = sum;
                Send(from, CoopKind.Mismatch);
                return;
            }
            sums[from] = sum;
            inside.Add(from);
            // came back after a break: the world as it is now
            if (Running)
                SendWorld(from);
        }

        void SendWorld(int to)
        {
            SendEnemies(to);
            SendThings(to);
            Send(to, CoopKind.Go, w.Clear().Float(RaidEscalation.Elapsed));
        }

        void Run()
        {
            if (Running)
                return;
            Running = true;
            RangedEnemy.Hold = !Host;
            Freeze(false);
            Say("");
        }

        // Before the start and while lying on the ground: no steps, no shots, and before the start no harm.
        void Freeze(bool on)
        {
            Health body = manager.Player;
            if (body == null)
                return;
            Set<PlayerController>(body, !on);
            Set<DodgeAbility>(body, !on);
            Set<PlayerWeapon>(body, !on);
            if (!body.TryGetComponent(out InvulnerabilityFlag flag))
                flag = body.gameObject.AddComponent<InvulnerabilityFlag>();
            flag.Locked = on && !Running;
        }

        static void Set<T>(Health body, bool on) where T : Behaviour
        {
            if (body.TryGetComponent(out T part))
                part.enabled = on;
        }

        // Everybody starts at the same place, the map was built around it. Now they step apart.
        void StepAside()
        {
            if (Me == 0 || manager.Player == null)
                return;
            Transform me = manager.Player.transform;
            Vector3 from = me.position;
            for (int i = 0; i < 8; i++)
            {
                Vector3 way = Quaternion.Euler(0f, 90f * (Me * 2 - 1) + i * 45f, 0f) * Vector3.forward;
                if (Physics.CheckCapsule(from + way * StartApart + Vector3.down * 0.3f, from + way * StartApart + Vector3.up * 0.5f, 0.4f, ~0, QueryTriggerInteraction.Ignore)
                    || Physics.Raycast(from, way, StartApart, ~0, QueryTriggerInteraction.Ignore))
                    continue;
                me.TryGetComponent(out CharacterController walker);
                walker.enabled = false;
                me.position = from + way * StartApart;
                walker.enabled = true;
                return;
            }
        }

        // ----- what comes in -----

        void OnHeard(int from, CoopKind kind, CoopReader r)
        {
            if (kind == CoopKind.Ready)
            {
                OnReady(from, (uint)r.Int());
                return;
            }
            // whoever is still building the map says Ready afterwards and gets everything
            if (!settled || HearPlayers(from, kind, r) || HearThings(from, kind, r))
                return;
            if (Host)
            {
                if (kind == CoopKind.Hit)
                    OnHit(from, r);
                return;
            }
            // the rest is only believed when it comes from the host
            if (from != 0)
                return;
            switch (kind)
            {
                case CoopKind.Go:
                    float elapsed = r.Float();
                    Run();
                    RaidEscalation.Current?.CatchUp(elapsed);
                    break;
                case CoopKind.Clock:
                    RaidEscalation.Current?.CatchUp(r.Float());
                    break;
                case CoopKind.Mismatch:
                    BreakOff("Your map does not match the one of the host. Do both have the same version?");
                    break;
                default:
                    HearEnemies(kind, r);
                    break;
            }
        }

        // ----- the end -----

        void OnSeats()
        {
            CoopRoster seats = CoopSession.Roster;
            if (seats == null)
                return;
            foreach (int slot in new List<int>(friends.Keys))
                if (seats.Seat(slot) == null)
                    Gone(slot);
        }

        // Back after a break: the others get, or this player asks for, everything that was missed.
        void WatchLine()
        {
            if (!CoopSession.InGroup)
                return;
            if (!CoopSession.Line.Up)
            {
                if (!lineLost)
                    Say("The connection is interrupted ...");
                lineLost = true;
                return;
            }
            if (!lineLost)
                return;
            lineLost = false;
            Say("");
            if (!Host)
                SayReady();
            else if (Running)
                foreach (int slot in inside)
                    if (slot != Me)
                        SendWorld(slot);
        }

        void OnOver(string reason)
        {
            foreach (int slot in new List<int>(friends.Keys))
                Gone(slot);
            if (Host)
            {
                if (manager.State == RaidState.Running)
                    Say("The connection is gone. You are on your own now");
                if (!Running && settled)
                    Run();
                return;
            }
            BreakOff(reason == "HOST_LEFT" ? "The host left the raid. You keep what you came with" : "The connection is gone. You keep what you came with");
        }

        // Without the host there is no raid any more.
        void BreakOff(string words)
        {
            if (manager.State != RaidState.Running)
                return;
            manager.BreakOff();
            CoopHud.Farewell = words;
            CoopSession.EndRaid();
            UI.LoadingScreen.Load(Core.SceneNames.Base);
        }

        void OnEnded(RaidResult result) => All(CoopKind.Out, w.Clear().Bool(result.Outcome == RaidState.Extracted));

        // Asked when the player wants home. The host is asked twice: the raid of the others ends with that.
        public bool MayLeave()
        {
            if (!GoesOn || leaveAnyway)
                return true;
            leaveAnyway = true;
            Say(FriendsInside == 1 ? "A friend is still out there. Going home now ends their raid. Tap again to go" :
                $"{FriendsInside} friends are still out there. Going home now ends their raid. Tap again to go");
            return false;
        }

        bool leaveAnyway;
    }
}
