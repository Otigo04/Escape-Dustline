using Dustline.Combat;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Raid
{
    // The one place that adds up what the worn, unbroken gear and the running stims change, with caps. The scripts ask here,
    // next to the skill tree. In a raid the raid's own gear counts, everywhere else the saved one.
    public static class GearEffects
    {
        public static GearModifiers Total(Equipment worn, ActiveBuffs buffs = null)
        {
            GearModifiers sum = worn != null ? worn.Modifiers : default;
            if (buffs != null)
                sum += buffs.Sum;
            return sum.Capped;
        }

        public static GearModifiers Now => Of(GameSession.Current);

        public static GearModifiers Of(GameState state)
        {
            RaidManager raid = RaidManager.Instance;
            return raid != null ? Total(raid.Gear, raid.Buffs) : Total(state?.Equipment);
        }

        // Multipliers, 1 = unchanged.
        public static float MoveSpeed => 1f + Now.MoveSpeed;
        public static float Healing => (1f + Now.Healing) * Contract.Healing;
        public static float Damage => 1f + Now.Damage;
        public static float Noise => (1f - Now.Noise) * Contract.Noise;
        public static float WeaponRange => 1f + Now.Range;

        // The gear that counts right now: the raid's own, else the saved one.
        public static Equipment Worn => RaidManager.Instance != null ? RaidManager.Instance.Gear : GameSession.Current?.Equipment;

        // A suppressed shot is still a shot: somebody this close always hears it.
        public const float QuietestShot = 5f;

        // How far a shot of the player is heard, in metres.
        public static float ShotNoise(float weaponNoise, float multipliers, float suppression)
        {
            float loud = NoiseBus.PlayerShot * weaponNoise * multipliers;
            return suppression <= 0f ? loud : Mathf.Min(loud, Mathf.Max(QuietestShot, loud * (1f - suppression)));
        }

        // The part of the damage that gets through armor and stims. They stack like armor pieces, up to the same cap.
        public static float DamageTaken(Equipment worn, ActiveBuffs buffs = null)
        {
            float armor = worn != null ? worn.DamageReduction : 0f;
            return 1f - Mathf.Min(1f - (1f - armor) * (1f - Total(worn, buffs).Armor), Equipment.ArmorCap);
        }
    }
}
