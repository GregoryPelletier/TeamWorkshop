using UnityEngine;

// Draws a boss's shield (Health with Has Shield ticked) as a ring around it that matches the creature:
//   Bone  a ring of white bones (the skeleton), broken by Fire
//   Flame a flickering ring of fire (the Fire Imp), broken by Water
//   Stone a heavy cracked rock ring (the Stone Golem), broken by Frost
// The pictures are drawn in code, so no picture files are needed. It also tells the player when
// the shield breaks and when it comes back.
[RequireComponent(typeof(Health))]
public class BossShieldLook : MonoBehaviour
{
    public enum ShieldStyle { Bone, Flame, Stone }

    public ShieldStyle shieldStyle = ShieldStyle.Bone;
    [Tooltip("How much bigger than the boss's height the ring is.")]
    public float ringSize = 1.3f;
    [Tooltip("Size the ring to the hit box instead of the picture (for pictures with lots of empty space around the creature).")]
    public bool fitToHitBox = false;
    [Tooltip("Stretch the ring into an oval that fits a long body (like the dragon) instead of a circle.")]
    public bool stretchToBody = false;
    [Tooltip("Shown when the shield breaks.")]
    public string messageWhenBroken = "The shield breaks! Hit the boss now!";
    [Tooltip("Shown when the shield comes back.")]
    public string messageWhenBack = "The shield is back!";

    Health bossHealth;
    Renderer modelRenderer;
    SpriteRenderer ringRenderer;
    Sprite[] ringFrames;
    bool wasUp;
    bool hasBroken;
    bool drawOwnRing = true;

    const int pictureSize = 128;

    void Awake()
    {
        bossHealth = GetComponent<Health>();
        modelRenderer = GetComponentInChildren<SkinnedMeshRenderer>();
        if (modelRenderer == null)
        {
            modelRenderer = GetComponentInChildren<MeshRenderer>();
        }
        if (modelRenderer == null)
        {
            modelRenderer = GetComponentInChildren<SpriteRenderer>();
        }
        // a boss that already has shield pictures (Character Looks > Shield Frames) keeps those
        CharacterLooks bossLooks = GetComponent<CharacterLooks>();
        drawOwnRing = bossLooks == null || bossLooks.shieldFrames == null || bossLooks.shieldFrames.Length == 0;
        MakeRing();
        wasUp = bossHealth.ShieldUp();
    }

    void LateUpdate()
    {
        bool shieldUp = bossHealth.ShieldUp();
        if (bossHealth.IsDefeated || bossHealth.IsHeld)
        {
            ringRenderer.enabled = false;
            wasUp = shieldUp;
            return;
        }
        if (wasUp && !shieldUp)
        {
            hasBroken = true;
            GameMessage.Show(messageWhenBroken, 2.5f);
        }
        else if (!wasUp && shieldUp && hasBroken)
        {
            GameMessage.Show(messageWhenBack, 2f);
        }
        wasUp = shieldUp;
        if (!drawOwnRing)
        {
            ringRenderer.enabled = false;
            return;
        }

        bool showRing = shieldUp;
        float backIn = bossHealth.ShieldBackIn();
        if (backIn > 0f && backIn < 1.2f)
        {
            showRing = Mathf.Repeat(Time.time * 8f, 1f) < 0.5f;   // blinks just before it comes back
        }
        ringRenderer.enabled = showRing;
        if (!showRing)
        {
            return;
        }
        PlaceRing();
    }

