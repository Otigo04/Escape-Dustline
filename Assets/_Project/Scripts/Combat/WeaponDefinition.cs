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

        public string DisplayName => displayName;
        public WeaponClass WeaponClass => weaponClass;
        public float Damage => damage;
        public float FireInterval => fireInterval;
        public float Range => range;
        public float ProjectileSpeed => projectileSpeed;
        public float SpreadDegrees => spreadDegrees;
        public Projectile ProjectilePrefab => projectilePrefab;
    }
}
