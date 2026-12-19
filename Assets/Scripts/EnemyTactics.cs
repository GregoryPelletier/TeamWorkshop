using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Gives the regular enemies special moves so they don't all just walk up and swing:
//   Pounce  (wolves, hounds, rats)        crouch, growl, then leap at the mage
//   Charge  (demon warriors)              shake and roar, then rush forward; worn out for a moment after
//   Hop     (magma cubes)                 bounce toward the mage instead of walking, splashing where they land
//   Swoop   (fairies, wisps, bats, crows) rise up, then dive at the mage and fly back up
//   Snap    (biting plants, snappers)     pull back, then lunge out further than their normal bite
// Every move is shown first (a crouch, shake or rise with a growl), so the player can see it coming.
// No move ever goes through a stump or wall, or off the edge of a stump or ledge.
// Walkers also sometimes step back after a swing. Speeds vary a little from enemy to enemy.
// Bosses and mini bosses keep their own fights. It puts itself on every enemy, so nothing is added by hand.
public class EnemyTactics : MonoBehaviour
{
    public enum MoveKind { Pounce, Charge, Hop, Swoop, Snap }

    public MoveKind moveKind = MoveKind.Charge;
    [Tooltip("Shortest and longest time between special moves.")]
    public float shortestRest = 2.5f;
    public float longestRest = 5f;

