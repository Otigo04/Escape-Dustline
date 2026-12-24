namespace Dustline.World
{
    // How fast everybody walks, in one place: the player, all enemies and the wolves. The numbers in their assets stay
    // relative to each other. Bullets, the dodge and the charges of the bosses keep their speed.
    // What people have to outwalk goes along: the belts and the driverless combine.
    // The walk animation follows by itself, it is measured from the ground covered (CharacterVisual).
    public static class Pace
    {
        public const float Walk = 0.78f;
    }
}
