using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Loot;
using Dustline.World;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // One wolf (or hound): the body that carries out the orders of its pack (WolfPackMind). It walks with a
    // CharacterController along the NavMesh, leaps, bites, leaves tracks and dies. Not a RangedEnemy on purpose: it counts
    // for no kill, quest or squad. Its middle is at the height of a person, so level bullets hit it.
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Health))]
    public sealed class Wolf : MonoBehaviour
    {
        // The wild side: hostile to scavengers and raiders alike. Not a member of the enum, which belongs to the squads.
        public const Faction Wild = (Faction)100;

        const float Acceleration = 16f;
        const float RepathSeconds = 0.4f, CornerReach = 0.6f, Snap = 3f;
        const float TrackEvery = 0.8f;
        const float Room = 1.25f;
        static readonly Color Warning = new Color(1f, 0.55f, 0.2f);

        [SerializeField] WolfKind kind;
        [SerializeField] WolfVisual visual;
        [SerializeField, Min(30f)] float turnSpeed = 420f;

        CharacterController controller;
        HitFlash flash;
        KnockbackReceiver knock;
        NavMeshPath path;
        readonly Vector3[] corners = new Vector3[24];
        int corner;
        float nextPath;
        Vector3 pathGoal;

        Vector3 velocity;
        float fall, sinceTrack;
        WolfState state;
        float stateSince = float.NegativeInfinity;
        Vector3 leapVelocity;
        bool bitten;

        public WolfKind Kind => kind;
        public Health Health { get; private set; }
        public CharacterController Controller => controller;
        public WolfVisual Visual => visual;
        public WolfState State => state;
        public bool IsHeld => knock != null && knock.IsStaggered;
        public Vector3 Ground => new Vector3(transform.position.x, Storeys.GroundAt(transform.position, 0f), transform.position.z);

        // who hurt it
        public event System.Action<Wolf, DamageInfo> Hurt;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            Health = GetComponent<Health>();
            flash = GetComponent<HitFlash>();
            if (flash != null)
                flash.KeepsDetail = true;
            Health.Configure(Team.Enemy, WolfRules.Health(kind));
            // the hounds belong to the raiders
            Health.Faction = kind == WolfKind.Hound ? Faction.Raider : Wild;
            // a wave of steps that does not match when several wake together
            nextPath = Random.Range(0f, RepathSeconds);
        }

        void OnEnable()
        {
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
        }

        void OnDisable()
        {
            Health.Damaged -= OnDamaged;
            Health.Died -= OnDied;
        }

        // Looks up the slow things, a few times a second.
        public void Notice()
        {
            if (knock == null)
                TryGetComponent(out knock);
        }

        // One frame of its order. prey: whom it may bite, null for none.
        public void Drive(in WolfOrder order, Wolf[] pack, Health prey, float now, float dt)
        {
            if (Health.IsDead)
                return;
            if (order.State != state || order.Since != stateSince)
                Begin(order, now);

            Vector3 wish = Vector3.zero;
            if (IsHeld)
                velocity = Vector3.zero;
            else if (state == WolfState.Leap)
            {
                velocity = wish = leapVelocity;
                Face(leapVelocity, dt * 2f);
                Bite(prey, Mathf.Clamp01((now - stateSince) / WolfRules.LeapSeconds));
            }
            else
            {
                if (order.Moves)
                    wish = Way(order.Goal, now) * order.Speed;
                velocity = Vector3.MoveTowards(velocity, wish, Acceleration * dt);
                if (velocity.sqrMagnitude > 0.2f && state != WolfState.Stalk)
                    Face(velocity, dt);
                else if (order.Looks)
                    Face(order.Look - transform.position, dt);
            }

            Vector3 before = transform.position;
            Vector3 step = velocity;
            if (!IsHeld && state != WolfState.Leap && state != WolfState.Crouch)
                step += Apart(pack);
            fall = controller.isGrounded ? Storeys.GroundPull(step) : fall + Physics.gravity.y * dt;
            controller.Move((step + Vector3.up * fall) * dt);

            // the paws follow the real way, not the wish: against a wall it does not run on the spot
            float moved = WolfRules.Flat(before, transform.position);
            float speed = dt > 0f ? Mathf.Min(moved / dt, velocity.magnitude + 0.6f) : 0f;
            Track(moved, speed);
            if (visual != null)
                visual.Tick(dt, speed < 0.12f ? 0f : speed, state, now - stateSince);
        }

        // After the animation.
        public void Watch(in WolfOrder order, float dt)
        {
            if (visual != null)
                visual.LookAt(order.Looks && !Health.IsDead && state != WolfState.Leap && !IsHeld, order.Look, dt);
        }

        void Begin(in WolfOrder order, float now)
        {
            state = order.State;
            stateSince = order.Since;
            switch (state)
            {
                case WolfState.Crouch:
                    velocity = Vector3.zero;
                    if (flash != null)
                        flash.Flash(Warning, WolfRules.CrouchSeconds);
                    Audio.Sfx.Play("wolf_growl", transform.position);
                    break;
                case WolfState.Leap:
                    bitten = false;
                    Vector3 from = transform.position, to = order.Goal;
                    // not through a wall and not off the walkable ground
                    if (NavMesh.SamplePosition(Ground, out NavMeshHit start, 1f, NavMesh.AllAreas)
                        && NavMesh.Raycast(start.position, new Vector3(to.x, start.position.y, to.z), out NavMeshHit edge, NavMesh.AllAreas))
                        to = edge.position;
                    leapVelocity = new Vector3(to.x - from.x, 0f, to.z - from.z) / WolfRules.LeapSeconds;
                    Audio.Sfx.Play("wolf_bite", transform.position);
                    break;
                case WolfState.Howl:
                    Audio.Sfx.Play("wolf_howl", transform.position);
                    break;
            }
        }

        // One chance per leap: whoever dodges at the moment of contact got away.
        void Bite(Health prey, float progress)
        {
            if (bitten || prey == null || prey.IsDead || !WolfRules.Bites(transform.position, prey.transform.position, progress))
                return;
            bitten = true;
            float damage = WolfRules.Damage(kind);
            Vector3 at = prey.transform.position;
            Faction side = Health.Faction;
            if (!AbilityFx.Hurt(prey, Ground, prey.Team == Team.Enemy ? damage * WolfRules.RaiderBite : damage, gameObject, side, 4f))
                return;
            Vector3 way = leapVelocity.sqrMagnitude > 0.01f ? leapVelocity.normalized : transform.forward;
            CombatFx.Impact(at + Vector3.up * 0.1f - way * 0.4f, -way, way, Team.Enemy, damage, prey, prey.IsDead);
        }

        // ----- ways -----

        Vector3 Way(Vector3 goal, float now)
        {
            if (now >= nextPath || (goal - pathGoal).sqrMagnitude > 9f)
            {
                nextPath = now + RepathSeconds;
                FindPath(goal);
            }
            Vector3 left = goal - transform.position;
            left.y = 0f;
            // there: no trembling around the spot
            if (left.sqrMagnitude < 0.09f)
                return Vector3.zero;
            return PathSteering.Steer(transform.position, corners, ref corner, CornerReach, goal, Storeys.Feet(transform));
        }

        // Without a NavMesh it runs straight.
        void FindPath(Vector3 goal)
        {
            pathGoal = goal;
            corner = corners.Length;
            float feet = Storeys.Feet(transform);
            if (!Storeys.Sample(transform.position, feet, Snap, out Vector3 a) || !Storeys.Sample(goal, feet, Snap, out Vector3 b))
                return;
            path ??= new NavMeshPath();
            if (!NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path) || path.status == NavMeshPathStatus.PathInvalid)
                return;
            int count = path.GetCornersNonAlloc(corners);
            if (count < 2)
                return;
            // the rest of the buffer holds an older path
            for (int i = count; i < corners.Length; i++)
                corners[i] = corners[count - 1];
            corner = 1;
        }

        // Keeps a little room to the others of the pack.
        Vector3 Apart(Wolf[] pack)
        {
            Vector3 push = Vector3.zero;
            for (int i = 0; i < pack.Length; i++)
            {
                Wolf other = pack[i];
                if (other == null || other == this || other.Health.IsDead)
                    continue;
                Vector3 away = transform.position - other.transform.position;
                away.y = 0f;
                float distance = away.magnitude;
                if (distance >= Room)
                    continue;
                away = distance > 0.02f ? away / distance : Quaternion.Euler(0f, i * 137f, 0f) * Vector3.forward;
                push += away * ((1f - distance / Room) * 3f);
            }
            return push;
        }

        void Face(Vector3 direction, float dt)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction, Vector3.up), turnSpeed * dt);
        }

        void Track(float moved, float speed)
        {
            // in the air there are no paws
            if (state == WolfState.Leap)
                return;
            sinceTrack += moved;
            if (sinceTrack < TrackEvery)
                return;
            sinceTrack = 0f;
            SnowTracks snow = SnowTracks.Current;
            if (snow != null)
                snow.Step(Ground, transform.eulerAngles.y, TrackKind.Wolf, speed > WolfRules.TrotSpeed * 1.3f ? 0.7f : 0.4f);
        }

        // ----- hurt, dead, gone -----

        void OnDamaged(Health source, DamageInfo info)
        {
            if (visual != null)
                visual.Flinch();
            Hurt?.Invoke(this, info);
        }

        void OnDied(Health source)
        {
            controller.enabled = false;
            Audio.Sfx.Play("wolf_yelp", transform.position);
            if (visual != null)
                visual.Die();
        }

        // Keeps the dead one falling; the pack no longer gives it orders.
        public void Lie(float dt)
        {
            if (visual != null)
                visual.Tick(dt, 0f, WolfState.Recover, 10f);
        }

        // The body can be searched like that of a raider.
        public void LeaveBody(ContainerDefinition corpse, LootTable bonus)
        {
            if (corpse == null)
                return;
            var body = gameObject.AddComponent<LootContainer>();
            body.SetupCorpse(corpse);
            if (bonus != null)
                body.SetBonus(bonus, 2, 3);
        }
    }
}
