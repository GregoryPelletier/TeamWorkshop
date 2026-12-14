using UnityEngine;

// The Stone Golem boss's spell: he makes it rain rocks on the player.
// The rocks appear at the top of the screen, wait there for a second, then drop on the player.
// Getting hit takes Damage health (once per cast). He can cast it from far away or right up close.
// The mage's shield blocks it, or step out from under the rocks.
[RequireComponent(typeof(Health))]
public class RockRainSpell : MonoBehaviour
{
    [Tooltip("The picture of one falling rock.")]
    public Sprite rockPicture;
    [Tooltip("How big each falling rock is.")]
    public float rockScale = 2.2f;
    [Tooltip("Health taken from the player when the rocks hit (once per cast).")]
    public int damage = 4;
    [Tooltip("Seconds between casts.")]
    public float castEvery = 5f;
    [Tooltip("He only casts when the player is closer than this (there is no closest limit: he can cast right up close).")]
    public float castRange = 10f;
    [Tooltip("How many rocks fall each cast.")]
    public int rockCount = 6;
    [Tooltip("How far to each side of the player the rocks can land.")]
    public float spreadWidth = 1.8f;
    [Tooltip("Seconds the marks show on the ground before the rocks land.")]
    public float warningTime = 0.8f;
    [Tooltip("How high above the ground the rocks start falling.")]
    public float fallHeight = 5f;
    public string messageFirstCast = "The Stone Golem makes it rain rocks! Watch the top of the screen!";

    Health myHealth;
    Health playerHealth;
    CharacterLooks myLooks;
    float nextCastTime;
    bool hasCast;
    static Sprite markPicture;

    void Awake()
    {
        myHealth = GetComponent<Health>();
        myLooks = GetComponent<CharacterLooks>();
        warningTime = EnemyProjectile.WaitSeconds;   // the rocks wait at the top of the screen this long
        nextCastTime = Time.time + castEvery * 0.6f;
    }

    void Update()
    {
        if (myHealth.IsDefeated || myHealth.IsHeld || myHealth.IsStunned)
        {
            nextCastTime = Mathf.Max(nextCastTime, Time.time + 1.5f);   // a short wait after being let out or stunned
            return;
        }
        if (Time.time < nextCastTime)
        {
            return;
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
        Bounds playerBox = playerHealth.BodyBounds();
        if (Vector2.Distance(transform.position, playerBox.center) > castRange)
        {
            return;
        }
        nextCastTime = Time.time + castEvery;
        CastRockRain(playerBox);
    }

    void CastRockRain(Bounds playerBox)
    {
        if (myLooks != null)
        {
            myLooks.PlayCast();
        }
        if (!hasCast)
        {
            hasCast = true;
            GameMessage.Show(messageFirstCast, 3f);
        }
        RockRainCast oneCast = new GameObject("Rock Rain").AddComponent<RockRainCast>();
        oneCast.playerHealth = playerHealth;
        oneCast.damage = damage;
        float groundHeight = playerBox.min.y;
        SpriteRenderer playerSprite = playerHealth.GetComponent<SpriteRenderer>();
        for (int rockIndex = 0; rockIndex < rockCount; rockIndex++)
        {
            // the first rock lands right where the player stands, the rest spread out to the sides
            float landX = playerBox.center.x;
            if (rockIndex > 0)
            {
                landX = playerBox.center.x + Random.Range(-spreadWidth, spreadWidth);
            }
            float dropDelay = warningTime + rockIndex * 0.12f;
            oneCast.AddRock(new Vector3(landX, groundHeight, 0f), fallHeight, dropDelay, rockPicture, rockScale, MarkPicture(), playerSprite);
        }
    }

    // a soft dark oval for the mark on the ground, drawn in code
    static Sprite MarkPicture()
    {
        if (markPicture != null)
        {
            return markPicture;
        }
        int pictureWidth = 64;
        int pictureHeight = 16;
        Texture2D markTexture = new Texture2D(pictureWidth, pictureHeight, TextureFormat.RGBA32, false);
        for (int rowIndex = 0; rowIndex < pictureHeight; rowIndex++)
        {
            for (int columnIndex = 0; columnIndex < pictureWidth; columnIndex++)
            {
                float acrossShare = (columnIndex + 0.5f) / pictureWidth * 2f - 1f;
                float upShare = (rowIndex + 0.5f) / pictureHeight * 2f - 1f;
                float edgeDistance = Mathf.Sqrt(acrossShare * acrossShare + upShare * upShare);
                float darkAmount = Mathf.Clamp01(1f - edgeDistance) * 0.8f;
                markTexture.SetPixel(columnIndex, rowIndex, new Color(0.1f, 0.05f, 0.02f, darkAmount));
            }
        }
        markTexture.Apply();
        markPicture = Sprite.Create(markTexture, new Rect(0, 0, pictureWidth, pictureHeight), new Vector2(0.5f, 0.5f), 64f);
        return markPicture;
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
