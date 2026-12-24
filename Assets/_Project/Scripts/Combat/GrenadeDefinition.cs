using UnityEngine;

namespace Dustline.Combat
{
    // What a thrown thing is for. Saved by number in the assets: only append.
    public enum GrenadeKind
    {
        // a blast, or fire or current by its numbers
        Ordinary,
        Smoke,
        Flash,
        Decoy,
        Mine,
        Sticky
    }

    // What a thrown grenade does. Used by the player's grenade item and by enemies that throw.
    [CreateAssetMenu(menuName = "Dustline/Grenade", fileName = "Grenade")]
    public class GrenadeDefinition : ScriptableObject
    {
        [SerializeField, Min(1f)] float damage = 60f;
        [SerializeField, Min(0.5f)] float radius = 3f;
        // Seconds from the throw to the explosion (the flight is part of it).
        [SerializeField, Min(0.3f)] float fuseSeconds = 1.6f;
        [SerializeField, Min(0.1f)] float flightSeconds = 0.7f;
        [SerializeField, Min(2f)] float throwRange = 9f;
        [SerializeField] GameObject model;
        // Fire: the ground burns for burnSeconds in the radius and sets everyone in it on fire (damage per second).
        [SerializeField, Min(0f)] float burnDamage;
        [SerializeField, Min(0f)] float burnSeconds;
        // Shock: enemies in the radius stand still this long.
        [SerializeField, Min(0f)] float stunSeconds;
        [SerializeField] GrenadeKind kind;
        // Smoke, decoy, mine: how long it lasts. Flash: how long it blinds. Sticky: how long it runs down.
        [SerializeField, Min(0f)] float effectSeconds;
        // How far it is heard (smoke, flash, decoy). A blast has its own noise. 25 and more counts as an explosion on some maps.
        [SerializeField, Min(0f)] float noiseRadius;

        public float Damage => damage;
        public float Radius => radius;
        public float FuseSeconds => Mathf.Max(flightSeconds, fuseSeconds);
        public float FlightSeconds => flightSeconds;
        public float ThrowRange => throwRange;
        public GameObject Model => model;
        public float BurnDamage => burnSeconds > 0f ? burnDamage : 0f;
        public float BurnSeconds => burnSeconds;
        public float StunSeconds => stunSeconds;
        public GrenadeKind Kind => kind;
        public float EffectSeconds => effectSeconds;
        public float NoiseRadius => noiseRadius;
        // Goes off as something else than an ordinary blast (SpecialGrenades).
        public bool IsSpecial => BurnDamage > 0f || stunSeconds > 0f || kind != GrenadeKind.Ordinary;

        // Full damage in the middle, a third of it at the edge, nothing outside.
        public float DamageAt(float distance)
        {
            if (distance > radius)
                return 0f;

            return damage * Mathf.Lerp(1f, 0.35f, Mathf.Clamp01(distance / radius));
        }

        public static GrenadeDefinition CreateRuntime(float damage, float radius)
        {
            var g = CreateInstance<GrenadeDefinition>();
            g.damage = damage;
            g.radius = radius;
            return g;
        }

        public static GrenadeDefinition CreateRuntime(GrenadeKind kind, float damage, float radius, float effectSeconds, float noiseRadius = 0f)
        {
            GrenadeDefinition g = CreateRuntime(damage, radius);
            g.kind = kind;
            g.effectSeconds = effectSeconds;
            g.noiseRadius = noiseRadius;
            return g;
        }
    }
}
