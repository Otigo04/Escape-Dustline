using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;
using Dustline.Save;

namespace Dustline.Cheats
{
    public enum AmmoTier
    {
        Plain,
        ArmorPiercing,
        HollowPoint
    }

    // A ready loadout for the arena and the cheat menu. Items by catalog id; ids that do not exist are skipped.
    public sealed class LoadoutPreset
    {
        public string Name;
        public string Weapon;
        public AmmoTier Ammo = AmmoTier.Plain;
        public int Rounds = 300;
        // helmet, armor, boots, backpack
        public string[] Gear = Array.Empty<string>();
        // what goes into the backpack besides the rounds
        public (string id, int count)[] Supplies = Array.Empty<(string, int)>();
    }

    // The presets. Add or change entries here, the menu lists them in this order.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class LoadoutPresets
    {
        public static readonly LoadoutPreset[] All =
        {
            new LoadoutPreset
            {
                Name = "Pistol", Weapon = "scrap_pistol", Ammo = AmmoTier.Plain, Rounds = 150,
                Gear = new[] { "scrap_vest", "pack_small" },
                Supplies = new[] { ("bandage", 4), ("frag_grenade", 2) }
            },
            new LoadoutPreset
            {
                Name = "Rifle + AP", Weapon = "dustline_ar", Ammo = AmmoTier.ArmorPiercing, Rounds = 400,
                Gear = new[] { "raider_helmet", "plate_carrier", "runner_boots", "pack_scout" },
                Supplies = new[] { ("medkit", 4), ("frag_grenade", 4) }
            },
            new LoadoutPreset
            {
                Name = "Heavy (LMG + grenades)", Weapon = "grinder_lmg", Ammo = AmmoTier.HollowPoint, Rounds = 800,
                Gear = new[] { "riot_helmet", "warlord_plate", "heavy_boots", "pack_big" },
                Supplies = new[] { ("frag_grenade", 20), ("medkit", 6), ("adrenaline", 3) }
            },
            new LoadoutPreset
            {
                Name = "Rail Gun (energy)", Weapon = "rail_gun", Ammo = AmmoTier.ArmorPiercing, Rounds = 300,
                Gear = new[] { "riot_helmet", "plate_carrier", "trail_boots", "pack_scout" },
                Supplies = new[] { ("medkit", 4), ("frag_grenade", 4) }
            },
            new LoadoutPreset
            {
                Name = "Shotgun", Weapon = "sawed_off", Ammo = AmmoTier.HollowPoint, Rounds = 200,
                Gear = new[] { "work_helmet", "scrap_vest", "runner_boots", "pack_small" },
                Supplies = new[] { ("bandage", 6), ("frag_grenade", 3) }
            },
            new LoadoutPreset
            {
                Name = "Full kit", Weapon = "plasma_rifle", Ammo = AmmoTier.ArmorPiercing, Rounds = 600,
                Gear = new[] { "riot_helmet", "warlord_plate", "heavy_boots", "pack_big" },
                Supplies = new[] { ("frag_grenade", 15), ("medkit", 10), ("adrenaline", 5), ("painkillers", 5) }
            },
        };

        public static LoadoutPreset Get(string name) => Array.Find(All, p => p.Name == name) ?? All[0];

        // The round for this ammo type and tier: AP ids end in "_ap", HP ids in "_hp", plain ones have neither.
        // Falls back to any round of the type.
        public static ItemDefinition PickAmmo(ItemCatalog catalog, AmmoType type, AmmoTier tier)
        {
            if (catalog == null || type == AmmoType.None)
                return null;

            ItemDefinition any = null;
            foreach (ItemDefinition item in catalog.Items)
            {
                if (item == null || item.AmmoType != type)
                    continue;
                any ??= item;
                if (TierOf(item) == tier)
                    return item;
            }

            return any;
        }

        public static AmmoTier TierOf(ItemDefinition ammo)
        {
            string id = ammo != null ? ammo.Id : string.Empty;
            if (id.EndsWith("_ap", StringComparison.OrdinalIgnoreCase))
                return AmmoTier.ArmorPiercing;
            if (id.EndsWith("_hp", StringComparison.OrdinalIgnoreCase))
                return AmmoTier.HollowPoint;
            return AmmoTier.Plain;
        }

        // Wears the preset's weapon and gear (like new) and packs the backpack with rounds and supplies.
        // The old backpack content is dropped: use this on a throwaway state (arena) or knowingly.
        // Returns the ids that were not found in the catalog.
        public static List<string> Apply(GameState state, ItemCatalog catalog, LoadoutPreset preset)
        {
            var missing = new List<string>();
            if (state == null || catalog == null || preset == null)
                return missing;

            state.Backpack.TakeAll();

            var wear = new List<string> { preset.Weapon };
            wear.AddRange(preset.Gear);
            foreach (string id in wear)
            {
                if (string.IsNullOrEmpty(id))
                    continue;
                if (catalog.TryGet(id, out ItemDefinition item) && item.IsEquipment)
                    state.Equipment.Set(item.EquipSlot, item);
                else
                    missing.Add(id);
            }

            // the bigger backpack has to be on first, so the rounds fit
            state.Backpack.TakeAll();
            WeaponDefinition weapon = state.Equipment.Weapon;
            ItemDefinition ammo = weapon != null ? PickAmmo(catalog, weapon.AmmoType, preset.Ammo) : null;
            if (ammo != null && preset.Rounds > 0)
                state.Backpack.Add(ammo, preset.Rounds);

            foreach (var (id, count) in preset.Supplies)
            {
                if (catalog.TryGet(id, out ItemDefinition item))
                    state.Backpack.Add(item, count);
                else
                    missing.Add(id);
            }

            return missing;
        }
    }
}
