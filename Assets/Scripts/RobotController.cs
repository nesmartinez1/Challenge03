using UnityEngine;
using UnityEngine.InputSystem;

// Controls the robot with the Input System: move, look, sprint, jump, double jump, dodge and shoot.
// The actions are defined in code so the whole action matrix can be read in one place (Awake).
[RequireComponent(typeof(CharacterController))]
public class RobotController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float walkSpeed = 4f;
    [SerializeField] float sprintSpeed = 8f;
    [SerializeField] float mouseSensitivity = 0.15f;
    [SerializeField] float stickLookSpeed = 180f; // degrees per second at full stick

    [Header("Jumping")]
    [SerializeField] float jumpHeight = 1.5f;
    [SerializeField] float gravity = -20f;
    [SerializeField] int maxJumps = 2; // 2 allows a double jump

    [Header("Dodge")]
    [SerializeField] float dodgeSpeed = 14f;
    [SerializeField] float dodgeDuration = 0.2f;
    [SerializeField] float dodgeCooldown = 0.8f;

    [Header("Shooting")]
    [SerializeField] Rigidbody projectilePrefab;
    [SerializeField] Transform firePoint;
    [SerializeField] float projectileSpeed = 20f;

    InputAction moveAction;
    InputAction lookAction;
    InputAction jumpAction;
    InputAction sprintAction;
    InputAction dodgeAction;
    InputAction shootAction;

    CharacterController controller;
    float verticalVelocity;
    int jumpsUsed;
    Vector3 dodgeDirection;
    float dodgeTimeLeft;
    float nextDodgeTime;

    void Awake()
    {
        controller = GetComponent<CharacterController>();

        // Horizontal and vertical movement: WASD, arrow keys, gamepad left stick
        moveAction = new InputAction("Move");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
        moveAction.AddBinding("<Gamepad>/leftStick");

        // Look: mouse movement or gamepad right stick
        lookAction = new InputAction("Look");
        lookAction.AddBinding("<Mouse>/delta");
        lookAction.AddBinding("<Gamepad>/rightStick");

        // Jump: Space or gamepad South button (A on Xbox)
        jumpAction = new InputAction("Jump");
        jumpAction.AddBinding("<Keyboard>/space");
        jumpAction.AddBinding("<Gamepad>/buttonSouth");

        // Sprint: hold Left Shift or press the left stick
        sprintAction = new InputAction("Sprint");
        sprintAction.AddBinding("<Keyboard>/leftShift");
        sprintAction.AddBinding("<Gamepad>/leftStickPress");

        // Dodge: Left Ctrl or gamepad East button (B on Xbox)
        dodgeAction = new InputAction("Dodge");
        dodgeAction.AddBinding("<Keyboard>/leftCtrl");
        dodgeAction.AddBinding("<Gamepad>/buttonEast");

        // Shoot: left mouse button or gamepad right trigger
        shootAction = new InputAction("Shoot");
        shootAction.AddBinding("<Mouse>/leftButton");
        shootAction.AddBinding("<Gamepad>/rightTrigger");

        if (projectilePrefab == null || firePoint == null)
        {
            Debug.LogWarning("RobotController: assign Projectile Prefab and Fire Point to enable shooting.");
        }
    }

    // Actions only listen for input while enabled
    void OnEnable()
    {
        moveAction.Enable();
        lookAction.Enable();
        jumpAction.Enable();
        sprintAction.Enable();
        dodgeAction.Enable();
        shootAction.Enable();
    }

    void OnDisable()
    {
        moveAction.Disable();
        lookAction.Disable();
        jumpAction.Disable();
        sprintAction.Disable();
        dodgeAction.Disable();
        shootAction.Disable();
    }

    // Lock and hide the mouse cursor when play begins
    void Start()
    {
        LockCursor();
    }

    void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        // Escape releases the cursor in the Editor; clicking back into the game locks it again
        if (Cursor.lockState != CursorLockMode.Locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            LockCursor();
        }

        Look();

        Vector3 horizontal = GetMovement();
        ApplyJumpAndGravity();
        horizontal = ApplyDodge(horizontal);

        controller.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);

        if (shootAction.WasPressedThisFrame())
        {
            Shoot();
        }
    }

    // Rotates the robot around its own Y axis
    void Look()
    {
        Vector2 look = lookAction.ReadValue<Vector2>();

        // Mouse delta is already "per frame", but a stick only gives a direction,
        // so the stick has to be scaled by time to turn at the same rate on any frame rate
        if (lookAction.activeControl != null && lookAction.activeControl.device is Gamepad)
        {
            transform.Rotate(0f, look.x * stickLookSpeed * Time.deltaTime, 0f);
        }
        else
        {
            transform.Rotate(0f, look.x * mouseSensitivity, 0f);
        }
    }

    // Returns the walking or sprinting velocity, relative to where the robot faces
    Vector3 GetMovement()
    {
        Vector2 input = moveAction.ReadValue<Vector2>();
        Vector3 direction = transform.right * input.x + transform.forward * input.y;

        float speed = sprintAction.IsPressed() ? sprintSpeed : walkSpeed;
        return direction * speed;
    }

    void ApplyJumpAndGravity()
    {
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            // A small downward push keeps isGrounded reliable on slopes and steps
            verticalVelocity = -2f;
            jumpsUsed = 0;
        }

        if (jumpAction.WasPressedThisFrame() && jumpsUsed < maxJumps)
        {
            // From physics (v = sqrt(2gh)): the speed needed to reach exactly jumpHeight
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpsUsed++;
        }

        verticalVelocity += gravity * Time.deltaTime;
    }

    // Replaces normal movement with a short, fast burst while a dodge is active
    Vector3 ApplyDodge(Vector3 horizontal)
    {
        if (dodgeAction.WasPressedThisFrame() && Time.time >= nextDodgeTime)
        {
            // Dodge in the direction you're moving, or step back if standing still
            dodgeDirection = horizontal.sqrMagnitude > 0.01f ? horizontal.normalized : -transform.forward;
            dodgeTimeLeft = dodgeDuration;
            nextDodgeTime = Time.time + dodgeCooldown;
        }

        if (dodgeTimeLeft > 0f)
        {
            dodgeTimeLeft -= Time.deltaTime;
            return dodgeDirection * dodgeSpeed;
        }

        return horizontal;
    }

    void Shoot()
    {
        if (projectilePrefab == null || firePoint == null)
        {
            return;
        }

        Rigidbody projectile = Instantiate(projectilePrefab, firePoint.position, firePoint.rotation);
        projectile.linearVelocity = firePoint.forward * projectileSpeed;

        // Remove old projectiles so they don't pile up in the scene
        Destroy(projectile.gameObject, 3f);
    }
}
