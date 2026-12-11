using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>First-person movement, mouse look and interaction using Input System actions.</summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public Transform cameraTransform;
    public float walkSpeed = 3f;
    public float runSpeed = 4.8f;
    public float mouseSensitivity = 0.1f;
    public float gravity = -20f;
    public float interactDistance = 3f;

    CharacterController cc;
    InputAction move, look, interact, sprint, pause;
    float pitch, yVel, bobTimer;

    void Awake()
    {
        cc = GetComponent<CharacterController>();

        // Input Actions (defined in code)
        move = new InputAction("Move", InputActionType.Value);
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
        interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
        sprint = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
        pause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
    }

    void OnEnable() { move.Enable(); look.Enable(); interact.Enable(); sprint.Enable(); pause.Enable(); }
    void OnDisable() { move.Disable(); look.Disable(); interact.Disable(); sprint.Disable(); pause.Disable(); }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;
        if (pause.WasPressedThisFrame()) UIManager.Instance.TogglePause();
        if (Time.timeScale == 0f) return;

        Look();
        Move();
        Interact();
    }

    void Look()
    {
        Vector2 d = look.ReadValue<Vector2>() * mouseSensitivity;
        transform.Rotate(0f, d.x, 0f);
        pitch = Mathf.Clamp(pitch - d.y, -80f, 80f);
        cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    void Move()
    {
        Vector2 input = move.ReadValue<Vector2>();
        Vector3 dir = transform.right * input.x + transform.forward * input.y;
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        float speed = sprint.IsPressed() ? runSpeed : walkSpeed;

        if (cc.isGrounded && yVel < 0f) yVel = -2f;
        yVel += gravity * Time.deltaTime;

        Vector3 vel = dir * speed;
        vel.y = yVel;
        cc.Move(vel * Time.deltaTime);

        // simple head bob
        bool moving = input.sqrMagnitude > 0.01f;
        bobTimer += Time.deltaTime * (moving ? speed * 2.5f : 0f);
        Vector3 p = cameraTransform.localPosition;
        p.y = 1.6f + (moving ? Mathf.Sin(bobTimer) * 0.03f : 0f);
        cameraTransform.localPosition = p;
    }

    void Interact()
    {
        bool lookingAtDoor = false;
        if (Physics.Raycast(cameraTransform.position, cameraTransform.forward, out RaycastHit hit,
                interactDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            DoorController door = hit.collider.GetComponentInParent<DoorController>();
            if (door != null && !door.IsOpen)
            {
                lookingAtDoor = true;
                UIManager.Instance.SetHint("Press E to open the exit door");
                if (interact.WasPressedThisFrame()) door.TryOpen();
            }
        }
        if (!lookingAtDoor) UIManager.Instance.SetHint("");
    }
}
