using System;

namespace Dustline.Loot
{
    // What kind of thing an item is, independent of its category. An item can have several tags.
    // Traders pay more for tags they like, loot spots prefer some tags, the swap board trades within a tag.
    [Flags]
    public enum ItemTag
    {
        None = 0,
        Tools = 1 << 0,
        Electric = 1 << 1,
        Chemical = 1 << 2,
        Medical = 1 << 3,
        Household = 1 << 4,
        Fuel = 1 << 5,
        Valuable = 1 << 6,
        Intel = 1 << 7,
        Trophy = 1 << 8
    }
}
