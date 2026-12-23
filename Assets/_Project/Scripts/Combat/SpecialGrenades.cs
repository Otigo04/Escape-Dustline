using System.Collections.Generic;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Combat
{
    // Grenades that do more than a blast (GrenadeDefinition.IsSpecial): the Fire Bottle breaks and leaves a burning patch,
    // the Shock Grenade stuns. Grenade asks Explode first; false means an ordinary blast.
    public static class SpecialGrenades
    {
        // how many cells far a crop fire of the Fire Bottle runs at most (Wheat.Ignite)
        const int CropHeat = 40;

        public static bool Explode(GrenadeDefinition definition, Vector3 at, Team team, Faction faction, GameObject source, System.Action<Health> hit)
        {
            if (definition == null || !definition.IsSpecial)
                return false;

            NoiseBus.Emit(at, NoiseBus.Explosion * 0.6f);
            foreach (Health health in new List<Health>(Health.Active))
            {
                if (!Reaches(at, health, definition.Radius) || !Factions.CanHurt(team, faction, health.Team, health.Faction) || Blast.Shielded(at, health))
                    continue;

                Vector3 offset = health.transform.position - at;
                offset.y = 0f;
                DamageFlags flags = definition.StunSeconds > 0f ? DamageFlags.None : DamageFlags.Explosive;
                var info = new DamageInfo(definition.DamageAt(offset.magnitude), team, health.transform.position, source, flags, faction);
                if (!health.TakeDamage(info))
                    continue;
                StunStatus.Apply(health, definition.StunSeconds);
                hit?.Invoke(health);
            }

            Destructible.BlastAll(at, definition.Damage, definition.Radius, source);
            Vector3 ground = at;
            ground.y = Storeys.GroundAt(at, 0f);
            if (definition.StunSeconds > 0f)
                CombatFx.Shock(ground, definition.Radius);
            if (definition.BurnDamage > 0f)
            {
                CombatFx.FireBurst(ground, definition.Radius);
                BurnPatch.Create(ground, definition.Radius, definition.BurnDamage, definition.BurnSeconds, source);
                // standing crop catches fire, on Harvest Fields only; how much may burn in a raid is up to the field
                if (ground.y < 1f)
                    Raid.Wheat.Ignite(ground, definition.Radius, CropHeat);
            }

            return true;
        }

        // Inside the circle (flat), alive and on the same storey.
        public static bool Reaches(Vector3 at, Health body, float radius)
        {
            if (body == null || body.IsDead || !Storeys.Same(at, body.transform.position))
                return false;
            Vector3 offset = body.transform.position - at;
            offset.y = 0f;
            return offset.sqrMagnitude <= radius * radius;
        }
    }
}
