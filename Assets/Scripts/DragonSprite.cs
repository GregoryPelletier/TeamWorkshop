using System.Collections.Generic;
using UnityEngine;

// Plays the pixel dragon's animations from what DragonBoss is doing:
//   idle while it waits, a roar (rearing up with its wings out) when it first sees the mage,
//   rearing back during the breath warning and then the fire, a bite that opens just as the fireballs fly out,
//   take off, a steady flapping loop in the air and a landing, a flinch when hurt, and the fall when beaten.
// The dragon pictures face right, so it flips the picture (and the mouth) to face the mage, even when beaten.
// It also keeps the dragon's hit box (and so its fire shield) on the dragon as it is drawn: in the flying
// pictures the dragon sits higher up in the picture, so the box follows it.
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
    [Tooltip("The breath picture where the fire starts coming out; frames from it on loop while the dragon breathes.")]
    public int breathLoopStart = 4;
    public Transform mouthSpot;
    [Tooltip("How much of the drawn dragon the hit box covers (the pictures have wing tips and tails that should not count).")]
    public float hitBoxShare = 0.85f;
    [Tooltip("How much bigger than the dragon the fire shield is drawn.")]
    public float shieldSize = 1.3f;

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
    float shownSpeed;
    float showStart;
    bool playOnce;
    int lastHealth;
    float hurtUntil;
    float mouthX;
    float mouthY;
    bool faceLeft;

    // the animations built from the picture sets
    Sprite[] roarFrames;
    Sprite[] windUpFrames;
    Sprite[] fireFrames;
    Sprite[] takeOffFrames;
    Sprite[] flapFrames;
    Sprite[] landingFrames;

    // the drawn part of each picture (pictures have empty space around the dragon)
    Dictionary<Sprite, Rect> drawnBoxes = new Dictionary<Sprite, Rect>();
    Rect smoothBox;
    bool hasSmoothBox;
    BoxCollider2D hitBox;
    float groundMouthLift;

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
            hitBox = dragonHealth.Body as BoxCollider2D;
        }
        if (mouthSpot != null)
        {
            mouthX = Mathf.Abs(mouthSpot.localPosition.x);
            mouthY = mouthSpot.localPosition.y;
        }
        BuildAnimations();
        // the fire shield follows the hit box and is stretched to the dragon's long body
        BossShieldLook shieldLook = GetComponentInParent<BossShieldLook>();
        if (shieldLook != null)
        {
            shieldLook.fitToHitBox = true;
            shieldLook.stretchToBody = true;
            shieldLook.ringSize = shieldSize / hitBoxShare;
        }
    }

    void BuildAnimations()
    {
        if (idleFrames == null || idleFrames.Length == 0)
        {
            return;
        }
        // roar: rears up with its wings out and back, twice
        if (riseFrames != null && riseFrames.Length >= 3)
        {
            roarFrames = new Sprite[] { riseFrames[0], riseFrames[1], riseFrames[2], riseFrames[1] };
        }
        if (breathFrames != null && breathFrames.Length > breathLoopStart)
        {
            windUpFrames = PartOf(breathFrames, 0, breathLoopStart);
            fireFrames = PartOf(breathFrames, breathLoopStart, breathFrames.Length - breathLoopStart);
        }
        // the flight pictures: 1-3 leave the ground, 4-11 flap in the air at one height, 12 comes back down
        if (flightFrames != null && flightFrames.Length >= 12)
        {
            takeOffFrames = PartOf(flightFrames, 0, 3);
            flapFrames = PartOf(flightFrames, 3, 8);
            landingFrames = new Sprite[] { flightFrames[11], flightFrames[0] };
        }
        else
        {
            takeOffFrames = flightFrames;
            flapFrames = flightFrames;
            landingFrames = flightFrames;
        }
        groundMouthLift = 0f;
    }

    static Sprite[] PartOf(Sprite[] allFrames, int firstIndex, int frameCount)
    {
        Sprite[] partFrames = new Sprite[frameCount];
        for (int frameIndex = 0; frameIndex < frameCount; frameIndex++)
        {
            partFrames[frameIndex] = allFrames[firstIndex + frameIndex];
        }
        return partFrames;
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
        PickAnimation();
        pictureRenderer.sprite = shownFrames[Mathf.Clamp(FrameNumber(), 0, shownFrames.Length - 1)];
        pictureRenderer.color = Time.time < hurtUntil ? new Color(1f, 0.55f, 0.55f, 1f) : Color.white;
    }

    void PickAnimation()
    {
        if (dragonBoss.IsBeaten)
        {
            Show(deadFrames, true, framesPerSecond);
            return;
        }
        if (dragonBoss.IsFlying)
        {
            if (dragonBoss.IsLanding)
            {
                Show(landingFrames, true, landingFrames.Length / 0.6f);
            }
            else if (shownFrames != riseFrames && shownFrames != takeOffFrames && shownFrames != flapFrames)
            {
                Show(riseFrames, true, framesPerSecond * 1.4f);
            }
            else if (shownFrames == riseFrames && Finished())
            {
                Show(takeOffFrames, true, framesPerSecond);
            }
            else if (shownFrames == takeOffFrames && Finished())
            {
                Show(flapFrames, false, framesPerSecond);
            }
            return;
        }
        if (dragonBoss.IsBreathWarning && windUpFrames != null)
        {
            // rearing back takes the whole warning, so the fire in the picture starts with the real fire
            Show(windUpFrames, true, windUpFrames.Length / Mathf.Max(0.2f, dragonBoss.BreathWarningSeconds));
            return;
        }
        if (dragonBoss.IsBreathingFire && fireFrames != null)
        {
            Show(fireFrames, false, framesPerSecond);
            return;
        }
        if (dragonBoss.IsSpitting || Time.time - dragonBoss.lastSpitTime < 0.55f)
        {
            // the bite opens over the bite seconds, so the mouth is wide open as the fireballs fly out
            Show(biteFrames, true, biteFrames.Length / (dragonBoss.biteSeconds + 0.15f));
            return;
        }
        if (Time.time < hurtUntil && hurtFrames != null && hurtFrames.Length > 0)
        {
            Show(hurtFrames, true, framesPerSecond * 1.6f);
            return;
        }
        if (dragonBoss.IsRoaring && roarFrames != null)
        {
            Show(roarFrames, false, 6f);
            return;
        }
        Show(idleFrames, false, framesPerSecond);
    }

    // Starts a new animation (does nothing if that one is already playing).
    void Show(Sprite[] wantedFrames, bool onlyOnce, float wantedSpeed)
    {
        if (wantedFrames == null || wantedFrames.Length == 0 || wantedFrames == shownFrames)
        {
            return;
        }
        shownFrames = wantedFrames;
        playOnce = onlyOnce;
        shownSpeed = wantedSpeed;
        showStart = Time.time;
    }

    int FrameNumber()
    {
        int frameNumber = Mathf.FloorToInt((Time.time - showStart) * shownSpeed);
        if (playOnce)
        {
            return Mathf.Min(frameNumber, shownFrames.Length - 1);
        }
        return frameNumber % shownFrames.Length;
    }

    bool Finished()
    {
        return Mathf.FloorToInt((Time.time - showStart) * shownSpeed) >= shownFrames.Length;
    }

    void LateUpdate()
    {
        if (pictureRenderer == null || pictureRenderer.sprite == null || hitBox == null)
        {
            return;
        }
        if (dragonHealth != null && dragonHealth.IsDefeated)
        {
            return;
        }
        FollowDrawnDragon();
    }

    // Moves the hit box (and with it the fire shield) onto the dragon as it is drawn right now.
    void FollowDrawnDragon()
    {
        Rect drawnBox = BodyBoxOf(BodyPicture());
        // the picture is flipped to face left: mirror the box around the picture's middle line
        if (pictureRenderer.flipX)
        {
            drawnBox = new Rect(-drawnBox.xMax, drawnBox.y, drawnBox.width, drawnBox.height);
        }
        if (!hasSmoothBox)
        {
            smoothBox = drawnBox;
            hasSmoothBox = true;
        }
        float followSpeed = Mathf.Clamp01(Time.deltaTime * 12f);
        smoothBox = new Rect(Mathf.Lerp(smoothBox.x, drawnBox.x, followSpeed), Mathf.Lerp(smoothBox.y, drawnBox.y, followSpeed),
            Mathf.Lerp(smoothBox.width, drawnBox.width, followSpeed), Mathf.Lerp(smoothBox.height, drawnBox.height, followSpeed));
        Vector3 boxCenter = transform.TransformPoint(new Vector3(smoothBox.center.x, smoothBox.center.y, 0f));
        Vector3 pictureScale = transform.lossyScale;
        Vector2 worldSize = new Vector2(smoothBox.width * Mathf.Abs(pictureScale.x), smoothBox.height * Mathf.Abs(pictureScale.y)) * hitBoxShare;
        Transform boxTransform = hitBox.transform;
        boxTransform.position = new Vector3(boxCenter.x, boxCenter.y, boxTransform.position.z);
        Vector3 boxScale = boxTransform.lossyScale;
        hitBox.offset = Vector2.zero;
        hitBox.size = new Vector2(worldSize.x / Mathf.Abs(boxScale.x), worldSize.y / Mathf.Abs(boxScale.y));
        // the mouth rides up and down with the drawn dragon too
        if (mouthSpot != null)
        {
            Rect groundBox = BodyBoxOf(idleFrames[0]);
            Vector3 mouthPlace = mouthSpot.localPosition;
            mouthPlace.y = mouthY + (smoothBox.yMin - groundBox.yMin);
            mouthSpot.localPosition = mouthPlace;
        }
    }

    // The picture whose drawn box stands for the dragon's body. While breathing fire the picture also
    // holds the flames, so the first breath picture (before any fire) is used instead.
    Sprite BodyPicture()
    {
        if (fireFrames != null && shownFrames == fireFrames && windUpFrames != null && windUpFrames.Length > 0)
        {
            return windUpFrames[windUpFrames.Length - 1];
        }
        return pictureRenderer.sprite;
    }

    // The drawn part of a picture, in the picture's own units (worked out once from its outline).
    Rect BodyBoxOf(Sprite onePicture)
    {
        Rect drawnBox;
        if (drawnBoxes.TryGetValue(onePicture, out drawnBox))
        {
            return drawnBox;
        }
        Vector2[] outlinePoints = onePicture.vertices;
        if (outlinePoints == null || outlinePoints.Length == 0)
        {
            drawnBox = new Rect(onePicture.bounds.min, onePicture.bounds.size);
        }
        else
        {
            Vector2 lowCorner = outlinePoints[0];
            Vector2 highCorner = outlinePoints[0];
            foreach (Vector2 onePoint in outlinePoints)
            {
                lowCorner = Vector2.Min(lowCorner, onePoint);
                highCorner = Vector2.Max(highCorner, onePoint);
            }
            drawnBox = new Rect(lowCorner, highCorner - lowCorner);
        }
        drawnBoxes[onePicture] = drawnBox;
        return drawnBox;
    }

    void FaceThePlayer()
    {
        if (playerTransform == null)
        {
            return;
        }
        // keeps facing the mage while beaten too (it only turns while it can still see where the mage went)
        faceLeft = playerTransform.position.x < transform.position.x;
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
            hurtUntil = Time.time + 0.35f;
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