    // keeps the ring centered on the boss and sized to it, and animates it
    void PlaceRing()
    {
        Bounds bodyBox = bossHealth.BodyBounds();
        if (!fitToHitBox && modelRenderer != null && modelRenderer != ringRenderer)
        {
            bodyBox = modelRenderer.bounds;
        }
        float ringWidth = Mathf.Max(bodyBox.size.y, bodyBox.size.x) * ringSize;
        float ringHeight = ringWidth;
        if (stretchToBody)
        {
            // an oval around a long body: as wide as the body, and tall enough to wrap it top to bottom
            ringWidth = bodyBox.size.x * ringSize;
            ringHeight = Mathf.Max(bodyBox.size.y * ringSize * 1.35f, ringWidth * 0.55f);
        }
        Transform ringTransform = ringRenderer.transform;
        ringTransform.position = new Vector3(bodyBox.center.x, bodyBox.center.y, transform.position.z - 0.2f);
        Vector3 parentScale = transform.lossyScale;
        float pulseAmount = 1f + 0.03f * Mathf.Sin(Time.time * 6f);
        ringTransform.localScale = new Vector3(ringWidth * pulseAmount / Mathf.Abs(parentScale.x), ringHeight * pulseAmount / Mathf.Abs(parentScale.y), 1f);
        if (shieldStyle == ShieldStyle.Flame)
        {
            ringRenderer.sprite = ringFrames[(int)(Time.time * 12f) % ringFrames.Length];
            ringTransform.rotation = Quaternion.identity;
        }
        else
        {
            float spinSpeed = shieldStyle == ShieldStyle.Bone ? 40f : 15f;
            ringTransform.rotation = Quaternion.Euler(0f, 0f, Time.time * spinSpeed);
        }
    }

    void MakeRing()
    {
        GameObject ringObject = new GameObject("Boss Shield");
        ringObject.transform.SetParent(transform, false);
        ringRenderer = ringObject.AddComponent<SpriteRenderer>();
        int frameCount = shieldStyle == ShieldStyle.Flame ? 6 : 1;
        ringFrames = new Sprite[frameCount];
        for (int frameIndex = 0; frameIndex < frameCount; frameIndex++)
        {
            ringFrames[frameIndex] = DrawRing(frameIndex);
        }
        ringRenderer.sprite = ringFrames[0];
        // on top of the boss, on the player's sorting layer
        foreach (Health oneHealth in Health.All)
        {
            SpriteRenderer otherSprite = oneHealth.GetComponent<SpriteRenderer>();
            if (oneHealth.team == Team.Player && otherSprite != null)
            {
                ringRenderer.sortingLayerID = otherSprite.sortingLayerID;
                ringRenderer.sortingOrder = otherSprite.sortingOrder + 4;
            }
        }
        SpriteRenderer mySprite = GetComponent<SpriteRenderer>();
        if (mySprite != null)
        {
            ringRenderer.sortingLayerID = mySprite.sortingLayerID;
            ringRenderer.sortingOrder = mySprite.sortingOrder + 4;
        }
        ringRenderer.enabled = false;
    }

    Sprite DrawRing(int frameIndex)
    {
        Texture2D ringTexture = new Texture2D(pictureSize, pictureSize, TextureFormat.RGBA32, false);
        ringTexture.filterMode = FilterMode.Bilinear;
        ringTexture.wrapMode = TextureWrapMode.Clamp;
        float halfSize = pictureSize * 0.5f;
        for (int rowIndex = 0; rowIndex < pictureSize; rowIndex++)
        {
            for (int columnIndex = 0; columnIndex < pictureSize; columnIndex++)
            {
                float offsetX = columnIndex + 0.5f - halfSize;
                float offsetY = rowIndex + 0.5f - halfSize;
                float edgeDistance = new Vector2(offsetX, offsetY).magnitude / halfSize;   // 0 middle, 1 edge
                float aroundAngle = Mathf.Atan2(offsetY, offsetX);
                Color pixelColor = Color.clear;
                if (shieldStyle == ShieldStyle.Bone)
                {
                    pixelColor = BonePixel(edgeDistance, aroundAngle);
                }
                else if (shieldStyle == ShieldStyle.Flame)
                {
                    pixelColor = FlamePixel(edgeDistance, aroundAngle, frameIndex);
                }
                else
                {
                    pixelColor = StonePixel(edgeDistance, aroundAngle, columnIndex, rowIndex);
                }
                ringTexture.SetPixel(columnIndex, rowIndex, pixelColor);
            }
        }
        ringTexture.Apply();
        return Sprite.Create(ringTexture, new Rect(0, 0, pictureSize, pictureSize), new Vector2(0.5f, 0.5f), pictureSize);
    }

