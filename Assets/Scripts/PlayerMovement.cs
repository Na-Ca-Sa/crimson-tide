using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public sealed class Player : MonoBehaviour
{
    public static Player Instance;
    private Rigidbody2D rb;
    private Vector2 moveInput;

    [SerializeField] private Animator anim;

    public bool IsRun;
    public bool IsWalk;

    // Footstep Sound
    [SerializeField] private float walkStepInterval = 0.4f;
    [SerializeField] private float runStepInterval = 0.25f;
    private float stepTimer = 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();

        Instance = this;
    }

    private void Start()
    {

    }
    // Read input every rendered frame so short key presses are not missed.
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            moveInput = Vector2.zero;
            IsRun = false;

            // Reset footstep timer when no keyboard is detected
            UpdateFootstepSound();

            return;
        }

        float horizontal = 0f;
        float vertical = 0f;

        if (keyboard.aKey.isPressed) horizontal -= 1f;
        if (keyboard.dKey.isPressed) horizontal += 1f;
        if (keyboard.sKey.isPressed) vertical -= 1f;
        if (keyboard.wKey.isPressed) vertical += 1f;

        // Keeps diagonal movement at the same speed as horizontal/vertical movement.
        // Opposite directions cancel each other out.
        moveInput = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);

        if (moveInput != Vector2.zero)
        {
            anim.SetBool("IsWalk", true);
        }
        else
        {
            anim.SetBool("IsWalk", false);

        }
        StatsManager stats = StatsManager.Instance;
        IsRun = stats != null && stats.UpdateMovementStamina(
            moveInput != Vector2.zero, keyboard.leftShiftKey.isPressed);

        // Play Footstep Sound
        UpdateFootstepSound();
    }

    // Footstep Sound Timer
    private void UpdateFootstepSound()
    {
        if (moveInput != Vector2.zero)
        {
            stepTimer += Time.deltaTime;

            float currentInterval = IsRun ? runStepInterval : walkStepInterval;

            if (stepTimer >= currentInterval)
            {
                SfxManager.Play("Footstep");
                stepTimer = 0f;
            }
        }
        else
        {
            stepTimer = 0f;
        }
    }

    // Apply Rigidbody2D movement on the physics timestep.
    private void FixedUpdate()
    {
        rb.linearVelocity = moveInput * StatsManager.Instance.WalkSpeed;
        if (IsRun)
        {
            rb.linearVelocity = moveInput * StatsManager.Instance.RunSpeed;
            anim.SetBool("IsRun", true);
        }
        else
        {
            anim.SetBool("IsRun", false);
        }
    }

    private void OnDisable()
    {
        IsRun = false;
        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        stepTimer = 0f;
    }
}
