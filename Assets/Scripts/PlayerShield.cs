using UnityEngine;
using UnityEngine.InputSystem;

// The mage's magic shield. Tap Left Shift (or the gamepad's left shoulder button) to raise it.
// It stays up by itself for Hold Seconds (7), then fades away over Fade Seconds, still blocking while it fades
// (all set on the Player Settings file). Tap the key again to drop it early.
// While it is up a glowing bubble covers the mage and every hit is blocked: thrown fireballs and bones
// break on it, and swings and bites do nothing. The mage can walk (a little slower), swing his staff and cast.
// Raising it takes Mana Cost mana. Then it needs Rest Seconds before it can go up again.
public class PlayerShield : MonoBehaviour
{
    [Tooltip("Longest time the shield can stay up in one go.")]
    public float holdSeconds = 10f;
    [Tooltip("Mana it takes to raise the shield.")]
    public float manaCost = 5f;
    [Tooltip("Seconds the shield keeps blocking after you let go of the key, while the bubble fades out.")]
    public float fadeSeconds = 1f;
    [Tooltip("Seconds the shield needs to recover after it has faded away.")]
    public float restSeconds = 0.3f;
    public Color bubbleColor = new Color(0.45f, 0.8f, 1f, 0.75f);
    [Tooltip("How much bigger than the mage's height the bubble is.")]
    public float bubbleSize = 1.15f;
    [Tooltip("The Animator state the mage holds while shielding (leave empty for none).")]
    public string shieldAnimation = "ShieldAnim";
    public string idleAnimation = "IdleAnim";

    // true while the key is held (he stands still); false again while the bubble fades out
    public bool IsUp { get; private set; }
    // true while it fades out after the key was let go: it still blocks, and he can move and attack
    public bool IsFading { get; private set; }

    Health myHealth;
    MeleeAttack staffAttack;
    Animator modelAnimator;
    SpriteRenderer bubbleRenderer;
    Renderer modelRenderer;
    float upTime;
    float readyTime;
    float fadeStartTime;
    bool testHold;
    Rigidbody2D myBody;
    bool showingShieldPose;   // standing still: the shield pose; walking: the normal run

    void Awake()
    {
        myHealth = GetComponent<Health>();
        staffAttack = GetComponent<MeleeAttack>();
        myBody = GetComponent<Rigidbody2D>();
        modelAnimator = GetComponentInChildren<Animator>();
        modelRenderer = GetComponentInChildren<SkinnedMeshRenderer>();
        MakeBubble();
    }

    void Update()
    {
        bool keyTapped = ShieldKeyTapped();
        bool wantShield = testHold || keyTapped;
        bool canShield = myHealth == null || !myHealth.IsDefeated;
        if (IsUp && keyTapped && Time.time - upTime > 0.3f)
        {
            StartFading();   // tapped again: drop it early
        }
        else if (wantShield && canShield && !IsUp && !IsFading && Time.time >= readyTime)
        {
            if (testHold || PlayerMana.For(gameObject).TrySpend(manaCost, "Shield"))
            {
                RaiseShield();
            }
            else
            {
                readyTime = Time.time + 0.5f;   // not enough mana: try again in a moment
            }
        }
        else if (IsUp && (!canShield || Time.time - upTime >= holdSeconds))
        {
            StartFading();
        }
        else if (IsFading && (!canShield || Time.time - fadeStartTime >= fadeSeconds))
        {
            LowerShield();
        }

        if (IsUp && (staffAttack == null || !staffAttack.IsAttacking))
        {
            UpdateShieldPose();
        }
        if (IsUp || IsFading)
        {
            UpdateBubble();
        }
    }

    // The shield key pressed this frame (Shift with Ctrl or Alt is a shortcut, not the shield).
    bool ShieldKeyTapped()
    {
        bool keyTapped = false;
        if (Keyboard.current != null)
        {
            bool shiftTapped = Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.rightShiftKey.wasPressedThisFrame;
            bool ctrlHeld = Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed;
            bool altHeld = Keyboard.current.leftAltKey.isPressed || Keyboard.current.rightAltKey.isPressed;
            keyTapped = shiftTapped && !ctrlHeld && !altHeld;
        }
        bool padTapped = Gamepad.current != null && Gamepad.current.leftShoulder.wasPressedThisFrame;
        return keyTapped || padTapped;
    }

    bool ShieldKeyHeld()
    {
        bool keyHeld = false;
        if (Keyboard.current != null)
        {
            bool shiftHeld = Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed;
            bool ctrlHeld = Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed;
            bool altHeld = Keyboard.current.leftAltKey.isPressed || Keyboard.current.rightAltKey.isPressed;
            // Shift with Ctrl or Alt is a shortcut (like Ctrl+Alt+Shift+Q for the Manager menu), not the shield
            keyHeld = shiftHeld && !ctrlHeld && !altHeld;
        }
        bool padHeld = Gamepad.current != null && Gamepad.current.leftShoulder.isPressed;
        return keyHeld || padHeld;
    }

    void RaiseShield()
    {
        IsUp = true;
        upTime = Time.time;
        if (myHealth != null)
        {
            myHealth.shieldUp = true;
        }
        bubbleRenderer.enabled = true;
        PlayState(shieldAnimation);
        showingShieldPose = true;
    }

