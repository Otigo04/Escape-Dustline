using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // The shift change: six seconds of siren, then two squads of three leave the social block, walk along the hall street
    // to the foundry and stay there. Their locker room is left open with a weapon case in it.
    public sealed class SirenSquads : MonoBehaviour
    {
        public const float SirenSeconds = 6f;
        // the end of the locker room, between the two rows of lockers
        public static readonly Vector3 CasePoint = new Vector3(26f, 0f, -20.4f);

        static readonly string[] First = { EnemyRoster.Riveter, EnemyRoster.Ripper, EnemyRoster.Welder };
        static readonly string[] Second = { EnemyRoster.Riveter, EnemyRoster.Loader, EnemyRoster.Electrician };

        // both leave by the north door; one goes round by the crane street, the other by the middle way
        public static readonly Vector3[] EastWay =
        {
            new Vector3(40f, 0f, 0f), new Vector3(74f, 0f, 1f), new Vector3(74f, 0f, 60f), new Vector3(66f, 0f, 64f), new Vector3(66f, 0f, 73f)
        };

        public static readonly Vector3[] WestWay =
        {
            new Vector3(20f, 0f, 0f), new Vector3(10f, 0f, 1f), new Vector3(10f, 0f, 60f), new Vector3(34f, 0f, 63f), new Vector3(34f, 0f, 73f)
        };

        sealed class March
        {
            public SquadBrain Brain;
            public Vector3 End;
        }

        readonly List<March> marches = new List<March>();
        float spawnAt = float.PositiveInfinity;
        float nextWail, nextCheck;
        System.Action spawned;

        public bool Running => !float.IsPositiveInfinity(spawnAt) || marches.Count > 0;

        public void Run(System.Action onSpawned)
        {
            spawnAt = Time.time + SirenSeconds;
            nextWail = Time.time;
            spawned = onSpawned;
        }

        void Update()
        {
            if (!float.IsPositiveInfinity(spawnAt))
            {
                if (Time.time >= nextWail)
                {
                    nextWail = Time.time + 2f;
                    Audio.Sfx.PlayFlat("shift_siren", 0.8f);
                }
                if (Time.time < spawnAt)
                    return;
                spawnAt = float.PositiveInfinity;
                Send(First, new Vector3(33f, 0f, -5.2f), EastWay);
                Send(Second, new Vector3(27f, 0f, -5.2f), WestWay);
                spawned?.Invoke();
                spawned = null;
            }

            if (marches.Count > 0 && Time.time >= nextCheck)
            {
                nextCheck = Time.time + 1f;
                CheckArrivals();
            }
        }

        void Send(string[] prefabs, Vector3 at, Vector3[] way)
        {
            SquadBrain brain = EventSquads.Spawn("Squad (Shift Change)", prefabs, at, 0.6f, SquadRoutine.Patrol, way);
            if (brain != null)
                marches.Add(new March { Brain = brain, End = way[way.Length - 1] });
        }

        // A patrol would walk its round again: whoever is there stays and guards the foundry's south gates.
        void CheckArrivals()
        {
            for (int i = marches.Count - 1; i >= 0; i--)
            {
                March march = marches[i];
                bool alive = false, there = false;
                if (march.Brain != null)
                    foreach (RangedEnemy member in march.Brain.Members)
                    {
                        if (member == null || member.Health == null || member.Health.IsDead)
                            continue;
                        alive = true;
                        Vector3 d = member.transform.position - march.End;
                        d.y = 0f;
                        there |= d.sqrMagnitude < 16f && (member.Mind == null || member.Mind.State == MindState.Routine);
                    }
                if (alive && !there)
                    continue;
                if (there)
                {
                    int count = march.Brain.Members.Count;
                    for (int m = 0; m < count; m++)
                    {
                        RangedEnemy member = march.Brain.Members[m];
                        if (member != null && member.Health != null && !member.Health.IsDead && (member.Mind == null || member.Mind.State == MindState.Routine))
                            member.JoinSquad(new EnemyMind(march.End + SquadBrain.SpreadAround(m, count), SquadRoutine.Guard, null));
                    }
                }
                marches.RemoveAt(i);
            }
        }
    }

    // Enemies that an event brings along: spawned from the roster on the NavMesh, with a squad brain of their own.
    public static class EventSquads
    {
        const float Spread = 1.6f;
        // the middle of a body above its feet, a little more for the big ones
        const float BodyMiddle = 1.15f;

        // Returns null when not a single enemy could be made; the event goes on without them.
        public static SquadBrain Spawn(string name, string[] prefabs, Vector3 at, float difficulty, SquadRoutine routine, Vector3[] way)
        {
            var random = new System.Random(System.Environment.TickCount ^ name.GetHashCode());
            var squad = new List<RangedEnemy>(prefabs.Length);
            for (int i = 0; i < prefabs.Length; i++)
            {
                Vector3 point = at + Vector3.right * ((i - (prefabs.Length - 1) * 0.5f) * Spread);
                if (NavMesh.SamplePosition(point, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
                    point = hit.position;
                point.y += BodyMiddle;

                EnemyTier tier = EnemyTiers.Roll(difficulty, random);
                RangedEnemy enemy = EnemyRoster.Spawn(prefabs[i], tier, point, Quaternion.identity);
                // the new types are not built yet: a plain raider takes the place
                if (enemy == null)
                    enemy = EnemyRoster.Spawn(EnemyRoster.Raider, tier, point, Quaternion.identity);
                if (enemy != null)
                    squad.Add(enemy);
            }
            if (squad.Count == 0)
                return null;

            var brain = new GameObject(name).AddComponent<SquadBrain>();
            brain.transform.position = at;
            brain.Setup(routine, way, squad.ToArray());
            return brain;
        }
    }
}
