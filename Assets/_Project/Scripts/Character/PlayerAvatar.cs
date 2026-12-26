using Dustline.Combat;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Characters
{
    // Puts the player's character model on the player object (hub and raid) and drives its animation
    // from the movement, aiming and dodging of the player scripts. Follows changes of look and equipment.
    [RequireComponent(typeof(CharacterController))]
    public class PlayerAvatar : MonoBehaviour
    {
        [SerializeField] GameObject characterModel;
        [SerializeField] float runSpeed = 4f;

        CharacterController controller;
        CharacterVisual visual;
        Dustline.Player.PlayerWeapon weapon;
        Dustline.Player.DodgeAbility dodge;
        Health health;
        GameState state;
        // what is worn: the raid's own gear during a raid, else the saved one
        Equipment worn;
        CosmeticCatalog cosmetics;
        bool wasDead;

        public CharacterVisual Visual => visual;

        public GameObject Model => characterModel;

        // For players created in code: call before the object is activated.
        public void Configure(GameObject model) => characterModel = model;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            weapon = GetComponent<Dustline.Player.PlayerWeapon>();
            dodge = GetComponent<Dustline.Player.DodgeAbility>();
            health = GetComponent<Health>();

            // the old placeholder capsule and marker are not needed any more
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
                if (r.GetComponentInParent<CharacterVisual>() == null)
                    r.enabled = false;

            visual = CharacterVisual.Create(characterModel, transform);
            if (health != null)
                GetComponent<HitFlash>()?.Refresh();
        }

        void Start()
        {
            cosmetics = Resources.Load<CosmeticCatalog>("CosmeticCatalog");
            state = GameSession.Current;
            state.Wardrobe.Changed += OnLookChanged;
            worn = Dustline.Raid.RaidManager.Worn ?? state.Equipment;
            worn.Changed += OnEquipmentChanged;
            Mastery.MasteryTracker.SkinChanged += OnEquipmentChanged;
            OnEquipmentChanged();

            if (weapon != null)
                weapon.Fired += visual.Recoil;
            if (health != null)
                health.Damaged += OnDamaged;
        }

        void OnDamaged(Health h, DamageInfo info) => visual.Flinch();

        void OnDestroy()
        {
            Mastery.MasteryTracker.SkinChanged -= OnEquipmentChanged;
            if (state != null)
                state.Wardrobe.Changed -= OnLookChanged;
            if (worn != null)
                worn.Changed -= OnEquipmentChanged;

            if (weapon != null && visual != null)
                weapon.Fired -= visual.Recoil;
            if (health != null)
                health.Damaged -= OnDamaged;
        }

        void OnLookChanged() => visual.Apply(state.Wardrobe.Look, cosmetics);

        void OnEquipmentChanged()
        {
            ItemDefinition item = worn.WeaponItem;
            visual.SetWeapon(item != null ? item.WorldModel : null, GearLooks.TwoHanded(item), Mastery.WeaponMastery.SkinOf(state, item), GearLooks.MuzzleModel(worn));
            visual.SetGear(worn);
            OnLookChanged();
        }

        void Update()
        {
            Vector3 v = controller.velocity;
            v.y = 0f;
            float speed01 = Mathf.Clamp01(v.magnitude / runSpeed);
            bool aiming = weapon != null && weapon.IsAiming;
            bool armed = worn != null && worn.WeaponItem != null;

            if (health != null && health.IsDead != wasDead)
            {
                wasDead = health.IsDead;
                visual.SetDead(wasDead);
            }

            visual.SetDodgeProgress(dodge != null && dodge.IsDodging ? dodge.DodgeProgress : -1f);
            visual.SetReloadProgress(weapon != null && weapon.IsReloading ? weapon.ReloadProgress : -1f);
            visual.Tick(Time.deltaTime, speed01, aiming, armed);
        }
    }
}
