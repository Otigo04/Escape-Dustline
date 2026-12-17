using System;
using UnityEngine;

namespace Dustline.Combat
{
    // Hit points for the player and for enemies. All damage goes through TakeDamage.
    public class Health : MonoBehaviour
    {
        [SerializeField] Team team = Team.Enemy;
        [SerializeField] float maxHealth = 100f;

        float current;
        bool initialized;
        bool dead;

        public Team Team => team;
        public float Max => maxHealth;
        public bool IsDead => dead;

        public float Current
        {
            get
            {
                EnsureInitialized();
                return current;
            }
        }

        public bool IsInvulnerable => TryGetComponent(out IInvulnerable source) && source.IsInvulnerable;

        // Fraction between 0 and 1, for health bars.
        public float Fraction => maxHealth > 0f ? Mathf.Clamp01(Current / maxHealth) : 0f;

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
            if (info.SourceTeam == team)
                return false;
            if (IsInvulnerable)
                return false;

            current = Mathf.Max(0f, current - info.Amount);
            Damaged?.Invoke(this, info);
            Changed?.Invoke(this);

            if (current <= 0f)
            {
                dead = true;
                Died?.Invoke(this);
            }

            return true;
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
