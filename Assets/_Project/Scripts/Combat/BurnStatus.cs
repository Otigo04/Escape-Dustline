using System.Collections.Generic;
using Dustline.Fx;
using Dustline.Loot;
using Dustline.Profile;
using UnityEngine;

namespace Dustline.Combat
{
    // The numbers of a fire on a body, as plain C# so they can be tested. A stronger (or equal) fire takes over, a weaker
    // one is ignored while the strong one burns: fires never add up.
    public struct Burn
    {
        // damage comes in portions, so the numbers stay readable and the frame rate does not matter
        public const float TickSeconds = 0.5f;

        public float PerSecond, Left;
        float sinceTick;

        public bool Burning => Left > 0f && PerSecond > 0f;

        // True if the new fire took over.
        public bool Ignite(float perSecond, float seconds)
        {
            if (perSecond <= 0f || seconds <= 0f || (Burning && perSecond < PerSecond))
                return false;

            Left = Burning && Mathf.Approximately(perSecond, PerSecond) ? Mathf.Max(Left, seconds) : seconds;
            PerSecond = perSecond;
            return true;
        }

        // Damage due in this step. All portions together are PerSecond x seconds.
        public float Step(float dt)
        {
            if (!Burning || dt <= 0f)
                return 0f;

            float burned = Mathf.Min(dt, Left);
            Left -= burned;
            sinceTick += burned;
            bool over = Left <= 0.0001f;
            if (sinceTick < TickSeconds && !over)
                return 0f;

            float amount = sinceTick * PerSecond;
            sinceTick = 0f;
            if (over)
                Left = 0f;
            return amount;
        }
    }

    // A body on fire: takes damage for a while after the flame that lit it (Dust Torch, Fire Bottle, slag). Added on first
    // use. Fireproof headgear (ItemDefinition.FireProof) keeps the player from burning at all.
    [RequireComponent(typeof(Health))]
    public sealed class BurnStatus : MonoBehaviour
    {
        static readonly Color NumberColor = new Color(1f, 0.55f, 0.18f);

        Health health;
        Burn burn;
        Team team;
        Faction faction;
        GameObject source;
        WeaponDefinition weapon;
        float nextFlame;

        public bool Burning => burn.Burning;

        public static void Apply(Health target, float perSecond, float seconds, Team team, GameObject source, Faction faction = Faction.None,
            WeaponDefinition weapon = null)
        {
            if (target == null || target.IsDead || perSecond <= 0f || seconds <= 0f || IsFireProof(target)
                || !Factions.CanHurt(team, faction, target.Team, target.Faction))
                return;

            if (!target.TryGetComponent(out BurnStatus status))
                status = target.gameObject.AddComponent<BurnStatus>();
            status.health = target;
            if (!status.burn.Ignite(perSecond, seconds))
                return;

            status.team = team;
            status.faction = faction;
            status.source = source;
            status.weapon = weapon;
            status.enabled = true;
        }

        // Hazards ask this too, before they hurt with heat.
        public static bool IsFireProof(Health target) =>
            target != null && target.Team == Team.Player && IsFireProof(Dustline.Raid.RaidManager.Worn);

        public static bool IsFireProof(Equipment worn)
        {
            if (worn == null)
                return false;
            foreach (KeyValuePair<EquipSlot, ItemDefinition> pair in worn.All)
                if (pair.Value != null && pair.Value.FireProof && !worn.IsBroken(pair.Key))
                    return true;
            return false;
        }

        void Update()
        {
            if (health == null || health.IsDead || !burn.Burning)
            {
                enabled = false;
                return;
            }

            if (Time.time >= nextFlame)
            {
                nextFlame = Time.time + 0.09f;
                Vector3 at = transform.position + Random.insideUnitSphere * 0.35f;
                CombatFx.Flame(at, 0.7f);
            }

            float amount = burn.Step(Time.deltaTime);
            if (amount > 0f && health.TakeDamage(new DamageInfo(amount, team, transform.position, source, DamageFlags.Shown, faction, weapon))
                && health.Team == Team.Enemy)
                CombatFx.Number(transform.position + Vector3.up * 1.1f, amount * health.DamageTakenMultiplier, NumberColor);
        }
    }
}
