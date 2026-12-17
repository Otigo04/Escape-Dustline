using UnityEngine;

namespace Dustline.Combat
{
    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly Team SourceTeam;
        public readonly Vector3 HitPoint;
        public readonly GameObject Source;

        public DamageInfo(float amount, Team sourceTeam, Vector3 hitPoint = default, GameObject source = null)
        {
            Amount = amount;
            SourceTeam = sourceTeam;
            HitPoint = hitPoint;
            Source = source;
        }
    }
}
