using System;
using Dustline.Characters;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Save;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Dustline.Player
{
    // Twin-stick weapon: you aim and shoot yourself (Orhan, 2026-12-17, replaces the auto-aim from the GDD).
    // Right stick: pushing it aims, and as long as it is pushed the weapon fires. Gamepad right stick and the
    // on-screen right stick share the same binding. On PC the mouse aims and the left button fires.
    // The weapon comes from the equipment in the save. The serialized weapon is the fallback (tests, empty save).
    [RequireComponent(typeof(Health))]
    public class PlayerWeapon : MonoBehaviour
    {
        const float AimDeadzone = 0.25f;
        // Distance (m) ahead on the aim line that the shot converges on. The gun sits beside the body, so without this the bullet
        // would fly parallel to the aim line and miss what the aim line points at.
        const float AimConvergence = 9f;

        [SerializeField] WeaponDefinition weapon;
        [SerializeField] float muzzleHeight = 0.3f;
        [SerializeField] float muzzleForward = 0.6f;
        [SerializeField] float aimTurnSpeed = 1080f;
        [SerializeField] Material aimLineMaterial;

        Health health;
        DodgeAbility dodge;
        PlayerAvatar avatar;
        InputAction aim;
        Camera viewCamera;
        Transform aimLine;
        float nextFireTime;
        Vector3 aimDirection = Vector3.forward;

        public WeaponDefinition Weapon => weapon;

        // True while the player pushes the aim stick or holds the mouse button.
        public bool IsAiming { get; private set; }

        // World direction of the aim on the ground plane. Keeps the last value when not aiming.
        public Vector3 AimDirection => aimDirection;

        public event Action Fired;

        void Awake()
        {
            health = GetComponent<Health>();
            dodge = GetComponent<DodgeAbility>();
            avatar = GetComponent<PlayerAvatar>();

            aim = new InputAction("Aim", InputActionType.Value);
            aim.AddBinding("<Gamepad>/rightStick");

            aimDirection = transform.forward;
            CreateAimLine();
        }

        void Start()
        {
            // Equipped weapon wins over the scene's fallback.
            GameState state = GameSession.Current;
            WeaponDefinition equipped = state?.Equipment.Weapon;
            if (equipped != null)
                weapon = equipped;

            // Armor lowers the damage the player takes.
            if (state != null)
                health.DamageTakenMultiplier = 1f - state.Equipment.DamageReduction;
        }

        void OnEnable() => aim.Enable();

        void OnDisable()
        {
            aim.Disable();
            IsAiming = false;
            if (aimLine != null)
                aimLine.gameObject.SetActive(false);
        }

        void OnDestroy() => aim.Dispose();

        void Update()
        {
            if (weapon == null || health.IsDead)
            {
                IsAiming = false;
                UpdateAimLine();
                return;
            }

            IsAiming = TryReadAim(out Vector3 direction);
            if (IsAiming)
            {
                aimDirection = direction;
                Quaternion target = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, aimTurnSpeed * Time.deltaTime);
            }

            UpdateAimLine();

            if (!IsAiming || (dodge != null && dodge.IsDodging))
                return;

            if (Time.time < nextFireTime)
                return;

            Fire(direction);
            nextFireTime = Time.time + weapon.FireInterval;
        }

        bool TryReadAim(out Vector3 direction)
        {
            direction = default;
            if (viewCamera == null)
            {
                viewCamera = Camera.main;
                if (viewCamera == null)
                    return false;
            }

            // Stick first. The vector is turned the same way as the movement stick: "up" is away from the camera.
            Vector2 stick = aim.ReadValue<Vector2>();
            if (stick.magnitude >= AimDeadzone)
            {
                Vector3 forward = Vector3.ProjectOnPlane(viewCamera.transform.forward, Vector3.up).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                direction = (forward * stick.y + right * stick.x).normalized;
                return true;
            }

            // Mouse, for the editor and PC.
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed
                && !(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                Ray ray = viewCamera.ScreenPointToRay(mouse.position.ReadValue());
                var ground = new Plane(Vector3.up, new Vector3(0f, transform.position.y + muzzleHeight, 0f));
                if (ground.Raycast(ray, out float enter))
                {
                    Vector3 toPoint = ray.GetPoint(enter) - transform.position;
                    toPoint.y = 0f;
                    if (toPoint.sqrMagnitude > 0.04f)
                    {
                        direction = toPoint.normalized;
                        return true;
                    }
                }
            }

            return false;
        }

        void Fire(Vector3 direction)
        {
            Vector3 origin = transform.position + Vector3.up * muzzleHeight + direction * muzzleForward;
            Vector3 aimed = direction;

            // the real muzzle of the weapon in the hand, if the model has one
            Transform muzzle = avatar != null && avatar.Visual != null ? avatar.Visual.Muzzle : null;
            if (muzzle != null)
            {
                origin = muzzle.position;
                Vector3 toAimPoint = transform.position + direction * AimConvergence - origin;
                toAimPoint.y = 0f;
                if (toAimPoint.sqrMagnitude > 0.01f)
                    aimed = toAimPoint.normalized;
            }

            float spread = UnityEngine.Random.Range(-weapon.SpreadDegrees, weapon.SpreadDegrees) * 0.5f;
            Vector3 shot = Quaternion.AngleAxis(spread, Vector3.up) * aimed;

            Projectile.Spawn(weapon, health.Team, origin, shot, gameObject);
            CombatFx.Muzzle(origin, shot, health.Team, weapon);
            Fired?.Invoke();
        }

        // A thin bar from the player towards the aim, as long as the weapon's range.
        void CreateAimLine()
        {
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = "Aim Line";
            Destroy(bar.GetComponent<Collider>());
            aimLine = bar.transform;
            aimLine.SetParent(transform, false);

            var renderer = bar.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (aimLineMaterial != null)
                renderer.sharedMaterial = aimLineMaterial;

            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(1f, 0.9f, 0.5f));
            renderer.SetPropertyBlock(block);
            bar.SetActive(false);
        }

        void UpdateAimLine()
        {
            if (aimLine == null)
                return;

            bool show = IsAiming && weapon != null;
            aimLine.gameObject.SetActive(show);
            if (!show)
                return;

            float length = weapon.Range;
            aimLine.position = transform.position + Vector3.up * 0.05f + aimDirection * (muzzleForward + length * 0.5f);
            aimLine.rotation = Quaternion.LookRotation(aimDirection, Vector3.up);
            aimLine.localScale = new Vector3(0.05f / Mathf.Max(0.01f, transform.lossyScale.x), 0.02f, length / Mathf.Max(0.01f, transform.lossyScale.z));
        }
    }
}
