using UnityEngine;

// Something an enemy throws at the player: a fireball, a bone, a rock.
// Put it on an object with a picture (SpriteRenderer) and a trigger collider, make that object a prefab,
// and give the prefab to an EnemyThrower. It flies in an arc, hurts the player on touch,
// and breaks against the player's shield (PlayerShield) without doing any harm.
[DefaultExecutionOrder(100)]   // after the camera has moved, so a waiting one stays exactly on the screen edge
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
    [Tooltip("Tick to fly straight through stumps and walls (the flame balls that cross the screen). It still stops at the floor.")]
    public bool flyThroughWalls = false;

    // How long a thrown or falling thing waits, standing still where it appeared, before it comes at the mage.
    public const float WaitSeconds = 1f;

    Vector2 flyVelocity;
    bool isBroken;
    bool isWaiting;
    float waitUntil;
    Vector2 velocityAfterWait;
    bool aimAtPlayerAfterWait;
    Vector2 aimOffsetAfterWait;
    float aimTurnAfterWait;
    float breakTimer;
    SpriteRenderer pictureRenderer;
    Vector3 startScale;

    float frameTimer;
    int frameNumber;

    // ---------------- appear, wait, then come ----------------

    // A spot on the side edge of the screen (the thrower's side of the mage), at the height of the mage's body.
    public static Vector3 ScreenEdgeSpot(float fromX, Vector3 playerSpot)
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            return new Vector3(fromX, playerSpot.y, 0f);
        }
        float halfWidth = mainCamera.orthographicSize * mainCamera.aspect;
        float sideDirection = fromX >= playerSpot.x ? 1f : -1f;
        float edgeX = mainCamera.transform.position.x + sideDirection * (halfWidth - 0.4f);
        return new Vector3(edgeX, playerSpot.y, 0f);
    }

    // The height just inside the top of the screen.
    public static float ScreenTopHeight()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            return 6f;
        }
        return mainCamera.transform.position.y + mainCamera.orthographicSize - 0.4f;
    }

    // Makes one at the side edge of the screen; it waits there for a second, then flies straight at the mage
    // (at wherever the mage is when it sets off). turnDegrees tips its path a little (the dragon's spread of three).
    public static EnemyProjectile ThrowFromScreenEdge(EnemyProjectile thingPrefab, float fromX, Health targetPlayer, float flySpeedOverride, float turnDegrees)
    {
        Vector3 playerSpot = targetPlayer.BodyBounds().center;
        Vector3 edgeSpot = ScreenEdgeSpot(fromX, playerSpot);
        EnemyProjectile thrownThing = Instantiate(thingPrefab, edgeSpot, Quaternion.identity);
        thrownThing.gameObject.SetActive(true);
        thrownThing.pinnedSide = fromX >= playerSpot.x ? 1f : -1f;   // stays right against that edge while it waits
        DrawInFront(thrownThing.GetComponent<SpriteRenderer>());
        if (flySpeedOverride > 0f)
        {
            thrownThing.flySpeed = flySpeedOverride;
        }
        thrownThing.arcGravity = 0f;   // straight at the mage, no lob
        thrownThing.WaitThenFlyAt(targetPlayer, turnDegrees);
        return thrownThing;
    }

    // Draws it in front of everything (leaves and branches at the top of the screen included), so it is
    // never hidden while it waits at the edge of the screen.
    public static void DrawInFront(SpriteRenderer pictureRenderer)
    {
        if (pictureRenderer == null || SortingLayer.layers.Length == 0)
        {
            return;
        }
        pictureRenderer.sortingLayerID = SortingLayer.layers[SortingLayer.layers.Length - 1].id;
        pictureRenderer.sortingOrder = 500;
    }

    // Makes one just inside the top of the screen at this x; it waits there for a second, then falls.
    public static EnemyProjectile DropFromScreenTop(EnemyProjectile thingPrefab, float dropX)
    {
        EnemyProjectile fallingThing = Instantiate(thingPrefab, new Vector3(dropX, ScreenTopHeight(), 0f), Quaternion.identity);
        fallingThing.gameObject.SetActive(true);
        fallingThing.pinnedToTop = true;   // stays right against the top edge while it waits
        DrawInFront(fallingThing.GetComponent<SpriteRenderer>());
        fallingThing.WaitThenLaunch(Vector2.down * fallingThing.flySpeed);
        return fallingThing;
    }

    // Stays where it is for WaitSeconds (harmless, still animating), then flies at the mage.
    public void WaitThenFlyAt(Health targetPlayer, float turnDegrees)
    {
        StartWaiting();
        aimAtPlayerAfterWait = true;
        aimTurnAfterWait = turnDegrees;
        aimOffsetAfterWait = Vector2.zero;
        playerToHit = targetPlayer;
        if (pictureRenderer != null && targetPlayer != null)
        {
            bool goingRight = targetPlayer.BodyBounds().center.x >= transform.position.x;
            pictureRenderer.flipX = goingRight != pictureFacesRight;
        }
    }

    // Stays where it is for WaitSeconds (harmless, still animating), then sets off at this speed and direction.
    public void WaitThenLaunch(Vector2 startVelocity)
    {
        StartWaiting();
        aimAtPlayerAfterWait = false;
        velocityAfterWait = startVelocity;
    }

    Health playerToHit;
    [System.NonSerialized] public float pinnedSide;   // -1 left edge, 1 right edge, 0 not pinned to a side
    [System.NonSerialized] public bool pinnedToTop;

    // While waiting, keeps its picture touching the edge of the screen (the camera can move meanwhile).
    void StayAtScreenEdge()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            return;
        }
        Bounds pictureBox = pictureRenderer != null ? pictureRenderer.bounds : new Bounds(transform.position, Vector3.one * 0.3f);
        Vector3 pinnedSpot = transform.position;
        if (pinnedSide != 0f)
        {
            float halfWidth = mainCamera.orthographicSize * mainCamera.aspect;
            float screenEdgeX = mainCamera.transform.position.x + pinnedSide * halfWidth;
            float pictureOffset = pictureBox.center.x - transform.position.x;
            pinnedSpot.x = screenEdgeX - pinnedSide * pictureBox.extents.x - pictureOffset;
        }
        if (pinnedToTop)
        {
            float screenTopY = mainCamera.transform.position.y + mainCamera.orthographicSize;
            float pictureOffset = pictureBox.center.y - transform.position.y;
            pinnedSpot.y = screenTopY - pictureBox.extents.y - pictureOffset;
        }
        transform.position = pinnedSpot;
    }

    void StartWaiting()
    {
        pictureRenderer = GetComponent<SpriteRenderer>();
        startScale = transform.localScale;
        if (GetComponent<Rigidbody2D>() == null)
        {
            Rigidbody2D flyBody = gameObject.AddComponent<Rigidbody2D>();
            flyBody.bodyType = RigidbodyType2D.Kinematic;
        }
        isWaiting = true;
        waitUntil = Time.time + WaitSeconds;
        flyVelocity = Vector2.zero;
        StayAtScreenEdge();
    }

    void EndWaiting()
    {
        isWaiting = false;
        PlayerMana.PlaySound("ThrowWhoosh", 0.35f);
        if (aimAtPlayerAfterWait && playerToHit != null && !playerToHit.IsDefeated)
        {
            Vector2 toPlayer = (Vector2)(playerToHit.BodyBounds().center - transform.position);
            if (toPlayer.sqrMagnitude < 0.0001f)
            {
                toPlayer = Vector2.left;
            }
            Vector2 aimDirection = Quaternion.Euler(0f, 0f, aimTurnAfterWait) * toPlayer.normalized;
            LaunchWithVelocity(aimDirection * flySpeed);
            return;
        }
        if (aimAtPlayerAfterWait)
        {
            Destroy(gameObject);   // nobody left to throw it at
            return;
        }
        LaunchWithVelocity(velocityAfterWait);
    }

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
        if (isWaiting)
        {
            StayAtScreenEdge();
            if (Time.time >= waitUntil)
            {
                EndWaiting();
            }
            return;
        }
        flyVelocity.y -= arcGravity * 9.81f * Time.deltaTime;
        Vector3 oldSpot = transform.position;
        transform.position += (Vector3)(flyVelocity * Time.deltaTime);
        // checks the whole path it moved this frame, so a fast one can never slip through the floor between frames
        if (HitGroundBetween(oldSpot, transform.position))
        {
            Break();
            return;
        }
        if (pointWhereFlying)
        {
            PointAlongFlight();
        }
        if (spinSpeed != 0f)
        {
            transform.Rotate(0f, 0f, -spinSpeed * Mathf.Sign(flyVelocity.x) * Time.deltaTime);
        }
    }

    // True if the path from one spot to the other crosses solid ground: the floor always counts;
    // walls and stumps only count when this does not fly through walls. Characters, pickups and
    // one-way branches it is rising up through are skipped.
    bool HitGroundBetween(Vector3 fromSpot, Vector3 toSpot)
    {
        RaycastHit2D[] pathHits = Physics2D.LinecastAll(fromSpot, toSpot);
        foreach (RaycastHit2D pathHit in pathHits)
        {
            Collider2D hitCollider = pathHit.collider;
            if (hitCollider == null || hitCollider.isTrigger || pathHit.fraction <= 0f)
            {
                continue;   // a trigger, or ground it started inside of
            }
            if (hitCollider.transform.IsChildOf(transform) || hitCollider.GetComponentInParent<Health>() != null)
            {
                continue;
            }
            if (hitCollider.usedByEffector && flyVelocity.y >= 0f)
            {
                continue;   // passing up through a one-way branch
            }
            bool isFloor = pathHit.normal.y > 0.5f;
            if (isFloor || !flyThroughWalls)
            {
                transform.position = pathHit.point;
                return true;
            }
        }
        return false;
    }

    // pinned again after the camera has moved this frame, so it never drifts off the edge
    void LateUpdate()
    {
        if (isWaiting)
        {
            StayAtScreenEdge();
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
        if (isBroken || isWaiting)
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
            if (Mathf.Abs(flyVelocity.x) > 0.1f)
            {
                Knockback.NextHitGoing(flyVelocity.x, Knockback.ThrownPush);
            }
            else
            {
                Knockback.NextHit(transform.position, hitHealth, Knockback.ThrownPush);   // falling straight down: away from where it landed
            }
            hitHealth.TakeDamage(damage, damageType, Team.Enemy);
            if (shieldWasUp)
            {
                GameMessage.Show("Blocked!", 0.6f);
            }
            Break();
            return;
        }
        if (!otherCollider.isTrigger && !flyThroughWalls && !otherCollider.usedByEffector)
        {
            Break();   // hits the ground or a wall
        }
    }

    void Break()
    {
        if (isBroken)
        {
            return;
        }
        // a small puff where it breaks: fiery for fire, dusty for bones and rocks
        bool isFire = damageType == DamageType.Fire;
        Color firstColor = isFire ? new Color(1f, 0.85f, 0.35f) : new Color(0.85f, 0.8f, 0.7f);
        Color secondColor = isFire ? new Color(1f, 0.3f, 0.05f) : new Color(0.5f, 0.45f, 0.4f);
        SparkEffects.Burst(transform.position, firstColor, secondColor, 10, 2f, 0.8f, GetComponent<SpriteRenderer>());
        isBroken = true;
        breakTimer = 0f;
        Collider2D myCollider = GetComponent<Collider2D>();
        if (myCollider != null)
        {
            myCollider.enabled = false;
        }
    }
}
