using System;

namespace Dustline.Hub
{
    // The steps of the guided camp, in order. Saved as a number, so only add new steps with care.
    public enum CampStep
    {
        Storage,
        OpenStorage,
        WeaponForge,
        Craft,
        ArmorForge,
        Locker,
        OpenLocker,
        TraderPost,
        Trade,
        Raid,
        Done
    }

    // The rules of the camp tutorial, without any UI. A build step is done as soon as the building stands (so older
    // camps skip what they already have), every other step once the player has done the thing.
    public static class CampScript
    {
        // The id of the building this step asks for, or null.
        public static string BuildingFor(CampStep step)
        {
            switch (step)
            {
                case CampStep.Storage: return "storage";
                case CampStep.WeaponForge: return "weapon_forge";
                case CampStep.ArmorForge: return "armor_forge";
                case CampStep.Locker: return "container";
                case CampStep.TraderPost: return "trader_post";
                default: return null;
            }
        }

        // The place the player has to use in this step, or None.
        public static HubPlace PlaceFor(CampStep step)
        {
            switch (step)
            {
                case CampStep.OpenStorage: return HubPlace.Storage;
                case CampStep.Craft: return HubPlace.WeaponForge;
                case CampStep.OpenLocker: return HubPlace.Container;
                case CampStep.Trade: return HubPlace.Quartermaster;
                case CampStep.Raid: return HubPlace.RaidGate;
                default: return HubPlace.None;
            }
        }

        // The first step that is still open. "built" tells whether a building was ever built,
        // "done" whether the action of the current step just happened.
        public static CampStep Advance(CampStep step, Func<string, bool> built, bool done)
        {
            while (step < CampStep.Done)
            {
                string building = BuildingFor(step);
                if (building != null ? !built(building) : !done)
                    break;

                if (building == null)
                    done = false;
                step++;
            }

            return step;
        }
    }
}
