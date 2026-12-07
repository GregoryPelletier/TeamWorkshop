using UnityEngine;

// Something an enemy throws at the player: a fireball, a bone, a rock.
// Put it on an object with a picture (SpriteRenderer) and a trigger collider, make that object a prefab,
// and give the prefab to an EnemyThrower. It flies in an arc, hurts the player on touch,
// and breaks against the player's shield (PlayerShield) without doing any harm.
public class EnemyProjectile : MonoBehaviour
{
    public float flySpeed = 6f;
    [Tooltip("0 flies straight (a fireball). About 1 makes a lobbed arc (a bone or a rock).")]
    public float arcGravity = 0f;
    [Tooltip("Degrees per second it spins while flying (a bone tumbling). 0 for none.")]
    public float spinSpeed = 0f;
    public int damage = 1;
    public DamageType damageType = DamageType.Physical;
    public float lifeSeconds = 4f;
    [Tooltip("Tick if the picture points right. Untick if it points left (like the fire spell frames).")]
    public bool pictureFacesRight = true;
    [Tooltip("Tick for a spear or arrow: the picture always points the way it is flying (leave Spin Speed at 0).")]
    public bool pointWhereFlying = false;
    [Tooltip("Optional: pictures to loop while it flies (a flickering fireball).")]
    public Sprite[] flyFrames = new Sprite[0];
    public float framesPerSecond = 12f;
    [Tooltip("Tick to fly straight through the ground, stumps and walls (the flame balls that cross the screen).")]
    public bool flyThroughWalls = false;

    Vector2 flyVelocity;
    bool isBroken;
    float breakTimer;
    SpriteRenderer pictureRenderer;
    Vector3 startScale;

    float frameTimer;
    int frameNumber;

    // Called by the thrower. aimDirection does not need to be length 1.
    public void Launch(Vector2 aimDirection)
    {
        LaunchWithVelocity(aimDirection.normalized * flySpeed);
    }

    // Starts it flying at exactly this speed and direction (used for lobbed throws).
    public void LaunchWithVelocity(Vector2 startVelocity)
    {
        flyVelocity = startVelocity;
        pictureRenderer = GetComponent<SpriteRenderer>();
        startScale = transform.localScale;
        if (GetComponent<Rigidbody2D>() == null)
        {
            Rigidbody2D flyBody = gameObject.AddComponent<Rigidbody2D>();
            flyBody.bodyType = RigidbodyType2D.Kinematic;   // moved by this script, but still notices what it touches
        }
        if (pictureRenderer != null)
        {
            bool goingRight = flyVelocity.x >= 0f;
            pictureRenderer.flipX = goingRight != pictureFacesRight;
            if (pointWhereFlying)
            {
                pictureRenderer.flipX = !pictureFacesRight;
                PointAlongFlight();
            }
        }
        Destroy(gameObject, lifeSeconds);
    }

    void Update()
    {
        if (isBroken)
        {
            // breaking apart: grows a little and fades out
            breakTimer += Time.deltaTime;
            float breakShare = Mathf.Clamp01(breakTimer / 0.25f);
            transform.localScale = startScale * (1f + breakShare * 0.6f);
            if (pictureRenderer != null)
            {
                Color fadeColor = pictureRenderer.color;
                fadeColor.a = 1f - breakShare;
                pictureRenderer.color = fadeColor;
            }
            if (breakShare >= 1f)
            {
                Destroy(gameObject);
            }
            return;
        }
        if (pictureRenderer != null && flyFrames != null && flyFrames.Length > 0)
        {
            frameTimer += Time.deltaTime;
            if (frameTimer >= 1f / framesPerSecond)
            {
                frameTimer = 0f;
                frameNumber = (frameNumber + 1) % flyFrames.Length;
                pictureRenderer.sprite = flyFrames[frameNumber];
            }
        }
        flyVelocity.y -= arcGravity * 9.81f * Time.deltaTime;
        transform.position += (Vector3)(flyVelocity * Time.deltaTime);
        if (pointWhereFlying)
        {
            PointAlongFlight();
        }
        if (spinSpeed != 0f)
        {
            transform.Rotate(0f, 0f, -spinSpeed * Mathf.Sign(flyVelocity.x) * Time.deltaTime);
        }
    }

    // turns the picture so its tip points the way it is moving
    void PointAlongFlight()
    {
        float flyAngle = Mathf.Atan2(flyVelocity.y, flyVelocity.x) * Mathf.Rad2Deg;
        if (!pictureFacesRight)
        {
            flyAngle = flyAngle + 180f;
        }
        transform.rotation = Quaternion.Euler(0f, 0f, flyAngle);
    }

    void OnTriggerEnter2D(Collider2D otherCollider)
    {
        if (isBroken)
        {
            return;
        }
        Health hitHealth = otherCollider.GetComponentInParent<Health>();
        if (hitHealth != null)
        {
            if (hitHealth.team != Team.Player)
            {
                return;   // flies past other enemies
            }
            bool shieldWasUp = hitHealth.shieldUp;
            hitHealth.TakeDamage(damage, damageType, Team.Enemy);
            if (shieldWasUp)
            {
                GameMessage.Show("Blocked!", 0.6f);
            }
            Break();
            return;
        }
        if (!otherCollider.isTrigger && !flyThroughWalls)
        {
            Break();   // hits the ground or a wall
        }
    }

    void Break()
    {
        isBroken = true;
        breakTimer = 0f;
        Collider2D myCollider = GetComponent<Collider2D>();
        if (myCollider != null)
        {
            myCollider.enabled = false;
        }
    }
}
