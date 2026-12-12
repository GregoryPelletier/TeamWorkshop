using UnityEngine;

// The warning before an enemy attack is thrown or shot at the player, so there is a fair chance to dodge.
// Every throw, spit, breath and falling thing waits at least Warn Seconds after its warning before it comes:
//   OnAttacker: a glowing orange "!" over the attacker (it follows the attacker) and a warning sound.
//   OnGround:   a pulsing red mark on the ground where something is going to land.
public static class AttackWarning
{
    // Seconds between the warning and the attack (the card asks for 1 to 2 seconds).
    public const float WarnSeconds = 1.2f;

    static Sprite signPicture;
    static Sprite markPicture;
    static float lastSoundTime = -10f;

    // A warning time that is never shorter than Warn Seconds.
    public static float AtLeast(float wantedSeconds)
    {
        return Mathf.Max(wantedSeconds, WarnSeconds);
    }

    // A glowing "!" above the attacker for this many seconds, and the warning sound.
    public static void OnAttacker(Transform attackerTransform, float warnSeconds)
    {
        if (attackerTransform == null)
        {
            return;
        }
        GameObject signObject = new GameObject("Attack Warning");
        signObject.transform.position = attackerTransform.position;
        SpriteRenderer signRenderer = signObject.AddComponent<SpriteRenderer>();
        signRenderer.sprite = SignPicture();
        signRenderer.sortingOrder = 60;
        WarningSign signScript = signObject.AddComponent<WarningSign>();
        signScript.followTarget = attackerTransform;
        signScript.lastsFor = warnSeconds;
        signScript.aboveHead = true;
        PlaySound();
    }

    // A pulsing red mark on the ground where something will land, for this many seconds.
    public static void OnGround(Vector3 landingSpot, float markWidth, float warnSeconds)
    {
        GameObject markObject = new GameObject("Landing Warning");
        markObject.transform.position = new Vector3(landingSpot.x, landingSpot.y + 0.03f, 0f);
        markObject.transform.localScale = new Vector3(markWidth, markWidth * 0.35f, 1f);
        SpriteRenderer markRenderer = markObject.AddComponent<SpriteRenderer>();
        markRenderer.sprite = MarkPicture();
        markRenderer.sortingOrder = 21;
        WarningSign signScript = markObject.AddComponent<WarningSign>();
        signScript.lastsFor = warnSeconds;
        signScript.markColor = new Color(1f, 0.15f, 0.1f);
    }

    // The first solid ground under this spot (skipping triggers and creatures).
    public static float GroundBelow(Vector3 fromSpot)
    {
        foreach (RaycastHit2D oneHit in Physics2D.RaycastAll(fromSpot, Vector2.down, 40f))
        {
            if (!oneHit.collider.isTrigger && oneHit.collider.GetComponentInParent<Health>() == null)
            {
                return oneHit.point.y;
            }
        }
        return fromSpot.y - 6f;
    }

    public static void PlaySound()
    {
        // never more than one warning sound at a time
        if (Time.time - lastSoundTime < 0.35f)
        {
            return;
        }
        lastSoundTime = Time.time;
        PlayerMana.PlaySound("AttackWarning", 0.55f);
    }

    // A glowing orange circle with a "!" in it, drawn in code.
    static Sprite SignPicture()
    {
        if (signPicture != null)
        {
            return signPicture;
        }
        int pictureSize = 48;
        Texture2D signTexture = new Texture2D(pictureSize, pictureSize, TextureFormat.RGBA32, false);
        float halfSize = pictureSize * 0.5f;
        for (int rowIndex = 0; rowIndex < pictureSize; rowIndex++)
        {
            for (int columnIndex = 0; columnIndex < pictureSize; columnIndex++)
            {
                float centerGap = new Vector2(columnIndex + 0.5f - halfSize, rowIndex + 0.5f - halfSize).magnitude / halfSize;
                Color pixelColor = new Color(1f, 0.55f, 0.1f, Mathf.Clamp01(1f - centerGap) * 0.9f);
                if (centerGap < 0.62f)
                {
                    pixelColor = new Color(1f, 0.78f, 0.2f, 1f);
                }
                if (centerGap >= 0.62f && centerGap < 0.7f)
                {
                    pixelColor = new Color(0.45f, 0.12f, 0.02f, 1f);
                }
                // the "!": a bar and a dot in the middle
                bool inBar = Mathf.Abs(columnIndex + 0.5f - halfSize) < 3.2f && rowIndex >= 19 && rowIndex <= 36;
                bool inDot = Mathf.Abs(columnIndex + 0.5f - halfSize) < 3.2f && rowIndex >= 11 && rowIndex <= 16;
                if (inBar || inDot)
                {
                    pixelColor = new Color(0.3f, 0.05f, 0.02f, 1f);
                }
                signTexture.SetPixel(columnIndex, rowIndex, pixelColor);
            }
        }
        signTexture.filterMode = FilterMode.Bilinear;
        signTexture.Apply();
        signPicture = Sprite.Create(signTexture, new Rect(0, 0, pictureSize, pictureSize), new Vector2(0.5f, 0.5f), 96f);
        return signPicture;
    }

