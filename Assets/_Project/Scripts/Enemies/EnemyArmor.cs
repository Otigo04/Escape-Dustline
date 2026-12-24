using Dustline.Combat;

namespace Dustline.Enemies
{
    // Who wears armor against bullets, for the grades of ammunition (Ballistics). It follows from what a type already is, so
    // new types need nothing: scavengers wear rags, bosses plates, and among the raiders the tough ones carry the steel
    // (Tank, Machine Gunner, Welder) while marksmen, medics and engineers travel light. Veterans and champions wear more.
    public static class EnemyArmor
    {
        public const float LightFrom = 80f, HeavyFrom = 120f;

        public static ArmorClass Of(EnemyRank rank, float maxHealth, EnemyTier tier = EnemyTier.Standard)
        {
            if (rank == EnemyRank.Boss || tier == EnemyTier.Champion)
                return ArmorClass.Heavy;
            ArmorClass own = rank == EnemyRank.Scavenger || maxHealth < LightFrom ? ArmorClass.None
                : maxHealth < HeavyFrom ? ArmorClass.Light : ArmorClass.Heavy;
            return own == ArmorClass.None && tier == EnemyTier.Veteran ? ArmorClass.Light : own;
        }
    }
}
