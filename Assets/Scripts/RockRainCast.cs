using System.Collections.Generic;
using UnityEngine;

// One cast of the Stone Golem's Rock Rain (made by RockRainSpell, never placed by hand).
// It shows the marks, drops the rocks, and hurts the player once if any rock hits.
public class RockRainCast : MonoBehaviour
{
    public Health playerHealth;
    public int damage = 4;

    class FallingRock
    {
        public Transform rockTransform;
        public SpriteRenderer rockRenderer;
        public SpriteRenderer markRenderer;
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

        GameObject markObject = new GameObject("Rock Mark");
        markObject.transform.SetParent(transform, false);
        markObject.transform.position = new Vector3(landSpot.x, landSpot.y + 0.03f, 0f);
        markObject.transform.localScale = new Vector3(rockScale * 0.35f, rockScale * 0.35f, 1f);
        oneRock.markRenderer = markObject.AddComponent<SpriteRenderer>();
        oneRock.markRenderer.sprite = markPicture;

        GameObject rockObject = new GameObject("Falling Rock");
        rockObject.transform.SetParent(transform, false);
        rockObject.transform.position = new Vector3(landSpot.x, landSpot.y + fallHeight, 0f);
        rockObject.transform.localScale = new Vector3(rockScale, rockScale, 1f);
        oneRock.rockRenderer = rockObject.AddComponent<SpriteRenderer>();
        oneRock.rockRenderer.sprite = rockPicture;
        oneRock.rockRenderer.enabled = false;
        oneRock.rockTransform = rockObject.transform;

        if (layerFrom != null)
        {
            oneRock.markRenderer.sortingLayerID = layerFrom.sortingLayerID;
            oneRock.markRenderer.sortingOrder = layerFrom.sortingOrder - 1;
            oneRock.rockRenderer.sortingLayerID = layerFrom.sortingLayerID;
            oneRock.rockRenderer.sortingOrder = layerFrom.sortingOrder + 3;
        }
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
            // the mark grows darker as the rock gets close
            float warnShare = 1f - Mathf.Clamp01((oneRock.dropTime - Time.time) / 0.8f);
            oneRock.markRenderer.color = new Color(1f, 1f, 1f, 0.4f + 0.6f * warnShare);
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
                oneRock.markRenderer.enabled = false;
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
            playerHealth.TakeDamage(damage, DamageType.Physical, Team.Enemy);
            if (shieldWasUp)
            {
                GameMessage.Show("Blocked!", 0.6f);
            }
        }
    }
}
