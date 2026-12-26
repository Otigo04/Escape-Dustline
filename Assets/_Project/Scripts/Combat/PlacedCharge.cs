using System;
using System.Collections.Generic;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Combat
{
    // A charge that waits before it goes off: the Tripwire Mine lies there until somebody hostile comes close, the Sticky Bomb
    // clings to the body (or the ground) it was thrown at and runs down. Both end as an ordinary grenade blast.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class PlacedCharge : MonoBehaviour
    {
        public const float ArmSeconds = 1.5f;
        public const float TriggerRadius = 1.8f;
        // a sticky bomb that lands this close to a body clings to it
        public const float StickReach = 1.3f;
        // so many mines lie at once, the oldest goes dead
        public const int MostMines = 3;

        static readonly List<PlacedCharge> mines = new List<PlacedCharge>();

        GrenadeDefinition definition;
        Team team;
        Faction faction;
        GameObject source;
        Action<Health> hit;
        bool mine;
        float born, end, nextLook, nextBeep;
        // 0: of a friend, whose own device does the damage
        public float Harm { get; set; } = 1f;
        Health carrier;
        Vector3 onBody;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => mines.Clear();

        public static PlacedCharge Mine(GrenadeDefinition definition, Vector3 ground, Team team, Faction faction, GameObject source, Action<Health> hit)
        {
            PlacedCharge charge = Create(definition, ground, team, faction, source, hit);
            charge.mine = true;
            mines.Add(charge);
            if (mines.Count > MostMines)
                mines[0].Expire();
            Dustline.Audio.Sfx.Play("mine_arm", ground);
            return charge;
        }

        public static PlacedCharge Sticky(GrenadeDefinition definition, Vector3 at, Vector3 ground, Team team, Faction faction, GameObject source, Action<Health> hit)
        {
            PlacedCharge charge = Create(definition, ground, team, faction, source, hit);
            charge.carrier = Nearest(at, team, faction, StickReach);
            if (charge.carrier != null)
            {
                // on the side it came from, at the chest
                Vector3 away = at - charge.carrier.transform.position;
                away.y = 0f;
                charge.onBody = (away.sqrMagnitude > 0.01f ? away.normalized : -charge.carrier.transform.forward) * 0.38f + Vector3.up * 0.25f;
                charge.transform.position = charge.carrier.transform.position + charge.onBody;
            }
            Dustline.Audio.Sfx.Play("sticky_attach", charge.transform.position);
            return charge;
        }

        static PlacedCharge Create(GrenadeDefinition definition, Vector3 at, Team team, Faction faction, GameObject source, Action<Health> hit)
        {
            var go = new GameObject("Placed Charge");
            go.transform.position = at;
            var charge = go.AddComponent<PlacedCharge>();
            charge.definition = definition;
            charge.team = team;
            charge.faction = faction;
            charge.source = source;
            charge.hit = hit;
            charge.born = Time.time;
            charge.end = Time.time + definition.EffectSeconds;
            Grenade.ModelOf(definition, go.transform);
            return charge;
        }

        void OnDestroy() => mines.Remove(this);

        void Expire()
        {
            mines.Remove(this);
            CombatFx.SmokePuff(transform.position + Vector3.up * 0.15f, 0.4f);
            Destroy(gameObject);
        }

        void Update()
        {
            if (mine)
                Watch();
            else
                Cling();
        }

        void Watch()
        {
            if (Time.time >= end)
            {
                Expire();
                return;
            }

            bool armed = Time.time - born >= ArmSeconds;
            if (Time.time >= nextBeep)
            {
                nextBeep = Time.time + (armed ? 1.6f : 0.3f);
                CombatFx.Twinkle(transform.position + Vector3.up * 0.3f, armed ? new Color(1f, 0.25f, 0.18f) : new Color(1f, 0.8f, 0.25f));
            }

            if (!armed || Time.time < nextLook)
                return;
            nextLook = Time.time + 0.1f;
            if (Nearest(transform.position + Vector3.up * Storeys.CentreHeight, team, faction, TriggerRadius) != null)
                GoOff();
        }

        void Cling()
        {
            // the bearer fell: it stays where he was
            if (carrier != null && !carrier.IsDead)
                transform.position = carrier.transform.position + onBody;
            float left = end - Time.time;
            if (left <= 0f)
            {
                GoOff();
                return;
            }

            if (Time.time < nextBeep)
                return;
            nextBeep = Time.time + Mathf.Lerp(0.12f, 0.5f, left / Mathf.Max(0.1f, definition.EffectSeconds));
            CombatFx.Twinkle(transform.position + Vector3.up * 0.25f, new Color(1f, 0.25f, 0.18f));
            Dustline.Audio.Sfx.Play("charge_beep", transform.position);
        }

        void GoOff()
        {
            Vector3 at = transform.position;
            at.y = Storeys.GroundAt(at, 0f) + (Storeys.Active ? Storeys.CentreHeight : 0f);
            // first out of the list and out of the world, the blast may set off others
            mines.Remove(this);
            Destroy(gameObject);
            enabled = false;
            Grenade.BlastAt(definition, at, team, faction, source, hit, Harm);
        }

        // The nearest living body this side may hurt, not behind a wall.
        static Health Nearest(Vector3 at, Team team, Faction faction, float reach)
        {
            Health best = null;
            IReadOnlyList<Health> all = Health.Active;
            for (int i = 0; i < all.Count; i++)
            {
                Health body = all[i];
                if (!SpecialGrenades.Reaches(at, body, reach) || !Factions.CanHurt(team, faction, body.Team, body.Faction) || Blast.Shielded(at, body))
                    continue;
                Vector3 d = body.transform.position - at;
                d.y = 0f;
                reach = Mathf.Max(0.01f, d.magnitude);
                best = body;
            }
            return best;
        }
    }
}
