using System;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Enemies
{
    // One of the eleven who brought the harvest in with Lindner: a scarecrow that gets up out of the ground. A thread of
    // straw runs from it to the Reaper, and while one stands he hardly feels a bullet. It mows around itself when the
    // player comes close, so it is best shot from afar. The last one that falls takes him off his feet (ReaperBoss).
    public sealed class ReaperHand : MonoBehaviour, IInvulnerable
    {
        public const float RiseSeconds = 1f;
        public const float MowWarn = 1f, MowRadius = 2.7f;
        const float Tall = 2.4f, Near = 5f, MowEvery = 3.4f, SpinSeconds = 0.45f, Middle = 1f;
        const int Points = 12;
        static readonly Color Straw = new Color(1f, 0.78f, 0.25f);

        Transform figure, master;
        Health health, target;
        Faction side;
        GroundMark ring;
        LineRenderer thread;
        Action<ReaperHand> fell;
        Vector3 ground;
        float born, damage, nextMow, mowStart = -1f, spinUntil;
        Func<bool> fights;

        public bool Stands => health != null && !health.IsDead;
        public bool IsInvulnerable => Time.time < born + RiseSeconds;

        // fights: false while the player is out of the arena, then it only stands there.
        public static ReaperHand Create(GameObject model, Vector3 ground, Vector3 lookAt, float delay, float hitPoints, float mowDamage, Transform master, Faction side, int layer, Func<bool> fights, Action<ReaperHand> fell)
        {
            var go = new GameObject("Harvest Hand") { layer = layer };
            go.transform.position = ground + Vector3.up * Middle;
            var hand = go.AddComponent<ReaperHand>();
            Vector3 look = lookAt - ground;
            look.y = 0f;
            hand.figure = new GameObject("Figure").transform;
            hand.figure.SetParent(go.transform, false);
            hand.figure.localRotation = look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity;
            if (model != null)
                Instantiate(model, hand.figure);
            else
                EnemyAccents.Part(hand.figure, "Post", PrimitiveType.Cube, Vector3.up * 1.2f, new Vector3(0.5f, 2.4f, 0.3f), Straw);
            foreach (Collider c in hand.figure.GetComponentsInChildren<Collider>())
                Destroy(c);

            hand.ground = ground;
            hand.master = master;
            hand.side = side;
            hand.fights = fights;
            hand.fell = fell;
            hand.damage = mowDamage;
            hand.born = Time.time + delay;
            hand.nextMow = hand.born + RiseSeconds + 0.6f;
            hand.Sink(0f);
            var body = go.AddComponent<CapsuleCollider>();
            body.radius = 0.45f;
            body.height = Tall;
            body.center = Vector3.up * (Tall * 0.5f - Middle);
            // he walks through his own people
            foreach (Collider his in master.GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(body, his);

            hand.health = go.AddComponent<Health>();
            hand.health.Configure(Team.Enemy, hitPoints);
            hand.health.Faction = side;
            hand.health.Died += hand.OnDied;
            go.AddComponent<HitFlash>();
            go.AddComponent<EnemyHealthBar>().Height = Tall - Middle + 0.4f;
            hand.ring = GroundMark.Disc(AbilityFx.Danger);
            hand.thread = AbilityFx.Line("Thread", go.transform, Straw, 0.07f, Points);
            return hand;
        }

        // It leaves without a fight: he is dead.
        public void Crumble()
        {
            if (!Stands)
                return;
            fell = null;
            Fall();
        }

        void OnDied(Health source)
        {
            fell?.Invoke(this);
            Fall();
        }

        void Fall()
        {
            CombatFx.Shatter(transform.position, DestructibleKind.Sandbag, Straw, 1.4f);
            Wheat.Cut(ground, 1.2f);
            Destroy(gameObject);
        }

        void OnDestroy() => ring?.Destroy();

        void Sink(float up)
        {
            // straight up with a last jerk
            float over = up < 1f ? up * (1.18f - 0.18f * up) : 1f;
            figure.localPosition = Vector3.up * (Mathf.Lerp(-Tall, 0f, Mathf.Clamp01(over)) - Middle);
        }

        void Update()
        {
            float now = Time.time;
            if (!Stands || now < born)
                return;

            float up = (now - born) / RiseSeconds;
            if (up < 1f)
            {
                if (up - Time.deltaTime / RiseSeconds <= 0f || UnityEngine.Random.value < Time.deltaTime * 8f)
                    CombatFx.Splinters(ground + Vector3.up * 0.2f, DestructibleKind.Sandbag, Straw);
                Sink(up);
                return;
            }
            Sink(1f);
            Bind(now);
            Mow(now);
        }

        // The thread hangs a little and trembles.
        void Bind(float now)
        {
            thread.enabled = master != null;
            if (master == null)
                return;
            Vector3 a = transform.position + Vector3.up * 0.7f, b = master.position + Vector3.up * 0.3f;
            thread.widthMultiplier = 0.06f + 0.025f * Mathf.Sin(now * 6f);
            for (int i = 0; i < Points; i++)
            {
                float t = i / (Points - 1f), sag = 4f * t * (1f - t);
                thread.SetPosition(i, Vector3.Lerp(a, b, t) + Vector3.up * (sag * (-0.35f + 0.08f * Mathf.Sin(now * 9f + t * 14f))));
            }
        }

        void Mow(float now)
        {
            if (spinUntil > now)
                figure.localRotation *= Quaternion.Euler(0f, 360f / SpinSeconds * Time.deltaTime, 0f);
            if (mowStart < 0f)
            {
                if (now < nextMow || !fights())
                    return;
                if (target == null || target.IsDead)
                    target = Player();
                if (target == null || BossMath.FlatDistance(ground, target.transform.position) > Near)
                    return;
                mowStart = now;
            }

            float filled = (now - mowStart) / MowWarn;
            if (filled < 1f)
            {
                ring.ShowDisc(Wheat.IsTall(ground) || target != null && Wheat.IsTall(target.transform.position) ? ground + Vector3.up * ReaperBoss.OverCrop : ground, MowRadius, filled);
                return;
            }
            ring.Hide();
            mowStart = -1f;
            nextMow = now + MowEvery - MowWarn;
            spinUntil = now + SpinSeconds;
            AbilityFx.HurtCircle(ground, MowRadius, damage, gameObject, side, 6f);
            Wheat.Cut(ground, MowRadius);
            CombatFx.Shake(0.15f, 0.08f);
        }

        static Health Player()
        {
            foreach (Health body in Health.Active)
                if (body.Team == Team.Player && !body.IsDead)
                    return body;
            return null;
        }
    }
}
