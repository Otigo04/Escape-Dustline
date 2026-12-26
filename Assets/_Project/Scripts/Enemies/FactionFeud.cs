using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Raid;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Enemies
{
    // Starts a fight between scavengers and raiders now and then, so the map feels alive and the player can come across
    // a battle and join in: an idle squad walks over to a hostile idle squad nearby (FeudPlanner), and once they see
    // each other they fight on their own (RangedEnemy shoots the other faction, the shots call more squads over).
    // One feud at a time, checked every few seconds. Creates itself on the raid maps, not in the tutorial or the arena.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class FactionFeud : MonoBehaviour
    {
        const float CheckEvery = 5f;
        const float FirstMin = 30f, FirstMax = 60f;
        const float GapMin = 75f, GapMax = 130f;
        // a feud that never met (blocked way, squads wiped out) stops counting after this
        const float FeudTimeout = 70f;

        readonly List<FeudPlanner.Squad> info = new List<FeudPlanner.Squad>();
        readonly List<SquadBrain> squads = new List<SquadBrain>();
        readonly List<Vector3> players = new List<Vector3>();
        float nextCheck;
        float nextFeud;
        float feudEnds;
        System.Random random;

        public int Started { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Create(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Create(scene);

        // Not in Old Tungelheim, at Checkpoint Zero, at Rust Harbor or in Hollow Mine: whoever sits in his house, his section of the wall or his
        // ship stays in it, so it is quiet there once it is cleared.
        public static bool AllowedOn(RaidMap map) => map == null || map.Id != OldTownPlan.MapId && map.Id != CheckpointPlan.MapId && map.Id != HarborPlan.MapId && map.Id != MinePlan.MapId;

        static void Create(Scene scene)
        {
            // no wars around a beginner either (BeginnerValeria)
            if (Coop.CoopSession.InRaid && !Coop.CoopSession.IsHost || !EnemyFactions.ActiveIn(scene.name) || BeginnerValeria.ActiveIn(scene.name) || !AllowedOn(RaidMaps.ForScene(scene.name)))
                return;
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<FactionFeud>() != null)
                return;
            var go = new GameObject("Faction Feud");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<FactionFeud>();
        }

        void Start()
        {
            random = RaidDice.Of(gameObject.scene, "feud");
            nextFeud = Time.time + Range(FirstMin, FirstMax);
        }

        float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);

        void Update()
        {
            if (Time.time < nextCheck)
                return;
            nextCheck = Time.time + CheckEvery;
            if (Time.time < nextFeud || Time.time < feudEnds)
                return;

            RaidManager manager = RaidManager.Instance;
            if (manager == null || manager.Player == null || manager.State != RaidState.Running)
                return;

            squads.Clear();
            info.Clear();
            foreach (SquadBrain squad in SquadBrain.All)
            {
                if (squad == null || squad.Stays || squad.Faction == Faction.None)
                    continue;
                int alive = squad.Alive(out bool idle);
                squads.Add(squad);
                info.Add(new FeudPlanner.Squad { Faction = squad.Faction, Position = squad.Home, Alive = alive, Idle = idle });
            }

            players.Clear();
            foreach (RaidPlayer player in manager.Players.All)
                if (player.Alive)
                    players.Add(player.Body.transform.position);
            if (!FeudPlanner.Pick(info, players, out int attacker, out int defender))
            {
                nextFeud = Time.time + 15f;
                return;
            }

            squads[attacker].SendTo(squads[defender].Home);
            Started++;
            feudEnds = Time.time + FeudTimeout;
            nextFeud = feudEnds + Range(GapMin, GapMax) - FeudTimeout;
        }
    }
}
