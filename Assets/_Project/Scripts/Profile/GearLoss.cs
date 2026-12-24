using System;
using System.Collections.Generic;
using Dustline.Loot;

namespace Dustline.Profile
{
    // What a death costs besides the backpack: every worn piece rolls on its own and may stay behind for good. All numbers
    // are here. The result is applied by GameState.LoseGear, the same way for a death in the raid and for a raid the app was
    // closed in. Nothing is lost in the tutorial. Skins, outfits and the safe container are never touched.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GearLoss
    {
        // Chance of each worn piece, and how many can go in one death. No piece lost at all is meant to happen.
        public const float Chance = 0.3f;
        public const int MaxPieces = 2;
        // new players lose less
        public const int BeginnerBelowLevel = 5;
        public const int MaxPiecesBeginner = 1;

        // Everything that is worn, in the order it is shown. The roll goes through it too, so one seed always gives one result.
        public static readonly EquipSlot[] Slots =
        {
            EquipSlot.Weapon, EquipSlot.Optic, EquipSlot.Muzzle, EquipSlot.Head, EquipSlot.Body, EquipSlot.Feet, EquipSlot.Backpack
        };

        public static int MaxFor(int level) => level < BeginnerBelowLevel ? MaxPiecesBeginner : MaxPieces;

        // The slots whose piece is lost. spared: a slot that does not roll (the last weapon, see GameState.LoseGear).
        public static List<EquipSlot> Roll(Equipment worn, int level, Random random, EquipSlot spared = EquipSlot.None)
        {
            var hit = new List<EquipSlot>();
            foreach (EquipSlot slot in Slots)
                if (slot != spared && worn.Get(slot) != null && random.NextDouble() < Chance)
                    hit.Add(slot);

            // too many: chance picks who stays behind, not the order of the slots
            while (hit.Count > MaxFor(level))
                hit.RemoveAt(random.Next(hit.Count));
            return hit;
        }

        // What the shop says wherever gear can come out of a purchase.
        public const string ShopNote = "Weapons, armor and backpacks are ordinary gear: if you die in a raid, they can be lost for good. " +
                                       "Skins and outfits are never lost.";

        // The short line before a raid.
        public static string Hint(int level) =>
            MaxFor(level) == 1 ? "If you die, 1 worn piece can be lost." : $"If you die, up to {MaxFor(level)} worn pieces can be lost.";
    }

    // What happened to the worn gear in a death.
    public sealed class GearLossReport
    {
        // gone for good
        public List<ItemStack> Lost { get; } = new List<ItemStack>();
        // came back, worn down
        public List<ItemStack> Kept { get; } = new List<ItemStack>();
        // the weapon the camp lends when no usable one is left, else null
        public ItemDefinition Lent { get; set; }

        public string LostNames() => string.Join(", ", Lost.ConvertAll(s => s.Item.DisplayName));
    }
}
