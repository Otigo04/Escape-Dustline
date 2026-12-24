namespace Dustline.Loot
{
    // Where an equipment item is worn. None means it cannot be equipped.
    public enum EquipSlot
    {
        None,
        Weapon,
        Head,
        Body,
        Feet,
        Backpack,
        // a scope on the weapon (saved by name and number: only append)
        Optic,
        // a suppressor on the barrel
        Muzzle
    }
}
