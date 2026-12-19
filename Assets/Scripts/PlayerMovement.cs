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

    [Tooltip("Share of the walking speed while the magic shield is held up.")]
    public float shieldWalkShare = 0.6f;
    private bool kneelToggled;   // C kneels until C is tapped again (or the player jumps)

    [Tooltip("Hold the down arrow or S (or tap C) to crouch: the player stops, kneels, and its collider shrinks to this share of its height (so it can duck under things) and attacks low.")]
    public float crouchHeight = 0.6f;
    [Tooltip("The Animator state played while crouching, and the one to go back to when standing up.")]
    public string crouchAnimation = "CrouchAnim";
    public string standAnimation = "IdleAnim";
    private BoxCollider2D bodyBox;
    private Vector2 standSize;
    private Vector2 standOffset;
    public bool IsCrouching { get; private set; }
    private MeleeAttack meleeAttack;
    private PlayerShield playerShield;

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
        bodyBox = GetComponent<BoxCollider2D>();
        if (bodyBox != null)
        {
            standSize = bodyBox.size;
            standOffset = bodyBox.offset;
        }
        playerAnimator = GetComponentInChildren<Animator>(); // Finds Animator on AnimeBoy Model
        meleeAttack = GetComponent<MeleeAttack>();
        playerShield = GetComponent<PlayerShield>();

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        wasGrounded = IsGrounded();
    }

    float knockSpeed;
    float knockUntil;
    float knockSeconds = 0.2f;

    // Called by Knockback when a hit lands: pushed sideways at this speed (slowing to a stop) with a small hop.
    public void KnockBack(float sideSpeed, float pushSeconds)
    {
        knockSpeed = sideSpeed;
        knockSeconds = Mathf.Max(0.05f, pushSeconds);
        knockUntil = Time.time + knockSeconds;
        if (playerBody != null && playerBody.linearVelocity.y < 2f)
        {
            playerBody.linearVelocity = new Vector2(sideSpeed, 2f);
        }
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

        // Crouch: hold Down Arrow or S, or tap C to kneel and tap C again to stand (jumping stands up too)
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
        {
            kneelToggled = !kneelToggled;
        }
        bool jumpPressed =
            (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame)) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
        if (jumpPressed || Mathf.Abs(moveInput) > 0.1f)
        {
            kneelToggled = false;   // jumping or walking (left or right) stands up from a C kneel
        }
        bool downHeld = kneelToggled ||
    (Keyboard.current != null && (Keyboard.current.downArrowKey.isPressed || Keyboard.current.sKey.isPressed)) ||
    (Gamepad.current != null && (Gamepad.current.leftStick.down.isPressed || Gamepad.current.dpad.down.isPressed));
        bool wantCrouch = downHeld && (IsCrouching || grounded);
        if (wantCrouch != IsCrouching)
        {
            SetCrouching(wantCrouch);
        }
        StandUpIfStuckKneeling();
        bool shieldHeld = playerShield != null && playerShield.IsUp;
        float walkInput = IsCrouching ? 0f : moveInput;   // no walking while crouched
        if (shieldHeld)
        {
            walkInput = walkInput * shieldWalkShare;   // slower while holding the shield up
        }

        float walkVelocity = walkInput * moveSpeed;
        // pushing into a wall would hold the player up against it (stuck in the air), so don't push into one
        if (walkVelocity != 0f && PushingIntoWall(Mathf.Sign(walkVelocity)))
        {
            walkVelocity = 0f;
        }
        if (Time.time < knockUntil)
        {
            // knocked back by a hit: slide away from it (slowing down), the controls come back when it ends
            float knockShare = (knockUntil - Time.time) / knockSeconds;
            walkVelocity = knockSpeed * knockShare;
            if (PushingIntoWall(Mathf.Sign(walkVelocity)))
            {
                walkVelocity = 0f;
            }
        }
        // only the edge of his body is still on a ledge (his feet are over the drop): he slides off it,
        // so he never stands on air past the end of a stump or step
        float edgeSide = grounded && Time.time >= knockUntil ? FeetPastEdge() : 0f;
        if (edgeSide != 0f && !(walkVelocity != 0f && Mathf.Sign(walkVelocity) != edgeSide))
        {
            walkVelocity = edgeSide * Mathf.Max(Mathf.Abs(walkVelocity), 3f);
        }
        playerBody.linearVelocity = new Vector2(walkVelocity, playerBody.linearVelocity.y);

        // Animator updates
        playerAnimator.SetFloat("Speed", Mathf.Abs(walkInput));
        playerAnimator.SetBool("isGrounded", grounded);
        playerAnimator.SetFloat("yVelocity", playerBody.linearVelocity.y);

        // Flip character to face left (-1) or right (1). Only the x flips, so the mage is never squashed.
        // (the player can still turn around while crouched)
        if (moveInput > 0.01f)
        {
            transform.localScale = new Vector3(1, 1, 1);
        }
        else if (moveInput < -0.01f)
        {
            transform.localScale = new Vector3(-1, 1, 1);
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

    // The kneeling animations have no way out by themselves, so if the mage is not crouching
    // but the model is still on one knee (for example a kneeling shot that ended after he stood up), stand him up.
    void StandUpIfStuckKneeling()
    {
        if (IsCrouching || playerAnimator == null || playerAnimator.runtimeAnimatorController == null || playerAnimator.IsInTransition(0))
        {
            return;
        }
        int stateHash = playerAnimator.GetCurrentAnimatorStateInfo(0).shortNameHash;
        bool onOneKnee = stateHash == Animator.StringToHash(crouchAnimation) || stateHash == Animator.StringToHash("CrouchShootAnim");
        if (onOneKnee)
        {
            PlayState(standAnimation);
        }
    }

    // Kneels down or stands back up. Only the collider gets shorter (feet stay on the ground);
    // the 3D model keeps its size and plays the kneeling animation.
    void SetCrouching(bool crouchNow)
    {
        IsCrouching = crouchNow;
        if (bodyBox != null)
        {
            float bottomEdge = standOffset.y - standSize.y * 0.5f;
            float boxHeight = crouchNow ? standSize.y * crouchHeight : standSize.y;
            bodyBox.size = new Vector2(standSize.x, boxHeight);
            bodyBox.offset = new Vector2(standOffset.x, bottomEdge + boxHeight * 0.5f);
        }
        if (meleeAttack != null)
        {
            meleeAttack.attackLow = crouchNow;
        }
        PlayState(crouchNow ? crouchAnimation : standAnimation);
        if (crouchNow)
        {
            PlaySound(crouchClip, 0.95f, 1.05f);
        }
    }

    void PlayState(string stateName)
    {
        if (playerAnimator == null || string.IsNullOrEmpty(stateName) || playerAnimator.runtimeAnimatorController == null)
        {
            return;
        }
        int stateHash = Animator.StringToHash(stateName);
        if (playerAnimator.HasState(0, stateHash))
        {
            playerAnimator.CrossFade(stateHash, 0.08f, 0);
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

    // True when a solid wall is right against the player's side in this direction
    // (not the floor under the feet, not one-way branches, not creatures or triggers).
    private bool PushingIntoWall(float sideDirection)
    {
        Bounds bodyBounds = playerCollider.bounds;
        Vector2 castSize = new Vector2(bodyBounds.size.x * 0.5f, bodyBounds.size.y * 0.6f);
        Vector2 castCenter = new Vector2(bodyBounds.center.x, bodyBounds.center.y + bodyBounds.size.y * 0.1f);
        float castDistance = bodyBounds.extents.x * 0.5f + 0.03f;
        int blockingLayers = Physics2D.GetLayerCollisionMask(gameObject.layer);
        foreach (RaycastHit2D wallHit in Physics2D.BoxCastAll(castCenter, castSize, 0f, new Vector2(sideDirection, 0f), castDistance, blockingLayers))
        {
            Collider2D hitCollider = wallHit.collider;
            if (hitCollider == null || hitCollider.isTrigger || hitCollider.usedByEffector || hitCollider.transform.IsChildOf(transform) || hitCollider.attachedRigidbody != null && hitCollider.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic)
            {
                continue;
            }
            if (wallHit.distance <= 0.001f || Mathf.Abs(wallHit.normal.x) < 0.7f || Physics2D.GetIgnoreCollision(playerCollider, hitCollider))
            {
                continue;   // already overlapping, or a slope / floor edge, not a wall
            }
            return true;
        }
        return false;
    }

    // +1 or -1 when his feet (the middle of his body) are past the edge of what he stands on:
    // the side the drop is on. 0 when his feet are on the ground.
    private float FeetPastEdge()
    {
        Bounds bodyBounds = playerCollider.bounds;
        float feetWidth = 0.04f;   // the middle of his body: once that is past the edge, he goes over
        Vector2 feetCenter = new Vector2(bodyBounds.center.x, bodyBounds.min.y + 0.1f);
        if (Physics2D.BoxCast(feetCenter, new Vector2(feetWidth, 0.05f), 0f, Vector2.down, 0.3f, groundLayer).collider != null)
        {
            return 0f;
        }
        bool groundLeft = Physics2D.Raycast(new Vector2(bodyBounds.min.x + 0.02f, feetCenter.y), Vector2.down, 0.3f, groundLayer).collider != null;
        bool groundRight = Physics2D.Raycast(new Vector2(bodyBounds.max.x - 0.02f, feetCenter.y), Vector2.down, 0.3f, groundLayer).collider != null;
        if (groundLeft && !groundRight)
        {
            return 1f;
        }
        if (groundRight && !groundLeft)
        {
            return -1f;
        }
        return 0f;
    }

    private bool IsGrounded()
    {
        Vector2 castSize = new Vector2(playerCollider.bounds.size.x * 0.8f, playerCollider.bounds.size.y);
        RaycastHit2D groundHit = Physics2D.BoxCast(playerCollider.bounds.center, castSize, 0f, Vector2.down, 0.1f, groundLayer);
        return groundHit.collider != null;
    }
}