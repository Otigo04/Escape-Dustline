using Dustline.Combat;
using Dustline.Profile;
using UnityEngine;

namespace Dustline.Characters
{
    // Gives an enemy the character model: its own clothes, a weapon in the hand, walking and shooting animation.
    [RequireComponent(typeof(CharacterController))]
    public class EnemyAvatar : MonoBehaviour
    {
        [SerializeField] GameObject characterModel;
        [SerializeField] GameObject weaponModel;
        [SerializeField] Appearance look = new Appearance { top = "top_red", pants = "pants_black", hair = "hair_buzz" };
        [SerializeField] float runSpeed = 3.5f;

        CharacterController controller;
        CharacterVisual visual;
        Health health;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();

            foreach (Renderer r in GetComponentsInChildren<Renderer>())
                r.enabled = false;

            visual = CharacterVisual.Create(characterModel, transform);
            visual.SetWeapon(weaponModel);
            visual.Apply(look, Resources.Load<CosmeticCatalog>("CosmeticCatalog"));
            GetComponent<HitFlash>()?.Refresh();
            if (health != null)
                health.Damaged += OnDamaged;
        }

        void OnDestroy()
        {
            if (health != null)
                health.Damaged -= OnDamaged;
        }

        void OnDamaged(Health h, DamageInfo info) => visual.Flinch();

        void Update()
        {
            Vector3 v = controller.velocity;
            v.y = 0f;
            float speed01 = Mathf.Clamp01(v.magnitude / runSpeed);
            visual.SetDead(health != null && health.IsDead);
            // an enemy that stands still is aiming at the player
            visual.Tick(Time.deltaTime, speed01, speed01 < 0.15f, weaponModel != null);
        }
    }
}
