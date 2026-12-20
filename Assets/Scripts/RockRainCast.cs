using System.Collections.Generic;
using UnityEngine;

// One cast of the Stone Golem's Rock Rain (made by RockRainSpell, never placed by hand).
// Each rock appears at the top of the screen, waits there, then drops. It hurts the player once if any rock hits.
public class RockRainCast : MonoBehaviour
{
    public Health playerHealth;
    public int damage = 4;

    class FallingRock
    {
        public Transform rockTransform;
        public SpriteRenderer rockRenderer;
        public Vector3 landSpot;
        public float dropTime;
        public float fallSpeed;
        public bool hasLanded;
        public float landedTime;
        public float spinSpeed;
    }

    readonly List<FallingRock> fallingRocks = new List<FallingRock>();
    bool hasHurt;
    float lastDropTime;

    public void AddRock(Vector3 landSpot, float fallHeight, float dropDelay, Sprite rockPicture, float rockScale, Sprite markPicture, SpriteRenderer layerFrom)
    {
        FallingRock oneRock = new FallingRock();
        oneRock.landSpot = landSpot;
        oneRock.dropTime = Time.time + dropDelay;
        oneRock.spinSpeed = Random.Range(-360f, 360f);
        lastDropTime = Mathf.Max(lastDropTime, oneRock.dropTime);

        GameObject rockObject = new GameObject("Falling Rock");
        rockObject.transform.SetParent(transform, false);
        // it appears just inside the top of the screen and waits there until its drop time
        rockObject.transform.position = new Vector3(landSpot.x, Mathf.Max(EnemyProjectile.ScreenTopHeight(), landSpot.y + 1f), 0f);
        rockObject.transform.localScale = new Vector3(rockScale, rockScale, 1f);
        oneRock.rockRenderer = rockObject.AddComponent<SpriteRenderer>();
        oneRock.rockRenderer.sprite = rockPicture;
        oneRock.rockTransform = rockObject.transform;

        if (layerFrom != null)
        {
            oneRock.rockRenderer.sortingLayerID = layerFrom.sortingLayerID;
            oneRock.rockRenderer.sortingOrder = layerFrom.sortingOrder + 3;
        }
        EnemyProjectile.DrawInFront(oneRock.rockRenderer);   // never hidden behind the leaves at the top of the screen
        fallingRocks.Add(oneRock);
    }

    void Update()
    {
        bool allDone = true;
        foreach (FallingRock oneRock in fallingRocks)
        {
            if (!UpdateRock(oneRock))
            {
                allDone = false;
            }
        }
        if (allDone && Time.time > lastDropTime)
        {
            Destroy(gameObject);
        }
    }

    // Moves one rock. Returns true once it has landed and faded away.
    bool UpdateRock(FallingRock oneRock)
    {
        if (Time.time < oneRock.dropTime)
        {
            // still waiting, right against the top edge of the screen (the camera can move meanwhile)
            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                float screenTopY = mainCamera.transform.position.y + mainCamera.orthographicSize;
                Vector3 waitSpot = oneRock.rockTransform.position;
                waitSpot.y = screenTopY - oneRock.rockRenderer.bounds.extents.y;
                oneRock.rockTransform.position = waitSpot;
            }
            return false;
        }
        if (!oneRock.hasLanded)
        {
            oneRock.rockRenderer.enabled = true;
            oneRock.fallSpeed += 25f * Time.deltaTime;
            Vector3 rockSpot = oneRock.rockTransform.position;
            rockSpot.y -= oneRock.fallSpeed * Time.deltaTime;
            oneRock.rockTransform.Rotate(0f, 0f, oneRock.spinSpeed * Time.deltaTime);
            float rockRadius = oneRock.rockRenderer.bounds.extents.y;
            if (rockSpot.y - rockRadius <= oneRock.landSpot.y)
            {
                rockSpot.y = oneRock.landSpot.y + rockRadius;
                oneRock.hasLanded = true;
                oneRock.landedTime = Time.time;
            }
            oneRock.rockTransform.position = rockSpot;
            HurtIfTouching(oneRock);
            return false;
        }
        // landed: crumble and fade
        float fadeShare = Mathf.Clamp01((Time.time - oneRock.landedTime) / 0.4f);
        oneRock.rockRenderer.color = new Color(1f, 1f, 1f, 1f - fadeShare);
        return fadeShare >= 1f;
    }

    void HurtIfTouching(FallingRock oneRock)
    {
        if (hasHurt || playerHealth == null || playerHealth.IsDefeated)
        {
            return;
        }
        Bounds rockBox = oneRock.rockRenderer.bounds;
        rockBox.Expand(-0.06f);
        if (rockBox.Intersects(playerHealth.BodyBounds()))
        {
            hasHurt = true;
            bool shieldWasUp = playerHealth.shieldUp;
            Knockback.NextHit(transform.position, playerHealth, Knockback.FallingRockPush);
            playerHealth.TakeDamage(damage, DamageType.Physical, Team.Enemy);
            if (shieldWasUp)
            {
                GameMessage.Show("Blocked!", 0.6f);
            }
        }
    }
}
