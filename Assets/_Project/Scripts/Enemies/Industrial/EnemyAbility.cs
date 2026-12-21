using System.Collections.Generic;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // Base of everything an industrial enemy can do besides shooting. RangedEnemy calls Tick in every frame of the fight;
    // when it stops calling (thrown by a blast, player out of sight or on another floor) a running attack is broken off,
    // so no warning ever stays on the ground.
    public abstract class EnemyAbility : MonoBehaviour, IEnemyAbility
    {
        protected RangedEnemy Self { get; private set; }
        protected Health Body { get; private set; }
        protected HitFlash Flash { get; private set; }
        // an attack is announced or running
        protected bool Busy { get; set; }

        readonly List<GroundMark> marks = new List<GroundMark>(2);
        int lastFrame = -10;

        protected virtual void Awake()
        {
            Self = GetComponent<RangedEnemy>();
            Body = GetComponent<Health>();
            Flash = GetComponent<HitFlash>();
            Body.Died += HandleDied;
        }

        protected virtual void OnDestroy()
        {
            if (Body != null)
                Body.Died -= HandleDied;
            foreach (GroundMark mark in marks)
                mark.Destroy();
        }

        // Keeps a mark until this enemy is gone.
        protected GroundMark Keep(GroundMark mark)
        {
            marks.Add(mark);
            return mark;
        }

        protected bool Fighting => Time.frameCount - lastFrame <= 2;

        public bool Tick(RangedEnemy self, Health target, float distance, bool clearShot, float dt)
        {
            if (Body.IsDead || target == null)
                return false;
            lastFrame = Time.frameCount;
            return Act(target, distance, clearShot, dt);
        }

        // One frame of the fight. True: the ability moves the enemy itself this frame.
        protected abstract bool Act(Health target, float distance, bool clearShot, float dt);

        // A running attack ends without its effect: hide everything that announced it.
        protected virtual void Interrupt() { }

        protected virtual void Dead() { }

        protected virtual void Update()
        {
            if (Busy && !Fighting)
                Break();
        }

        protected void Break()
        {
            Busy = false;
            foreach (GroundMark mark in marks)
                mark.Hide();
            Interrupt();
        }

        void HandleDied(Health source)
        {
            Break();
            Dead();
        }

        // Stands still (gravity still works) and turns towards a point. turn: 1 = as fast as it can.
        protected void Hold(Vector3 lookAt, float turn, float dt)
        {
            Self.AbilityMove(Vector3.zero);
            if (turn > 0f)
                Self.AbilityFace(DirectionTo(lookAt), dt * turn);
        }

        protected Vector3 DirectionTo(Vector3 point)
        {
            Vector3 to = point - transform.position;
            to.y = 0f;
            return to.sqrMagnitude > 0.0001f ? to.normalized : transform.forward;
        }

        protected Vector3 HandPosition => transform.position + transform.forward * 0.4f + Vector3.up * (0.45f * transform.lossyScale.y);
    }
}