    // 12 bones around the ring, each a shaft with a knob at both ends
    static Color BonePixel(float edgeDistance, float aroundAngle)
    {
        Color boneColor = new Color(0.93f, 0.9f, 0.8f, 1f);
        Color insideColor = new Color(0.9f, 0.88f, 0.78f, 0.14f);
        float boneCount = 12f;
        float boneSpot = Mathf.Repeat(aroundAngle / (Mathf.PI * 2f) * boneCount, 1f);   // 0 to 1 along one bone
        float ringGap = Mathf.Abs(edgeDistance - 0.86f);
        bool onShaft = boneSpot > 0.1f && boneSpot < 0.9f && ringGap < 0.035f;
        float knobLeft = Mathf.Min(Mathf.Abs(boneSpot - 0.12f), Mathf.Abs(boneSpot - 0.88f));
        bool onKnob = knobLeft < 0.07f && ringGap < 0.075f && Mathf.Abs(ringGap - 0.035f) < 0.045f;
        if (onShaft || onKnob)
        {
            float shadeAmount = 0.85f + 0.15f * (1f - ringGap / 0.075f);
            return new Color(boneColor.r * shadeAmount, boneColor.g * shadeAmount, boneColor.b * shadeAmount, 1f);
        }
        if (edgeDistance < 0.8f)
        {
            return insideColor;
        }
        return Color.clear;
    }

    // a ring of fire with flickering tongues on the outside
    static Color FlamePixel(float edgeDistance, float aroundAngle, int frameIndex)
    {
        float flickerPhase = frameIndex * 1.1f;
        float tongueHeight = 0.07f + 0.06f * Mathf.Abs(Mathf.Sin(aroundAngle * 9f + flickerPhase)) + 0.03f * Mathf.Sin(aroundAngle * 23f - flickerPhase * 2f);
        float innerEdge = 0.72f;
        float outerEdge = 0.86f + tongueHeight;
        if (edgeDistance > innerEdge && edgeDistance < outerEdge)
        {
            float heatShare = 1f - (edgeDistance - innerEdge) / (outerEdge - innerEdge);   // 1 inside, 0 at the tips
            Color hotColor = new Color(1f, 0.92f, 0.45f, 1f);
            Color coolColor = new Color(0.95f, 0.25f, 0.05f, 1f);
            Color fireColor = Color.Lerp(coolColor, hotColor, heatShare);
            fireColor.a = Mathf.Clamp01(0.35f + heatShare);
            return fireColor;
        }
        if (edgeDistance <= innerEdge)
        {
            return new Color(1f, 0.5f, 0.1f, 0.12f + 0.1f * edgeDistance);
        }
        return Color.clear;
    }

    // a thick ring of grey brown rock with dark cracks
    static Color StonePixel(float edgeDistance, float aroundAngle, int columnIndex, int rowIndex)
    {
        float roughEdge = 0.02f * Mathf.Sin(aroundAngle * 17f) + 0.015f * Mathf.Sin(aroundAngle * 41f);
        float innerEdge = 0.7f + roughEdge;
        float outerEdge = 0.95f + roughEdge;
        if (edgeDistance > innerEdge && edgeDistance < outerEdge)
        {
            float speckleAmount = Mathf.PerlinNoise(columnIndex * 0.18f, rowIndex * 0.18f);
            Color rockColor = Color.Lerp(new Color(0.38f, 0.35f, 0.31f, 1f), new Color(0.62f, 0.58f, 0.52f, 1f), speckleAmount);
            // cracks: thin dark lines across the ring every so often, and at the joins between blocks
            float blockSpot = Mathf.Repeat(aroundAngle / (Mathf.PI * 2f) * 10f, 1f);
            bool onCrack = blockSpot < 0.035f || Mathf.Abs(Mathf.PerlinNoise(columnIndex * 0.06f + 7f, rowIndex * 0.06f) - 0.5f) < 0.018f;
            if (onCrack)
            {
                rockColor = new Color(0.15f, 0.13f, 0.12f, 1f);
            }
            float rimShade = 1f - 0.35f * Mathf.Abs((edgeDistance - innerEdge) / (outerEdge - innerEdge) - 0.5f) * 2f;
            return new Color(rockColor.r * rimShade, rockColor.g * rimShade, rockColor.b * rimShade, 1f);
        }
        if (edgeDistance <= innerEdge)
        {
            return new Color(0.55f, 0.5f, 0.45f, 0.12f);
        }
        return Color.clear;
    }
}
