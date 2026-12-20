namespace Dustline.Loot
{
    // Loot categories from the GDD.
    public enum ItemCategory
    {
        Consumable,
        Material,
        Valuable,
        Equipment,
        Ammo,
        Throwable,
        // Added for the economy. New values only ever go at the end: Unity saves enums as numbers.
        Barter,
        Component
    }
}
