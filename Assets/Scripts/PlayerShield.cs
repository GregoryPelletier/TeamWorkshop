using UnityEngine;
using UnityEngine.InputSystem;

// The mage's magic shield. Hold Left Shift (or the gamepad's left shoulder button) to raise it.
// While it is up a glowing bubble covers the mage and every hit is blocked: thrown fireballs and bones
// break on it, and swings and bites do nothing. The mage stands still and cannot attack or cast.
// It lasts Hold Seconds at most, then needs Rest Seconds before it can go up again.
public class PlayerShield : MonoBehaviour
{
    [Tooltip("Longest time the shield can stay up in one go.")]
    public float holdSeconds = 3f;
    [Tooltip("Seconds the shield needs to recover after it goes down.")]
    public float restSeconds = 1.5f;
    public Color bubbleColor = new Color(0.45f, 0.8f, 1f, 0.75f);
    [Tooltip("How much bigger than the mage's height the bubble is.")]
    public float bubbleSize = 1.15f;
    [Tooltip("The Animator state the mage holds while shielding (leave empty for none).")]
    public string shieldAnimation = "ShieldAnim";
    public string idleAnimation = "IdleAnim";

    public bool IsUp { get; private set; }

    Health myHealth;
    MeleeAttack staffAttack;
    Animator modelAnimator;
    SpriteRenderer bubbleRenderer;
    Renderer modelRenderer;
    float upTime;
    float readyTime;
    bool testHold;

    void Awake()
    {
        myHealth = GetComponent<Health>();
        staffAttack = GetComponent<MeleeAttack>();
        modelAnimator = GetComponentInChildren<Animator>();
        modelRenderer = GetComponentInChildren<SkinnedMeshRenderer>();
        MakeBubble();
    }

    void Update()
    {
        bool wantShield = testHold || ShieldKeyHeld();
        bool canShield = myHealth == null || !myHealth.IsDefeated;
        if (wantShield && canShield && !IsUp && Time.time >= readyTime)
        {
            RaiseShield();
        }
        else if (IsUp && (!wantShield || !canShield || Time.time - upTime >= holdSeconds))
        {
            LowerShield();
        }

        if (IsUp)
        {
            if (staffAttack != null)
            {
                staffAttack.BusyFor(0.15f);   // no staff swings or spells while shielding
            }
            UpdateBubble();
        }
    }

    bool ShieldKeyHeld()
    {
        bool keyHeld = Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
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
    }

    void LowerShield()
    {
        IsUp = false;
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
        float timeLeft = 1f - (Time.time - upTime) / holdSeconds;
        Color fadeColor = bubbleColor;
        fadeColor.a = bubbleColor.a * Mathf.Lerp(0.35f, 1f, timeLeft);
        if (timeLeft < 0.25f && Mathf.Repeat(Time.time * 10f, 1f) < 0.5f)
        {
            fadeColor.a *= 0.4f;   // flickers just before it drops
        }
        bubbleRenderer.color = fadeColor;
    }

    // For testing from an editor script: holds the shield as if the key were held.
    public void HoldForTest(bool holdNow)
    {
        testHold = holdNow;
    }
}
