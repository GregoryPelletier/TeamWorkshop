using UnityEngine;

// The magic bolt the mage's wand shoots (made by MeleeAttack when Shoot Bolt is ticked, never placed by hand).
// It flies straight from the wand tip, hurts the first enemy it touches and fizzles on walls or after Range.
public class WandBolt : MonoBehaviour
{
    int damage;
    DamageType damageType;
    Team casterTeam;
    Vector2 flyVelocity;
    float flyRange;
    Vector3 startSpot;
    bool isSpent;
    float fadeTimer;
    SpriteRenderer glowRenderer;
    float bandBottom;
    static Sprite glowSprite;

    // Makes a bolt at startSpot flying straight left or right (flyDirection is 1 or -1).
    // It hits anything in a band from its own height down to bandBottom (so short creatures are not missed),
    // and first checks the stretch from sweepFromX (the caster's body) to the wand, for creatures right at his feet.
    public static WandBolt Shoot(Vector3 startSpot, float flyDirection, float flySpeed, float flyRange, int damage, DamageType damageType, Team casterTeam, Color boltColor, int sortingLayer, int sortingOrder, float bandBottom, float sweepFromX)
    {
        WandBolt boltScript = ShootAlong(startSpot, new Vector2(Mathf.Sign(flyDirection), 0f), flySpeed, flyRange, damage, damageType, casterTeam, boltColor, sortingLayer, sortingOrder);
        boltScript.bandBottom = Mathf.Min(bandBottom, startSpot.y - 0.05f);
        boltScript.SweepBand(new Vector2(sweepFromX, startSpot.y), Mathf.Abs(startSpot.x - sweepFromX));
        return boltScript;
    }

    // Makes a bolt at startSpot flying along aimDirection (it can slant up or down).
    public static WandBolt ShootAlong(Vector3 startSpot, Vector2 aimDirection, float flySpeed, float flyRange, int damage, DamageType damageType, Team casterTeam, Color boltColor, int sortingLayer, int sortingOrder)
    {
        GameObject boltObject = new GameObject("Wand Bolt");
        boltObject.transform.position = new Vector3(startSpot.x, startSpot.y, 0f);
        boltObject.transform.localScale = new Vector3(0.6f, 0.26f, 1f);   // a little streak, longer than tall
        SpriteRenderer boltRenderer = boltObject.AddComponent<SpriteRenderer>();
        boltRenderer.sprite = GlowSprite();
        boltRenderer.color = boltColor;
        boltRenderer.sortingLayerID = sortingLayer;
        boltRenderer.sortingOrder = sortingOrder;
        CircleCollider2D boltCollider = boltObject.AddComponent<CircleCollider2D>();
        boltCollider.isTrigger = true;
        boltCollider.radius = 0.1f;   // a small hit size, so it only hits what is right at its height
        Rigidbody2D boltBody = boltObject.AddComponent<Rigidbody2D>();
        boltBody.bodyType = RigidbodyType2D.Kinematic;
        WandBolt boltScript = boltObject.AddComponent<WandBolt>();
        boltScript.damage = damage;
        boltScript.damageType = damageType;
        boltScript.casterTeam = casterTeam;
        boltScript.flyVelocity = aimDirection.normalized * flySpeed;
        float slantAngle = Mathf.Atan2(aimDirection.y, Mathf.Abs(aimDirection.x)) * Mathf.Rad2Deg;
        boltObject.transform.rotation = Quaternion.Euler(0f, 0f, aimDirection.x >= 0f ? slantAngle : -slantAngle);   // the streak points the way it flies
        boltScript.flyRange = flyRange;
        boltScript.startSpot = boltObject.transform.position;
        boltScript.glowRenderer = boltRenderer;
        boltScript.bandBottom = startSpot.y - 0.05f;   // just its own size, unless Shoot sets a taller band
        return boltScript;
    }

    // Finds the WandTip bone anywhere under this character, or null if it has no wand.
    public static Transform FindWandTip(Transform characterRoot)
    {
        foreach (Transform oneChild in characterRoot.GetComponentsInChildren<Transform>())
        {
            if (oneChild.name == "WandTip")
            {
                return oneChild;
            }
        }
        return null;
    }

    // A soft round glow, drawn in code so no picture file is needed.
    static Sprite GlowSprite()
    {
        if (glowSprite != null)
        {
            return glowSprite;
        }
        int pictureSize = 32;
        Texture2D glowTexture = new Texture2D(pictureSize, pictureSize, TextureFormat.RGBA32, false);
        float halfSize = pictureSize * 0.5f;
        for (int rowIndex = 0; rowIndex < pictureSize; rowIndex++)
        {
            for (int columnIndex = 0; columnIndex < pictureSize; columnIndex++)
            {
                float centerGap = new Vector2(columnIndex + 0.5f - halfSize, rowIndex + 0.5f - halfSize).magnitude / halfSize;
                float glowAmount = Mathf.Clamp01(1f - centerGap);
                float coreAmount = Mathf.Clamp01(1f - centerGap * 2.5f);
                Color pixelColor = Color.Lerp(new Color(1f, 1f, 1f, glowAmount * glowAmount), Color.white, coreAmount);
                glowTexture.SetPixel(columnIndex, rowIndex, pixelColor);
            }
        }
        glowTexture.Apply();
        glowSprite = Sprite.Create(glowTexture, new Rect(0, 0, pictureSize, pictureSize), new Vector2(0.5f, 0.5f), pictureSize);
        return glowSprite;
    }

