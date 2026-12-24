namespace Dustline.Combat
{
    // Grade of a round. Plain is the measure for everything; the other two are better against some and worse against others.
    public enum AmmoTier
    {
        Plain,
        ArmorPiercing,
        HollowPoint
    }

    // What a body wears against bullets (EnemyArmor says who wears what).
    public enum ArmorClass
    {
        None,
        Light,
        Heavy
    }

    // How the grades of rounds get along with armor. The strength of a round (ItemDefinition.AmmoDamage) is what it does to a
    // body without armor, compared with the plain one (AP 0.9, HP 1.25 or 1.2); this factor comes on top:
    //            none   light   heavy
    //   plain    1.00   1.00    1.00
    //   AP       0.90   1.08    1.22
    //   HP       1.25   0.90    0.63
    // Checked with tools/combat/ammo-table.js.
    public static class Ballistics
    {
        public static float ArmorFactor(AmmoTier round, ArmorClass armor)
        {
            switch (round)
            {
                case AmmoTier.ArmorPiercing:
                    return armor == ArmorClass.Heavy ? 1.35f : armor == ArmorClass.Light ? 1.2f : 1f;
                case AmmoTier.HollowPoint:
                    return armor == ArmorClass.Heavy ? 0.5f : armor == ArmorClass.Light ? 0.72f : 1f;
                default:
                    return 1f;
            }
        }
    }
}
