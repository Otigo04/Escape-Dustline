using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Save;

namespace Dustline.Loot
{
    // Which gun fires which ammunition, in words and pictures for the item details. All of it is read from the weapons
    // and rounds themselves, so new ones need no entry here.
    public static class AmmoGuide
    {
        const int NamesShown = 3;

        // The ordinary round for this type, the one a picture of the ammunition shows. Null for None.
        public static ItemDefinition PlainRound(ItemCatalog items, AmmoType type)
        {
            if (items == null || type == AmmoType.None)
                return null;
            foreach (ItemDefinition item in items.Items)
                if (item != null && item.AmmoType == type && item.AmmoTier == AmmoTier.Plain)
                    return item;
            return null;
        }

        // The ammunition of a gun item, null for everything else.
        public static ItemDefinition RoundFor(ItemCatalog items, ItemDefinition gun) =>
            gun != null && gun.Weapon != null ? PlainRound(items, gun.Weapon.AmmoType) : null;

        // The kinds of guns in the game that fire it.
        public static GunKinds Users(ItemCatalog items, AmmoType type)
        {
            var kinds = GunKinds.None;
            if (items == null || type == AmmoType.None)
                return kinds;
            foreach (ItemDefinition item in items.Items)
                if (item != null && item.Weapon != null && item.Weapon.AmmoType == type)
                    kinds |= WeaponFit.KindOf(item.Weapon);
            return kinds;
        }

        // The player's own guns that fire it, each kind once: the one in the hand first, then backpack, cases and storage.
        public static List<ItemDefinition> OwnedGuns(GameState state, AmmoType type)
        {
            var guns = new List<ItemDefinition>();
            if (state == null || type == AmmoType.None)
                return guns;

            void Look(ItemDefinition item)
            {
                if (item != null && item.Weapon != null && item.Weapon.AmmoType == type && !guns.Contains(item))
                    guns.Add(item);
            }

            Look(state.Equipment.Get(EquipSlot.Weapon));
            foreach (GridInventory.Entry e in state.Backpack.Entries)
                Look(e.Item);
            foreach (GridInventory.Entry e in state.Owned.InTakeOrder())
                Look(e.Item);
            return guns;
        }

        // "For your Scrap Pistol, Nail Gun and 2 more", or the kinds of guns if the player has none for it.
        public static string UsersText(IReadOnlyList<ItemDefinition> owned, GunKinds kinds)
        {
            if (owned.Count == 0)
                return kinds == GunKinds.None ? "" : $"For {WeaponFit.Names(kinds)}. You own none";

            var names = new List<string>();
            for (int i = 0; i < owned.Count && i < NamesShown; i++)
                names.Add(owned[i].DisplayName);
            string more = owned.Count > NamesShown ? $" and {owned.Count - NamesShown} more" : "";
            return $"For your {string.Join(", ", names)}{more}";
        }
    }
}
