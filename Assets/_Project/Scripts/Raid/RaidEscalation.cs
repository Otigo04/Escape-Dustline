using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Drives the raid clock (RaidClock) of a raid map: puts up short banners, opens every exit when the storm comes and lets
    // it hurt afterwards (StormToll). Only with RaidClockSettings.Reinforcements, which no map uses, it also sends squads in
    // from the edge of the map that look for the player, and alerts the patrols near him.
    // Creates itself in raid scenes whose map has a clock (RaidMaps), never in the tutorial or the cheat arena.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class RaidEscalation : MonoBehaviour
    {
        const float SpawnMinDistance = 22f;
        const float HuntEvery = 3f;
        const float AlertRadius = 40f;
        const float Spread = 1.6f;

        static RaidEscalation current;

        public static RaidEscalation Current => current;
        // Seconds since the raid started, for timed exits. Without a clock: the time since the scene loaded.
        public static float Elapsed => current != null ? current.clock.Elapsed : Time.timeSinceLevelLoad;
        public static bool ExitsForced => current != null && current.clock.ExitsForced;
        // a short line for the HUD (RaidClockView): banner text
        public static event System.Action<string> Banner;
        // the same for an event of the map: shown bigger, longer and with a sound
        public static event System.Action<string, string> EventBanner;

        RaidClock clock;
        RaidMap map;
        System.Random random;
        // the first map goes easy on beginners (BeginnerValeria)
        bool easy;
        readonly List<RangedEnemy> reinforcements = new List<RangedEnemy>();
        float nextHunt;

        public RaidClock Clock => clock;
        public int AliveReinforcements => reinforcements.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Create(SceneManager.GetActiveScene());
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            current = null;
            Banner = null;
            EventBanner = null;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Create(scene);

        static void Create(Scene scene)
        {
            RaidMap raidMap = RaidMaps.ForScene(scene.name);
            if (raidMap == null || raidMap.Clock == null || Cheats.ArenaSession.Active)
                return;
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<RaidEscalation>() != null)
                return;

            var go = new GameObject("Raid Escalation");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<RaidEscalation>().Init(raidMap);
        }

        public void Init(RaidMap raidMap)
        {
            map = raidMap;
            easy = BeginnerValeria.ActiveIn(gameObject.scene.name);
            RaidClockSettings settings = Contract.Clock(NightRaid.Active ? NightRaid.Clock(raidMap.Clock) : raidMap.Clock);
            clock = new RaidClock(easy ? BeginnerValeria.Clock(settings) : settings);
            random = RaidDice.Of(gameObject.scene, "waves");
            current = this;
            if (!settings.Reinforcements)
                gameObject.AddComponent<StormToll>().Init(clock, easy);
            if (raidMap.Id == "valeria" && !easy)
                AssignValeriaTiers(random);
        }

        // Veterans and champions in Valeria: none by the road, a few at the guard post, the Warlord's guard at least
        // Veteran (SquadTiers, like Suburbs). Each squad's zone comes from the layout entry nearest to its brain.
        static void AssignValeriaTiers(System.Random random)
        {
            foreach (SquadBrain brain in FindObjectsByType<SquadBrain>())
            {
                ValeriaLayout.Squad squad = ValeriaLayout.Nearest(brain.transform.position);
                if (squad != null)
                    SquadTiers.AssignSquad(brain, ValeriaLayout.Difficulty(squad.Zone), squad.Boss, random);
            }
        }

        void OnDestroy()
        {
            if (current == this)
                current = null;
        }

        void Update()
        {
            RaidManager manager = RaidManager.Instance;
            if (clock == null || manager == null || Coop.CoopRaid.Waiting || manager.State != RaidState.Running && !Coop.CoopRaid.GoesOn)
                return;
            // the guided first raid has no clock
            if (manager.TutorialRun)
            {
                Destroy(gameObject);
                return;
            }

            foreach (RaidClockEvent e in clock.Advance(Time.deltaTime))
                Handle(e, manager);

            reinforcements.RemoveAll(r => r == null || r.Health == null || r.Health.IsDead);
            if (Time.time >= nextHunt)
            {
                nextHunt = Time.time + HuntEvery;
                Hunt(manager);
            }
        }

        // Co-op: the clock of the host counts.
        public void CatchUp(float elapsed)
        {
            if (clock == null || RaidManager.Instance == null || elapsed < clock.Elapsed + 0.3f)
                return;
            foreach (RaidClockEvent e in clock.Advance(elapsed - clock.Elapsed))
                Handle(e, RaidManager.Instance);
        }

        void Handle(RaidClockEvent e, RaidManager manager)
        {
            switch (e.Kind)
            {
                case RaidClockEventKind.Warning:
                    Say(clock.Settings.Reinforcements
                        ? $"Dust storm in {ExitRules.Clock(clock.Remaining)}. Head for an exit"
                        : StormToll.EarlyWarning(clock.Remaining, easy));
                    break;
                case RaidClockEventKind.Phase when e.Phase == RaidPhase.Reinforcements:
                    Say("They heard you. Reinforcements incoming");
                    break;
                case RaidClockEventKind.Phase when e.Phase == RaidPhase.LastCall:
                    Say(clock.Settings.Reinforcements ? "The storm is closing in. Every exit is open, get out!" : StormToll.LastCall(clock.LastCallRemaining));
                    break;
                case RaidClockEventKind.Phase when e.Phase == RaidPhase.Overtime:
                    Say(clock.Settings.Reinforcements ? "The storm is here. They are hunting you" : StormToll.Here);
                    break;
                case RaidClockEventKind.Wave:
                    int count = clock.Allowed(e.Count, reinforcements.Count);
                    if (count > 0 && SpawnWave(manager, count, e.Phase == RaidPhase.Overtime) > 0 && e.Phase == RaidPhase.Reinforcements && clock.Elapsed > clock.ReinforceTime + 1f)
                        Say("More of them are coming");
                    // a beginner does not get the whole neighbourhood on top
                    if (!easy)
                        AlertNearby(manager);
                    break;
            }
        }

        static void Say(string text) => Banner?.Invoke(text);

        // ----- cheats -----

        // Moves the clock on to the warning before the storm. False if the raid is past it.
        public bool SkipToWarning() => SkipToTime(clock.Duration - clock.Settings.WarnBefore);

        // Moves the clock on to the start of a phase. False if the raid is past it, or the map has no such phase.
        public bool SkipTo(RaidPhase phase) => (phase != RaidPhase.Reinforcements || clock.Settings.Reinforcements) && SkipToTime(
            phase == RaidPhase.Overtime ? clock.OvertimeTime : phase == RaidPhase.LastCall ? clock.Duration : phase == RaidPhase.Reinforcements ? clock.ReinforceTime : 0f);

        bool SkipToTime(float seconds)
        {
            RaidManager manager = RaidManager.Instance;
            if (clock.Elapsed >= seconds || manager == null || manager.State != RaidState.Running)
                return false;
            // of the waves that would have come in between only the last one comes
            RaidClockEvent? wave = null;
            foreach (RaidClockEvent e in clock.Advance(seconds - clock.Elapsed))
                if (e.Kind == RaidClockEventKind.Wave)
                    wave = e;
                else if (e.Kind == RaidClockEventKind.Warning || e.Phase == clock.Phase)
                    Handle(e, manager);
            if (wave.HasValue)
                Handle(wave.Value, manager);
            return true;
        }

        // One squad of reinforcements now. Returns how many came.
        public int CallWave()
        {
            RaidManager manager = RaidManager.Instance;
            if (manager == null || manager.State != RaidState.Running)
                return 0;
            int count = clock.Allowed(clock.Settings.WaveSize, reinforcements.Count);
            return count > 0 ? SpawnWave(manager, count, clock.Phase == RaidPhase.Overtime) : 0;
        }

        // The same banner for what happens on a map.
        public static void Announce(string text) => Say(text);

        // One of the planned events of the map begins; its picture comes from EventIcons.
        public static void AnnounceEvent(string text, string icon) => EventBanner?.Invoke(text, icon);

        int SpawnWave(RaidManager manager, int count, bool overtime)
        {
            if (!clock.Settings.Reinforcements || manager.Player == null || !TryPickSpot(out Vector3 at))
                return 0;

            var spawned = new List<RangedEnemy>();
            Vector3 toPlayer = RaidPlayers.NearestTo(at) - at;
            toPlayer.y = 0f;
            Quaternion look = toPlayer.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toPlayer.normalized) : Quaternion.identity;
            Vector3 side = look * Vector3.right;
            float difficulty = easy ? 0f : ReinforcementDifficulty(map, clock.Elapsed / 60f, overtime);
            for (int i = 0; i < count; i++)
            {
                Vector3 point = at + side * ((i - (count - 1) * 0.5f) * Spread);
                if (NavMesh.SamplePosition(point, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                    point = hit.position;

                (string prefab, EnemyTier tier) = PickReinforcement(map.Id, difficulty, random);
                RangedEnemy enemy = EnemyRoster.Spawn(prefab, tier, point, look);
                if (enemy == null)
                {
                    // without the roster asset: a copy of a living raider of the map
                    GameObject copy = FallbackEnemy();
                    if (copy == null)
                        break;
                    GameObject go = Instantiate(copy, point, look);
                    go.SetActive(true);
                    if (!go.TryGetComponent(out enemy))
                        continue;
                    manager.Register(enemy);
                }

                enemy.name = prefab + " (Reinforcement)";
                spawned.Add(enemy);
            }

            if (spawned.Count > 0)
            {
                var brain = new GameObject("Squad (Reinforcements)").AddComponent<SquadBrain>();
                brain.transform.position = at;
                brain.Setup(SquadRoutine.Guard, null, spawned.ToArray());
                reinforcements.AddRange(spawned);
            }

            return spawned.Count;
        }

        // How hard the reinforcements are: the map's base, harder the longer the raid runs (EnemyTiers.Escalation), harder
        // still in the storm.
        public static float ReinforcementDifficulty(RaidMap map, float minutes, bool overtime) =>
            Mathf.Clamp01(map.ReinforcementDifficulty + EnemyTiers.Escalation(minutes) + (overtime ? 0.2f : 0f));

        // A type and tier from the roster. Never a scavenger: the prefab has no look of its own (it would be a capsule).
        public static (string prefab, EnemyTier tier) PickReinforcement(float difficulty, System.Random random) => PickReinforcement(null, difficulty, random);

        // The same with the mix of this map (EnemyRoster.Pick).
        public static (string prefab, EnemyTier tier) PickReinforcement(string mapId, float difficulty, System.Random random)
        {
            for (int i = 0; i < 6; i++)
            {
                var pick = EnemyRoster.Pick(mapId, difficulty, random);
                if (pick.prefab != EnemyRoster.Scavenger)
                    return pick;
            }

            return (EnemyRoster.Raider, EnemyTiers.Roll(difficulty, random));
        }

        // A spot at the map edge out of everybody's sight, as close to a player as allowed, so they arrive soon.
        bool TryPickSpot(out Vector3 spot)
        {
            spot = default;
            float best = float.MaxValue;
            bool found = false;
            Camera camera = Camera.main;
            foreach (Vector2 xz in map.ReinforcementSpots)
            {
                if (!SampleSpot(xz, out NavMeshHit hit))
                    continue;
                float distance = Vector3.Distance(hit.position, RaidPlayers.NearestTo(hit.position));
                if (distance < SpawnMinDistance || (camera != null && RangedEnemy.IsOnScreen(camera, hit.position + Vector3.up, 0.05f)))
                    continue;
                if (distance < best)
                {
                    best = distance;
                    spot = hit.position;
                    found = true;
                }
            }

            return found;
        }

        // The ground at a spot. On maps with storeys it may lie higher up, where a search from height 0 does not get to.
        static bool SampleSpot(Vector2 xz, out NavMeshHit hit)
        {
            const float Reach = 8f;
            var point = new Vector3(xz.x, 0f, xz.y);
            if (NavMesh.SamplePosition(point, out hit, Reach, NavMesh.AllAreas) && hit.distance < Reach - 0.5f)
                return true;
            for (int floor = 1; World.Storeys.Active && floor <= World.Storeys.MaxFloor; floor++)
                if (NavMesh.SamplePosition(point + Vector3.up * (floor * World.Storeys.Height), out NavMeshHit higher, 3f, NavMesh.AllAreas))
                {
                    hit = higher;
                    return true;
                }
            return hit.hit;
        }

        // When the data list has nothing that exists: a copy of a living raider of the map.
        static GameObject FallbackEnemy()
        {
            foreach (RangedEnemy enemy in FindObjectsByType<RangedEnemy>())
                if (enemy.Definition != null && enemy.Definition.Rank == EnemyRank.Raider && enemy.Health != null && !enemy.Health.IsDead)
                    return enemy.gameObject;
            return null;
        }

        // The patrols and guards close to the player go and look where the player is. Bosses stay home.
        void AlertNearby(RaidManager manager)
        {
            if (!clock.Settings.Reinforcements || manager.Player == null)
                return;
            foreach (RangedEnemy enemy in FindObjectsByType<RangedEnemy>())
            {
                if (enemy.Mind == null || enemy.Health == null || enemy.Health.IsDead || enemy.Mind.State != MindState.Routine)
                    continue;
                if (enemy.Definition != null && enemy.Definition.Rank == EnemyRank.Boss)
                    continue;
                Vector3 player = RaidPlayers.NearestTo(enemy.transform.position);
                if (Vector3.Distance(enemy.transform.position, player) <= AlertRadius)
                    enemy.Mind.Alarm(player);
            }
        }

        // Reinforcements keep coming towards the player until they find the player.
        void Hunt(RaidManager manager)
        {
            if (!clock.Settings.Reinforcements || manager.Player == null)
                return;
            foreach (RangedEnemy enemy in reinforcements)
                if (enemy.Mind != null && enemy.Mind.State != MindState.Engaged)
                    enemy.Mind.Alarm(RaidPlayers.NearestTo(enemy.transform.position));
            // in the storm everybody hunts
            if (clock.Phase == RaidPhase.Overtime && !easy)
                AlertNearby(manager);
        }
    }
}
