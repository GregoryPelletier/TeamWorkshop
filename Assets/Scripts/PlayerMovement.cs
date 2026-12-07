using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 7f;
    public float jumpForce = 25f;
    [Tooltip("Multiplies upward velocity when jump is released early (0.4 = short hop, 0.7 = higher hop).")]
    [Range(0.1f, 0.9f)]
    public float jumpCutMultiplier = 0.5f;
    public LayerMask groundLayer;
    public float jumpClipLength = 0.875f;

    private Rigidbody2D playerBody;
    private Collider2D playerCollider;
    private Animator playerAnimator;
    private float moveInput;

    [Tooltip("Hold the down arrow or S to crouch: the player stops, ducks down to this share of its height and attacks low.")]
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
        playerAnimator = GetComponentInChildren<Animator>(); // Finds Animator on AnimeBoy Model
        meleeAttack = GetComponent<MeleeAttack>();

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        wasGrounded = IsGrounded();
    }

    void Update()
    {
        bool grounded = IsGrounded();

        // Variable jump: cut upward speed if jump button is released while rising
        bool jumpReleased =
            (Keyboard.current != null && (Keyboard.current.spaceKey.wasReleasedThisFrame || Keyboard.current.wKey.wasReleasedThisFrame || Keyboard.current.upArrowKey.wasReleasedThisFrame)) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.wasReleasedThisFrame);

        if (jumpReleased && playerBody.linearVelocity.y > 0f)
        {
            playerBody.linearVelocity = new Vector2(playerBody.linearVelocity.x, playerBody.linearVelocity.y * jumpCutMultiplier);
        }

        // Crouch (Down Arrow or S)
        bool downHeld = Keyboard.current != null && (Keyboard.current.downArrowKey.isPressed || Keyboard.current.sKey.isPressed);
        bool wantCrouch = downHeld && (IsCrouching || grounded);
        if (wantCrouch != IsCrouching)
        {
            SetCrouching(wantCrouch);
        }
        float walkInput = IsCrouching ? 0f : moveInput;

        playerBody.linearVelocity = new Vector2(walkInput * moveSpeed, playerBody.linearVelocity.y);

        // Animator updates
        playerAnimator.SetFloat("Speed", Mathf.Abs(walkInput));
        playerAnimator.SetBool("isGrounded", grounded);
        playerAnimator.SetFloat("yVelocity", playerBody.linearVelocity.y);

        // Flip character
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

        // Footstep timer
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
            playerBody.linearVelocity = new Vector2(playerBody.linearVelocity.x, jumpForce);
            PlaySound(jumpClip, 0.95f, 1.05f);

            float gravityStrength = Mathf.Abs(Physics2D.gravity.y * playerBody.gravityScale);
            float totalHangTime = (jumpForce * 2f) / gravityStrength;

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
        Vector2 castSize = new Vector2(playerCollider.bounds.size.x * 0.8f, playerCollider.bounds.size.y);
        RaycastHit2D groundHit = Physics2D.BoxCast(playerCollider.bounds.center, castSize, 0f, Vector2.down, 0.1f, groundLayer);
        return groundHit.collider != null;
    }
}