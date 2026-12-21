using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Enemies
{
    // One squad of enemies: gives every member its mind (routine at its post, or the squad's round), and four times a
    // second checks whether the squad has to go looking: a member in a fight calls the others to the player, a noise one of
    // them heard calls them to the noise. Members that see the player fight on their own. Set up by the map builders.
    public class SquadBrain : MonoBehaviour
    {
        const float CheckSeconds = 0.25f;
        const float FormationSpacing = 1.4f;

        [SerializeField] SquadRoutine routine = SquadRoutine.Guard;
        [SerializeField] Vector3[] waypoints = new Vector3[0];
        [SerializeField] RangedEnemy[] members = new RangedEnemy[0];

        readonly List<SquadAlarm.Member> snapshot = new List<SquadAlarm.Member>();
        float nextCheck;
        float lastCheck;

        public SquadRoutine Routine => routine;
        public IReadOnlyList<Vector3> Waypoints => waypoints;
        public IReadOnlyList<RangedEnemy> Members => members;

        public void Setup(SquadRoutine squadRoutine, Vector3[] route, RangedEnemy[] squad)
        {
            routine = squadRoutine;
            waypoints = route ?? new Vector3[0];
            members = squad ?? new RangedEnemy[0];
        }

        // One more member (night raids). Only before Start: Start gives every member its mind.
        public void AddMember(RangedEnemy enemy)
        {
            if (enemy == null)
                return;
            System.Array.Resize(ref members, members.Length + 1);
            members[members.Length - 1] = enemy;
        }

        void Start()
        {
            for (int i = 0; i < members.Length; i++)
            {
                RangedEnemy member = members[i];
                if (member == null)
                    continue;

                // a round is walked side by side, not in one file
                Vector3[] route = null;
                if (routine == SquadRoutine.Patrol && waypoints.Length > 0)
                {
                    Vector3 offset = new Vector3((i - (members.Length - 1) * 0.5f) * FormationSpacing, 0f, 0f);
                    route = new Vector3[waypoints.Length];
                    for (int w = 0; w < waypoints.Length; w++)
                        route[w] = waypoints[w] + offset;
                }

                member.JoinSquad(new EnemyMind(member.transform.position, routine, route));
            }

            lastCheck = Time.time;
        }

        // A point on a small ring around the alarm, one per member.
        public static Vector3 SpreadAround(int index, int count)
        {
            if (count <= 1)
                return Vector3.zero;
            float angle = index * Mathf.PI * 2f / count;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 1.8f;
        }

        void Update()
        {
            if (Time.time < nextCheck)
                return;
            nextCheck = Time.time + CheckSeconds;

            snapshot.Clear();
            foreach (RangedEnemy member in members)
            {
                if (member == null || member.Mind == null || member.Health == null || member.Health.IsDead)
                    continue;
                snapshot.Add(new SquadAlarm.Member { State = member.Mind.State, Position = member.transform.position, LastKnown = member.Mind.LastKnown });
            }

            if (SquadAlarm.Decide(snapshot, lastCheck, out Vector3 at))
            {
                // everyone gets their own spot around it, so they spread out instead of jamming on one point
                for (int i = 0; i < members.Length; i++)
                {
                    RangedEnemy member = members[i];
                    if (member != null && member.Mind != null && member.Mind.State != MindState.Engaged && !member.Health.IsDead)
                        member.Mind.Alarm(at + SpreadAround(i, members.Length));
                }
            }

            lastCheck = Time.time;
        }
    }
}
