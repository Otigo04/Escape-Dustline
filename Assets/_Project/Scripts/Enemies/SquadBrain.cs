using System.Collections.Generic;
using Dustline.Combat;
using Dustline.World;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Enemies
{
    // One squad of enemies: gives every member its mind (routine at its post, or the squad's round), and four times a
    // second checks whether the squad has to go looking: a member in a fight calls the others to the player, a noise one of
    // them heard calls them to the noise. Members that see the player fight on their own. Set up by the map builders.
    // In a fight with the player, once a second it plays a simple tactic: part of the squad keeps shooting, the rest goes
    // round to the player's side (FlankPlanner). On the raid maps the squad has a side, scavengers or raiders
    // (EnemyFactions), and shouts when a mate falls (Barks). Works for any number of squads and members.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class SquadBrain : MonoBehaviour
    {
        const float CheckSeconds = 0.25f;
        const float TacticsSeconds = 1f;
        const float FormationSpacing = 1.4f;

        static readonly List<SquadBrain> all = new List<SquadBrain>();

        [SerializeField] SquadRoutine routine = SquadRoutine.Guard;
        [SerializeField] Vector3[] waypoints = new Vector3[0];
        [SerializeField] RangedEnemy[] members = new RangedEnemy[0];

        readonly List<SquadAlarm.Member> snapshot = new List<SquadAlarm.Member>();
        readonly List<RangedEnemy> fighting = new List<RangedEnemy>();
        readonly List<RangedEnemy> flankers = new List<RangedEnemy>();
        readonly List<EnemyRank> ranks = new List<EnemyRank>();
        bool[] seenDead = new bool[0];
        float nextCheck;
        float lastCheck;
        float nextTactics;
        float nextPlan;
        Vector3 home;

        public SquadRoutine Routine => routine;
        public IReadOnlyList<Vector3> Waypoints => waypoints;
        public IReadOnlyList<RangedEnemy> Members => members;
        public Faction Faction { get; private set; }
        // where the squad was at the start (its post or first waypoint): where a rival squad comes looking for it
        public Vector3 Home => home;
        // lives where it stands (a house, a stronghold): nobody sends it to war or to somebody else's alarm
        public bool Stays { get; set; }
        // from how much of the distance the squad hears noises: less in a house or beside loud music
        public float Hearing { get; set; } = 1f;
        public static IReadOnlyList<SquadBrain> All => all;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            all.Clear();
            path = null;
        }

        void OnEnable() => all.Add(this);

        void OnDisable() => all.Remove(this);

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

            // the squad's side: what most of its members are (a night raid's extra raider does not turn a scavenger squad)
            ranks.Clear();
            Vector3 centre = Vector3.zero;
            int counted = 0;
            foreach (RangedEnemy member in members)
            {
                if (member == null || member.Definition == null)
                    continue;
                ranks.Add(member.Definition.Rank);
                centre += member.transform.position;
                counted++;
            }
            home = counted > 0 ? centre / counted : transform.position;
            Faction = EnemyFactions.ActiveIn(gameObject.scene.name) ? EnemyFactions.OfSquad(ranks) : Faction.None;
            if (Faction != Faction.None)
                foreach (RangedEnemy member in members)
                    if (member != null)
                        member.SetFaction(Faction);

            seenDead = new bool[members.Length];
            lastCheck = Time.time;
            nextPlan = Time.time + 2f;
        }

        // A point on a small ring around the alarm, one per member.
        public static Vector3 SpreadAround(int index, int count)
        {
            if (count <= 1)
                return Vector3.zero;
            float angle = index * Mathf.PI * 2f / count;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 1.8f;
        }

        // The spot of one member around an alarm. On an upper floor only where there is floor, else the alarm itself.
        static Vector3 SpotAround(Vector3 at, int index, int count)
        {
            Vector3 spot = at + SpreadAround(index, count);
            if (!Storeys.Active)
                return spot;
            return Storeys.Sample(spot, at.y, Storeys.CentreHeight + 0.4f, out Vector3 floor) ? floor : at;
        }

        // Members alive, and whether all of them are going about their routine (nobody fighting, alarmed or searching).
        public int Alive(out bool idle)
        {
            int alive = 0;
            idle = true;
            foreach (RangedEnemy member in members)
            {
                if (member == null || member.Health == null || member.Health.IsDead)
                    continue;
                alive++;
                if (member.Mind != null && member.Mind.State != MindState.Routine && member.Mind.State != MindState.Return)
                    idle = false;
            }
            return alive;
        }

        // Sends every member that is not fighting to look at this spot (a rival squad, FactionFeud).
        public void SendTo(Vector3 at)
        {
            for (int i = 0; i < members.Length; i++)
            {
                RangedEnemy member = members[i];
                if (member != null && member.Mind != null && member.Mind.State != MindState.Engaged && !member.Health.IsDead)
                    member.Mind.Alarm(SpotAround(at, i, members.Length));
            }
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

            if (SquadAlarm.Decide(snapshot, lastCheck, out Vector3 at, Hearing))
            {
                // everyone gets their own spot around it, so they spread out instead of jamming on one point
                for (int i = 0; i < members.Length; i++)
                {
                    RangedEnemy member = members[i];
                    if (member != null && member.Mind != null && member.Mind.State != MindState.Engaged && !member.Health.IsDead)
                        member.Mind.Alarm(SpotAround(at, i, members.Length));
                }
            }

            lastCheck = Time.time;
            CheckFallen();
            if (Time.time >= nextTactics)
            {
                nextTactics = Time.time + TacticsSeconds;
                Tactics();
            }
        }

        // A mate that just fell: the nearest one still standing shouts it.
        void CheckFallen()
        {
            for (int i = 0; i < members.Length && i < seenDead.Length; i++)
            {
                RangedEnemy member = members[i];
                if (seenDead[i] || member == null || member.Health == null || !member.Health.IsDead)
                    continue;
                seenDead[i] = true;

                RangedEnemy nearest = null;
                float best = 15f * 15f;
                foreach (RangedEnemy other in members)
                {
                    if (other == null || other == member || other.Health == null || other.Health.IsDead)
                        continue;
                    float sqr = (other.transform.position - member.transform.position).sqrMagnitude;
                    if (sqr < best)
                    {
                        best = sqr;
                        nearest = other;
                    }
                }
                if (nearest != null)
                    Barks.Say(nearest, BarkKind.ManDown);
            }
        }

        // Suppress and flank: with two or more members fighting the player, the best fit go round his side, the others
        // keep shooting. Needs a NavMesh (the flank point must be reachable); without one the squad fights as before.
        void Tactics()
        {
            fighting.Clear();
            Health player = null;
            Vector3 centre = Vector3.zero;
            foreach (RangedEnemy member in members)
            {
                if (member == null || member.Health == null || member.Health.IsDead || member.Mind == null)
                    continue;
                if (member.Mind.State != MindState.Engaged || !member.TargetIsPlayer || member.Target == null)
                    continue;
                // no flanking from another storey
                if (!Storeys.SameFeet(member.transform, member.Target.transform))
                    continue;
                fighting.Add(member);
                centre += member.transform.position;
                player = member.Target;
            }

            int flankCount = FlankPlanner.FlankerCount(fighting.Count);
            if (flankCount == 0 || player == null || Time.time < nextPlan)
                return;
            centre /= fighting.Count;
            Vector3 at = player.transform.position;

            // the best fit go round; the rest stay
            flankers.Clear();
            for (int n = 0; n < flankCount; n++)
            {
                RangedEnemy pick = null;
                float bestScore = 0f;
                foreach (RangedEnemy member in fighting)
                {
                    EnemyDefinition d = member.Definition;
                    if (flankers.Contains(member) || d == null || member.IsReloading || !FlankPlanner.CanFlank(d.Role, d.Rank))
                        continue;
                    float score = FlankPlanner.Suitability(d.Role, d.FlankChance);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        pick = member;
                    }
                }
                if (pick != null)
                    flankers.Add(pick);
            }

            nextPlan = Time.time + 4f;
            if (flankers.Count == 0)
                return;

            int sent = 0;
            for (int i = 0; i < flankers.Count; i++)
            {
                RangedEnemy flanker = flankers[i];
                // two flankers take both sides
                int side = i == 0 ? FlankPlanner.PickSide(at, centre, flanker.transform.position) : -FlankPlanner.PickSide(at, centre, flankers[0].transform.position);
                if (TryFlankPoint(at, centre, side, out Vector3 point) || TryFlankPoint(at, centre, -side, out point))
                {
                    flanker.OrderFlank(point, FlankPlanner.FlankSeconds);
                    sent++;
                    if (sent == 1)
                        Barks.Say(flanker, BarkKind.CoverMe);
                }
            }

            if (sent == 0)
                return;

            bool called = false;
            foreach (RangedEnemy member in fighting)
            {
                if (member.HasFlankOrder)
                    continue;
                member.OrderSuppress(FlankPlanner.SuppressSeconds);
                if (!called)
                    called = Barks.Say(member, BarkKind.Flank) || Barks.Say(member, BarkKind.Suppress);
            }

            nextPlan = Time.time + FlankPlanner.PlanEvery;
        }

        // The flank point on the NavMesh, reachable from where the squad stands.
        static NavMeshPath path;

        static bool TryFlankPoint(Vector3 player, Vector3 centre, int side, out Vector3 point)
        {
            point = FlankPlanner.FlankPoint(player, centre, side);
            if (!Storeys.Sample(point, Storeys.FeetOf(point), 2.5f, out Vector3 spot))
                return false;
            if (!Storeys.Sample(centre, Storeys.FeetOf(centre), 3f, out Vector3 from))
                return false;
            path ??= new NavMeshPath();
            if (!NavMesh.CalculatePath(from, spot, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                return false;
            point = spot;
            return true;
        }
    }
}
