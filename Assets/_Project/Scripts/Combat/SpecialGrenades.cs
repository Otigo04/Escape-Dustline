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

        // harm 0: a friend threw it, whose own device does the damage. Stun and flash work here all the same.
        public static bool Explode(GrenadeDefinition definition, Vector3 at, Team team, Faction faction, GameObject source, System.Action<Health> hit, float harm = 1f)
        {
            if (definition == null || !definition.IsSpecial)
                return false;

            if (definition.Kind != GrenadeKind.Ordinary)
            {
                Gadget(definition, at, team, faction, source, hit, harm);
                return true;
            }

            NoiseBus.Emit(at, NoiseBus.Explosion * 0.6f);
            foreach (Health health in new List<Health>(Health.Active))
            {
                if (!Reaches(at, health, definition.Radius) || !Factions.CanHurt(team, faction, health.Team, health.Faction) || Blast.Shielded(at, health))
                    continue;

                Vector3 offset = health.transform.position - at;
                offset.y = 0f;
                DamageFlags flags = DamageFlags.Shown | (definition.StunSeconds > 0f ? DamageFlags.None : DamageFlags.Explosive);
                var info = new DamageInfo(definition.DamageAt(offset.magnitude), team, health.transform.position, source, flags, faction);
                if (harm > 0f && !health.TakeDamage(info))
                    continue;
                StunStatus.Apply(health, definition.StunSeconds);
                hit?.Invoke(health);
            }

            Destructible.BlastAll(at, definition.Damage * harm, definition.Radius, source);
            Vector3 ground = at;
            ground.y = Storeys.GroundAt(at, 0f);
            if (definition.StunSeconds > 0f)
                CombatFx.Shock(ground, definition.Radius);
            if (definition.BurnDamage > 0f)
            {
                CombatFx.FireBurst(ground, definition.Radius);
                BurnPatch.Create(ground, definition.Radius, definition.BurnDamage * harm, definition.BurnSeconds, source);
                // standing crop catches fire, on Harvest Fields only; how much may burn in a raid is up to the field
                if (ground.y < 1f)
                    Raid.Wheat.Ignite(ground, definition.Radius, CropHeat);
            }

            return true;
        }

        // Smoke, flash, decoy, mine and sticky bomb: what is there once it has landed.
        static void Gadget(GrenadeDefinition definition, Vector3 at, Team team, Faction faction, GameObject source, System.Action<Health> hit, float harm)
        {
            Vector3 ground = at;
            ground.y = Storeys.GroundAt(at, 0f);
            switch (definition.Kind)
            {
                case GrenadeKind.Smoke:
                    NoiseBus.Emit(at, definition.NoiseRadius);
                    SmokeCloud.Create(ground, definition.Radius, definition.EffectSeconds);
                    Dustline.Audio.Sfx.Play("smoke_hiss", ground);
                    break;
                case GrenadeKind.Flash:
                    Flash(definition, at, ground, team, faction, source, hit, harm);
                    break;
                case GrenadeKind.Decoy:
                    NoiseDecoy.Create(ground, definition);
                    break;
                case GrenadeKind.Mine:
                    PlacedCharge.Mine(definition, ground, team, faction, source, hit).Harm = harm;
                    break;
                default:
                    PlacedCharge.Sticky(definition, at, ground, team, faction, source, hit).Harm = harm;
                    break;
            }
        }

        // Blinds everyone hostile who has it in sight, the player too when he stands close (his own as well).
        static void Flash(GrenadeDefinition definition, Vector3 at, Vector3 ground, Team team, Faction faction, GameObject source, System.Action<Health> hit, float harm)
        {
            NoiseBus.Emit(at, definition.NoiseRadius);
            foreach (Health health in new List<Health>(Health.Active))
            {
                if (health != null && health.Team == Team.Player)
                {
                    if (Storeys.Same(at, health.transform.position))
                        PlayerGlare.Flash(at, definition.Radius, health);
                    continue;
                }

                if (!Reaches(at, health, definition.Radius) || !Factions.CanHurt(team, faction, health.Team, health.Faction) || Blast.Shielded(at, health))
                    continue;
                var info = new DamageInfo(definition.Damage, team, health.transform.position, source, DamageFlags.Shown, faction);
                if (harm > 0f && !health.TakeDamage(info))
                    continue;
                FlashStatus.Apply(health, definition.EffectSeconds);
                hit?.Invoke(health);
            }

            CombatFx.Flashbang(ground, definition.Radius);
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
