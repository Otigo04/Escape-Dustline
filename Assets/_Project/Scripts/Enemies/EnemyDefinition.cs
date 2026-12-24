using Dustline.Combat;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Enemies
{
    public enum EnemyRank
    {
        Scavenger,
        Raider,
        Boss
    }

    // How a type fights (RangedEnemy): the gunner keeps its distance, the tank walks in behind a plate and sprays long bursts,
    // the bomber runs at the player and goes off, the stormer rushes in zigzag with a scattergun, the marksman shoots far
    // after a long laser telegraph.
    public enum EnemyRole
    {
        Gunner,
        Tank,
        Bomber,
        Stormer,
        Marksman
    }

    // Static data of one enemy type. Values are placeholders until balancing (GDD).
    [CreateAssetMenu(menuName = "Dustline/Enemy", fileName = "Enemy")]
    public class EnemyDefinition : ScriptableObject
    {
        [SerializeField] string displayName = "Enemy";
        [SerializeField] EnemyRank rank = EnemyRank.Scavenger;
        [SerializeField, Min(1f)] float maxHealth = 40f;
        [SerializeField, Min(0.1f)] float moveSpeed = 3.5f;
        [SerializeField, Min(1f)] float detectionRange = 14f;
        [SerializeField, Min(0f)] float preferredMinDistance = 6f;
        [SerializeField, Min(0f)] float preferredMaxDistance = 9f;
        [SerializeField, Min(0f)] float windupSeconds = 0.35f;
        [SerializeField, Min(1f)] float turnSpeed = 360f;
        [SerializeField] WeaponDefinition weapon;
        // Optional: throws this now and then while engaged.
        [SerializeField] GrenadeDefinition grenade;
        [SerializeField, Min(1f)] float grenadeCooldown = 7f;
        // What the body holds. Without it the enemy just disappears.
        [SerializeField] ContainerDefinition corpse;

        [Header("Behaviour")]
        [SerializeField] EnemyRole role = EnemyRole.Gunner;
        // 0 aims where the player stands, 1 leads a player running straight perfectly (EnemyAim)
        [SerializeField, Range(0f, 1f)] float aimLead;
        // error of the lead per shot, 0.3 = about 30 % off
        [SerializeField, Range(0f, 1f)] float aimNoise = 0.3f;
        // the last seconds of the windup the aim no longer follows the player (marksman): a late side step beats it
        [SerializeField, Min(0f)] float aimLockSeconds;
        // shows a thin aim line at the end of the windup (the whole windup for a marksman)
        [SerializeField] bool aimLine;
        // chance to circle around the player instead of drifting, when a squad mate fights too
        [SerializeField, Range(0f, 1f)] float flankChance;
        // the grenade is only thrown at a player who hides behind cover for a while
        [SerializeField] bool grenadeOnlyAtCover;

        public EnemyRole Role => role;
        public float AimLead => aimLead;
        public float AimNoise => aimNoise;
        public float AimLockSeconds => Mathf.Min(aimLockSeconds, windupSeconds);
        public bool AimLine => aimLine;
        public float FlankChance => flankChance;
        public bool GrenadeOnlyAtCover => grenadeOnlyAtCover;

        public string DisplayName => displayName;
        public EnemyRank Rank => rank;
        public float MaxHealth => maxHealth;
        public float MoveSpeed => moveSpeed * Dustline.World.Pace.Walk;
        public float DetectionRange => detectionRange;
        public float PreferredMinDistance => preferredMinDistance;
        public float PreferredMaxDistance => Mathf.Max(preferredMinDistance, preferredMaxDistance);
        public float WindupSeconds => windupSeconds;
        public float TurnSpeed => turnSpeed;
        public WeaponDefinition Weapon => weapon;
        public GrenadeDefinition Grenade => grenade;
        public float GrenadeCooldown => grenadeCooldown;
        public ContainerDefinition Corpse => corpse;
    }
}
