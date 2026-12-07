using System.Collections.Generic;
using UnityEngine;

// Makes it rain stones while the player walks through the level. Small and medium stones fall from the top
// of the screen, and a dark mark on the ground shows where each one will land, so the player can step aside.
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
    readonly List<EnemyProjectile> fallingStones = new List<EnemyProjectile>();
    readonly List<SpriteRenderer> groundMarks = new List<SpriteRenderer>();
    readonly List<float> markHeights = new List<float>();
    static Sprite markPicture;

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
        UpdateMarks();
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
        float topHeight = mainCamera.transform.position.y + mainCamera.orthographicSize + 0.6f;
        EnemyProjectile fallingStone = Instantiate(chosenStone, new Vector3(dropX, topHeight, 0f), Quaternion.identity);
        fallingStone.gameObject.SetActive(true);
        fallingStone.Launch(Vector2.down);

        float landHeight = FindLanding(dropX, topHeight);
        GameObject markObject = new GameObject("Stone Mark");
        markObject.transform.SetParent(transform, false);
        markObject.transform.position = new Vector3(dropX, landHeight + 0.02f, 0f);
        float markWidth = chosenStone.transform.localScale.x * 0.28f;
        markObject.transform.localScale = new Vector3(markWidth, markWidth, 1f);
        SpriteRenderer markRenderer = markObject.AddComponent<SpriteRenderer>();
        markRenderer.sprite = MarkPicture();
        markRenderer.sortingOrder = 20;
        markRenderer.color = new Color(1f, 1f, 1f, 0.2f);
        fallingStones.Add(fallingStone);
        groundMarks.Add(markRenderer);
        markHeights.Add(topHeight - landHeight);
    }

    // the marks get darker as their stone comes down, and go away when the stone is gone
    void UpdateMarks()
    {
        for (int markIndex = groundMarks.Count - 1; markIndex >= 0; markIndex--)
        {
            EnemyProjectile fallingStone = fallingStones[markIndex];
            SpriteRenderer markRenderer = groundMarks[markIndex];
            bool stoneGone = fallingStone == null || !fallingStone.GetComponent<Collider2D>().enabled;
            if (stoneGone)
            {
                if (markRenderer != null)
                {
                    Destroy(markRenderer.gameObject);
                }
                fallingStones.RemoveAt(markIndex);
                groundMarks.RemoveAt(markIndex);
                markHeights.RemoveAt(markIndex);
                continue;
            }
            float heightLeft = fallingStone.transform.position.y - markRenderer.transform.position.y;
            float fallShare = 1f - Mathf.Clamp01(heightLeft / Mathf.Max(0.1f, markHeights[markIndex]));
            markRenderer.color = new Color(1f, 1f, 1f, 0.2f + 0.8f * fallShare);
        }
    }

    // the first solid thing below the drop spot (the ground or a stump), skipping triggers and creatures
    static float FindLanding(float dropX, float topHeight)
    {
        RaycastHit2D[] downHits = Physics2D.RaycastAll(new Vector2(dropX, topHeight), Vector2.down, 30f);
        foreach (RaycastHit2D oneHit in downHits)
        {
            if (oneHit.collider.isTrigger)
            {
                continue;
            }
            if (oneHit.collider.GetComponentInParent<Health>() != null)
            {
                continue;
            }
            return oneHit.point.y;
        }
        return 1f;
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
}
