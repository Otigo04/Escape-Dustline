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
        // blast of a grenade, an explosive vest or a barrel: sets off other vests and barrels
        Explosive = 2
    }

    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly Team SourceTeam;
        public readonly Vector3 HitPoint;
        public readonly GameObject Source;
        public readonly DamageFlags Flags;
        // the faction of the shooter (scavenger or raider), None for the player and for blasts
        public readonly Faction SourceFaction;

        public DamageInfo(float amount, Team sourceTeam, Vector3 hitPoint = default, GameObject source = null, DamageFlags flags = DamageFlags.None,
            Faction sourceFaction = Faction.None)
        {
            Amount = amount;
            SourceTeam = sourceTeam;
            HitPoint = hitPoint;
            Source = source;
            Flags = flags;
            SourceFaction = sourceFaction;
        }

        public bool Has(DamageFlags flag) => (Flags & flag) != 0;
    }
}
