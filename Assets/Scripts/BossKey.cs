using UnityEngine;

// The key to the boss's cage. It is hidden up in the trees before the boss, in a different spot each time
// the level starts (one of Hiding Spots, picked at random), and it is colored like the level's walls so it
// is hard to see. Jump up to it to pick it up, then walk up to the cage (CageLock) to open it.
public class BossKey : MonoBehaviour
{
    [Tooltip("Pictures the key loops through (the sparkle).")]
    public Sprite[] keyFrames = new Sprite[0];
    public float framesPerSecond = 8f;
    [Tooltip("How close the player has to be to pick it up.")]
    public float pickUpRange = 0.6f;
    [Tooltip("How far it floats up and down.")]
    public float bobAmount = 0.08f;
    [Tooltip("Places the key can be hidden (world positions). One is picked at random each time the level starts.")]
    public Vector2[] hidingSpots = new Vector2[0];
    [Tooltip("The key is recolored to this (the color of the level's walls). White keeps it gold.")]
    public Color keyColor = Color.white;
    public string messageWhenFound = "You found the cage key! Touch the boss's cage to open it.";

    // true once the player has picked up this level's key (it resets when a level loads)
    public static bool HasKey { get; private set; }

    // Manager menu (Go To Boss): gives the player the cage key and hides the key in the level.
    public static void GiveKeyForTesting()
    {
        HasKey = true;
        foreach (BossKey oneKey in FindObjectsByType<BossKey>(FindObjectsSortMode.None))
        {
            oneKey.gameObject.SetActive(false);
        }
    }

    // The key still waiting to be found in this level (null once it is picked up), for the Light Orb.
    public static BossKey Waiting
    {
        get
        {
            if (waitingKey == null || HasKey || !waitingKey.gameObject.activeInHierarchy)
            {
                return null;
            }
            return waitingKey;
        }
    }

    static BossKey waitingKey;
    SpriteRenderer keyRenderer;
    Vector3 homeSpot;
    Health playerHealth;
    Sprite[] goldFrames;
    bool isLit;

    void Awake()
    {
        HasKey = false;
        waitingKey = this;
        keyRenderer = GetComponent<SpriteRenderer>();
        EnemyProjectile.DrawInFront(keyRenderer);   // never lost behind the trees or the ground
        goldFrames = keyFrames;
        if (hidingSpots != null && hidingSpots.Length > 0)
        {
            Vector2 pickedSpot = hidingSpots[Random.Range(0, hidingSpots.Length)];
            transform.position = new Vector3(pickedSpot.x, pickedSpot.y, transform.position.z);
        }
        homeSpot = transform.position;
        if (keyColor != Color.white)
        {
            RecolorFrames();
        }
    }

    void Update()
    {
        // float and sparkle
        transform.position = homeSpot + new Vector3(0f, Mathf.Sin(Time.time * 3f) * bobAmount, 0f);
        if (keyRenderer != null && keyFrames != null && keyFrames.Length > 0)
        {
            int frameNumber = (int)(Time.time * framesPerSecond) % keyFrames.Length;
            keyRenderer.sprite = keyFrames[frameNumber];
        }
        if (playerHealth == null)
        {
            playerHealth = FindPlayer();
            if (playerHealth == null)
            {
                return;
            }
        }
        if (playerHealth.IsDefeated)
        {
            return;
        }
        Vector2 playerSpot = playerHealth.BodyBounds().center;
        if (Vector2.Distance(playerSpot, transform.position) <= pickUpRange)
        {
            HasKey = true;
            GameMessage.Show(messageWhenFound);
            gameObject.SetActive(false);
        }
    }

    // The Light Orb found it: it turns back to gold and sparkles, so it is easy to see.
    public void LightUp()
    {
        if (isLit)
        {
            return;
        }
        isLit = true;
        if (goldFrames != null && goldFrames.Length > 0)
        {
            keyFrames = goldFrames;
        }
        SparkEffects.Burst(transform.position, new Color(1f, 0.9f, 0.4f), new Color(1f, 1f, 0.8f), 16, 2.5f, 1f, null);
        PlayerMana.PlaySound("SpellPickup", 0.6f);
        GameMessage.Show("The Light Orb found the cage key!", 2f);
    }

    // Makes copies of the key pictures in the wall color, keeping the light and dark parts
    // (the outline and shine) so it still reads as a key when you look closely.
    void RecolorFrames()
    {
        if (keyFrames == null)
        {
            return;
        }
        Sprite[] newFrames = new Sprite[keyFrames.Length];
        for (int frameIndex = 0; frameIndex < keyFrames.Length; frameIndex++)
        {
            Sprite oldFrame = keyFrames[frameIndex];
            if (oldFrame == null || !oldFrame.texture.isReadable)
            {
                return;   // the pictures must have Read/Write turned on
            }
            Rect frameRect = oldFrame.rect;
            Texture2D newTexture = new Texture2D((int)frameRect.width, (int)frameRect.height, TextureFormat.RGBA32, false);
            newTexture.filterMode = FilterMode.Point;
            Color[] oldPixels = oldFrame.texture.GetPixels((int)frameRect.x, (int)frameRect.y, (int)frameRect.width, (int)frameRect.height);
            for (int pixelIndex = 0; pixelIndex < oldPixels.Length; pixelIndex++)
            {
                Color oldPixel = oldPixels[pixelIndex];
                float pixelLight = oldPixel.r * 0.299f + oldPixel.g * 0.587f + oldPixel.b * 0.114f;
                float lightAmount = Mathf.Lerp(0.5f, 1.35f, pixelLight);
                Color newPixel = new Color(keyColor.r * lightAmount, keyColor.g * lightAmount, keyColor.b * lightAmount, oldPixel.a);
                oldPixels[pixelIndex] = newPixel;
            }
            newTexture.SetPixels(oldPixels);
            newTexture.Apply();
            Vector2 pivotShare = new Vector2(oldFrame.pivot.x / frameRect.width, oldFrame.pivot.y / frameRect.height);
            newFrames[frameIndex] = Sprite.Create(newTexture, new Rect(0, 0, frameRect.width, frameRect.height), pivotShare, oldFrame.pixelsPerUnit);
        }
        keyFrames = newFrames;
        if (keyRenderer != null)
        {
            keyRenderer.sprite = keyFrames[0];
        }
    }

    static Health FindPlayer()
    {
        foreach (Health oneHealth in Health.All)
        {
            if (oneHealth != null && oneHealth.team == Team.Player)
            {
                return oneHealth;
            }
        }
        return null;
    }
}
