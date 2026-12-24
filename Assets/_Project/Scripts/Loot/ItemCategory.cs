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
        Component,
        // Quest items (questline masterplan 4.4): no price, not sold, not in the safe container, gone after the turn-in.
        Quest,
        // Opens one locked room of one map (Raid/Keys). At home it hangs on the key ring (KeyRing), never in the storage.
        Key,
        // Teaches a recipe (Economy.BlueprintPlan), used up by learning it at home (Crafting.Blueprints).
        Blueprint
    }
}
