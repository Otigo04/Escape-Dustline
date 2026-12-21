using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Ripper runs in and lunges with a saw blade: a short lane shows the lunge, its direction is fixed for the last
    // moment, and after it he stands open for almost a second. Dodge first, then shoot.
    public class RipperAbility : EnemyAbility
    {
        [SerializeField, Min(1f)] float damage = 20f;
        [SerializeField, Min(0.5f)] float lunge = 3f;
        [SerializeField, Min(0.1f)] float warnSeconds = 0.45f;
        [SerializeField, Min(0.1f)] float restSeconds = 0.9f;

        const float LungeSpeed = 13f;
        const float Reach = 0.8f;
        const float LockSeconds = 0.12f;

        enum Step { Warn, Lunge, Rest }

        GroundMark lane;
        Step step;
        Vector3 direction, start;
        float until, nextStart;
        bool hit;

        protected override bool Act(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (!Busy)
            {
                if (now < nextStart || distance > lunge + 0.6f || !clearShot || !AbilityFx.OnScreen(transform.position))
                    return false;
                Busy = true;
                step = Step.Warn;
                until = now + warnSeconds;
                hit = false;
                lane ??= Keep(GroundMark.Lane(AbilityFx.Danger));
                Flash?.Flash(AbilityFx.Heat, warnSeconds);
            }

            switch (step)
            {
                case Step.Warn:
                    if (until - now > LockSeconds || direction == Vector3.zero)
                        direction = DirectionTo(target.transform.position);
                    Hold(transform.position + direction, 2f, dt);
                    lane.ShowLane(AbilityFx.GroundUnder(transform), direction, Reach * 2f, lunge + Reach, 1f - (until - now) / warnSeconds);
                    if (now >= until)
                    {
                        step = Step.Lunge;
                        start = transform.position;
                        until = now + lunge / LungeSpeed + 0.1f;
                    }
                    break;

                case Step.Lunge:
                    Self.AbilityMove(direction * LungeSpeed);
                    // the whole way of this frame counts, a slow phone must not let him jump over the player
                    if (!hit && Strike(target))
                        hit = true;
                    if (now >= until || BossMath.FlatDistance(start, transform.position) >= lunge)
                    {
                        step = Step.Rest;
                        until = now + restSeconds;
                        lane.Hide();
                    }
                    break;

                default:
                    Hold(transform.position, 0f, dt);
                    if (now >= until)
                    {
                        nextStart = now + 0.5f;
                        direction = Vector3.zero;
                        Break();
                    }
                    break;
            }
            return true;
        }

        bool Strike(Health target)
        {
            float gone = BossMath.FlatDistance(start, transform.position);
            return BossMath.InLane(start, direction, target.transform.position, gone + 0.2f, Reach)
                   && AbilityFx.Hurt(target, AbilityFx.GroundUnder(transform), damage, gameObject, Self.Faction);
        }

        protected override void Interrupt()
        {
            direction = Vector3.zero;
            nextStart = Mathf.Max(nextStart, Time.time + 0.5f);
        }
    }
}
