using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Characters
{
    // Which part of the character model an equipped item shows ("Gear_*", tools/blender/char_gear.py), what it covers on
    // the body, and how a weapon is held. An item can name its look itself (ItemDefinition.WornModel); an item nobody
    // listed here gets the look of its protection class, so new armor is never invisible.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GearLooks
    {
        public const string Prefix = "Gear_";
        // A look on several bones: "Gear_Vest_Heavy", "Gear_Vest_Heavy__Pelvis" ...
        public const string BoneSeparator = "__";

        // From this distance between grip and muzzle a weapon needs both hands.
        const float TwoHandedLength = 0.45f;

        static readonly Dictionary<string, string> ById = new Dictionary<string, string>
        {
            { "work_helmet", "Gear_Helm_Work" },
            { "raider_helmet", "Gear_Helm_Raider" },
            { "riot_helmet", "Gear_Helm_Riot" },
            { "scrap_vest", "Gear_Vest_Scrap" },
            { "plate_carrier", "Gear_Vest_Plate" },
            { "warlord_plate", "Gear_Vest_Heavy" },
            { "trail_boots", "Gear_Boots_Trail" },
            { "runner_boots", "Gear_Boots_Runner" },
            { "heavy_boots", "Gear_Boots_Heavy" },
        };

        // The model part for an equipped item, null if it shows nothing of its own (weapons are held, not worn).
        public static string For(ItemDefinition item)
        {
            if (item == null)
                return null;
            if (!string.IsNullOrEmpty(item.WornModel))
                return item.WornModel;
            if (ById.TryGetValue(item.Id, out string look))
                return look;

            float armor = item.DamageReduction;
            switch (item.EquipSlot)
            {
                case EquipSlot.Head: return armor < 0.11f ? "Gear_Helm_Work" : armor < 0.18f ? "Gear_Helm_Raider" : "Gear_Helm_Riot";
                case EquipSlot.Body:
                    return armor < 0.15f ? "Gear_Vest_Scrap" : armor < 0.22f ? "Gear_Vest_Police" : armor < 0.34f ? "Gear_Vest_Plate" : "Gear_Vest_Heavy";
                case EquipSlot.Feet: return armor < 0.08f ? "Gear_Boots_Trail" : armor < 0.13f ? "Gear_Boots_Runner" : "Gear_Boots_Heavy";
                default: return null;
            }
        }

        // The looks can be worn in other colors: the main color of a part (and its dark tone) becomes the item's own color
        // (ItemDefinition.WornColor), everything else (soles, straps, lamps) stays. White = as the model is.
        // tools/blender/make_goods2.py paints the icons by the same rule.
        const string MaterialPrefix = "Mat_Gear";
        const string DarkTone = "Dark";
        public const float DarkFactor = 0.68f;
        static readonly HashSet<string> MainColors = new HashSet<string> { "Main", "Leather", "Navy", "Olive", "Steel", "Teal" };

        public static Color Tint(string material, Color original, Color own)
        {
            if (own == Color.white || material == null || !material.StartsWith(MaterialPrefix, System.StringComparison.Ordinal))
                return original;

            string tone = material.Substring(MaterialPrefix.Length);
            bool dark = tone.EndsWith(DarkTone, System.StringComparison.Ordinal);
            if (!MainColors.Contains(dark ? tone.Substring(0, tone.Length - DarkTone.Length) : tone))
                return original;
            return dark ? new Color(own.r * DarkFactor, own.g * DarkFactor, own.b * DarkFactor, own.a) : own;
        }

        // True if this model part belongs to the look: the part itself or one of its pieces on another bone.
        public static bool BelongsTo(string part, string look) =>
            !string.IsNullOrEmpty(look) && part.StartsWith(look, System.StringComparison.Ordinal)
            && (part.Length == look.Length || string.CompareOrdinal(part, look.Length, BoneSeparator, 0, BoneSeparator.Length) == 0);

        // A broken vest has lost the plate on the right shoulder.
        public static bool LostWhenBroken(string part) => part.EndsWith(BoneSeparator + "ShoulderR", System.StringComparison.Ordinal);

        // Parts of the body that would poke through and are replaced by the look.
        public static bool Covers(string look, string bodyPart, bool broken)
        {
            if (string.IsNullOrEmpty(look))
                return false;
            if (look.StartsWith("Gear_Boots_"))
                return bodyPart.StartsWith("Boot") || bodyPart.StartsWith("Toecap") || (look == "Gear_Boots_Heavy" || look == "Gear_Boots_Exo") && bodyPart.StartsWith("Kneepad");
            // every vest with shoulders of its own
            if (look.StartsWith("Gear_Vest_") && look != "Gear_Vest_Scrap")
                return bodyPart == "ShoulderL" || bodyPart == "ShoulderR" && !broken;
            return false;
        }

        // A helmet takes the place of the hat. Only long hair hangs out below it, and not below a closed helmet.
        public static bool HelmetHidesHair(string helmet, string hairModel) =>
            !string.IsNullOrEmpty(helmet) && (hairModel != "Hair_Long" || Closed.Contains(helmet));

        static readonly HashSet<string> Closed = new HashSet<string> { "Gear_Helm_Riot", "Gear_Helm_Biker", "Gear_Helm_Gas", "Gear_Helm_Jugg" };

        // How far a vest pushes the backpack away from the back (metres in the model).
        public static float PackOffset(string vest)
        {
            switch (vest)
            {
                case "Gear_Vest_Scrap": return 0.035f;
                case "Gear_Vest_Police":
                case "Gear_Vest_Medic":
                case "Gear_Vest_Jacket": return 0.03f;
                case "Gear_Vest_Coat": return 0.04f;
                case "Gear_Vest_Poncho": return 0.06f;
                case "Gear_Vest_Plate": return 0.065f;
                case "Gear_Vest_Heavy": return 0.085f;
                default: return 0f;
            }
        }

        // The suppressor on the gun, null when there is none or it does not fit.
        public static GameObject MuzzleModel(Profile.Equipment worn)
        {
            ItemDefinition item = worn != null ? worn.Attachment(EquipSlot.Muzzle) : null;
            return item != null ? item.WorldModel : null;
        }

        // Rifles, shotguns and everything long is held with both hands, pistols with one.
        public static bool TwoHanded(ItemDefinition item)
        {
            if (item == null || item.WorldModel == null)
                return false;
            if (item.Weapon != null && item.Weapon.WeaponClass == WeaponClass.Rifle)
                return true;

            foreach (Transform t in item.WorldModel.GetComponentsInChildren<Transform>(true))
                if (t.name == "MuzzlePoint")
                    return Vector3.Distance(t.position, item.WorldModel.transform.position) >= TwoHandedLength;
            return false;
        }
    }
}
