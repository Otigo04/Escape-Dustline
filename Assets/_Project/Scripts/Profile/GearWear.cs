using Dustline.Loot;
using UnityEngine;

namespace Dustline.Profile
{
    // Wear of the worn gear (docs/analyse-progression.md, F3 and T3). The weapon, its suppressor and the armor pieces lose durability with every
    // raid; the backpack and the sight do not. Wear is the used-up share (0 = like new, 1 = broken), so a save without it means "like new".
    // A death can also cost a piece for good (GearLoss). A broken piece does not vanish: it stays where it is, gives nothing (no armor, the weapon is not used) and cannot be put on
    // until it is repaired in the forge.
    public static class GearWear
    {
        // Feedback 0.6.1 (too much money): a raid wears gear down three times as fast as before, so repairs are a steady cost.
        public const float PerExtraction = 0.03f;
        public const float PerDeath = 0.25f;
        // Repair costs this share of the buy price for the whole durability.
        public const float RepairShare = 0.2f;
        // Gear no trader sells is repaired as if it cost this many times its sell value (it used to be nearly free).
        public const int UnsoldPriceFactor = 15;

        public static bool Wears(EquipSlot slot) =>
            slot == EquipSlot.Weapon || slot == EquipSlot.Head || slot == EquipSlot.Body || slot == EquipSlot.Feet || slot == EquipSlot.Muzzle;

        public static bool Wears(ItemDefinition item) => item != null && item.IsEquipment && Wears(item.EquipSlot);

        public static bool IsBroken(float wear) => wear >= 0.999f;

        public static float Clamp(float wear) => Mathf.Clamp01(wear);

        // Worn gear sells for less: price x (1 - 0.5 x wear). Broken still gets half.
        public const float SellLossAtBroken = 0.5f;
        public static float SellFactor(float wear) => 1f - SellLossAtBroken * Clamp(wear);

        // The raid briefing warns below this durability (share left).
        public const float WarnBelowDurability = 0.3f;

        public static bool IsWornOut(float wear) => 1f - Clamp(wear) < WarnBelowDurability;

        // One line per worn piece that is broken or below 30 % durability. Never blocks the raid.
        public static System.Collections.Generic.List<string> Warnings(Equipment equipment)
        {
            var lines = new System.Collections.Generic.List<string>();
            if (equipment == null)
                return lines;

            foreach (var pair in equipment.All)
                if (Wears(pair.Key) && pair.Value != null && IsWornOut(equipment.WearOf(pair.Key)))
                    lines.Add($"Your {pair.Value.DisplayName} is worn out - repair at the Forge");
            return lines;
        }

        // Durability in whole percent, as shown to the player.
        public static int Percent(float wear) => Mathf.Clamp(Mathf.RoundToInt((1f - Clamp(wear)) * 100f), 0, 100);

        static int RepairPrice(ItemDefinition item) => item.BuyPrice > 0 ? item.BuyPrice : item.SellValue * UnsoldPriceFactor;

        // Coins to make the piece like new: ceil(price x lost share x 0.2). Nothing worn costs nothing.
        public static int RepairCost(ItemDefinition item, float wear)
        {
            if (item == null || wear <= 0f)
                return 0;

            return Mathf.Max(1, Mathf.CeilToInt(RepairPrice(item) * Clamp(wear) * RepairShare - 0.0001f));
        }
    }
}
