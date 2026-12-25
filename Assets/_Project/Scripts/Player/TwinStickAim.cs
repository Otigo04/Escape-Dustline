using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Player
{
    // The aim stick on a phone, as pure logic (first phone test: shots flew wherever the thumb was on its way).
    // A light push only aims: the body turns, nothing is fired. Further out it fires. The direction follows the thumb
    // smoothly instead of taking every twitch, and a shot always leaves where the body points.
    public sealed class TwinStickAim
    {
        public const float AimFrom = 0.2f;
        public const float FireFrom = 0.6f;
        // once firing, the thumb may sag back this far before it stops
        public const float FireHysteresis = 0.12f;
        // about the time the direction needs to settle on a new thumb angle
        public const float SmoothSeconds = 0.05f;

        Vector3 direction = Vector3.forward;
        bool aiming;

        public bool Aiming => aiming;
        public bool Firing { get; private set; }
        public Vector3 Direction => direction;

        // stick: length 0..1; worldDirection: where the stick points on the ground. Returns whether it aims.
        public bool Update(float stickLength, Vector3 worldDirection, float deltaTime)
        {
            if (stickLength < AimFrom || worldDirection.sqrMagnitude < 0.0001f)
            {
                aiming = false;
                Firing = false;
                return false;
            }

            worldDirection.y = 0f;
            worldDirection.Normalize();
            // a fresh touch takes the thumb's direction at once, after that it is smoothed
            if (!aiming)
                direction = worldDirection;
            else
            {
                float t = 1f - Mathf.Exp(-Mathf.Max(0f, deltaTime) / SmoothSeconds);
                direction = Vector3.Slerp(direction, worldDirection, t).normalized;
            }

            aiming = true;
            Firing = stickLength >= (Firing ? FireFrom - FireHysteresis : FireFrom);
            return true;
        }

        public void Release()
        {
            aiming = false;
            Firing = false;
        }
    }

    // A small pull towards an enemy close to the aim line, for thumbs on a phone. Picks the target with the smallest
    // angle within maxAngle and range; returns the direction unchanged when none qualifies.
    public static class AimAssist
    {
        public const float MaxAngle = 10f;

        // Can a shot from this height over the shooter's middle get there, with nothing solid in between? On the way of the
        // bullet, not over the heads: what is taller than the barrel stops it. target may be much bigger (bosses).
        public static bool Reaches(Transform shooter, Transform target, float muzzleHeight)
        {
            Vector3 from = shooter.position + Vector3.up * muzzleHeight, to = target.position;
            to.y = from.y + World.Storeys.Feet(target) - World.Storeys.Feet(shooter);
            return !Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(target);
        }

        public static Vector3 Adjust(Vector3 origin, Vector3 direction, IEnumerable<Vector3> targets, float range, float maxAngle = MaxAngle)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
                return direction;
            direction.Normalize();

            Vector3 best = direction;
            float bestAngle = maxAngle;
            foreach (Vector3 target in targets)
            {
                Vector3 to = target - origin;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance < 0.3f || distance > range)
                    continue;
                float angle = Vector3.Angle(direction, to);
                if (angle <= bestAngle)
                {
                    bestAngle = angle;
                    best = to / distance;
                }
            }

            return best;
        }
    }
}
