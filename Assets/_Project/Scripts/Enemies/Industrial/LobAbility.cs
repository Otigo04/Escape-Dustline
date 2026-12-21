using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // Throws a LobbedHazard now and then: stands still for the windup with a ring where it will land, aimed at where the
    // player stands at that moment (never led), then throws. Between throws the enemy fights as usual.
    public abstract class LobAbility : EnemyAbility
    {
        [SerializeField, Min(0.5f)] float every = 8f;
        [SerializeField, Min(0f)] float minRange = 3f;
        [SerializeField, Min(1f)] float maxRange = 11f;
        [SerializeField, Min(0.1f)] float windup = 0.7f;
        [SerializeField, Min(0.1f)] float flight = 0.8f;
        // the model of what is thrown, if it has one
        [SerializeField] GameObject model;

        LobbedHazard hazard;
        float throwAt, next = float.PositiveInfinity;
        Vector3 spot;

        protected abstract LobbedHazard Make(GameObject withModel);
        protected abstract string Line { get; }
        protected abstract Color Tint { get; }
        // from the player towards the thrower: a coil lands beside him, a pool on him
        protected virtual float Short => 0f;

        protected override bool Act(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (float.IsPositiveInfinity(next))
                next = now + Random.Range(1.2f, 2.8f);

            if (!Busy)
            {
                if (now < next || distance < minRange || distance > maxRange || !clearShot || !AbilityFx.OnScreen(transform.position))
                    return false;
                hazard ??= Make(model);
                if (!hazard.IsIdle || !AbilityFx.TryStartArea())
                    return false;

                Busy = true;
                throwAt = now + windup;
                spot = AbilityFx.GroundUnder(target.transform);
                spot -= DirectionTo(spot) * Short;
                hazard.Announce(spot, windup + flight);
                Flash?.Flash(Tint, windup);
                AbilityFx.Shout(Self, Line, Tint);
            }

            Hold(spot, 1f, dt);
            if (now >= throwAt)
            {
                hazard.Launch(HandPosition);
                Audio.Sfx.GrenadeThrow(transform.position);
                next = now + every * Random.Range(0.9f, 1.15f);
                Busy = false;
            }
            return true;
        }

        protected override void Interrupt()
        {
            hazard?.Cancel();
            next = Mathf.Max(next, Time.time + 1.5f);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (hazard != null)
                hazard.Release();
        }
    }
}
