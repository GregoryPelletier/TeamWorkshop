using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 7f;
    public float jumpForce = 25f;
    public LayerMask groundLayer;
    public float jumpClipLength = 0.840f; 
    private Rigidbody2D playerBody;
    private Collider2D playerCollider;
    private Animator playerAnimator;
    private float moveInput;

    [Tooltip("Hold the down arrow to crouch: the player stops, ducks down to this share of its height and attacks low.")]
    public float crouchHeight = 0.6f;
    public bool IsCrouching { get; private set; }
    private MeleeAttack meleeAttack;

    [Header("Movement Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip[] footstepClips;
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip landClip;
    [SerializeField] private AudioClip crouchClip;
    [SerializeField] private float stepInterval = 0.35f;

    private float stepTimer;
    private bool wasGrounded;

    void Start()
    {
        playerBody = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        playerAnimator = GetComponent<Animator>();
        meleeAttack = GetComponent<MeleeAttack>();

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        // Prevents a landing sound from firing on frame 1 when the level loads
        wasGrounded = IsGrounded();
    }

    void Update()
    {
        bool grounded = IsGrounded();

        // Down arrow: crouch (only starting on the ground, and staying down while it is held)
        bool downHeld = Keyboard.current != null && (Keyboard.current.downArrowKey.isPressed || Keyboard.current.sKey.isPressed);
        bool wantCrouch = downHeld && (IsCrouching || grounded);
        if (wantCrouch != IsCrouching)
        {
            SetCrouching(wantCrouch);
        }
        float walkInput = IsCrouching ? 0f : moveInput;   // no walking while crouched

        playerBody.linearVelocity = new Vector2(walkInput * moveSpeed, playerBody.linearVelocity.y);

        // Tells the Animator how fast the player is trying to move
        playerAnimator.SetFloat("Speed", Mathf.Abs(walkInput));

        // Updates the Animator with jumping/falling data
        playerAnimator.SetBool("isGrounded", grounded);
        playerAnimator.SetFloat("yVelocity", playerBody.linearVelocity.y);

        // Flips the entire character object to face left (-1) or right (1)
        // (the player can still turn around while crouched)
        float bodyHeight = IsCrouching ? crouchHeight : 1f;
        if (moveInput > 0.01f)
        {
            transform.localScale = new Vector3(1, bodyHeight, 1);
        }
        else if (moveInput < -0.01f)
        {
            transform.localScale = new Vector3(-1, bodyHeight, 1);
        }

        // Landing sound
        if (grounded && !wasGrounded)
        {
            PlaySound(landClip, 0.95f, 1.05f);
        }

        // Footstep timer (uses walkInput so footsteps stop while crouched)
        if (grounded && Mathf.Abs(walkInput) > 0.1f)
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                PlayFootstep();
                stepTimer = stepInterval;
            }
        }
        else
        {
            stepTimer = 0.05f;
        }

        wasGrounded = grounded;
    }

    // Ducks down or stands back up, keeping the feet on the ground.
    void SetCrouching(bool crouchNow)
    {
        float feetHeight = playerCollider.bounds.min.y;
        IsCrouching = crouchNow;
        Vector3 crouchScale = transform.localScale;
        crouchScale.y = crouchNow ? crouchHeight : 1f;
        transform.localScale = crouchScale;
        Physics2D.SyncTransforms();
        transform.position += new Vector3(0f, feetHeight - playerCollider.bounds.min.y, 0f);
        if (meleeAttack != null)
        {
            meleeAttack.attackLow = crouchNow;
        }
        if (crouchNow)
        {
            PlaySound(crouchClip, 0.95f, 1.05f);
        }
    }

    void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>().x;
    }

    void OnJump(InputValue value)
    {
        if (value.isPressed && IsGrounded() && !IsCrouching)
        {
            // Apply the jump force
            playerBody.linearVelocity = new Vector2(playerBody.linearVelocity.x, jumpForce);
            PlaySound(jumpClip, 0.95f, 1.05f);

            // Calculate hang time: (2 * Initial Velocity) / Gravity
            float gravityStrength = Mathf.Abs(Physics2D.gravity.y * playerBody.gravityScale);
            float totalHangTime = (jumpForce * 2f) / gravityStrength;

            // Set animation speed so clip length perfectly matches hang time
            float calculatedSpeed = jumpClipLength / totalHangTime;
            playerAnimator.SetFloat("JumpSpeedMultiplier", calculatedSpeed);
        }
    }

    private void PlayFootstep()
    {
        if (footstepClips == null || footstepClips.Length == 0) return;

        AudioClip clip = footstepClips[Random.Range(0, footstepClips.Length)];
        PlaySound(clip, 0.9f, 1.1f);
    }

    private void PlaySound(AudioClip clip, float minPitch, float maxPitch)
    {
        if (audioSource == null || clip == null) return;

        audioSource.pitch = Random.Range(minPitch, maxPitch);
        audioSource.PlayOneShot(clip);
    }

    private bool IsGrounded()
    {
        // The box is made a little narrower than the player so a wall beside the player
        // does not count as ground (that is what let the player stick to the side of things).
        Vector2 castSize = new Vector2(playerCollider.bounds.size.x * 0.8f, playerCollider.bounds.size.y);
        RaycastHit2D groundHit = Physics2D.BoxCast(playerCollider.bounds.center, castSize, 0f, Vector2.down, 0.1f, groundLayer);
        return groundHit.collider != null;
    }
}