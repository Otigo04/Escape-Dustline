namespace Dustline.Combat
{
    // A component that changes the damage of a single hit before Health applies it (an armor plate in front, a vest that
    // goes off from a blast). Returns the factor for this hit, 1 = unchanged.
    public interface IDamageModifier
    {
        float DamageFactor(in DamageInfo info);
    }
}
