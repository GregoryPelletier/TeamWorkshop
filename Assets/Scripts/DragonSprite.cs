using UnityEngine;

// Plays the pixel dragon's animations from what DragonBoss is doing:
// idle while it waits, the fire breath while it breathes, a bite when it spits fireballs,
// take off then flapping while it flies, and the fall when it is beaten.
// The dragon pictures face right, so it flips the picture (and the mouth) to face the mage.
public class DragonSprite : MonoBehaviour
{
    public Sprite[] idleFrames;
    public Sprite[] breathFrames;
    public Sprite[] biteFrames;
    public Sprite[] riseFrames;
    public Sprite[] flightFrames;
    public Sprite[] hurtFrames;
    public Sprite[] deadFrames;
    public float framesPerSecond = 10f;
    [Tooltip("The breath picture where the fire starts coming out; frames after it loop while the dragon breathes.")]
    public int breathLoopStart = 4;
    public Transform mouthSpot;

    // older pictures (the drawn dragon), still used if no frames are set
    public Sprite wingsUp;
    public Sprite wingsDown;
    public Sprite mouthOpen;
    public Sprite lyingDown;

    DragonBoss dragonBoss;
    Health dragonHealth;
    SpriteRenderer pictureRenderer;
    Transform playerTransform;
    Sprite[] shownFrames;
    float showStart;
    bool playOnce;
    int lastHealth;
    float hurtUntil;
    float mouthX;

    void Start()
    {
        dragonBoss = GetComponentInParent<DragonBoss>();
        dragonHealth = GetComponentInParent<Health>();
        pictureRenderer = GetComponent<SpriteRenderer>();
        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement != null)
        {
            playerTransform = playerMovement.transform;
        }
        if (dragonHealth != null)
        {
            lastHealth = dragonHealth.CurrentHealth;
        }
        if (mouthSpot != null)
        {
            mouthX = Mathf.Abs(mouthSpot.localPosition.x);
        }
    }

    void Update()
    {
        if (dragonBoss == null || pictureRenderer == null)
        {
            return;
        }
        if (idleFrames == null || idleFrames.Length == 0)
        {
            OldPictures();
            return;
        }
        FaceThePlayer();
        CheckForHurt();

        if (dragonBoss.IsBeaten)
        {
            Show(deadFrames, true);
        }
        else if (dragonBoss.IsFlying)
        {
            if (shownFrames != riseFrames && shownFrames != flightFrames)
            {
                Show(riseFrames, true);
            }
            else if (shownFrames == riseFrames && FrameNumber() >= riseFrames.Length - 1)
            {
                Show(flightFrames, false);
            }
        }
        else if (dragonBoss.IsBreathing)
        {
            Show(breathFrames, true);
        }
        else if (Time.time - dragonBoss.lastSpitTime < 0.5f)
        {
            Show(biteFrames, true);
        }
        else if (Time.time < hurtUntil && hurtFrames != null && hurtFrames.Length > 0)
        {
            Show(hurtFrames, true);
        }
        else
        {
            Show(idleFrames, false);
        }

        int frameNumber = FrameNumber();
        int rawFrame = Mathf.FloorToInt((Time.time - showStart) * framesPerSecond);
        if (shownFrames == breathFrames && dragonBoss.IsBreathing && rawFrame >= breathFrames.Length - 2)
        {
            // keep the fire coming out while the dragon is still breathing
            int loopLength = Mathf.Max(1, breathFrames.Length - 2 - breathLoopStart);
            frameNumber = breathLoopStart + (rawFrame - breathLoopStart) % loopLength;
        }
        pictureRenderer.sprite = shownFrames[Mathf.Clamp(frameNumber, 0, shownFrames.Length - 1)];
        pictureRenderer.color = Time.time < hurtUntil ? new Color(1f, 0.55f, 0.55f, 1f) : Color.white;
    }

    // Starts a new animation (does nothing if that one is already playing).
    void Show(Sprite[] wantedFrames, bool onlyOnce)
    {
        if (wantedFrames == null || wantedFrames.Length == 0 || wantedFrames == shownFrames)
        {
            return;
        }
        shownFrames = wantedFrames;
        playOnce = onlyOnce;
        showStart = Time.time;
    }

    int FrameNumber()
    {
        int frameNumber = Mathf.FloorToInt((Time.time - showStart) * framesPerSecond);
        if (playOnce)
        {
            return Mathf.Min(frameNumber, shownFrames.Length - 1);
        }
        return frameNumber % shownFrames.Length;
    }

    void FaceThePlayer()
    {
        if (playerTransform == null || dragonBoss.IsBeaten)
        {
            return;
        }
        bool faceLeft = playerTransform.position.x < transform.position.x;
        pictureRenderer.flipX = faceLeft;
        if (mouthSpot != null)
        {
            Vector3 mouthPlace = mouthSpot.localPosition;
            mouthPlace.x = faceLeft ? -mouthX : mouthX;
            mouthSpot.localPosition = mouthPlace;
        }
    }

    void CheckForHurt()
    {
        if (dragonHealth == null)
        {
            return;
        }
        if (dragonHealth.CurrentHealth < lastHealth)
        {
            hurtUntil = Time.time + 0.25f;
        }
        lastHealth = dragonHealth.CurrentHealth;
    }

    void OldPictures()
    {
        if (dragonBoss.IsBeaten)
        {
            pictureRenderer.sprite = lyingDown;
            return;
        }
        if (dragonBoss.IsBreathing)
        {
            pictureRenderer.sprite = mouthOpen;
            return;
        }
        float flapTime = dragonBoss.IsFlying ? 0.15f : 0.35f;
        bool wingsAreUp = Mathf.FloorToInt(Time.time / flapTime) % 2 == 0;
        pictureRenderer.sprite = wingsAreUp ? wingsUp : wingsDown;
    }
}
