using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Now and then a small group of raiders walks into a raid that is under way: on Hard and Very Hard maps only, where and how
    // often says DifficultyRules, when says ArrivalClock. They come in at a start point or an exit far from the player and out
    // of the picture. They do not know where he is: they go from one place of interest to the next (camps, crates) and find
    // him, his noise or his dead (BodyWatch), or they do not. These are the only ones who come later, apart from a boss's own help.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class RaidArrivals : MonoBehaviour
    {
        const float CheckEvery = 1f;
        const float Spread = 1.6f;
        const int Tries = 24;

        RaidMap map;
        DifficultyRules.Row rules;
        ArrivalClock clock;
        System.Random random;
        ExtractionZone[] exits;
        float nextCheck;

        readonly List<Vector3> bosses = new List<Vector3>();
        readonly List<Vector3> ways = new List<Vector3>();
        NavMeshPath path;

        // for the notes of a test raid
        public ArrivalClock Clock => clock;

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
            RaidMap raidMap = RaidMaps.ForScene(scene.name);
            if (raidMap == null || raidMap.Clock == null || DifficultyRules.Of(raidMap).ArrivalsMax == 0 || Cheats.ArenaSession.Active || Coop.CoopSession.InRaid && !Coop.CoopSession.IsHost)
                return;
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<RaidArrivals>() != null)
                return;
            var go = new GameObject("Raid Arrivals");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<RaidArrivals>().Init(raidMap);
        }

        void Init(RaidMap raidMap)
        {
            map = raidMap;
            rules = DifficultyRules.Of(raidMap);
            random = RaidDice.Of(gameObject.scene, "arrivals");
            clock = new ArrivalClock(rules, raidMap.Clock.Duration, random);
            path = new NavMeshPath();
        }

        void Start() => exits = FindObjectsByType<ExtractionZone>();

        void Update()
        {
            if (Time.time < nextCheck)
                return;
            nextCheck = Time.time + CheckEvery;
            RaidManager manager = RaidManager.Instance;
            if (clock.Left == 0 || manager == null || manager.TutorialRun || manager.State != RaidState.Running || manager.Player == null)
                return;

            float now = RaidEscalation.Elapsed;
            // first the cheap question
            if (!clock.Due(now, true))
                return;
            int alive = Bosses();
            if (!clock.Due(now, ArrivalClock.Quiet(Time.time - RangedEnemy.PlayerEngagedAt, Time.time - RangedEnemy.BossEngagedAt, !ClearOfBosses(manager), InExit())))
                return;

            int size = ArrivalClock.Size(rules, alive, random);
            if (size > 0 && FindWayIn(out Vector3 at) && Come(size, at) > 0)
                clock.Came(now);
            else
                clock.NoWayIn(now);
        }

        bool InExit()
        {
            foreach (ExtractionZone exit in exits)
                if (exit != null && exit.PlayerInside)
                    return true;
            return false;
        }

        // Where the living bosses are. Returns how many enemies live, as DifficultyRules.Most counts them.
        int Bosses()
        {
            bosses.Clear();
            int alive = 0, home = 0;
            IReadOnlyList<RangedEnemy> all = RangedEnemy.Active;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] == null || all[i].Health == null || all[i].Health.IsDead)
                    continue;
                if (all[i].AtHome)
                    home++;
                else
                    alive++;
                if (all[i].Definition != null && all[i].Definition.Rank == EnemyRank.Boss)
                    bosses.Add(all[i].transform.position);
            }
            return alive + Mathf.Min(home, rules.Indoors);
        }

        bool ClearOfBosses(RaidManager manager)
        {
            foreach (RaidPlayer player in manager.Players.All)
                if (player.Alive && !ArrivalPlan.ClearOf(player.Body.transform.position, bosses, ArrivalPlan.FromBoss))
                    return false;
            return true;
        }

        bool FindWayIn(out Vector3 at)
        {
            ways.Clear();
            foreach (Vector2 spawn in map.Spawns)
                ways.Add(new Vector3(spawn.x, 0f, spawn.y));
            foreach (ExtractionZone exit in exits)
                if (exit != null)
                    ways.Add(exit.transform.position);

            Camera view = Camera.main;
            while (ways.Count > 0)
            {
                int i = random.Next(ways.Count);
                Vector3 way = ways[i];
                ways.RemoveAt(i);
                if (!Floor(way, out at) || !ArrivalPlan.MayEnter(at, RaidPlayers.NearestTo(at), view != null && RangedEnemy.IsOnScreen(view, at + Vector3.up, 0.1f), bosses))
                    continue;
                return true;
            }
            at = default;
            return false;
        }

        // The start points are flat numbers; on a map with storeys the ground there may lie higher.
        static bool Floor(Vector3 point, out Vector3 floor)
        {
            for (int storey = 0; storey <= (Storeys.Active ? Storeys.MaxFloor : 0); storey++)
                if (NavMesh.SamplePosition(point + Vector3.up * (storey * Storeys.Height), out NavMeshHit hit, 3f, NavMesh.AllAreas))
                {
                    floor = hit.position;
                    return true;
                }
            floor = point;
            return false;
        }

        int Come(int size, Vector3 at)
        {
            Vector3[] round = Round(at);
            if (round.Length < 2)
                return 0;
            Vector3 way = round[0] - at;
            way.y = 0f;
            Quaternion look = way.sqrMagnitude > 0.01f ? Quaternion.LookRotation(way) : Quaternion.identity;
            var group = new List<RangedEnemy>();
            var kinds = new List<string>();
            float difficulty = rules.Danger + EnemyTiers.Escalation(RaidEscalation.Elapsed / 60f) + RaidThreat.Current.Elite;
            for (int i = 0; i < size; i++)
            {
                Vector3 point = at + look * Vector3.right * ((i - (size - 1) * 0.5f) * Spread);
                if (NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                    point = hit.position;
                (string prefab, EnemyTier tier) = RaidEscalation.PickReinforcement(map.Id, difficulty, random);
                // one specialist a group at most
                if (kinds.Count == 0 && random.NextDouble() < rules.Specialists)
                    prefab = EnemyRoster.PickSpecialist(difficulty, kinds, random) ?? prefab;
                RangedEnemy enemy = EnemyRoster.Spawn(prefab, tier, point + Vector3.up * Storeys.CentreHeight, look)
                    ?? EnemyRoster.Spawn(EnemyRoster.Raider, tier, point + Vector3.up * Storeys.CentreHeight, look);
                if (enemy == null)
                    continue;
                kinds.Add(prefab);
                enemy.name = prefab + " (Arrival)";
                // far away from the player, but on their way (EnemySleep)
                enemy.StaysAwake = true;
                group.Add(enemy);
            }
            if (group.Count == 0)
                return 0;

            var squad = new GameObject("Squad (Arrival)");
            SceneManager.MoveGameObjectToScene(squad, gameObject.scene);
            squad.transform.position = at;
            squad.AddComponent<RoamingSquad>();
            squad.AddComponent<SquadBrain>().Setup(SquadRoutine.Patrol, round, group.ToArray());
            Debug.Log($"[Arrivals] {map.Id}: {group.Count} at {at}, {RaidEscalation.Elapsed:0} s");
            return group.Count;
        }

        // A round from place to place: other raiders' camps and posts, and crates. Rolled, the player plays no part in it. Only
        // places they get to, and never by the boss.
        Vector3[] Round(Vector3 from)
        {
            var places = new List<Vector3>();
            foreach (SquadBrain squad in SquadBrain.All)
                places.Add(squad.Home);
            foreach (LootContainer crate in LootContainer.Active)
                if (crate != null && !crate.IsCorpse)
                    places.Add(crate.transform.position);

            var round = new List<Vector3>();
            Vector3 last = from;
            for (int tries = 0; tries < Tries && round.Count < ArrivalPlan.Places && places.Count > 0; tries++)
            {
                int i = random.Next(places.Count);
                Vector3 place = places[i];
                places.RemoveAt(i);
                float far = ArrivalPlan.Flat(place, last);
                if (far < ArrivalPlan.NextMin || far > ArrivalPlan.NextMax * (round.Count == 0 ? 1.6f : 1f) || !ArrivalPlan.ClearOf(place, round, ArrivalPlan.NextMin) || !ArrivalPlan.ClearOf(place, bosses, ArrivalPlan.FromBoss))
                    continue;
                if (NavMesh.SamplePosition(place, out NavMeshHit hit, 2.5f, NavMesh.AllAreas) && Walkable(last, hit.position))
                {
                    round.Add(hit.position);
                    last = hit.position;
                }
            }
            return round.ToArray();
        }

        bool Walkable(Vector3 from, Vector3 to)
        {
            if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                return false;
            Vector3[] corners = path.corners;
            for (int i = 1; i < corners.Length; i++)
            {
                if (ArrivalPlan.Dangerous(map.Id, corners[i - 1], corners[i]))
                    return false;
                for (int b = 0; b < bosses.Count; b++)
                    if (ArrivalPlan.Flat(corners[i], bosses[b]) < ArrivalPlan.FromBoss * 0.6f)
                        return false;
            }
            return true;
        }
    }
}
