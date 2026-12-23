using Dustline.Combat;
using Dustline.Fx;
using Dustline.Save;
using Dustline.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dustline.Player
{
    // Dodge as defined in the GDD: 0.6 s of movement, the first 0.3 s invulnerable, 3 s cooldown, no stamina.
    // Distance is not specified in the GDD, so speed is a placeholder balance value.
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerController))]
    public class DodgeAbility : MonoBehaviour, IInvulnerable
    {
        [SerializeField] float duration = 0.6f;
        [SerializeField] float invulnerableDuration = 0.3f;
        [SerializeField] float cooldown = 3f;
        [SerializeField] float dodgeSpeed = 6f;

        CharacterController controller;
        PlayerController player;
        InputAction dodge;
        bool requested;
        Vector3 direction;
        float startTime = float.NegativeInfinity;

        public bool IsDodging => Time.time - startTime < duration;
        public bool IsInvulnerable => Time.time - startTime < invulnerableDuration;
        // 0..1 over the movement phase of the dodge.
        public float DodgeProgress => Mathf.Clamp01((Time.time - startTime) / duration);
        public float CooldownRemaining => Mathf.Max(0f, startTime + Cooldown - Time.time);

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            player = GetComponent<PlayerController>();

            dodge = new InputAction("Dodge", InputActionType.Button);
            dodge.AddBinding("<Keyboard>/space");
            dodge.AddBinding("<Gamepad>/buttonSouth");
        }

        void OnEnable() => dodge.Enable();

        void OnDisable() => dodge.Disable();

        void OnDestroy() => dodge.Dispose();

        void Update()
        {
            // not while the game is paused: a space typed into a text field is no dodge
            if (Time.timeScale > 0f && !IsDodging && CooldownRemaining <= 0f && (requested || dodge.WasPressedThisFrame()))
                StartDodge();
            requested = false;

            if (IsDodging)
            {
                Vector3 velocity = direction * dodgeSpeed;
                // a roll follows a stair down instead of flying off it
                if (Storeys.Active && controller.isGrounded)
                    velocity.y = Storeys.GroundPull(velocity);
                controller.Move(velocity * Time.deltaTime);
            }
        }

        // For the on-screen button.
        public void RequestDodge()
        {
            Pressed?.Invoke();
            // held by somebody: the press is for getting free, not for a roll afterwards
            requested = enabled;
        }

        // The on-screen button was pressed, also while no roll is possible.
        public event System.Action Pressed;

        // The skill tree (Evasion) takes up to 0.75 s off, light or powered gear a little more; never below 1 s.
        public float Cooldown => Mathf.Max(1f, cooldown - (GameSession.Current != null ? GameSession.Current.Tree.DodgeCooldownCut : 0f)
            - Dustline.Raid.GearEffects.Now.Dodge);

        void StartDodge()
        {
            direction = player.MoveDirection.sqrMagnitude > 0.0001f ? player.MoveDirection.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            startTime = Time.time;
            CombatFx.DodgeStarted(transform.position, direction);
        }
    }
}
