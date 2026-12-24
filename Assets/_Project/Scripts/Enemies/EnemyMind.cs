using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    public enum MindState { Routine, Alerted, Engaged, Search, Return }

    // What an enemy does at its post: stand guard, sit by the fire, or walk a round.
    public enum SquadRoutine { Guard, Camp, Patrol }

    // What the enemy noticed this frame. Filled by RangedEnemy.
    public struct MindSense
    {
        public float Time;
        public Vector3 Position;
        // height of the feet on a map with storeys, 0 on flat maps
        public float Feet;
        // the player is in the picture, close enough and not behind a wall
        public bool SeesPlayer;
        public Vector3 PlayerPosition;
        // took damage since the last frame (PlayerPosition then is where the shot came from)
        public bool WasHit;
        // wanted to walk but has not moved for a while (squad mates, a car in the way): counts as arrived
        public bool Blocked;
    }

    // The decisions of an enemy that belongs to a squad, as plain C#: routine at the post, alarm from noise or the squad,
    // the fight, the search where the player was last seen, the way back. RangedEnemy reads State and Destination and
    // does the walking, aiming and shooting itself.
    public sealed class EnemyMind
    {
        // seconds without seeing the player before the fight turns into a search
        public const float LoseAfter = 4f;
        public const float SearchSeconds = 8f;
        public const float PatrolPause = 2f;
        public const float ArriveDistance = 1.2f;
        // an alarm spot only has to be roughly reached, the squad spreads out around it
        public const float AlarmReach = 2.5f;

        // where a guard stands; moves to where it got stuck on the way back, so it does not push forever
        Vector3 post;
        readonly SquadRoutine routine;
        readonly Vector3[] waypoints;

        int waypoint;
        bool waiting;
        float waitUntil;
        float lastSeen;
        float searchUntil;
        bool alarmPending;
        Vector3 alarmAt;
        // a dead comrade: first go to him, then have a look further on (Investigate)
        bool leadPending, further;
        Vector3 leadAt, furtherAt;
        float leadSeconds, warySeconds, waryUntil = float.NegativeInfinity;

        public EnemyMind(Vector3 post, SquadRoutine routine, Vector3[] waypoints)
        {
            this.post = post;
            this.waypoints = waypoints != null && waypoints.Length > 0 ? waypoints : null;
            this.routine = this.waypoints == null && routine == SquadRoutine.Patrol ? SquadRoutine.Guard : routine;
            State = MindState.Routine;
        }

        public MindState State { get; private set; }
        public SquadRoutine Routine => routine;
        public bool HasDestination { get; private set; }
        public Vector3 Destination { get; private set; }
        public Vector3 LastKnown { get; private set; }
        // going about its routine, no alarm waiting (EnemySleep)
        public bool IsIdle => State == MindState.Routine && !alarmPending && !leadPending;
        // on the way to a body or searching around it: slowly, with the gun up
        public bool Careful { get; private set; }
        // nothing more urgent to do than to look at a body
        public bool CanInvestigate => State == MindState.Routine || State == MindState.Return;
        // back at the routine after a body was found, but on guard for a while
        public bool IsWary(float now) => now < waryUntil;

        // Noise heard or a squad mate in a fight: go and look. Taken into account on the next Tick.
        public void Alarm(Vector3 position)
        {
            alarmPending = true;
            alarmAt = position;
        }

        // A dead comrade lies there: go and look around for so many seconds, then the same at a second place, then back to the
        // routine, wary for a while. A noise, a mate's fight or the player come first and end it.
        public void Investigate(Vector3 position, Vector3? thenAt, float seconds, float wary)
        {
            leadPending = true;
            leadAt = position;
            further = thenAt.HasValue;
            furtherAt = thenAt ?? position;
            leadSeconds = seconds;
            warySeconds = wary;
        }

        void ForgetLead() => leadPending = further = Careful = false;

        public void Tick(MindSense s)
        {
            if (s.SeesPlayer || s.WasHit)
            {
                ForgetLead();
                if (State != MindState.Engaged)
                    State = MindState.Engaged;
                lastSeen = s.Time;
                LastKnown = s.PlayerPosition;
            }

            bool alarm = alarmPending;
            alarmPending = false;
            if (alarm && State != MindState.Engaged)
            {
                ForgetLead();
                State = MindState.Alerted;
                LastKnown = alarmAt;
            }
            else if (leadPending)
            {
                leadPending = false;
                if (CanInvestigate)
                {
                    State = MindState.Alerted;
                    Careful = true;
                    LastKnown = leadAt;
                }
            }

            switch (State)
            {
                case MindState.Engaged:
                    if (s.Time - lastSeen > LoseAfter)
                    {
                        State = MindState.Search;
                        searchUntil = s.Time + SearchSeconds;
                        Go(LastKnown);
                    }
                    else
                    {
                        Go(LastKnown);
                    }

                    break;

                case MindState.Alerted:
                    if (s.Blocked || Arrived(s, LastKnown, AlarmReach))
                    {
                        State = MindState.Search;
                        searchUntil = s.Time + (Careful ? leadSeconds : SearchSeconds);
                        Stand();
                    }
                    else
                    {
                        Go(LastKnown);
                    }

                    break;

                case MindState.Search:
                    if (s.Time >= searchUntil && Careful && further)
                    {
                        further = false;
                        State = MindState.Alerted;
                        LastKnown = furtherAt;
                        Go(LastKnown);
                    }
                    else if (s.Time >= searchUntil)
                    {
                        if (Careful)
                            waryUntil = s.Time + warySeconds;
                        Careful = false;
                        State = MindState.Return;
                        Go(HomeFrom(s.Position));
                    }
                    else if (HasDestination && (s.Blocked || Arrived(s, Destination, AlarmReach)))
                    {
                        // there: look around
                        Stand();
                    }

                    break;

                case MindState.Return:
                    if (s.Blocked || Arrived(s, Destination))
                    {
                        State = MindState.Routine;
                        waiting = false;
                        RoutineStep(s);
                    }
                    else
                    {
                        Go(Destination);
                    }

                    break;

                default:
                    RoutineStep(s);
                    break;
            }
        }

        void RoutineStep(MindSense s)
        {
            if (routine != SquadRoutine.Patrol)
            {
                if (s.Blocked)
                    post = s.Position;
                if (Arrived(s, post))
                    Stand();
                else
                    Go(post);
                return;
            }

            if (waiting)
            {
                if (s.Time < waitUntil)
                {
                    Stand();
                    return;
                }

                waiting = false;
                waypoint = (waypoint + 1) % waypoints.Length;
            }

            if (s.Blocked || Arrived(s, waypoints[waypoint]))
            {
                waiting = true;
                waitUntil = s.Time + PatrolPause;
                Stand();
            }
            else
            {
                Go(waypoints[waypoint]);
            }
        }

        // the post, or for a patrol the waypoint closest to where the enemy is now
        Vector3 HomeFrom(Vector3 position)
        {
            if (routine != SquadRoutine.Patrol)
                return post;

            int best = 0;
            for (int i = 1; i < waypoints.Length; i++)
                if (Flat(waypoints[i] - position).sqrMagnitude < Flat(waypoints[best] - position).sqrMagnitude)
                    best = i;
            waypoint = best;
            return waypoints[best];
        }

        void Go(Vector3 target)
        {
            HasDestination = true;
            Destination = target;
        }

        void Stand() => HasDestination = false;

        // below or above the target is not there yet
        static bool Arrived(in MindSense s, Vector3 target, float reach = ArriveDistance) =>
            Flat(target - s.Position).sqrMagnitude <= reach * reach && Storeys.Same(s.Feet, target.y);

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
