using UnityEngine;

// Sends stones at the player while they walk through the level. Each small or medium stone appears at the
// left or right edge of the screen, waits there for a second (the player's moment to get ready), then flies
// straight at the player. Stumps and the shield stop them.
public class StoneRainSpawner : MonoBehaviour
{
    [Tooltip("The small stone prefab (an EnemyProjectile).")]
    public EnemyProjectile smallStone;
    [Tooltip("The medium stone prefab (an EnemyProjectile).")]
    public EnemyProjectile mediumStone;
    [Tooltip("Shortest and longest wait between stones, in seconds.")]
    public float shortestGap = 0.7f;
    public float longestGap = 1.4f;
    [Tooltip("Stones only fall while the player is between these two spots (left to right).")]
    public float startX = 0f;
    public float stopX = 172f;
    [Tooltip("Share of the stones that fall near the player instead of anywhere on the screen.")]
    [Range(0f, 1f)]
    public float nearShare = 0.25f;
    [Tooltip("How far to each side of the player the near stones can fall.")]
    public float nearWidth = 1.5f;

    Transform playerTransform;
    Health playerHealth;
    Camera mainCamera;
    float nextStoneTime;

    void Start()
    {
        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement != null)
        {
            playerTransform = playerMovement.transform;
            playerHealth = playerMovement.GetComponent<Health>();
        }
        mainCamera = Camera.main;
        // how often stones come and how much they hurt are set in Hazard Settings (Level 3 Stone Rain)
        HazardSettings hazardSettings = HazardSettings.Current;
        shortestGap = hazardSettings.stoneRainShortestGap;
        longestGap = Mathf.Max(hazardSettings.stoneRainShortestGap, hazardSettings.stoneRainLongestGap);
        nextStoneTime = Time.time + 2f;
    }

    void Update()
    {
        if (playerTransform == null || mainCamera == null || smallStone == null || mediumStone == null)
        {
            return;
        }
        bool playerInside = playerTransform.position.x > startX && playerTransform.position.x < stopX;
        bool playerAlive = playerHealth == null || !playerHealth.IsDefeated;
        if (!playerInside || !playerAlive)
        {
            nextStoneTime = Mathf.Max(nextStoneTime, Time.time + 1f);
            return;
        }
        if (Time.time >= nextStoneTime)
        {
            DropStone();
            nextStoneTime = Time.time + Random.Range(shortestGap, longestGap);
        }
    }

    // The stone appears at the left or right edge of the screen at the mage's height, waits a second,
    // then flies straight at the mage, just like the bones and fireballs.
    void DropStone()
    {
        if (playerHealth == null)
        {
            return;
        }
        EnemyProjectile chosenStone = Random.value < 0.5f ? smallStone : mediumStone;
        float sideDirection = Random.value < 0.5f ? -1f : 1f;
        float fromX = playerTransform.position.x + sideDirection;
        EnemyProjectile thrownStone = EnemyProjectile.ThrowFromScreenEdge(chosenStone, fromX, playerHealth, 0f, 0f);
        if (thrownStone != null)
        {
            thrownStone.damage = HazardSettings.Current.stoneRainDamage;
        }
    }
}
