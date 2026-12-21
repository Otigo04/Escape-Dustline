using System.Collections.Generic;
using Dustline.Combat;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // What the three bosses of the Industrial Zone share: phases by health (each starts once), one special attack at a
    // time with a breather in between, and a leash: a player who leaves the arena is not chased, the boss walks home and
    // heals. Everything works in any scene without setup; the map may set home and leash with Configure.
    public abstract class BossBase : EnemyAbility
    {
        [SerializeField, Min(5f)] float leash = 36f;

        const float Breather = 1.1f;

        readonly PhaseGate gate = new PhaseGate();
        readonly EnemyNavigator navigator = new EnemyNavigator();
        Vector3 home;
        bool homeSet;
        float nextAttack;
        float nextLook;
        Health player;
        BossAnimator animator;
        bool landed;

        public abstract BossKind Kind { get; }
        public int Phase => gate.Phase;
        public Vector3 Home => home;
        // on the way home, the player is out of the arena
        public bool Leashed { get; private set; }

        protected abstract float[] PhaseAt { get; }

        public void Configure(Vector3 newHome, float newLeash)
        {
            home = newHome;
            leash = Mathf.Max(5f, newLeash);
            homeSet = true;
        }

        protected override void Awake()
        {
            base.Awake();
            animator = GetComponent<BossAnimator>();
        }

        // Plays a move, age seconds into it. Only for the eye: without a BossAnimator the fight is the same.
        protected void Show(BossMove move, float age = 0f)
        {
            if (animator != null)
                animator.Play(move, age);
        }

        protected bool Shows(BossMove move) => animator != null && animator.Current == move;

        // Throws a worn piece off. False: nobody does it, the caller has to hide it.
        protected bool ThrowOff(string part) => animator != null && animator.ThrowOff(part);

        // The current of something in the arena carries this boss right now.
        public virtual bool Carried => false;

        protected virtual void Start()
        {
            // his long warnings must not paint over the swing they announce
            if (Flash != null)
                Flash.KeepsDetail = true;
            if (!homeSet)
                home = transform.position;
            homeSet = true;
        }

        protected sealed override bool Act(Health target, float distance, bool clearShot, float dt)
        {
            while (gate.Advance(Body.Fraction, PhaseAt))
            {
                PhaseStarted(gate.Phase);
                Show(BossMove.Rage);
            }

            if (Leashed)
            {
                if (Busy)
                    Break();
                Vector3 way = home - transform.position;
                way.y = 0f;
                if (way.sqrMagnitude < 1f)
                    return true;
                Vector3 walk = navigator.Direction(transform.position, home, Time.time);
                if (walk == Vector3.zero)
                    walk = way.normalized;
                Self.AbilityFace(walk, dt);
                Self.AbilityMove(walk * Self.Definition.MoveSpeed);
                return true;
            }

            return Fight(target, distance, clearShot, dt);
        }

        // One frame of the fight inside the arena.
        protected abstract bool Fight(Health target, float distance, bool clearShot, float dt);

        // A new phase begins (1, 2), once each.
        protected virtual void PhaseStarted(int phase) { }

        // May a special attack start now? Books the breather after the last one.
        protected bool MayAttack => !Busy && Time.time >= nextAttack && AbilityFx.OnScreen(transform.position);

        protected void AttackStarts(string line, Color color, float warnSeconds)
        {
            Busy = true;
            Flash?.Flash(color, warnSeconds);
            AbilityFx.Shout(Self, line, color);
        }

        protected void AttackEnds()
        {
            nextAttack = Time.time + Breather;
            // the blow has landed: its follow-through belongs to it
            landed = true;
            Break();
            landed = false;
            if (animator != null)
                animator.Finish();
        }

        protected override void Interrupt()
        {
            nextAttack = Mathf.Max(nextAttack, Time.time + Breather);
            if (!landed && animator != null)
                animator.Interrupt();
        }

        protected override void Update()
        {
            base.Update();
            if (Body.IsDead)
                return;

            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.25f;
                if (player == null || player.IsDead)
                    player = FindPlayer();
                Leashed = player != null && homeSet && BossMath.OutOfLeash(home, player.transform.position, leash, Leashed);
                // four times a second is enough for the health bar
                if (Leashed && Body.Fraction < 1f)
                    Body.Heal(BossMath.Healing(Body.Max, 0.25f));
            }
        }

        static Health FindPlayer()
        {
            IReadOnlyList<Health> all = Health.Active;
            for (int i = 0; i < all.Count; i++)
                if (all[i].Team == Team.Player && !all[i].IsDead)
                    return all[i];
            return null;
        }

        // Calls help: a small squad at a point near by that walks to the player. Without the roster asset nobody comes.
        protected void CallSquad(Vector3 at, Vector3 lookAt, params string[] prefabs)
        {
            float feet = Storeys.Feet(transform);
            if (!Storeys.Sample(new Vector3(at.x, transform.position.y, at.z), feet, 6f, out Vector3 door))
                door = transform.position - transform.forward * 3f;

            var squad = new List<RangedEnemy>(prefabs.Length);
            Vector3 toward = lookAt - door;
            toward.y = 0f;
            Quaternion look = toward.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toward) : Quaternion.identity;
            for (int i = 0; i < prefabs.Length; i++)
            {
                Vector3 spot = door + look * new Vector3((i - (prefabs.Length - 1) * 0.5f) * 1.7f, 0f, 0f);
                if (Storeys.Sample(spot, door.y, 2f, out Vector3 free))
                    spot = free;
                RangedEnemy enemy = EnemyRoster.Spawn(prefabs[i], EnemyTier.Standard, spot + Vector3.up * Storeys.CentreHeight, look);
                if (enemy == null)
                    continue;
                enemy.name = prefabs[i] + " (Called)";
                squad.Add(enemy);
            }
            if (squad.Count == 0)
                return;

            var brain = new GameObject("Squad (Called)").AddComponent<SquadBrain>();
            brain.transform.position = door;
            brain.Setup(SquadRoutine.Guard, null, squad.ToArray());
            called = brain;
            calledTo = lookAt;
            // its members get their minds in the next frame
            Invoke(nameof(SendCalled), 0.3f);
        }

        SquadBrain called;
        Vector3 calledTo;

        void SendCalled()
        {
            if (called != null)
                called.SendTo(player != null ? player.transform.position : calledTo);
        }
    }
}
