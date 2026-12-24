using Dustline.Combat;
using Dustline.Fx;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Trapper throws an open jaw trap on the way between himself and the player and hopes to be chased. It lies there in
    // plain sight with a ring around it. Whoever steps in limps for a while; dodging over it is fine. Two at most.
    public class TrapperAbility : EnemyAbility
    {
        [SerializeField, Min(1f)] float every = 7f;
        [SerializeField, Min(0f)] float minRange = 4f;
        [SerializeField, Min(1f)] float maxRange = 11f;
        [SerializeField, Min(0.1f)] float windup = 0.7f;
        [SerializeField, Min(0.1f)] float flight = 0.6f;
        [SerializeField] GameObject model;

        readonly JawTrap[] traps = new JawTrap[2];
        JawTrap current;
        float throwAt, next = float.PositiveInfinity;
        Vector3 spot;

        protected override bool Act(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (float.IsPositiveInfinity(next))
                next = now + Random.Range(0.8f, 2f);

            if (!Busy)
            {
                if (now < next || distance < minRange || distance > maxRange || !clearShot || !AbilityFx.OnScreen(transform.position))
                    return false;
                current = Free();
                if (current == null)
                    return false;
                // in front of the player, never under his feet
                Vector3 ground = AbilityFx.GroundUnder(target.transform);
                spot = ground - DirectionTo(ground) * Mathf.Clamp(distance * 0.4f, 1.8f, 3.5f);
                Busy = true;
                throwAt = now + windup;
                current.Announce(spot, windup + flight);
                Flash?.Flash(AbilityFx.Heat, windup);
                AbilityFx.Shout(Self, "Come and get me!", AbilityFx.Heat);
            }

            Hold(spot, 1f, dt);
            if (now >= throwAt)
            {
                current.Launch(HandPosition);
                Audio.Sfx.GrenadeThrow(transform.position);
                next = now + every * Random.Range(0.9f, 1.2f);
                Busy = false;
            }
            return true;
        }

        JawTrap Free()
        {
            for (int i = 0; i < traps.Length; i++)
            {
                if (traps[i] == null)
                    traps[i] = LobbedHazard.Create<JawTrap>(Self, model);
                if (traps[i].IsIdle)
                    return traps[i];
            }
            return null;
        }

        protected override void Interrupt()
        {
            if (current != null)
                current.Cancel();
            next = Mathf.Max(next, Time.time + 1.5f);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (JawTrap trap in traps)
                if (trap != null)
                    trap.Release();
        }
    }

    // Lies open until the player steps in or its time is up.
    public sealed class JawTrap : LobbedHazard
    {
        public const float Damage = 14f;
        public const float SlowTo = 0.35f;
        public const float SlowSeconds = 1.8f;
        const float StepRadius = 0.75f;
        const float FeetRadius = 0.25f;

        Transform body;

        protected override Color Tint => AbilityFx.Heat;
        protected override float Radius => StepRadius;
        protected override float ActiveSeconds => 22f;
        protected override float DamagePerSecond => 0f;
        protected override float ArmSeconds => 0.8f;

        protected override void Build(GameObject model)
        {
            body = model != null ? Instantiate(model, transform).transform : null;
            if (body != null)
                foreach (Collider c in body.GetComponentsInChildren<Collider>())
                    Destroy(c);
            if (body == null)
            {
                body = new GameObject("Jaws").transform;
                body.SetParent(transform, false);
                EnemyAccents.Part(body, "Plate", PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0f), new Vector3(0.7f, 0.04f, 0.7f), new Color(0.25f, 0.27f, 0.29f));
                for (int i = 0; i < 8; i++)
                {
                    Quaternion turn = Quaternion.Euler(0f, i * 45f, 0f);
                    EnemyAccents.Part(body, "Tooth", PrimitiveType.Cube, turn * new Vector3(0f, 0.15f, 0.34f), new Vector3(0.07f, 0.18f, 0.05f), new Color(0.55f, 0.58f, 0.6f)).localRotation = turn;
                }
            }
            body.gameObject.SetActive(false);
        }

        protected override void Landed()
        {
            body.gameObject.SetActive(true);
            Audio.Sfx.Play("trap_creak", Ground, 0.8f);
        }

        protected override void Running()
        {
            RaidManager manager = RaidManager.Instance;
            Health player = manager != null ? manager.Player : null;
            if (player == null || player.IsDead || BossMath.FlatDistance(player.transform.position, Ground) > StepRadius - FeetRadius
                || !World.Storeys.Same(World.Storeys.Feet(player.transform), Ground.y))
                return;
            // a dodge goes over it, and it stays open
            if (!AbilityFx.Hurt(player, Ground, Damage, Owner != null ? Owner.gameObject : null, Side))
                return;
            ForestBodies.Slow(player.transform, SlowTo, SlowSeconds);
            Audio.Sfx.Play("trap_snap", Ground);
            CombatFx.Shake(0.25f);
            Stop();
        }

        protected override void Stopped() => body.gameObject.SetActive(false);
    }
}
