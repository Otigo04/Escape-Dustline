using System;
using System.Collections.Generic;
using Dustline.Audio;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Loot
{
    // The kinds of guns a sight or suppressor goes on. Saved by number in the assets: only append.
    [Flags]
    public enum GunKinds
    {
        // on an item: fits everything
        None = 0,
        Pistol = 1,
        Revolver = 2,
        Smg = 4,
        Rifle = 8,
        Sniper = 16,
        Lmg = 32,
        Shotgun = 64,
        Energy = 128,
        // rail guns, launchers, crossbows, tools, torches
        Special = 256
    }

    // Which attachment goes on which gun. The kind of a gun comes from the same place as its sound, so a new gun needs no
    // entry here. An attachment that does not fit stays in its place and simply does nothing (Equipment.Modifiers).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class WeaponFit
    {
        static readonly Dictionary<WeaponDefinition, GunKinds> known = new Dictionary<WeaponDefinition, GunKinds>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => known.Clear();

        public static bool IsAttachment(EquipSlot slot) => slot == EquipSlot.Optic || slot == EquipSlot.Muzzle;

        // Asked every frame through GearEffects, so each gun is looked at once.
        public static GunKinds KindOf(WeaponDefinition weapon)
        {
            if (weapon == null)
                return GunKinds.None;
            if (!known.TryGetValue(weapon, out GunKinds kind))
                known[weapon] = kind = Look(weapon);
            return kind;
        }

        static GunKinds Look(WeaponDefinition weapon)
        {
            // quiet by nature (crossbow, nail gun), explosive or a flame: no barrel to screw anything on
            if (weapon.NoiseScale < 0.6f || weapon.BlastRadius > 0f || weapon.IsFlame || weapon.Pierce > 0)
                return GunKinds.Special;
            switch (WeaponSound.ShotKind(weapon))
            {
                case "pistol": return GunKinds.Pistol;
                case "revolver": return GunKinds.Revolver;
                case "smg": return GunKinds.Smg;
                case "rifle": return GunKinds.Rifle;
                case "sniper": return GunKinds.Sniper;
                case "lmg": return GunKinds.Lmg;
                case "shotgun":
                case "sawedoff": return GunKinds.Shotgun;
                case "energy": return GunKinds.Energy;
                default: return GunKinds.Special;
            }
        }

        // Without a gun in the hand everything fits: nothing to compare it with.
        public static bool Fits(ItemDefinition attachment, WeaponDefinition weapon) =>
            attachment == null || weapon == null || attachment.Fits == GunKinds.None || (attachment.Fits & KindOf(weapon)) != 0;

        static readonly (GunKinds kind, string name)[] KindNames =
        {
            (GunKinds.Pistol, "pistols"), (GunKinds.Revolver, "revolvers"), (GunKinds.Smg, "SMGs"), (GunKinds.Rifle, "rifles"),
            (GunKinds.Sniper, "sniper rifles"), (GunKinds.Lmg, "LMGs"), (GunKinds.Shotgun, "shotguns"), (GunKinds.Energy, "energy weapons"),
            (GunKinds.Special, "special weapons")
        };

        // "Fits pistols, SMGs"
        public static string Text(GunKinds fits) => fits == GunKinds.None ? "Fits every weapon" : "Fits " + Names(fits);

        // "pistols, SMGs"
        public static string Names(GunKinds kinds)
        {
            var names = new List<string>();
            foreach (var (kind, name) in KindNames)
                if ((kinds & kind) != 0)
                    names.Add(name);
            return string.Join(", ", names);
        }
    }
}
