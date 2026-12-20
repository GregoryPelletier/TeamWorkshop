using UnityEngine;

// Knockback: a hit pushes the one who was hit away from where the hit came from.
// How far depends on the attack (the numbers below, in units). Heavy creatures (bosses) move less,
// the dragon and frozen or held creatures do not move, and a push stops at walls and ledges.
// Whoever deals the damage calls NextHit (or NextHitGoing) just before TakeDamage; Health then
// pushes the target only if the hit really counted (not blocked by a shield or a guard).
// It is added to the creature by code the first time it is pushed, so nothing needs setting up.
public class Knockback : MonoBehaviour
{
    // How far each attack pushes (units). Change these to tune the feel.
    public const float StaffPush = 0.6f;
    public const float WandPush = 0.4f;
    public const float FireballPush = 0.8f;
    public const float LightningPush = 1.0f;
    public const float EnemyMeleePush = 0.8f;
    public const float BossMeleePush = 1.4f;
    public const float BossStompPush = 1.6f;
    public const float ContactPush = 0.6f;
    public const float ThrownPush = 0.5f;
    public const float FurniturePush = 0.8f;
    public const float FallingRockPush = 0.5f;
    public const float SpikePush = 0.9f;

    const float pushSeconds = 0.2f;
    const float bossShare = 0.35f;   // bosses are heavy: they move about a third as far

    // the hit about to be dealt this frame (set by the attacker, used by Health)
    static float nextSide;
    static float nextPush;
    static int nextFrame = -1;

    float pushSpeed;
    float pushDirection;
    float pushTimeLeft;
    ChaseAI myChaser;
    Health myHealth;

    // The next hit this frame comes from this spot and pushes this far.
    public static void NextHit(Vector3 hitFrom, Health target, float pushDistance)
    {
        if (target == null)
        {
            return;
        }
        float sideGap = target.BodyBounds().center.x - hitFrom.x;
        NextHitGoing(sideGap >= 0f ? 1f : -1f, pushDistance);
    }

    // The next hit this frame pushes the target this way (1 = right, -1 = left), for things that fly into you.
    public static void NextHitGoing(float sideDirection, float pushDistance)
    {
        nextSide = sideDirection >= 0f ? 1f : -1f;
        nextPush = pushDistance;
        nextFrame = Time.frameCount;
    }

    // Called by Health after every TakeDamage: pushes the target if the hit counted.
    public static void AfterHit(Health target, bool hitCounted)
    {
        bool hasPush = nextFrame == Time.frameCount && nextPush > 0f;
        float pushSide = nextSide;
        float pushDistance = nextPush;
        nextFrame = -1;
        if (!hasPush || !hitCounted || target == null)
        {
            return;
        }
        Push(target, pushSide, pushDistance);
    }

    static void Push(Health target, float pushSide, float pushDistance)
    {
        if (target.team == Team.Neutral || target.IsHeld || target.IsStunned)
        {
            return;   // props, caged bosses, and frozen or rooted creatures stay put
        }
        if (target.GetComponent<DragonBoss>() != null || target.GetComponent<LivingDecoration>() != null)
        {
            return;
        }
        if (target.name.ToLower().Contains("boss"))
        {
            pushDistance = pushDistance * bossShare;
        }
        PlayerMovement playerMovement = target.GetComponent<PlayerMovement>();
        if (playerMovement != null)
        {
            playerMovement.KnockBack(pushSide * pushDistance * 2f / pushSeconds, pushSeconds);
            return;
        }
        Knockback targetPush = target.GetComponent<Knockback>();
        if (targetPush == null)
        {
            targetPush = target.gameObject.AddComponent<Knockback>();
        }
        targetPush.StartPush(pushSide, pushDistance);
    }

    void StartPush(float pushSide, float pushDistance)
    {
        myChaser = GetComponent<ChaseAI>();
        myHealth = GetComponent<Health>();
        pushDirection = pushSide;
        pushSpeed = pushDistance * 2f / pushSeconds;   // slows to a stop, so it starts at twice the average speed
        pushTimeLeft = pushSeconds;
    }

    void Update()
    {
        if (pushTimeLeft <= 0f)
        {
            return;
        }
        if (myHealth != null && (myHealth.IsDefeated || myHealth.IsStunned || myHealth.IsHeld))
        {
            pushTimeLeft = 0f;
            return;
        }
        float slowShare = pushTimeLeft / pushSeconds;
        float stepSize = pushSpeed * slowShare * Time.deltaTime;
        pushTimeLeft -= Time.deltaTime;
        if (!CanSlide(stepSize))
        {
            pushTimeLeft = 0f;
            return;
        }
        transform.position += new Vector3(pushDirection * stepSize, 0f, 0f);
    }

    // Stops at walls, and walkers stop at the edge of a ledge (so they are never pushed into the air).
    bool CanSlide(float stepSize)
    {
        if (myChaser != null && !myChaser.CanStepToward(pushDirection))
        {
            return false;
        }
        Bounds myBox = myHealth != null ? myHealth.BodyBounds() : new Bounds(transform.position, Vector3.one * 0.5f);
        float lookDistance = myBox.extents.x + stepSize + 0.05f;
        foreach (RaycastHit2D wallHit in Physics2D.RaycastAll(myBox.center, new Vector2(pushDirection, 0f), lookDistance))
        {
            Collider2D hitCollider = wallHit.collider;
            if (hitCollider == null || hitCollider.isTrigger || hitCollider.transform.IsChildOf(transform))
            {
                continue;
            }
            if (hitCollider.GetComponentInParent<Health>() != null || hitCollider.usedByEffector)
            {
                continue;   // other characters and one-way branches
            }
            return false;
        }
        return true;
    }
}