    // A soft round blob, drawn in code (tinted red for the landing marks).
    static Sprite MarkPicture()
    {
        if (markPicture != null)
        {
            return markPicture;
        }
        int pictureSize = 48;
        Texture2D markTexture = new Texture2D(pictureSize, pictureSize, TextureFormat.RGBA32, false);
        float halfSize = pictureSize * 0.5f;
        for (int rowIndex = 0; rowIndex < pictureSize; rowIndex++)
        {
            for (int columnIndex = 0; columnIndex < pictureSize; columnIndex++)
            {
                float centerGap = new Vector2(columnIndex + 0.5f - halfSize, rowIndex + 0.5f - halfSize).magnitude / halfSize;
                float edgeGlow = Mathf.Clamp01(1f - centerGap);
                markTexture.SetPixel(columnIndex, rowIndex, new Color(1f, 1f, 1f, Mathf.Sqrt(edgeGlow)));
            }
        }
        markTexture.Apply();
        markPicture = Sprite.Create(markTexture, new Rect(0, 0, pictureSize, pictureSize), new Vector2(0.5f, 0.5f), pictureSize);
        return markPicture;
    }
}

// One warning on screen: it pulses, follows its attacker (if it has one) and goes away after Lasts For.
public class WarningSign : MonoBehaviour
{
    public Transform followTarget;
    public float lastsFor = 1.2f;
    public bool aboveHead;
    public Color markColor = Color.white;
    float bornTime;
    SpriteRenderer signRenderer;
    Vector3 startScale;

    void Start()
    {
        bornTime = Time.time;
        signRenderer = GetComponent<SpriteRenderer>();
        startScale = transform.localScale;
        PlaceOverTarget();
    }

    void LateUpdate()
    {
        float signAge = Time.time - bornTime;
        if (signAge >= lastsFor)
        {
            Destroy(gameObject);
            return;
        }
        PlaceOverTarget();
        // beats faster as the attack gets closer
        float beatSpeed = Mathf.Lerp(6f, 16f, signAge / lastsFor);
        float beatAmount = 0.5f + 0.5f * Mathf.Sin(signAge * beatSpeed);
        transform.localScale = startScale * (1f + 0.15f * beatAmount);
        Color signColor = markColor;
        signColor.a = aboveHead ? 1f : 0.35f + 0.55f * (signAge / lastsFor) * (0.6f + 0.4f * beatAmount);
        signRenderer.color = signColor;
    }

    void PlaceOverTarget()
    {
        if (followTarget == null)
        {
            return;
        }
        if (!followTarget.gameObject.activeInHierarchy)
        {
            Destroy(gameObject);
            return;
        }
        Vector3 topSpot = followTarget.position + Vector3.up * 0.9f;
        Health targetHealth = followTarget.GetComponentInParent<Health>();
        if (targetHealth != null && targetHealth.transform == followTarget)
        {
            Bounds bodyBox = targetHealth.BodyBounds();
            if (bodyBox.size.sqrMagnitude > 0.001f)
            {
                topSpot = new Vector3(bodyBox.center.x, bodyBox.max.y + 0.3f, 0f);
            }
        }
        transform.position = new Vector3(topSpot.x, topSpot.y, 0f);
    }
}
