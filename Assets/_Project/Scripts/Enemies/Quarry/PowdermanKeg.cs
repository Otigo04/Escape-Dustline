using System;
using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The keg he rolls: its way with both bounces lies on the ground before it leaves his hand. It goes off at the end of
    // that way, at whoever it reaches, and at once when it is shot: then it also hurts his own side, and him most of all.
    public sealed class PowdermanKeg : MonoBehaviour
    {
        const float Radius = 0.42f, Width = 1f, HitPoints = 5f, SparkEvery = 0.07f, Drop = 1.5f;
        // bodies on his own side that the player's shot catches
        public const float Backfire = 70f;
        static readonly Color Wood = new Color(0.55f, 0.28f, 0.16f);
        static readonly RaycastHit[] hits = new RaycastHit[16];

        readonly List<Vector3> way = new List<Vector3>(PowdermanMath.KegBounces + 2);
        readonly GroundMark[] lanes = new GroundMark[PowdermanMath.KegBounces + 1];
        Func<Vector3, Vector3, float, (float, Vector3)> cast;
        GroundMark ring;
        Transform barrel;
        Rigidbody body;
        Destructible prop;
        GameObject source;
        Faction side;
        float damage, gone, whole, floor, nextSpark;
        bool shot;

        public bool Rolls { get; private set; }

        public static PowdermanKeg Create(GameObject model, float scale, GameObject owner, Faction faction, float hurt)
        {
            var go = new GameObject("Powderman Keg");
            var keg = go.AddComponent<PowdermanKeg>();
            keg.source = owner;
            keg.side = faction;
            keg.damage = hurt;
            keg.cast = keg.Cast;
            for (int i = 0; i < keg.lanes.Length; i++)
                keg.lanes[i] = GroundMark.Lane(AbilityFx.Danger);
            keg.ring = GroundMark.Disc(AbilityFx.Danger);
            keg.barrel = new GameObject("Barrel").transform;
            keg.barrel.SetParent(go.transform, false);
            if (model != null)
            {
                Instantiate(model, keg.barrel).transform.localScale *= CharacterVisual.ModelScale * scale;
                foreach (Collider c in keg.barrel.GetComponentsInChildren<Collider>())
                    Destroy(c);
            }
            else
            {
                EnemyAccents.Part(keg.barrel, "Block", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.8f, 0.45f, 0.8f), Wood).localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            keg.barrel.gameObject.SetActive(false);
            return keg;
        }

        // Before it rolls: its way from here, new in every frame until he has made up his mind.
        public void Aim(Vector3 ground, Vector3 direction)
        {
            floor = ground.y;
            PowdermanMath.KegPath(ground + Vector3.up * Radius, direction, cast, way);
        }

        public void Warn(float filled)
        {
            for (int i = 0; i < lanes.Length; i++)
            {
                if (i + 1 >= way.Count)
                {
                    lanes[i].Hide();
                    continue;
                }
                Vector3 leg = way[i + 1] - way[i];
                if (leg.magnitude > 0.05f)
                    lanes[i].ShowLane(OnFloor(way[i]), leg.normalized, Width, leg.magnitude, filled);
            }
        }

        public void Roll()
        {
            Rolls = true;
            whole = 0f;
            for (int i = 1; i < way.Count; i++)
                whole += Vector3.Distance(way[i - 1], way[i]);
            transform.position = way[0];
            barrel.gameObject.SetActive(true);

            var hull = gameObject.AddComponent<SphereCollider>();
            hull.radius = Radius;
            if (source != null)
                foreach (Collider his in source.GetComponentsInChildren<Collider>())
                    Physics.IgnoreCollision(hull, his);
            body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            prop = gameObject.AddComponent<Destructible>();
            prop.Configure(DestructibleKind.Explosive, HitPoints, barrel, Wood, 0f);
            prop.Broken += OnShot;
        }

        void OnShot(Destructible broken) => shot = true;

        void OnDestroy()
        {
            foreach (GroundMark lane in lanes)
                lane?.Destroy();
            ring?.Destroy();
        }

        void Update()
        {
            if (!Rolls)
                return;
            if (shot)
            {
                GoOff(KillCredit.IsPlayerKill(prop.LastDamage));
                return;
            }

            float step = PowdermanMath.KegSpeed * Time.deltaTime;
            gone += step;
            Vector3 at = Along(gone, out Vector3 heading);
            at.y = Storeys.GroundAt(at, floor) + Radius;
            if (at.y < floor - Drop || gone >= whole)
            {
                GoOff(false);
                return;
            }
            transform.position = at;
            if (heading != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(heading);
                barrel.localRotation *= Quaternion.Euler(step / Radius * Mathf.Rad2Deg, 0f, 0f);
            }
            Warn(1f);
            ring.ShowDisc(at + Vector3.down * Radius, PowdermanMath.KegRadius, gone / whole);
            if (Time.time >= nextSpark)
            {
                nextSpark = Time.time + SparkEvery;
                CombatFx.FuseBurn(at + Vector3.up * Radius);
            }

            for (int i = 0; i < Health.Active.Count; i++)
            {
                Health other = Health.Active[i];
                if (!other.IsDead && other.gameObject != source && Factions.CanHurt(Team.Enemy, side, other.Team, other.Faction)
                    && Storeys.Same(other.transform.position.y, at.y + 1f) && BossMath.FlatDistance(other.transform.position, at) <= PowdermanMath.KegTouch)
                {
                    GoOff(false);
                    return;
                }
            }
        }

        Vector3 Along(float metres, out Vector3 heading)
        {
            heading = Vector3.zero;
            for (int i = 1; i < way.Count; i++)
            {
                Vector3 leg = way[i] - way[i - 1];
                float length = leg.magnitude;
                if (length < 0.001f)
                    continue;
                heading = leg / length;
                if (metres <= length)
                    return way[i - 1] + heading * metres;
                metres -= length;
            }
            return way[way.Count - 1];
        }

        void GoOff(bool byPlayer)
        {
            Rolls = false;
            Vector3 at = transform.position, ground = OnFloor(at);
            AbilityFx.HurtCircle(ground, PowdermanMath.KegRadius, damage, source, side, 9f);
            Destructible.BlastAll(at, damage, PowdermanMath.KegRadius, source);
            if (byPlayer)
                for (int i = Health.Active.Count - 1; i >= 0; i--)
                {
                    if (i >= Health.Active.Count)
                        continue;
                    Health his = Health.Active[i];
                    if (his.Team == Team.Enemy && !his.IsDead && Storeys.Same(his.transform.position.y, at.y + 1f) && BossMath.FlatDistance(his.transform.position, at) <= PowdermanMath.KegRadius)
                        his.TakeDamage(new DamageInfo(Backfire, Team.Player, his.transform.position, prop.LastDamage.Source, DamageFlags.Explosive));
                }
            CombatFx.BigExplosion(at, PowdermanMath.KegRadius, false);
            Destroy(gameObject);
        }

        Vector3 OnFloor(Vector3 point)
        {
            point.y = floor;
            return point;
        }

        // How far it rolls from here, and what turns it round. Bodies do not.
        (float, Vector3) Cast(Vector3 from, Vector3 direction, float length)
        {
            const float Thin = 0.3f, Skin = 0.12f;
            int count = Physics.SphereCastNonAlloc(from + Vector3.up * 0.15f, Thin, direction, hits, length, ~0, QueryTriggerInteraction.Ignore);
            float free = length;
            Vector3 face = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                // zero: it began inside; a flat face is a bump in the floor
                if (hits[i].distance <= 0f || hits[i].distance >= free || hits[i].normal.y > 0.7f || hits[i].collider.GetComponentInParent<Health>() != null || hits[i].collider.GetComponentInParent<PowdermanKeg>() != null)
                    continue;
                free = hits[i].distance;
                face = hits[i].normal;
            }
            return (face == Vector3.zero ? free : Mathf.Max(0f, free - Skin), face);
        }
    }
}
