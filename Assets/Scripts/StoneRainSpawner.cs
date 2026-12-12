using UnityEngine;

// Makes it rain stones while the player walks through the level. Each small or medium stone appears just
// inside the top of the screen, waits there for a second (the player's moment to step aside), then falls.
// Some stones fall near the player, the rest anywhere on the screen. Stumps and the shield stop them.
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

    void DropStone()
    {
        EnemyProjectile chosenStone = Random.value < 0.5f ? smallStone : mediumStone;
        float halfWidth = mainCamera.orthographicSize * mainCamera.aspect;
        float cameraX = mainCamera.transform.position.x;
        float dropX = Random.Range(cameraX - halfWidth + 0.3f, cameraX + halfWidth - 0.3f);
        if (Random.value < nearShare)
        {
            dropX = playerTransform.position.x + Random.Range(-nearWidth, nearWidth);
        }
        EnemyProjectile.DropFromScreenTop(chosenStone, dropX);
    }
}
