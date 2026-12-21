using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // Something thrown that stays dangerous where it lands (gas cloud, slag pool, tesla coil). The ring is on the ground
    // from the first moment of the windup until it is harmless again. Each thrower owns one and uses it again and again.
    public abstract class LobbedHazard : MonoBehaviour
    {
        const float TickSeconds = 0.25f;
        const float FadeSeconds = 0.8f;
        const float ArcHeight = 2.4f;

        enum Stage { Idle, Announced, Flying, Arming, Active, Fading }

        Stage stage = Stage.Idle;
        GroundMark mark;
        Transform flying;
        Vector3 from;
        float announcedAt, landsAt, flightStart, until, nextTick;
        bool orphan;

        protected RangedEnemy Owner { get; private set; }
        protected Vector3 Ground { get; private set; }
        protected Faction Side { get; private set; }

        protected abstract Color Tint { get; }
        protected abstract float Radius { get; }
        protected abstract float ActiveSeconds { get; }
        protected abstract float DamagePerSecond { get; }
        protected virtual float ImpactDamage => 0f;
        // lies there harmless for a moment before it starts
        protected virtual float ArmSeconds => 0f;

        public bool IsIdle => stage == Stage.Idle;
        public bool IsActive => stage == Stage.Active;

        public static T Create<T>(RangedEnemy owner, GameObject model) where T : LobbedHazard
        {
            var go = new GameObject(typeof(T).Name);
            // built while switched off, so nothing starts before it is thrown
            go.SetActive(false);
            var hazard = go.AddComponent<T>();
            hazard.Owner = owner;
            hazard.mark = GroundMark.Disc(hazard.Tint);
            hazard.Build(model);
            hazard.flying = EnemyAccents.Part(go.transform, "Thrown", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.32f, hazard.Tint, glow: true);
            return hazard;
        }

        // The windup starts: the ring lies at the spot and fills until it lands. warn: windup plus flight.
        public void Announce(Vector3 ground, float warn)
        {
            Ground = ground;
            Side = Owner != null ? Owner.Faction : Faction.None;
            announcedAt = Time.time;
            landsAt = Time.time + warn;
            stage = Stage.Announced;
            transform.position = ground;
            flying.gameObject.SetActive(false);
            gameObject.SetActive(true);
        }

        public void Launch(Vector3 hand)
        {
            if (stage != Stage.Announced)
                return;
            from = hand;
            flightStart = Time.time;
            landsAt = Mathf.Max(landsAt, Time.time + 0.3f);
            stage = Stage.Flying;
            flying.position = hand;
            flying.gameObject.SetActive(true);
        }

        // The thrower was stopped in the windup. Once it flies it comes down.
        public void Cancel()
        {
            if (stage == Stage.Announced)
                End();
        }

        // The thrower is gone: the hazard burns out and removes itself.
        public void Release()
        {
            orphan = true;
            if (stage == Stage.Idle || stage == Stage.Announced)
                Remove();
        }

        protected virtual void Build(GameObject model) { }
        protected virtual void Landed() { }
        protected virtual void Started() { }
        // every frame while dangerous
        protected virtual void Running() { }
        // no longer dangerous, about to vanish
        protected virtual void Stopped() { }

        // Ends the dangerous part early (the coil was shot).
        protected void Stop()
        {
            if (stage != Stage.Active && stage != Stage.Arming)
                return;
            stage = Stage.Fading;
            until = Time.time + FadeSeconds;
            mark.Hide();
            Stopped();
        }

        void End()
        {
            stage = Stage.Idle;
            mark.Hide();
            gameObject.SetActive(false);
            if (orphan)
                Remove();
        }

        // never switched on means no OnDestroy, so the ring goes here
        void Remove()
        {
            mark.Destroy();
            Destroy(gameObject);
        }

        void Update()
        {
            float now = Time.time;
            switch (stage)
            {
                case Stage.Announced:
                    ShowWarning(now);
                    break;

                case Stage.Flying:
                    ShowWarning(now);
                    float t = Mathf.InverseLerp(flightStart, landsAt, now);
                    Vector3 p = Vector3.Lerp(from, Ground, t);
                    p.y += 4f * ArcHeight * t * (1f - t);
                    flying.position = p;
                    if (now < landsAt)
                        break;
                    flying.gameObject.SetActive(false);
                    if (ImpactDamage > 0f)
                        AbilityFx.HurtCircle(Ground, Radius, ImpactDamage, Owner != null ? Owner.gameObject : null, Side);
                    stage = Stage.Arming;
                    until = now + ArmSeconds;
                    Landed();
                    break;

                case Stage.Arming:
                    mark.ShowDisc(Ground, Radius, 1f - (until - now) / Mathf.Max(0.01f, ArmSeconds));
                    if (now < until)
                        break;
                    stage = Stage.Active;
                    until = now + ActiveSeconds;
                    nextTick = now + TickSeconds;
                    mark.ShowDisc(Ground, Radius, 1f);
                    Started();
                    break;

                case Stage.Active:
                    Running();
                    if (now >= nextTick)
                    {
                        nextTick += TickSeconds;
                        AbilityFx.HurtCircle(Ground, Radius, DamagePerSecond * TickSeconds, Owner != null ? Owner.gameObject : null, Side);
                    }
                    if (now >= until)
                        Stop();
                    break;

                case Stage.Fading:
                    if (now >= until)
                        End();
                    break;
            }
        }

        void ShowWarning(float now) => mark.ShowDisc(Ground, Radius, Mathf.InverseLerp(announcedAt, landsAt, now));
    }
}
