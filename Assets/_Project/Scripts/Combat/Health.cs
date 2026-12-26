using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Combat
{
    // Hit points for the player and for enemies. All damage goes through TakeDamage.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class Health : MonoBehaviour
    {
        static readonly List<Health> active = new List<Health>();
        static readonly List<IInvulnerable> invulnerableBuffer = new List<IInvulnerable>();
        static readonly List<IDamageModifier> modifierBuffer = new List<IDamageModifier>();

        [SerializeField] Team team = Team.Enemy;
        [SerializeField] float maxHealth = 100f;

        float current;
        float damageTakenMultiplier = 1f;
        bool initialized;
        bool dead;

        // All enabled Health components, used for target search. Do not modify.
        public static IReadOnlyList<Health> Active => active;

        public Team Team => team;
        public float Max => maxHealth;
        public bool IsDead => dead;

        // Scavenger or raider (set by the squad at the start of a raid map): hostile factions can hurt each other although
        // both are Team.Enemy. None for the player and everywhere outside the raid maps.
        public Faction Faction { get; set; }

        // The last hit that landed, the killing blow once dead: who gets the kill (KillCredit).
        public DamageInfo LastDamage { get; private set; }
        // What that hit really took, after armor and everything else.
        public float LastTaken { get; private set; }

        // 1 = full damage. Armor lowers it (0.2 = takes only 20 %). Clamped to 0..1.
        public float DamageTakenMultiplier
        {
            get => damageTakenMultiplier;
            set => damageTakenMultiplier = Mathf.Clamp01(value);
        }

        // What the body wears against bullets: only the grade of the round looks at it.
        public ArmorClass Armor { get; set; }

        public float Current
        {
            get
            {
                EnsureInitialized();
                return current;
            }
        }

        // True if any IInvulnerable component on this object is currently active.
        public bool IsInvulnerable
        {
            get
            {
                GetComponents(invulnerableBuffer);
                for (int i = 0; i < invulnerableBuffer.Count; i++)
                {
                    if (invulnerableBuffer[i].IsInvulnerable)
                    {
                        invulnerableBuffer.Clear();
                        return true;
                    }
                }

                invulnerableBuffer.Clear();
                return false;
            }
        }

        // Fraction between 0 and 1, for health bars.
        public float Fraction => maxHealth > 0f ? Mathf.Clamp01(Current / maxHealth) : 0f;

        // Co-op: another device decides about this body, it hears of every hit. Here nothing is taken off, Show tells what is left.
        public Action<DamageInfo> Elsewhere { get; set; }

        public event Action<Health> Changed;
        public event Action<Health, DamageInfo> Damaged;
        public event Action<Health> Died;

        // Sets team and maximum at runtime and refills. Used when a definition asset drives the values.
        public void Configure(Team newTeam, float newMax)
        {
            team = newTeam;
            maxHealth = Mathf.Max(1f, newMax);
            current = maxHealth;
            dead = false;
            initialized = true;
            Changed?.Invoke(this);
        }

        // Returns true if the damage was applied.
        public bool TakeDamage(in DamageInfo info)
        {
            EnsureInitialized();

            if (dead || info.Amount <= 0f)
                return false;
            if (!Factions.CanHurt(info.SourceTeam, info.SourceFaction, team, Faction))
                return false;
            if (IsInvulnerable)
                return false;

            float amount = Dustline.Cheats.CheatFlags.PlayerDamage(info.Amount, info.SourceTeam, team) * damageTakenMultiplier * ModifierFactor(info)
                           * Ballistics.ArmorFactor(info.Round, Armor)
                           * Factions.DamageFactor(info.SourceTeam, team);
            // enemies are more dangerous on the harder maps
            amount = Dustline.Enemies.RaidThreat.Raise(info, team, amount, maxHealth);
            LastTaken = amount;
            if (Elsewhere != null)
            {
                LastDamage = info;
                Damaged?.Invoke(this, info);
                Elsewhere(info);
                return true;
            }
            current = Mathf.Max(0f, current - amount);
            LastDamage = info;
            Damaged?.Invoke(this, info);
            Changed?.Invoke(this);

            if (current <= 0f)
            {
                dead = true;
                Died?.Invoke(this);
            }

            return true;
        }

        // As the other device says: how much is left, 0 to 1.
        public void Show(float share)
        {
            EnsureInitialized();
            if (dead)
                return;
            current = Mathf.Max(0.01f, maxHealth * Mathf.Clamp01(share));
            Changed?.Invoke(this);
        }

        // It fell over there by this blow.
        public void Fall(in DamageInfo blow)
        {
            EnsureInitialized();
            if (dead)
                return;
            current = 0f;
            LastDamage = blow;
            dead = true;
            Changed?.Invoke(this);
            Died?.Invoke(this);
        }

        // Back on the feet with this share of the health.
        public void Rise(float share)
        {
            if (!dead)
                return;
            dead = false;
            current = Mathf.Max(1f, maxHealth * Mathf.Clamp01(share));
            Changed?.Invoke(this);
        }

        // The product of all IDamageModifier components on this object for this hit (1 without any).
        public float ModifierFactor(in DamageInfo info)
        {
            GetComponents(modifierBuffer);
            float factor = 1f;
            for (int i = 0; i < modifierBuffer.Count; i++)
                factor *= Mathf.Max(0f, modifierBuffer[i].DamageFactor(info));
            modifierBuffer.Clear();
            return factor;
        }

        // Returns the amount that was actually healed.
        public float Heal(float amount)
        {
            EnsureInitialized();

            if (dead || amount <= 0f)
                return 0f;

            float healed = Mathf.Min(amount, maxHealth - current);
            if (healed <= 0f)
                return 0f;

            current += healed;
            Changed?.Invoke(this);
            return healed;
        }

        void OnEnable() => active.Add(this);

        void OnDisable() => active.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active.Clear();

        void EnsureInitialized()
        {
            if (initialized)
                return;

            maxHealth = Mathf.Max(1f, maxHealth);
            current = maxHealth;
            initialized = true;
        }
    }
}
