using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // Static data of one enemy type. Values are placeholders until balancing (GDD).
    [CreateAssetMenu(menuName = "Dustline/Enemy", fileName = "Enemy")]
    public class EnemyDefinition : ScriptableObject
    {
        [SerializeField] string displayName = "Enemy";
        [SerializeField, Min(1f)] float maxHealth = 40f;
        [SerializeField, Min(0.1f)] float moveSpeed = 3.5f;
        [SerializeField, Min(1f)] float detectionRange = 14f;
        [SerializeField, Min(0f)] float preferredMinDistance = 6f;
        [SerializeField, Min(0f)] float preferredMaxDistance = 9f;
        [SerializeField, Min(0f)] float windupSeconds = 0.35f;
        [SerializeField, Min(1f)] float turnSpeed = 360f;
        [SerializeField] WeaponDefinition weapon;

        public string DisplayName => displayName;
        public float MaxHealth => maxHealth;
        public float MoveSpeed => moveSpeed;
        public float DetectionRange => detectionRange;
        public float PreferredMinDistance => preferredMinDistance;
        public float PreferredMaxDistance => Mathf.Max(preferredMinDistance, preferredMaxDistance);
        public float WindupSeconds => windupSeconds;
        public float TurnSpeed => turnSpeed;
        public WeaponDefinition Weapon => weapon;
    }
}