    void Update()
    {
        if (isSpent)
        {
            fadeTimer += Time.deltaTime;
            float fadeShare = Mathf.Clamp01(fadeTimer / 0.15f);
            transform.localScale = Vector3.Lerp(new Vector3(0.6f, 0.26f, 1f), new Vector3(0.8f, 0.8f, 1f), fadeShare);
            Color fadeColor = glowRenderer.color;
            fadeColor.a = 1f - fadeShare;
            glowRenderer.color = fadeColor;
            if (fadeShare >= 1f)
            {
                Destroy(gameObject);
            }
            return;
        }
        // check the whole stretch it moves this frame, so nothing in its path is missed
        Vector2 moveStep = flyVelocity * Time.deltaTime;
        SweepBand(transform.position, moveStep.magnitude);
        if (isSpent)
        {
            return;
        }
        transform.position += (Vector3)moveStep;
        if (Vector2.Distance(transform.position, startSpot) > flyRange)
        {
            Fizzle();
        }
    }

    // Checks a band from the bolt's height down to bandBottom, along the way it flies, for sweepLength.
    // Creatures anywhere in the band are hit (so short ones are not missed); only the bolt itself,
    // at its own height, is stopped by walls and the ground.
    void SweepBand(Vector2 fromSpot, float sweepLength)
    {
        Vector2 flyWay = flyVelocity.normalized;
        float nearestStop = float.MaxValue;
        Collider2D nearestThing = null;
        float bandTop = fromSpot.y + 0.05f;
        float bandLow = Mathf.Min(bandBottom, fromSpot.y - 0.05f);
        Vector2 bandMiddle = new Vector2(fromSpot.x, (bandTop + bandLow) * 0.5f);
        Vector2 bandSize = new Vector2(0.16f, bandTop - bandLow);
        foreach (RaycastHit2D bandHit in Physics2D.BoxCastAll(bandMiddle, bandSize, 0f, flyWay, sweepLength))
        {
            Health bandHealth = bandHit.collider.GetComponentInParent<Health>();
            if (bandHealth == null || bandHealth.team == casterTeam || bandHealth.IsDefeated || !bandHealth.CanBeHurtBy(casterTeam))
            {
                continue;   // only creatures count in the band
            }
            if (bandHit.distance < nearestStop)
            {
                nearestStop = bandHit.distance;
                nearestThing = bandHit.collider;
            }
        }
        foreach (RaycastHit2D lineHit in Physics2D.CircleCastAll(fromSpot, 0.05f, flyWay, sweepLength))
        {
            if (lineHit.collider.isTrigger || lineHit.collider.GetComponentInParent<Health>() != null || lineHit.collider.gameObject == gameObject)
            {
                continue;
            }
            if (lineHit.distance < nearestStop)
            {
                nearestStop = lineHit.distance;   // a wall or the ground right in its path
                nearestThing = lineHit.collider;
            }
            break;
        }
        if (nearestThing != null)
        {
            TouchSomething(nearestThing);
            if (isSpent)
            {
                Vector2 stopSpot = fromSpot + flyWay * nearestStop;
                transform.position = new Vector3(stopSpot.x, stopSpot.y, 0f);
            }
        }
    }

    void OnTriggerEnter2D(Collider2D otherCollider)
    {
        TouchSomething(otherCollider);
    }

    void TouchSomething(Collider2D otherCollider)
    {
        if (isSpent || otherCollider == null || otherCollider.gameObject == gameObject)
        {
            return;
        }
        Health hitHealth = otherCollider.GetComponentInParent<Health>();
        if (hitHealth != null)
        {
            if (hitHealth.team == casterTeam || hitHealth.IsDefeated || !hitHealth.CanBeHurtBy(casterTeam))
            {
                return;   // flies past the caster and anything it cannot hurt
            }
            // the mage's wand shot: an enemy on Enemy Settings takes its own staff damage
            Knockback.NextHitGoing(flyVelocity.x, Knockback.WandPush);
            if (!PlayerHits.HitListedEnemy(hitHealth, PlayerAttack.Staff, damageType, casterTeam, 1f))
            {
                hitHealth.TakeDamage(damage, damageType, casterTeam);
            }
            Fizzle();
            return;
        }
        if (!otherCollider.isTrigger)
        {
            Fizzle();   // a wall or the ground
        }
    }

    void Fizzle()
    {
        isSpent = true;
        fadeTimer = 0f;
        GetComponent<Collider2D>().enabled = false;
    }
}
