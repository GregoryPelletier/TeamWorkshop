using UnityEngine;

// Sends small and medium flame balls flying across the screen while the player walks through the level.
// Each ball appears at the edge of the screen, at the height it will fly, and waits there for a second
// (the player's moment to get ready), then the same ball flies across. Low balls have to be jumped over, high balls can be ducked under (hold Down),
// and the shield blocks them too. The balls fly through the ground and stumps (Fly Through Walls).
public class FlameBallSpawner : MonoBehaviour
{
    [Tooltip("The small flame ball prefab (an EnemyProjectile).")]
    public EnemyProjectile smallBall;
    [Tooltip("The medium flame ball prefab (an EnemyProjectile).")]
    public EnemyProjectile mediumBall;
    [Tooltip("Shortest and longest wait between flame balls, in seconds.")]
    public float shortestGap = 2.5f;
    public float longestGap = 4.5f;
    [Tooltip("Flame balls only come while the player is between these two spots (left to right).")]
    public float startX = 1f;
    public float stopX = 106f;
    [Tooltip("Height of the low balls (jump over them) and the high balls (duck under them).")]
    public float lowHeight = 1.16f;
    public float highHeight = 1.54f;
    [Tooltip("Share of the balls that come from behind (the left side) instead of the front.")]
    [Range(0f, 1f)]
    public float behindShare = 0.2f;

    Transform playerTransform;
    Health playerHealth;
    Camera mainCamera;
    float nextBallTime;

    void Start()
    {
        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement != null)
        {
            playerTransform = playerMovement.transform;
            playerHealth = playerMovement.GetComponent<Health>();
        }
        mainCamera = Camera.main;
        nextBallTime = Time.time + longestGap;
    }

    void Update()
    {
        if (playerTransform == null || mainCamera == null || smallBall == null || mediumBall == null)
        {
            return;
        }
        bool playerInside = playerTransform.position.x > startX && playerTransform.position.x < stopX;
        bool playerAlive = playerHealth == null || !playerHealth.IsDefeated;
        if (!playerInside || !playerAlive)
        {
            nextBallTime = Mathf.Max(nextBallTime, Time.time + 1f);
            return;
        }
        if (Time.time >= nextBallTime)
        {
            SendBall();
        }
    }

    // picks the next ball (size, height and side); it appears at the screen edge, waits a second, then flies
    void SendBall()
    {
        EnemyProjectile chosenBall = Random.value < 0.5f ? smallBall : mediumBall;
        float chosenHeight = Random.value < 0.5f ? lowHeight : highHeight;
        float chosenSide = Random.value < behindShare ? -1f : 1f;
        float halfWidth = mainCamera.orthographicSize * mainCamera.aspect;
        float edgeX = mainCamera.transform.position.x + chosenSide * (halfWidth - 0.4f);
        EnemyProjectile flyingBall = Instantiate(chosenBall, new Vector3(edgeX, chosenHeight, 0f), Quaternion.identity);
        flyingBall.gameObject.SetActive(true);
        flyingBall.pinnedSide = chosenSide;   // right against the screen edge while it waits
        EnemyProjectile.DrawInFront(flyingBall.GetComponent<SpriteRenderer>());
        flyingBall.WaitThenLaunch(new Vector2(-chosenSide * flyingBall.flySpeed, 0f));
        SpriteRenderer ballPicture = flyingBall.GetComponent<SpriteRenderer>();
        if (ballPicture != null)
        {
            ballPicture.flipX = (chosenSide < 0f) != flyingBall.pictureFacesRight;
        }
        nextBallTime = Time.time + EnemyProjectile.WaitSeconds + Random.Range(shortestGap, longestGap);
    }
}
