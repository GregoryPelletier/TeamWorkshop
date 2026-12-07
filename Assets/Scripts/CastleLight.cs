using System.Collections.Generic;
using UnityEngine;

// A wall sconce, candelabra or chandelier in the dragon's castle.
// While the dragon lives every light burns low: cold, dim and flickering, as if something haunts the hall.
// When the dragon is beaten, CastleLight.BrightenAll() turns every light warm and bright again,
// and the dark gloom over the castle (CastleGloom) fades away.
// It steps through its flame pictures and draws a soft round glow behind itself (made in code, no picture file).
public class CastleLight : MonoBehaviour
{
    [Header("Flame pictures (played in a loop)")]
    public Sprite[] flameFrames = new Sprite[0];
    public float framesPerSecond = 8f;

    [Header("Glow")]
    public float glowSize = 2.4f;
    public Color dimGlow = new Color(0.5f, 0.35f, 0.9f, 0.24f);
    public Color brightGlow = new Color(1f, 0.72f, 0.32f, 0.42f);

    [Header("Flame tint")]
    public Color dimTint = new Color(0.55f, 0.55f, 0.85f, 1f);
    public Color brightTint = Color.white;

    [Tooltip("Seconds to go from dim to bright once the dragon is beaten.")]
    public float brightenSeconds = 2.5f;

    public static bool LightsBright { get; private set; }

    static readonly List<CastleLight> allLights = new List<CastleLight>();
    static Sprite glowSprite;

    SpriteRenderer flameRenderer;
    SpriteRenderer glowRenderer;
    float brightAmount;
    float flickerSeed;

    void Awake()
    {
        LightsBright = false;
    }

    void OnEnable()
    {
        allLights.Add(this);
    }

    void OnDisable()
    {
        allLights.Remove(this);
    }

    void Start()
    {
        flameRenderer = GetComponent<SpriteRenderer>();
        flickerSeed = Random.Range(0f, 100f);
        GameObject glowObject = new GameObject("Glow");
        glowObject.transform.SetParent(transform, false);
        glowObject.transform.localPosition = new Vector3(0f, 0.3f, 0f);
        glowRenderer = glowObject.AddComponent<SpriteRenderer>();
        glowRenderer.sprite = GlowPicture();
        if (flameRenderer != null)
        {
            glowRenderer.sortingLayerID = flameRenderer.sortingLayerID;
            glowRenderer.sortingOrder = flameRenderer.sortingOrder - 1;
        }
        float parentScale = Mathf.Max(0.01f, transform.lossyScale.x);
        glowObject.transform.localScale = Vector3.one * (glowSize / parentScale);
    }

    void Update()
    {
        float goalBright = LightsBright ? 1f : 0f;
        brightAmount = Mathf.MoveTowards(brightAmount, goalBright, Time.deltaTime / Mathf.Max(0.01f, brightenSeconds));

        // dim lights flicker hard and nervously; bright lights only waver a little
        float flickerSpeed = Mathf.Lerp(9f, 3f, brightAmount);
        float flickerDepth = Mathf.Lerp(0.45f, 0.1f, brightAmount);
        float flickerValue = 1f - flickerDepth * Mathf.PerlinNoise(flickerSeed, Time.time * flickerSpeed);

        if (flameRenderer != null)
        {
            if (flameFrames.Length > 0)
            {
                int frameIndex = Mathf.FloorToInt((Time.time + flickerSeed) * framesPerSecond) % flameFrames.Length;
                flameRenderer.sprite = flameFrames[frameIndex];
            }
            Color flameColor = Color.Lerp(dimTint, brightTint, brightAmount);
            flameColor.a = Mathf.Lerp(0.6f, 1f, brightAmount) * Mathf.Lerp(flickerValue, 1f, 0.5f);
            flameRenderer.color = flameColor;
        }
        if (glowRenderer != null)
        {
            Color glowColor = Color.Lerp(dimGlow, brightGlow, brightAmount);
            glowColor.a *= flickerValue;
            glowRenderer.color = glowColor;
        }
    }

    // Called when the dragon is beaten.
    public static void BrightenAll()
    {
        LightsBright = true;
    }

    // A soft white circle that fades to clear at the edge, made once and shared by every light.
    static Sprite GlowPicture()
    {
        if (glowSprite != null)
        {
            return glowSprite;
        }
        int pictureSize = 64;
        Texture2D glowTexture = new Texture2D(pictureSize, pictureSize, TextureFormat.RGBA32, false);
        glowTexture.wrapMode = TextureWrapMode.Clamp;
        float halfSize = pictureSize / 2f;
        for (int pixelY = 0; pixelY < pictureSize; pixelY++)
        {
            for (int pixelX = 0; pixelX < pictureSize; pixelX++)
            {
                float centerGap = Vector2.Distance(new Vector2(pixelX + 0.5f, pixelY + 0.5f), new Vector2(halfSize, halfSize)) / halfSize;
                float glowAlpha = Mathf.Clamp01(1f - centerGap);
                glowTexture.SetPixel(pixelX, pixelY, new Color(1f, 1f, 1f, glowAlpha * glowAlpha));
            }
        }
        glowTexture.Apply();
        glowSprite = Sprite.Create(glowTexture, new Rect(0, 0, pictureSize, pictureSize), new Vector2(0.5f, 0.5f), pictureSize);
        return glowSprite;
    }
}
