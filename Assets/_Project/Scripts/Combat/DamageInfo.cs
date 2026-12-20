using UnityEngine;

namespace Dustline.Combat
{
    // What kind of hit it was, for armor plates and explosive vests.
    [System.Flags]
    public enum DamageFlags
    {
        None = 0,
        // goes through armor plates and bodies (Rail Gun)
        Piercing = 1,
        // blast of a grenade or an explosive vest: sets off other vests
        Explosive = 2
    }

    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly Team SourceTeam;
        public readonly Vector3 HitPoint;
        public readonly GameObject Source;
        public readonly DamageFlags Flags;

        public DamageInfo(float amount, Team sourceTeam, Vector3 hitPoint = default, GameObject source = null, DamageFlags flags = DamageFlags.None)
        {
            Amount = amount;
            SourceTeam = sourceTeam;
            HitPoint = hitPoint;
            Source = source;
            Flags = flags;
        }

        public bool Has(DamageFlags flag) => (Flags & flag) != 0;
    }
}