    // Walking with the shield up plays the normal run; standing still holds the shield pose.
    void UpdateShieldPose()
    {
        bool isWalking = myBody != null && Mathf.Abs(myBody.linearVelocity.x) > 0.2f;
        if (isWalking && showingShieldPose)
        {
            PlayState(idleAnimation);
            showingShieldPose = false;
        }
        else if (!isWalking && !showingShieldPose)
        {
            PlayState(shieldAnimation);
            showingShieldPose = true;
        }
    }

    // The key was let go: the shield keeps blocking while the bubble fades, and he can move and attack again.
    void StartFading()
    {
        IsUp = false;
        IsFading = true;
        fadeStartTime = Time.time;
        PlayState(idleAnimation);
    }

    void LowerShield()
    {
        IsUp = false;
        IsFading = false;
        readyTime = Time.time + restSeconds;
        if (myHealth != null)
        {
            myHealth.shieldUp = false;
        }
        bubbleRenderer.enabled = false;
        PlayState(idleAnimation);
    }

    void PlayState(string stateName)
    {
        if (modelAnimator == null || string.IsNullOrEmpty(stateName) || modelAnimator.runtimeAnimatorController == null)
        {
            return;
        }
        int stateHash = Animator.StringToHash(stateName);
        if (modelAnimator.HasState(0, stateHash))
        {
            modelAnimator.CrossFade(stateHash, 0.08f, 0);
        }
    }

    // A soft glowing ring, drawn in code so no picture file is needed.
    void MakeBubble()
    {
        int pictureSize = 128;
        Texture2D bubbleTexture = new Texture2D(pictureSize, pictureSize, TextureFormat.RGBA32, false);
        bubbleTexture.filterMode = FilterMode.Bilinear;
        float halfSize = pictureSize * 0.5f;
        for (int rowIndex = 0; rowIndex < pictureSize; rowIndex++)
        {
            for (int columnIndex = 0; columnIndex < pictureSize; columnIndex++)
            {
                float edgeDistance = new Vector2(columnIndex + 0.5f - halfSize, rowIndex + 0.5f - halfSize).magnitude / halfSize;
                float ringGlow = Mathf.Clamp01(1f - Mathf.Abs(edgeDistance - 0.9f) / 0.12f);
                float insideGlow = edgeDistance < 0.9f ? 0.18f + 0.25f * edgeDistance : 0f;
                float pixelAlpha = Mathf.Clamp01(Mathf.Max(ringGlow, insideGlow));
                bubbleTexture.SetPixel(columnIndex, rowIndex, new Color(1f, 1f, 1f, pixelAlpha));
            }
        }
        bubbleTexture.Apply();
        GameObject bubbleObject = new GameObject("Shield Bubble");
        bubbleObject.transform.SetParent(transform, false);
        bubbleRenderer = bubbleObject.AddComponent<SpriteRenderer>();
        bubbleRenderer.sprite = Sprite.Create(bubbleTexture, new Rect(0, 0, pictureSize, pictureSize), new Vector2(0.5f, 0.5f), pictureSize);
        bubbleRenderer.color = bubbleColor;
        SpriteRenderer mySprite = GetComponent<SpriteRenderer>();
        if (mySprite != null)
        {
            bubbleRenderer.sortingLayerID = mySprite.sortingLayerID;
            bubbleRenderer.sortingOrder = mySprite.sortingOrder + 5;
        }
        bubbleRenderer.enabled = false;
    }

    // keeps the bubble round and centered on the body, pulsing, and fading as time runs out
    void UpdateBubble()
    {
        // the whole mage, head to feet (the 3D model if there is one, otherwise the body hit box)
        Bounds bodyBox = myHealth != null ? myHealth.BodyBounds() : new Bounds(transform.position, Vector3.one * 0.6f);
        if (modelRenderer != null)
        {
            bodyBox = modelRenderer.bounds;
        }
        float bubbleWidth = bodyBox.size.y * bubbleSize;
        float pulseAmount = 1f + 0.04f * Mathf.Sin(Time.time * 12f);
        Transform bubbleTransform = bubbleRenderer.transform;
        bubbleTransform.position = new Vector3(bodyBox.center.x, bodyBox.center.y, transform.position.z - 0.1f);
        Vector3 parentScale = transform.lossyScale;
        bubbleTransform.localScale = new Vector3(bubbleWidth * pulseAmount / Mathf.Abs(parentScale.x), bubbleWidth * pulseAmount / Mathf.Abs(parentScale.y), 1f);
        // full while held; after the key is let go it fades out, and flickers just before it is gone
        Color fadeColor = bubbleColor;
        if (IsFading)
        {
            float fadeLeft = 1f - (Time.time - fadeStartTime) / Mathf.Max(0.01f, fadeSeconds);
            fadeColor.a = bubbleColor.a * Mathf.Clamp01(fadeLeft);
            if (fadeLeft < 0.25f && Mathf.Repeat(Time.time * 10f, 1f) < 0.5f)
            {
                fadeColor.a *= 0.4f;
            }
        }
        bubbleRenderer.color = fadeColor;
    }

    // For testing from an editor script: holds the shield as if the key were held.
    public void HoldForTest(bool holdNow)
    {
        testHold = holdNow;
    }
}
