using Dustline.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dustline.Player
{
    // Moves the player relative to the camera, so "up" on the stick is "away from the camera".
    // Input: on-screen stick (virtual gamepad), gamepad left stick, WASD and arrow keys.
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 4f;
        [SerializeField] float turnSpeed = 540f;
        [SerializeField] float acceleration = 35f;
        [SerializeField] float deceleration = 45f;
        [SerializeField] float inputDeadzone = 0.1f;

        // About as wide as the body that is drawn. The scenes come with Unity's default (0.5 and 0.08 of skin), which needs a
        // gap of 1.16 m: he stopped in front of gaps between houses, fences and props that plainly had room for him.
        public const float BodyRadius = 0.34f;
        public const float BodySkin = 0.04f;

        CharacterController controller;
        Transform viewCamera;
        InputAction move;
        DodgeAbility dodge;
        PlayerWeapon weapon;
        float verticalVelocity;
        Vector3 horizontalVelocity;
        Vector3 lastSafePosition;

        // Input of an on-screen control that is not an Input System device (the hub's UI Toolkit stick).
        public Vector2 ExternalInput { get; set; }

        // Off while a menu or the build mode is open.
        public bool InputEnabled { get; set; } = true;

        // Something carries him (a bucket of the ropeway): he turns, but neither walks nor falls.
        public bool Carried { get; set; }

        // Where he looks while he is carried and does not aim (the bow of his boat). Zero: where the stick points.
        public Vector3 CarriedFacing { get; set; }

        // World-space input direction of the last frame, zero when idle.
        public Vector3 MoveDirection { get; private set; }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            Slim(controller);
            dodge = GetComponent<DodgeAbility>();
            weapon = GetComponent<PlayerWeapon>();

            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");
        }

        // Narrower, but his middle stays as high over the ground as before (Storeys.CentreHeight counts on it).
        public static void Slim(CharacterController body)
        {
            if (body.radius <= BodyRadius)
                return;
            body.height += 2f * (body.skinWidth - BodySkin);
            body.skinWidth = BodySkin;
            body.radius = BodyRadius;
        }

        void Start() => lastSafePosition = transform.position;

        void OnEnable() => move.Enable();

        void OnDisable() => move.Disable();

        void OnDestroy() => move.Dispose();

        // Last line of defence: whoever slips below the world comes back to where they last stood.
        void LateUpdate()
        {
            if (transform.position.y < -3f)
            {
                controller.enabled = false;
                transform.position = lastSafePosition;
                controller.enabled = true;
                verticalVelocity = 0f;
                horizontalVelocity = Vector3.zero;
            }
            // on the water there is nowhere to come back to
            else if (!Carried && controller.isGrounded && transform.position.y > 0f)
            {
                lastSafePosition = transform.position;
            }
        }

        void Update()
        {
            if (viewCamera == null)
            {
                if (Camera.main == null)
                    return;
                viewCamera = Camera.main.transform;
            }

            Vector2 input = InputEnabled ? Vector2.ClampMagnitude(move.ReadValue<Vector2>() + ExternalInput, 1f) : Vector2.zero;
            if (input.magnitude < inputDeadzone)
                input = Vector2.zero;

            Vector3 forward = Vector3.ProjectOnPlane(viewCamera.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = forward * input.y + right * input.x;
            MoveDirection = direction;

            if (dodge != null && dodge.IsDodging)
            {
                horizontalVelocity = Vector3.zero;
                return;
            }

            if (Carried)
            {
                horizontalVelocity = Vector3.zero;
                verticalVelocity = 0f;
                Face(CarriedFacing.sqrMagnitude > 0.0001f ? new Vector3(CarriedFacing.x, 0f, CarriedFacing.z) : direction);
                return;
            }

            verticalVelocity = controller.isGrounded ? Storeys.GroundPull(horizontalVelocity) : verticalVelocity + Physics.gravity.y * Time.deltaTime;

            // Accelerate towards the target velocity, brake faster than we accelerate for a precise stop.
            Vector3 targetVelocity = direction * moveSpeed * Dustline.World.Pace.Walk * Dustline.Cheats.CheatFlags.Speed * Dustline.Raid.GearEffects.MoveSpeed * Dustline.Raid.PivotSprinkler.SpeedAt(transform.position) * Dustline.Raid.ForestBodies.SpeedOf(transform);
            float rate = targetVelocity.sqrMagnitude > horizontalVelocity.sqrMagnitude ? acceleration : deceleration;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, rate * Time.deltaTime);

            controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);

            Face(direction);
        }

        // While aiming, the weapon decides where the body looks (twin-stick).
        void Face(Vector3 direction)
        {
            bool aiming = weapon != null && weapon.IsAiming;
            if (!aiming && direction.sqrMagnitude > 0.0001f)
            {
                Quaternion target = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
            }
        }
    }
}
