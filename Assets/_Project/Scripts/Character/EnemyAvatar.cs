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
        // NPC-style extras worn on top of the look ("Extra_Hood", "Extra_Vest", "Extra_Scarf" ...), see CharacterVisual.SetExtras.
        [SerializeField] string[] extras = new string[0];
        // raiders: dressed at random from the gang's wardrobe (RaiderLooks), the look and extras above are the signature
        [SerializeField] bool randomLook;
        [SerializeField] float runSpeed = 3.5f;

        CharacterController controller;
        CharacterVisual visual;
        // he falls limp instead of with the clip, null while he lives
        CharacterRagdoll ragdoll;
        Health health;
        // off duty when the raid starts, null for most
        Enemies.EnemyRest rest;
        public void Show(Enemies.EnemyRest offDuty) => rest = offDuty;

        public CharacterVisual Visual => visual;
        // Co-op: how fast it walks where it is decided, null when it walks by itself
        public Vector3? Walks { get; set; }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();

            foreach (Renderer r in GetComponentsInChildren<Renderer>())
                r.enabled = false;

            Appearance wear = look;
            string[] worn = extras;
            if (randomLook)
                RaiderLooks.Pick(RaiderLooks.SeedFor(transform.position), look, extras, out wear, out worn);

            visual = CharacterVisual.Create(characterModel, transform);
            visual.SetWeapon(weaponModel);
            visual.SetExtras(worn);
            visual.Apply(wear, Resources.Load<CosmeticCatalog>("CosmeticCatalog"));
            GetComponent<HitFlash>()?.Refresh();
            if (health != null)
            {
                health.Damaged += OnDamaged;
                health.Died += OnDied;
            }
        }

        void OnDestroy()
        {
            if (health != null)
            {
                health.Damaged -= OnDamaged;
                health.Died -= OnDied;
            }
            ragdoll?.End();
        }

        void OnDamaged(Health h, DamageInfo info) => visual.Flinch();

        // At once and not in the next frame: the blast that killed him throws him right after this.
        void OnDied(Health h)
        {
            bool boss = TryGetComponent(out Enemies.RangedEnemy enemy) && enemy.Definition != null && enemy.Definition.Rank == Enemies.EnemyRank.Boss;
            ragdoll = CharacterRagdoll.Begin(transform, visual, controller.velocity, h.LastDamage, Enemies.HitWeight.Of(gameObject), boss);
        }

        void Update()
        {
            Vector3 v = Walks ?? controller.velocity;
            v.y = 0f;
            float speed01 = Mathf.Clamp01(v.magnitude / runSpeed);
            bool dead = health != null && health.IsDead;
            visual.SetDead(dead);
            if (!dead && ragdoll != null)
            {
                ragdoll.End();
                ragdoll = null;
            }
            visual.Limp = ragdoll != null && ragdoll.Limp;
            bool resting = rest != null && !dead;
            if (resting)
                rest.Before(visual);
            // an enemy that stands still is aiming at the player
            // and one off duty has the gun down
            bool idle = resting && rest.Resting && rest.Pose != RestPose.Stand;
            visual.Tick(Time.deltaTime, speed01, speed01 < 0.15f && !idle, weaponModel != null && !idle);
            if (resting)
                rest.After(visual, Time.deltaTime);
            // unscaled like the clip: the raid freezes time on the death screen
            ragdoll?.Tick(Mathf.Max(Time.deltaTime, Time.unscaledDeltaTime));
        }
    }
}
