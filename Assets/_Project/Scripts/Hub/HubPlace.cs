namespace Dustline.Hub
{
    // Everything in the hub the player can walk up to and use.
    public enum HubPlace
    {
        None,
        Storage,
        WeaponForge,
        ArmorForge,
        Container,
        RaidGate,
        Quartermaster,
        Tailor,
        Elder,
        WeaponDealer,
        ArmorDealer,
        ScrapDealer,
        Trophies,
        ClanPost
    }

    public static class HubPlaceInfo
    {
        public static string Title(HubPlace place)
        {
            switch (place)
            {
                case HubPlace.Storage: return "Storage";
                case HubPlace.WeaponForge: return "Weapon Forge";
                case HubPlace.ArmorForge: return "Armor Forge";
                case HubPlace.Container: return "Locker";
                case HubPlace.RaidGate: return "Trail Out";
                case HubPlace.Quartermaster: return "Quartermaster";
                case HubPlace.Tailor: return "Tailor";
                case HubPlace.Elder: return "Mara";
                case HubPlace.WeaponDealer: return "Weapon Dealer";
                case HubPlace.ArmorDealer: return "Armor Dealer";
                case HubPlace.ScrapDealer: return "Scrap Dealer";
                case HubPlace.Trophies: return "Trophy Wall";
                case HubPlace.ClanPost: return "Clan Post";
                default: return string.Empty;
            }
        }

        // The place in a sentence: "Mara", "the Storage".
        public static string Named(HubPlace place) => place == HubPlace.Elder ? Title(place) : "the " + Title(place);

        // Text of the interact button while the player stands at the place.
        public static string Action(HubPlace place)
        {
            switch (place)
            {
                case HubPlace.Storage: return "Open Storage";
                case HubPlace.WeaponForge: return "Craft Weapons";
                case HubPlace.ArmorForge: return "Craft Armor";
                case HubPlace.Container: return "Equipment";
                case HubPlace.RaidGate: return "Go on Raid";
                case HubPlace.Quartermaster: return "Trade";
                case HubPlace.Tailor: return "Change Look";
                case HubPlace.Elder: return "Talk";
                case HubPlace.WeaponDealer:
                case HubPlace.ArmorDealer:
                case HubPlace.ScrapDealer: return "Sell";
                case HubPlace.Trophies: return "Look";
                case HubPlace.ClanPost: return "Clan";
                default: return string.Empty;
            }
        }

        // Which place a building of the base is. Matches the ids of the building definitions.
        public static HubPlace ForBuilding(string buildingId)
        {
            switch (buildingId)
            {
                case "storage": return HubPlace.Storage;
                case "weapon_forge": return HubPlace.WeaponForge;
                case "armor_forge": return HubPlace.ArmorForge;
                case "container": return HubPlace.Container;
                case "trader_post": return HubPlace.Quartermaster;
                case "tailor_tent": return HubPlace.Tailor;
                case "weapon_dealer": return HubPlace.WeaponDealer;
                case "armor_dealer": return HubPlace.ArmorDealer;
                case "scrap_dealer": return HubPlace.ScrapDealer;
                case "clan_post": return HubPlace.ClanPost;
                default: return HubPlace.None;
            }
        }

        // The trader at a place, or null. Quartermaster and the three dealers buy loot.
        public static Dustline.Trading.Dealer DealerAt(HubPlace place)
        {
            switch (place)
            {
                case HubPlace.Quartermaster: return Dustline.Trading.Dealers.For("trader_post");
                case HubPlace.WeaponDealer: return Dustline.Trading.Dealers.For("weapon_dealer");
                case HubPlace.ArmorDealer: return Dustline.Trading.Dealers.For("armor_dealer");
                case HubPlace.ScrapDealer: return Dustline.Trading.Dealers.For("scrap_dealer");
                default: return null;
            }
        }
    }
}
