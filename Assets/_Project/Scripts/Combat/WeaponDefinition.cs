using UnityEngine;

namespace Dustline.Combat
{
    // Weapon classes from the GDD. The slice only uses Pistol.
    public enum WeaponClass
    {
        Melee,
        Pistol,
        Rifle
    }

    // Which ammunition a weapon uses. None means it never runs dry (enemies).
    public enum AmmoType
    {
        None,
        Pistol,
        Rifle,
        Energy
    }

    // Static weapon data. Enemies use the same asset type, so their shots are tuned the same way.
    [CreateAssetMenu(menuName = "Dustline/Weapon", fileName = "Weapon")]
    public class WeaponDefinition : ScriptableObject
    {
        [SerializeField] string displayName = "Weapon";
        [SerializeField] WeaponClass weaponClass = WeaponClass.Pistol;
        [SerializeField, Min(0f)] float damage = 10f;
        [SerializeField, Min(0.05f)] float fireInterval = 0.5f;
        [SerializeField, Min(0.5f)] float range = 10f;
        [SerializeField, Min(1f)] float projectileSpeed = 20f;
        [SerializeField, Range(0f, 45f)] float spreadDegrees = 2f;
        [SerializeField] Projectile projectilePrefab;
        [SerializeField] AmmoType ammoType = AmmoType.None;
        [SerializeField, Min(1)] int magazineSize = 12;
        [SerializeField, Min(0.1f)] float reloadSeconds = 1.6f;
        // Shotguns: several projectiles leave at once, one round is used.
        [SerializeField, Min(1)] int pellets = 1;
        // Energy weapons: the color of the beam. Fully transparent means an ordinary bullet.
        [SerializeField] Color beamColor = new Color(0f, 0f, 0f, 0f);
        // Several shots per trigger pull. For the player the fire interval counts from burst to burst.
        [SerializeField, Min(1)] int burstCount = 1;
        [SerializeField, Min(0.02f)] float burstInterval = 0.12f;
        // How many bodies a shot goes through after the first (Rail Gun). Above 0 the shot also ignores armor plates.
        [SerializeField, Min(0)] int pierce;
        // Fire: damage per second on the body that was hit, and for how long (BurnStatus). 0 = no fire.
        [SerializeField, Min(0f)] float burnDamage;
        [SerializeField, Min(0f)] float burnSeconds;
        // Lightning: how many more bodies a hit jumps to, how far, and the share of the damage each of them takes (ChainHit).
        [SerializeField, Min(0)] int chainTargets;
        [SerializeField, Min(0f)] float chainRange;
        [SerializeField, Range(0f, 1f)] float chainFactor;
        // Launchers: the shot goes off where it lands and hurts everyone hostile in this radius.
        [SerializeField, Min(0f)] float blastRadius;
        // How far the player's shot is heard, as a share of the ordinary noise.
        [SerializeField, Min(0f)] float noiseScale = 1f;

        public string DisplayName => displayName;
        public WeaponClass WeaponClass => weaponClass;
        public float Damage => damage;
        public float FireInterval => fireInterval;
        public float Range => range;
        public float ProjectileSpeed => projectileSpeed;
        public float SpreadDegrees => spreadDegrees;
        public Projectile ProjectilePrefab => projectilePrefab;
        public AmmoType AmmoType => ammoType;
        public int MagazineSize => Mathf.Max(1, magazineSize);
        public float ReloadSeconds => Mathf.Max(0.1f, reloadSeconds);
        public int Pellets => Mathf.Max(1, pellets);
        public bool HasBeam => beamColor.a > 0f;
        public Color BeamColor => beamColor;
        public int BurstCount => Mathf.Max(1, burstCount);
        public float BurstInterval => Mathf.Max(0.02f, burstInterval);
        public int Pierce => Mathf.Max(0, pierce);
        public float BurnDamage => Mathf.Max(0f, burnDamage);
        public float BurnSeconds => Mathf.Max(0f, burnSeconds);
        public int ChainTargets => Mathf.Max(0, chainTargets);
        public float ChainRange => Mathf.Max(0f, chainRange);
        public float ChainFactor => Mathf.Clamp01(chainFactor);
        public float BlastRadius => Mathf.Max(0f, blastRadius);
        public float NoiseScale => Mathf.Max(0f, noiseScale);
        // Rounds per second in the player's hands while the trigger is held.
        public float RoundsPerSecond => BurstCount / Mathf.Max(0.05f, fireInterval);
        // A crossbow: no powder, so no flash, no smoke, no shell and no bang.
        public bool IsSilent => NoiseScale < 0.3f;
        // A stream of flame: many weak hits, shown as fire instead of bullet impacts.
        public bool IsFlame => burnDamage > 0f && pellets > 1;
    }
}
