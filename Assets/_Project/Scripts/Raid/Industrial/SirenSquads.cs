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
        const float Reached = 5f;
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
            public Vector3[] Way;
            public int Step;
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
                Lead();
            }
        }

        void Send(string[] prefabs, Vector3 at, Vector3[] way)
        {
            SquadBrain brain = EventSquads.Spawn("Squad (Shift Change)", prefabs, at, 0.6f, SquadRoutine.Guard, null);
            if (brain != null)
                marches.Add(new March { Brain = brain, Way = way });
        }

        // Leads the squads from point to point. An order and not a patrol: patrols far from the player sleep (EnemySleep),
        // and they would walk back again. Whoever meets the player fights and catches up later.
        void Lead()
        {
            for (int i = marches.Count - 1; i >= 0; i--)
            {
                March march = marches[i];
                IReadOnlyList<RangedEnemy> members = march.Brain != null ? march.Brain.Members : null;
                bool alive = false, there = false;
                for (int m = 0; members != null && m < members.Count; m++)
                {
                    if (!Walks(members[m]))
                        continue;
                    alive = true;
                    Vector3 d = members[m].transform.position - march.Way[march.Step];
                    d.y = 0f;
                    there |= d.sqrMagnitude < Reached * Reached;
                }
                if (!alive)
                {
                    marches.RemoveAt(i);
                    continue;
                }

                bool last = march.Step == march.Way.Length - 1;
                if (there && last)
                {
                    // here they stay and guard the foundry's south gates
                    for (int m = 0; m < members.Count; m++)
                        if (Walks(members[m]) && members[m].Mind.State != MindState.Engaged)
                            members[m].JoinSquad(new EnemyMind(march.Way[march.Step] + SquadBrain.SpreadAround(m, members.Count), SquadRoutine.Guard, null));
                    marches.RemoveAt(i);
                    continue;
                }

                if (there)
                    march.Step++;
                for (int m = 0; m < members.Count; m++)
                    if (Walks(members[m]) && (there || members[m].Mind.State != MindState.Alerted) && members[m].Mind.State != MindState.Engaged)
                        members[m].Mind.Alarm(march.Way[march.Step] + SquadBrain.SpreadAround(m, members.Count));
            }
        }

        static bool Walks(RangedEnemy member) => member != null && member.Mind != null && member.Health != null && !member.Health.IsDead;
    }

    // Enemies that an event brings along: spawned from the roster on the NavMesh, with a squad brain of their own. They take
    // the place of others far away (EnemyRange.MakeRoom), so an event never makes the map fuller.
    public static class EventSquads
    {
        const float Spread = 1.6f;
        // the middle of a body above its feet, a little more for the big ones
        const float BodyMiddle = 1.15f;

        // The place itself, or the closest one around it that is not in the picture and has a way there: nobody appears out of
        // thin air in front of the player. The place itself when there is none.
        public static Vector3 OutOfSight(Vector3 at)
        {
            Camera view = Camera.main;
            if (view == null || !Seen(view, at))
                return at;
            var way = new NavMeshPath();
            for (float far = 8f; far <= 40f; far += 4f)
                for (int i = 0; i < 12; i++)
                {
                    Vector3 wish = at + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * far;
                    if (!NavMesh.SamplePosition(wish, out NavMeshHit hit, 2f, NavMesh.AllAreas) || Seen(view, hit.position))
                        continue;
                    if (NavMesh.SamplePosition(at, out NavMeshHit goal, 2.5f, NavMesh.AllAreas)
                        && NavMesh.CalculatePath(hit.position, goal.position, NavMesh.AllAreas, way) && way.status == NavMeshPathStatus.PathComplete)
                        return hit.position;
                }
            return at;
        }

        // The feet or the head, and the squad stands some way to the left and right.
        static bool Seen(Camera view, Vector3 at)
        {
            const float Margin = -0.05f;
            for (int i = -1; i <= 1; i++)
                if (RangedEnemy.IsOnScreen(view, at + Vector3.right * (i * Spread), Margin) || RangedEnemy.IsOnScreen(view, at + new Vector3(i * Spread, 2f, 0f), Margin))
                    return true;
            return false;
        }

        // Returns null when nobody is left to come; the event goes on without them.
        public static SquadBrain Spawn(string name, string[] prefabs, Vector3 at, float difficulty, SquadRoutine routine, Vector3[] way)
        {
            var random = RaidDice.Of(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), name);
            int room = EnemyRange.MakeRoom(prefabs.Length);
            var squad = new List<RangedEnemy>(room);
            for (int i = 0; i < room; i++)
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
