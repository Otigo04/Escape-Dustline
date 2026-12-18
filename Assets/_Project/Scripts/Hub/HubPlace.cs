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
        Elder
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
                case HubPlace.Elder: return "Camp Elder";
                default: return string.Empty;
            }
        }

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
                default: return HubPlace.None;
            }
        }
    }
}
