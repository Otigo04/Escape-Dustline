using Dustline.Combat;

namespace Dustline.Audio
{
    // Which shot and reload sounds a weapon uses. The name decides first (enemy weapons fire in slow bursts, so their
    // numbers say little), then the stats.
    public static class WeaponSound
    {
        public enum ReloadStyle { Magazine, Pistol, Rifle, Shells, Energy }

        public static string ShotKind(WeaponDefinition weapon)
        {
            if (weapon == null)
                return "pistol";
            return ShotKind(weapon.DisplayName, weapon.WeaponClass, weapon.Damage, weapon.FireInterval, weapon.Pellets,
                weapon.MagazineSize, weapon.HasBeam, weapon.Pierce);
        }

        public static string ShotKind(string name, WeaponClass weaponClass, float damage, float fireInterval, int pellets,
            int magazine, bool beam, int pierce)
        {
            string n = (name ?? string.Empty).ToLowerInvariant();
            if (pierce > 0 || n.Contains("rail"))
                return "railgun";
            if (beam || n.Contains("plasma") || n.Contains("arc ") || n.Contains("tesla") || n.Contains("laser"))
                return "energy";
            if (n.Contains("sawed") || n.Contains("sawn") || (pellets > 1 && magazine <= 2))
                return "sawedoff";
            if (pellets > 1 || n.Contains("shotgun") || n.Contains("scatter"))
                return "shotgun";
            if (n.Contains("lmg") || n.Contains("grinder") || n.Contains("minigun"))
                return "lmg";
            if (n.Contains("smg") || n.Contains("rattler"))
                return "smg";
            if (n.Contains("sniper") || n.Contains("hunting") || n.Contains("marksman") || n.Contains("longshot"))
                return "sniper";
            if (n.Contains("revolver") || n.Contains("cannon") || n.Contains("magnum"))
                return "revolver";
            if (n.Contains("rifle") || n.Contains("carbine") || n.Contains(" ar"))
                return damage >= 40f && fireInterval >= 0.9f ? "sniper" : "rifle";
            if (weaponClass == WeaponClass.Rifle)
                return fireInterval < 0.12f && magazine >= 50 ? "lmg" : "rifle";
            if (fireInterval < 0.15f)
                return "smg";
            return damage >= 20f ? "revolver" : "pistol";
        }

        public static ReloadStyle Reload(string shotKind)
        {
            switch (shotKind)
            {
                case "pistol":
                case "revolver":
                case "smg":
                    return ReloadStyle.Pistol;
                case "shotgun":
                case "sawedoff":
                    return ReloadStyle.Shells;
                case "energy":
                case "railgun":
                    return ReloadStyle.Energy;
                default:
                    return ReloadStyle.Rifle;
            }
        }

        // True if the weapon throws out a brass case after each shot.
        public static bool EjectsCasing(string shotKind) =>
            shotKind != "energy" && shotKind != "railgun" && shotKind != "sawedoff" && shotKind != "revolver";
    }
}