    ChaseAI chaseBrain;
    Health myHealth;
    MeleeAttack meleeAttack;
    CharacterLooks myLooks;
    bool moveRunning;
    float nextMoveTime;
    bool wasAttacking;
    float nextHopTime;
    Vector3 baseScale;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Setup()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
        SceneManager.sceneLoaded += WhenSceneLoaded;
        AddToEveryEnemy();
    }

    static void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        AddToEveryEnemy();
    }

    static void AddToEveryEnemy()
    {
        ChaseAI[] allChasers = FindObjectsByType<ChaseAI>(FindObjectsInactive.Include);
        foreach (ChaseAI oneChaser in allChasers)
        {
            if (oneChaser.GetComponent<EnemyTactics>() != null || IsBossLike(oneChaser))
            {
                continue;
            }
            EnemyTactics newTactics = oneChaser.gameObject.AddComponent<EnemyTactics>();
            newTactics.moveKind = KindFor(oneChaser);
        }
    }

    static bool IsBossLike(ChaseAI oneChaser)
    {
        string lowerName = oneChaser.name.ToLower();
        if (lowerName.Contains("boss") || lowerName.Contains("golem") || lowerName.Contains("imp") || lowerName.Contains("dragon"))
        {
            return true;
        }
        if (KnightTactics.IsKnight(oneChaser.gameObject))
        {
            return true;   // the castle knights have their own moves (KnightTactics)
        }
        return oneChaser.GetComponent<LivingDecoration>() != null || oneChaser.GetComponent<DragonBoss>() != null;
    }

    static MoveKind KindFor(ChaseAI oneChaser)
    {
        string lowerName = oneChaser.name.ToLower();
        if (lowerName.Contains("wolf") || lowerName.Contains("hound") || lowerName.Contains("rat"))
        {
            return MoveKind.Pounce;
        }
        if (lowerName.Contains("magma") || lowerName.Contains("cube") || lowerName.Contains("slime"))
        {
            return MoveKind.Hop;
        }
        if (oneChaser.moveStyle == ChaseAI.MoveStyle.Fly)
        {
            return MoveKind.Swoop;
        }
        if (oneChaser.moveStyle == ChaseAI.MoveStyle.StayPut)
        {
            return MoveKind.Snap;
        }
        return MoveKind.Charge;
    }

    void Start()
    {
        chaseBrain = GetComponent<ChaseAI>();
        myHealth = GetComponent<Health>();
        meleeAttack = GetComponent<MeleeAttack>();
        myLooks = GetComponent<CharacterLooks>();
        if (chaseBrain != null)
        {
            chaseBrain.moveSpeed = Mathf.Min(chaseBrain.moveSpeed * Random.Range(0.85f, 1.15f), EnemyBehavior.Current.enemyTopSpeed);   // no two quite the same, never above the top speed
        }
        shortestRest = shortestRest * EnemyBehavior.Current.enemySpecialMoveRestScale;
        longestRest = longestRest * EnemyBehavior.Current.enemySpecialMoveRestScale;
        nextMoveTime = Time.time + Random.Range(1f, 3f) * EnemyBehavior.Current.enemySpecialMoveRestScale;
    }

    bool FreeToMove()
    {
        if (chaseBrain == null || !chaseBrain.enabled || myHealth == null)
        {
            return false;
        }
        if (myHealth.IsDefeated || myHealth.IsHeld || myHealth.IsStunned)
        {
            return false;
        }
        if (meleeAttack != null && meleeAttack.IsAttacking)
        {
            return false;
        }
        return chaseBrain.IsChasing && chaseBrain.Target != null && !chaseBrain.Target.IsDefeated;
    }

    void Update()
    {
        if (moveRunning)
        {
            return;
        }
        // walkers sometimes step back after a swing, so they don't just stand and trade hits
        bool attackingNow = meleeAttack != null && meleeAttack.IsAttacking;
        if (wasAttacking && !attackingNow && chaseBrain != null && chaseBrain.moveStyle == ChaseAI.MoveStyle.Walk && Random.value < EnemyBehavior.Current.enemyStepBackChance && FreeToMove())
        {
            StartCoroutine(StepBack());
        }
        wasAttacking = attackingNow;
        if (!FreeToMove())
        {
            return;
        }
        if (moveKind == MoveKind.Hop)
        {
            if (Time.time >= nextHopTime)
            {
                StartCoroutine(HopAtTarget());
            }
            return;
        }
        if (Time.time < nextMoveTime)
        {
            return;
        }
        float sideGap = Mathf.Abs(chaseBrain.Target.BodyBounds().center.x - chaseBrain.BodyBox().center.x);
        if (moveKind == MoveKind.Pounce && sideGap > 1f && sideGap < 3.2f)
        {
            StartCoroutine(PounceAtTarget());
        }
        else if (moveKind == MoveKind.Charge && sideGap > 1.2f && sideGap < 4f)
        {
            StartCoroutine(ChargeAtTarget());
        }
        else if (moveKind == MoveKind.Swoop && sideGap < 3.5f)
        {
            StartCoroutine(SwoopAtTarget());
        }
        else if (moveKind == MoveKind.Snap && sideGap < 2.3f)
        {
            StartCoroutine(SnapAtTarget());
        }
    }

    // ---------------- helpers ----------------

    void BeginMove()
    {
        moveRunning = true;
        chaseBrain.enabled = false;   // the normal chasing waits while a special move runs
    }

    void EndMove()
    {
        transform.localScale = baseScale;
        moveRunning = false;
        if (myHealth != null && !myHealth.IsDefeated)
        {
            chaseBrain.enabled = true;
        }
        nextMoveTime = Time.time + Random.Range(shortestRest, longestRest);
    }

    bool Interrupted()
    {
        return myHealth == null || myHealth.IsDefeated || myHealth.IsHeld || myHealth.IsStunned;
    }

    void Face(float sideDirection)
    {
        if (myLooks != null)
        {
            myLooks.Face(sideDirection > 0f);
        }
    }

    // hurts the target once if the two bodies touch
    bool TryHit(Health targetHealth, bool alreadyHit)
    {
        if (alreadyHit || targetHealth == null || targetHealth.IsDefeated)
        {
            return alreadyHit;
        }
        Bounds myBox = chaseBrain.BodyBox();
        myBox.Expand(0.1f);
        if (!myBox.Intersects(targetHealth.BodyBounds()))
        {
            return false;
        }
        int hitDamage = meleeAttack != null ? meleeAttack.damage : 1;
        DamageType hitType = meleeAttack != null ? meleeAttack.damageType : DamageType.Physical;
        Knockback.NextHit(transform.position, targetHealth, Knockback.EnemyMeleePush);
        targetHealth.TakeDamage(hitDamage, hitType, myHealth.team);
        return true;
    }

    // the warning before a move: squash or stretch, shake a little and growl
    IEnumerator WindUp(float windSeconds, Vector3 squashShape, float sideDirection)
    {
        Face(sideDirection);
        baseScale = transform.localScale;   // after turning, since some enemies turn by flipping their scale
        PlayerMana.PlaySound("EnemyWindup", 0.5f);
        Vector3 startSpot = transform.position;
        float windTimer = 0f;
        while (windTimer < windSeconds)
        {
            if (Interrupted())
            {
                transform.position = startSpot;
                yield break;
            }
            windTimer += Time.deltaTime;
            float windShare = Mathf.Clamp01(windTimer / windSeconds);
            transform.localScale = Vector3.Scale(baseScale, Vector3.Lerp(Vector3.one, squashShape, windShare));
            float shakeAmount = 0.025f * windShare;
            transform.position = startSpot + new Vector3(Random.Range(-shakeAmount, shakeAmount), 0f, 0f);
            yield return null;
        }
        transform.position = startSpot;
        transform.localScale = baseScale;
    }

    // ---------------- checking the way ahead ----------------

    // True if the enemy can move this way at this feet height: nothing solid (a stump, a wall, a gate)
    // in front of its body, and, for anything that walks or grows, ground under its front foot.
    // The check is always made at ground height, so a leap or hop can never carry it into a stump.
    bool PathClear(float sideDirection, float feetHeight)
    {
        Bounds myBox = chaseBrain.BodyBox();
        float lookDistance = myBox.extents.x + 0.15f;
        float bodyHeight = myBox.size.y;
        float[] rayHeights = { feetHeight + 0.12f, feetHeight + bodyHeight * 0.5f, feetHeight + bodyHeight * 0.9f };
        foreach (float rayHeight in rayHeights)
        {
            if (SolidHit(new Vector2(myBox.center.x, rayHeight), new Vector2(sideDirection, 0f), lookDistance))
            {
                return false;
            }
        }
        if (chaseBrain.moveStyle != ChaseAI.MoveStyle.Fly)
        {
            Vector2 footStart = new Vector2(myBox.center.x + sideDirection * (myBox.extents.x + 0.08f), feetHeight + 0.15f);
            if (!SolidHit(footStart, Vector2.down, 0.4f))
            {
                return false;   // the edge of a stump or a ledge
            }
        }
        return true;
    }

    // True if a ray hits something solid that is not a character, a pickup, or this enemy itself.
    bool SolidHit(Vector2 rayStart, Vector2 rayDirection, float rayLength)
    {
        RaycastHit2D[] rayHits = Physics2D.RaycastAll(rayStart, rayDirection, rayLength);
        foreach (RaycastHit2D rayHit in rayHits)
        {
            Collider2D hitCollider = rayHit.collider;
            if (hitCollider == null || hitCollider.isTrigger || hitCollider.transform.IsChildOf(transform))
            {
                continue;
            }
            if (hitCollider.GetComponentInParent<Health>() != null)
            {
                continue;
            }
            if (hitCollider.usedByEffector && rayDirection.y >= 0f)
            {
                continue;   // one-way branches only count as ground from above
            }
            return true;
        }
        return false;
    }

    // ---------------- the moves ----------------

    IEnumerator PounceAtTarget()
    {
        BeginMove();
        Health targetHealth = chaseBrain.Target;
        float sideDirection = Mathf.Sign(targetHealth.BodyBounds().center.x - chaseBrain.BodyBox().center.x);
        yield return WindUp(0.65f, new Vector3(1.15f, 0.8f, 1f), sideDirection);
        if (!Interrupted())
        {
            float leapDistance = Mathf.Min(3f, Mathf.Abs(targetHealth.BodyBounds().center.x - chaseBrain.BodyBox().center.x) + 0.6f);
            float leapSeconds = Mathf.Max(0.4f, leapDistance / 4f);
            float startHeight = transform.position.y;
            float startFeet = chaseBrain.BodyBox().min.y;
            float liftAmount = 0f;
            float leapTimer = 0f;
            bool hitDone = false;
            while (leapTimer < leapSeconds && !Interrupted())
            {
                leapTimer += Time.deltaTime;
                float leapShare = Mathf.Clamp01(leapTimer / leapSeconds);
                Vector3 leapSpot = transform.position;
                if (PathClear(sideDirection, startFeet) && WithinHome(leapSpot.x + sideDirection * 0.1f))
                {
                    leapSpot.x += sideDirection * (leapDistance / leapSeconds) * Time.deltaTime;
                }
                liftAmount = Mathf.Sin(leapShare * Mathf.PI) * 0.55f;
                leapSpot.y = startHeight + liftAmount;
                transform.position = leapSpot;
                hitDone = TryHit(targetHealth, hitDone);
                yield return null;
            }
            transform.position = new Vector3(transform.position.x, startHeight, transform.position.z);
            yield return new WaitForSeconds(0.6f);
        }
        EndMove();
    }

    IEnumerator ChargeAtTarget()
    {
        BeginMove();
        Health targetHealth = chaseBrain.Target;
        float sideDirection = Mathf.Sign(targetHealth.BodyBounds().center.x - chaseBrain.BodyBox().center.x);
        yield return WindUp(0.85f, new Vector3(0.9f, 1.1f, 1f), sideDirection);
        if (!Interrupted())
        {
            if (myLooks != null)
            {
                myLooks.SetMoving(true);
            }
            float runDistance = 0f;
            bool hitDone = false;
            while (runDistance < 3.5f && !hitDone && !Interrupted())
            {
                float feetHeight = chaseBrain.BodyBox().min.y;
                if (!PathClear(sideDirection, feetHeight) || !WithinHome(transform.position.x + sideDirection * 0.1f))
                {
                    break;
                }
                float stepSize = 3.2f * Time.deltaTime;
                transform.position += new Vector3(sideDirection * stepSize, 0f, 0f);
                runDistance += stepSize;
                hitDone = TryHit(targetHealth, hitDone);
                yield return null;
            }
            if (myLooks != null)
            {
                myLooks.SetMoving(false);
            }
            yield return new WaitForSeconds(1.2f);   // worn out: a good moment to hit back
        }
        EndMove();
    }

    IEnumerator HopAtTarget()
    {
        BeginMove();
        Health targetHealth = chaseBrain.Target;
        float sideGap = targetHealth.BodyBounds().center.x - chaseBrain.BodyBox().center.x;
        float sideDirection = Mathf.Sign(sideGap);
        Face(sideDirection);
        baseScale = transform.localScale;
        // squash before the jump
        float squashTimer = 0f;
        while (squashTimer < 0.28f && !Interrupted())
        {
            squashTimer += Time.deltaTime;
            transform.localScale = Vector3.Scale(baseScale, new Vector3(1.15f, 0.8f, 1f));
            yield return null;
        }
        transform.localScale = baseScale;
        float hopDistance = Mathf.Clamp(Mathf.Abs(sideGap), 0.4f, 1.4f);
        float hopSeconds = 0.65f;
        float startHeight = transform.position.y;
        float startFeet = chaseBrain.BodyBox().min.y;
        float hopTimer = 0f;
        bool hitDone = false;
        while (hopTimer < hopSeconds && !Interrupted())
        {
            hopTimer += Time.deltaTime;
            float hopShare = Mathf.Clamp01(hopTimer / hopSeconds);
            Vector3 hopSpot = transform.position;
            if (PathClear(sideDirection, startFeet) && WithinHome(hopSpot.x + sideDirection * 0.1f))
            {
                hopSpot.x += sideDirection * (hopDistance / hopSeconds) * Time.deltaTime;
            }
            hopSpot.y = startHeight + Mathf.Sin(hopShare * Mathf.PI) * 0.45f;
            transform.position = hopSpot;
            if (hopShare > 0.7f)
            {
                hitDone = TryHit(targetHealth, hitDone);   // only the landing hurts
            }
            yield return null;
        }
        transform.position = new Vector3(transform.position.x, startHeight, transform.position.z);
        Bounds landBox = chaseBrain.BodyBox();
        SparkEffects.Burst(new Vector3(landBox.center.x, landBox.min.y + 0.05f, 0f), new Color(1f, 0.8f, 0.3f), new Color(0.9f, 0.25f, 0.05f), 8, 1.8f, 0.7f, GetComponentInChildren<SpriteRenderer>());
        moveRunning = false;
        if (myHealth != null && !myHealth.IsDefeated)
        {
            chaseBrain.enabled = true;
        }
        // the cube rests between hops, and swings if it lands right next to the mage
        nextHopTime = Time.time + Random.Range(0.9f, 1.5f);
    }

    IEnumerator SwoopAtTarget()
    {
        BeginMove();
        Health targetHealth = chaseBrain.Target;
        float sideDirection = Mathf.Sign(targetHealth.BodyBounds().center.x - chaseBrain.BodyBox().center.x);
        Face(sideDirection);
        baseScale = transform.localScale;
        PlayerMana.PlaySound("EnemyWindup", 0.4f);
        // rise up first, so the dive is easy to see coming
        Vector3 riseStart = transform.position;
        float riseTimer = 0f;
        while (riseTimer < 0.65f && !Interrupted())
        {
            riseTimer += Time.deltaTime;
            transform.position = riseStart + Vector3.up * Mathf.SmoothStep(0f, 0.7f, riseTimer / 0.65f);
            yield return null;
        }
        if (!Interrupted())
        {
            Vector3 aimSpot = targetHealth.BodyBounds().center;
            Vector3 diveDirection = (aimSpot - chaseBrain.BodyBox().center).normalized;
            float diveLength = Vector3.Distance(aimSpot, chaseBrain.BodyBox().center) + 1f;
            float diveDone = 0f;
            bool hitDone = false;
            float lowestHeight = targetHealth.BodyBounds().min.y + 0.1f;   // never dives into the ground
            while (diveDone < diveLength && !Interrupted())
            {
                float stepSize = 3.5f * Time.deltaTime;
                // stops at a stump or wall instead of flying through it
                Bounds diveBox = chaseBrain.BodyBox();
                if (SolidHit(diveBox.center, diveDirection, diveBox.extents.x + stepSize + 0.05f))
                {
                    break;
                }
                transform.position += diveDirection * stepSize;
                diveDone += stepSize;
                float bodyBottom = chaseBrain.BodyBox().min.y;
                if (bodyBottom < lowestHeight)
                {
                    transform.position += Vector3.up * (lowestHeight - bodyBottom);
                    diveDirection.y = 0f;   // skims along just above the ground instead
                }
                hitDone = TryHit(targetHealth, hitDone);
                yield return null;
            }
        }
        EndMove();   // the normal chase flies it back up to its hovering height
    }

    IEnumerator SnapAtTarget()
    {
        BeginMove();
        Health targetHealth = chaseBrain.Target;
        float sideDirection = Mathf.Sign(targetHealth.BodyBounds().center.x - chaseBrain.BodyBox().center.x);
        Vector3 rootSpot = transform.position;
        float rootFeet = chaseBrain.BodyBox().min.y;
        yield return WindUp(0.7f, new Vector3(0.85f, 1.1f, 1f), sideDirection);
        if (!Interrupted())
        {
            if (myLooks != null)
            {
                myLooks.PlayAttack();
            }
            bool hitDone = false;
            float reachNow = 0f;
            float lungeTimer = 0f;
            // stretches out, but never past the edge of the stump or into a wall
            while (lungeTimer < 0.25f && !Interrupted())
            {
                lungeTimer += Time.deltaTime;
                float wantedReach = Mathf.Lerp(0f, 0.9f, lungeTimer / 0.25f);
                float reachStep = wantedReach - reachNow;
                if (reachStep > 0f && PathClear(sideDirection, rootFeet))
                {
                    reachNow = wantedReach;
                    transform.position = rootSpot + new Vector3(sideDirection * reachNow, 0f, 0f);
                }
                hitDone = TryHit(targetHealth, hitDone);
                yield return null;
            }
            yield return new WaitForSeconds(0.3f);
            float backTimer = 0f;
            float reachAtEnd = reachNow;
            while (backTimer < 0.4f)
            {
                backTimer += Time.deltaTime;
                transform.position = rootSpot + new Vector3(sideDirection * Mathf.Lerp(reachAtEnd, 0f, backTimer / 0.4f), 0f, 0f);
                yield return null;
            }
        }
        transform.position = rootSpot;   // rooted plants always end up back where they grow
        EndMove();
    }

    IEnumerator StepBack()
    {
        BeginMove();
        baseScale = transform.localScale;
        Health targetHealth = chaseBrain.Target;
        float awayDirection = -Mathf.Sign(targetHealth.BodyBounds().center.x - chaseBrain.BodyBox().center.x);
        float backTimer = 0f;
        while (backTimer < 0.4f && !Interrupted())
        {
            backTimer += Time.deltaTime;
            float feetHeight = chaseBrain.BodyBox().min.y;
            if (!PathClear(awayDirection, feetHeight) || !WithinHome(transform.position.x + awayDirection * 0.1f))
            {
                break;
            }
            transform.position += new Vector3(awayDirection * 1.4f * Time.deltaTime, 0f, 0f);
            yield return null;
        }
        moveRunning = false;
        if (myHealth != null && !myHealth.IsDefeated)
        {
            chaseBrain.enabled = true;
        }
    }

    bool WithinHome(float spotX)
    {
        return Mathf.Abs(spotX - chaseBrain.HomePosition.x) <= chaseBrain.stayNearHome + 1f;
    }

    void OnDisable()
    {
        // a move cut short (the enemy beaten or switched off) never leaves it squashed or without its chase
        if (moveRunning)
        {
            StopAllCoroutines();
            moveRunning = false;
            if (baseScale != Vector3.zero)
            {
                transform.localScale = baseScale;
            }
            if (chaseBrain != null)
            {
                chaseBrain.enabled = true;
            }
        }
    }
}
