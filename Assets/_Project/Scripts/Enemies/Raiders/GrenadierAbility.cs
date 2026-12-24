using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Grenadier lobs three shells in a line that walks over where the player stands. All three rings lie on the ground
    // before the first one flies: a few steps to the side are enough. Too close he cannot use it and has only a pistol.
    public class GrenadierAbility : EnemyAbility
    {
        [SerializeField, Min(1f)] float every = 8.5f;
        [SerializeField, Min(0f)] float minRange = 5f;
        [SerializeField, Min(1f)] float maxRange = 14f;
        [SerializeField, Min(0.1f)] float windup = 1f;
        [SerializeField, Min(0.1f)] float between = 0.35f;
        [SerializeField, Min(0.1f)] float flight = 0.75f;

        readonly GrenadierShell[] shells = new GrenadierShell[RaiderMath.Shells];
        Vector3 middle;
        float startedAt, next = float.PositiveInfinity;
        int fired;

        protected override bool Act(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (float.IsPositiveInfinity(next))
                next = now + Random.Range(1.5f, 3f);

            if (!Busy)
            {
                if (now < next || distance < minRange || distance > maxRange || !clearShot || !AbilityFx.OnScreen(transform.position) || !Idle() || !AbilityFx.TryStartArea())
                    return false;
                Busy = true;
                fired = 0;
                startedAt = now;
                middle = AbilityFx.GroundUnder(target.transform);
                Vector3 way = DirectionTo(middle);
                for (int i = 0; i < shells.Length; i++)
                {
                    if (shells[i] == null)
                        shells[i] = LobbedHazard.Create<GrenadierShell>(Self, null);
                    shells[i].Announce(RaiderMath.ShellSpot(middle, way, i), windup + i * between + flight);
                }
                Flash?.Flash(AbilityFx.Danger, windup);
                AbilityFx.Shout(Self, "Three on the way!", AbilityFx.Danger);
            }

            Hold(middle, 1f, dt);
            if (now >= startedAt + windup + fired * between)
            {
                shells[fired].Launch(HandPosition);
                Audio.Sfx.Play("shot_sawedoff", transform.position, 0.7f, 0.65f);
                if (++fired >= shells.Length)
                {
                    next = now + every * Random.Range(0.9f, 1.15f);
                    Busy = false;
                }
            }
            return true;
        }

        bool Idle()
        {
            foreach (GrenadierShell shell in shells)
                if (shell != null && !shell.IsIdle)
                    return false;
            return true;
        }

        protected override void Interrupt()
        {
            foreach (GrenadierShell shell in shells)
                if (shell != null)
                    shell.Cancel();
            next = Mathf.Max(next, Time.time + 2f);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (GrenadierShell shell in shells)
                if (shell != null)
                    shell.Release();
        }
    }

    // One shell: hurts once, where its ring is, and leaves nothing behind.
    public sealed class GrenadierShell : LobbedHazard
    {
        protected override Color Tint => AbilityFx.Danger;
        protected override float Radius => RaiderMath.ShellRadius;
        protected override float ActiveSeconds => 0.05f;
        protected override float DamagePerSecond => 0f;
        protected override float ImpactDamage => 20f;

        protected override void Landed()
        {
            CombatFx.Explosion(Ground + Vector3.up * 0.3f, RaiderMath.ShellRadius);
            Audio.Sfx.Explosion(Ground);
        }
    }
}
