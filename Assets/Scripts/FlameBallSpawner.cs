using UnityEngine;

// Sends small and medium flame balls flying across the screen while the player walks through the level.
// A little ember blinks at the edge of the screen first, at the height the ball will fly, so the player
// has a moment to get ready. Low balls have to be jumped over, high balls can be ducked under (hold Down),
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
    [Tooltip("Seconds the warning ember blinks at the edge of the screen before the ball comes.")]
    public float warningSeconds = 0.9f;

    Transform playerTransform;
    Health playerHealth;
    Camera mainCamera;
    SpriteRenderer warningRenderer;
    float nextBallTime;
    float warningStartTime;
    bool isWarning;
    EnemyProjectile chosenBall;
    float chosenHeight;
    float chosenSide;

    void Start()
    {
        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement != null)
        {
            playerTransform = playerMovement.transform;
            playerHealth = playerMovement.GetComponent<Health>();
        }
        mainCamera = Camera.main;
        GameObject warningObject = new GameObject("Flame Ball Warning");
        warningObject.transform.SetParent(transform, false);
        warningRenderer = warningObject.AddComponent<SpriteRenderer>();
        warningRenderer.sortingOrder = 30;
        warningRenderer.enabled = false;
        nextBallTime = Time.time + longestGap;
    }

    void Update()
    {
        if (playerTransform == null || mainCamera == null || smallBall == null || mediumBall == null)
        {
            return;
        }
        if (isWarning)
        {
            BlinkWarning();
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
            StartWarning();
        }
    }

    // picks the next ball (size, height and side) and starts the ember blinking at the screen edge
    void StartWarning()
    {
        chosenBall = Random.value < 0.5f ? smallBall : mediumBall;
        chosenHeight = Random.value < 0.5f ? lowHeight : highHeight;
        chosenSide = Random.value < behindShare ? -1f : 1f;
        SpriteRenderer ballPicture = chosenBall.GetComponent<SpriteRenderer>();
        warningRenderer.sprite = ballPicture != null ? ballPicture.sprite : null;
        warningRenderer.flipX = (chosenSide < 0f) != chosenBall.pictureFacesRight;
        warningRenderer.transform.localScale = chosenBall.transform.localScale * 0.7f;
        warningStartTime = Time.time;
        isWarning = true;
        warningRenderer.enabled = true;
    }

    void BlinkWarning()
    {
        float halfWidth = mainCamera.orthographicSize * mainCamera.aspect;
        float edgeX = mainCamera.transform.position.x + chosenSide * (halfWidth - 0.35f);
        warningRenderer.transform.position = new Vector3(edgeX, chosenHeight, 0f);
        bool blinkOn = Mathf.Repeat((Time.time - warningStartTime) * 6f, 1f) < 0.6f;
        warningRenderer.color = new Color(1f, 1f, 1f, blinkOn ? 0.9f : 0.25f);
        if (Time.time - warningStartTime < warningSeconds)
        {
            return;
        }
        isWarning = false;
        warningRenderer.enabled = false;
        float startEdge = mainCamera.transform.position.x + chosenSide * (halfWidth + 0.5f);
        EnemyProjectile flyingBall = Instantiate(chosenBall, new Vector3(startEdge, chosenHeight, 0f), Quaternion.identity);
        flyingBall.gameObject.SetActive(true);
        flyingBall.Launch(new Vector2(-chosenSide, 0f));
        nextBallTime = Time.time + Random.Range(shortestGap, longestGap);
    }
}
