using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// The castle's Haunted Knights fight back with real knight moves (playtest: they just stood there):
//   Shield Block   raises the shield and blocks some hits that come from the front
//   Shield Bash    up close: two quick strikes that push the mage back
//   Sword Wave     from a distance: swings the sword and sends a cutting wave along the floor
//   Leap Slam      the mage is up on a ledge or down below: it jumps over and slams down where he stands
//   Charge         rushes the mage, then has to catch its breath (the moment to hit back)
// Every move is shown first (the knight crouches, shakes and flashes red), so the player can see it coming.
// No move goes through a wall or off into a gap. It puts itself on every Haunted Knight.
public class KnightTactics : MonoBehaviour
{
    const float blockChance = 0.3f;
    const float shortestRest = 1.4f;
    const float longestRest = 2.6f;

    ChaseAI chaseBrain;
    Health myHealth;
    MeleeAttack meleeAttack;
    CharacterLooks myLooks;
    SpriteRenderer mySprite;
    StandOnFloor floorKeeper;
    bool moveRunning;
    float nextMoveTime;
    float nextBlockTime;
    Vector3 baseScale;
    Color baseColor = Color.white;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Setup()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
        SceneManager.sceneLoaded += WhenSceneLoaded;
        AddToKnights();
    }

    static void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        AddToKnights();
    }

    static void AddToKnights()
    {
        foreach (ChaseAI oneChaser in FindObjectsByType<ChaseAI>(FindObjectsInactive.Include))
        {
            if (IsKnight(oneChaser.gameObject) && oneChaser.GetComponent<KnightTactics>() == null)
            {
                oneChaser.gameObject.AddComponent<KnightTactics>();
            }
        }
    }

    public static bool IsKnight(GameObject someObject)
    {
        return someObject.name.ToLower().Contains("knight");
    }

    void Start()
    {
        chaseBrain = GetComponent<ChaseAI>();
        myHealth = GetComponent<Health>();
        meleeAttack = GetComponent<MeleeAttack>();
        myLooks = GetComponent<CharacterLooks>();
        mySprite = GetComponentInChildren<SpriteRenderer>();
        floorKeeper = GetComponent<StandOnFloor>();
        baseScale = transform.localScale;
        if (mySprite != null)
        {
            baseColor = mySprite.color;
        }
        // a knight notices the mage from further away and will leave its post to fight him
        chaseBrain.noticeRange = Mathf.Max(chaseBrain.noticeRange, 7f);
        chaseBrain.noticeHeight = Mathf.Max(chaseBrain.noticeHeight, 4f);
        chaseBrain.stayNearHome = Mathf.Max(chaseBrain.stayNearHome, 6f);
        nextMoveTime = Time.time + Random.Range(0.8f, 1.6f);
        if (myHealth != null && myHealth.AvoidHit == null)
        {
            myHealth.AvoidHit = TryBlock;
        }
    }

    void OnDisable()
    {
        if (myHealth != null && myHealth.AvoidHit == TryBlock)
        {
            myHealth.AvoidHit = null;
        }
        if (moveRunning)
        {
            StopAllCoroutines();
            FinishMove();
        }
    }

    void Update()
    {
        if (moveRunning || Time.time < nextMoveTime || Interrupted() || chaseBrain == null)
        {
            return;
        }
        if (meleeAttack != null && meleeAttack.IsAttacking)
        {
            return;
        }
        Health targetHealth = chaseBrain.Target;
        if (targetHealth == null || targetHealth.IsDefeated)
        {
            return;
        }
        Bounds myBox = chaseBrain.BodyBox();
        Bounds targetBox = targetHealth.BodyBounds();
        float sideGap = targetBox.center.x - myBox.center.x;
        float bodyGap = Mathf.Abs(sideGap) - myBox.extents.x - targetBox.extents.x;
        float heightGap = targetBox.min.y - myBox.min.y;
        if (Mathf.Abs(sideGap) > 7.5f || Mathf.Abs(heightGap) > 4f)
        {
            return;   // too far away: it waits at its post
        }
        if (Mathf.Abs(heightGap) > 0.6f && Mathf.Abs(sideGap) < 6f)
        {
            StartCoroutine(LeapSlam(targetHealth));
        }
        else if (bodyGap < 1.2f)
        {
            StartCoroutine(ShieldBash(targetHealth));
        }
        else if (Random.value < 0.6f)
        {
            StartCoroutine(SwordWave(targetHealth));
        }
        else
        {
            StartCoroutine(Charge(targetHealth));
        }
    }

    // ---------------- blocking ----------------

    // Some hits from the front bounce off the knight's shield (never while it is busy with a move).
    bool TryBlock(DamageType hitType)
    {
        if (moveRunning || Interrupted() || Time.time < nextBlockTime || Random.value > blockChance)
        {
            return false;
        }
        Health targetHealth = chaseBrain != null ? chaseBrain.Target : null;
        if (targetHealth == null)
        {
            return false;
        }
        float playerSide = Mathf.Sign(targetHealth.BodyBounds().center.x - chaseBrain.BodyBox().center.x);
        if (playerSide != FacingSide())
        {
            return false;   // hit from behind: the shield is on the wrong side
        }
        nextBlockTime = Time.time + 1.2f;
        Bounds myBox = chaseBrain.BodyBox();
        SparkEffects.Burst(new Vector3(myBox.center.x + playerSide * myBox.extents.x, myBox.center.y, 0f), Color.white, new Color(0.6f, 0.8f, 1f), 10, 2.5f, 0.8f, mySprite);
        PlayerMana.PlaySound("SpellHit", 0.5f);
        GameMessage.Show("The knight blocks with its shield! Hit it from behind or while it attacks.", 2f);
        return true;
    }

    // ---------------- moves ----------------

    IEnumerator ShieldBash(Health targetHealth)
    {
        BeginMove();
        float sideDirection = SideTo(targetHealth);
        yield return WindUp(0.45f, sideDirection);
        for (int strikeNumber = 0; strikeNumber < 2 && !Interrupted(); strikeNumber++)
        {
            if (myLooks != null)
            {
                myLooks.PlayAttack();
            }
            PlayerMana.PlaySound("EnemyWindup", 0.35f);
            float lungeDone = 0f;
            bool hitDone = false;
            while (lungeDone < 0.35f && !Interrupted())
            {
                float stepSize = 4f * Time.deltaTime;
                if (!PathClear(sideDirection))
                {
                    break;
                }
                transform.position += new Vector3(sideDirection * stepSize, 0f, 0f);
                lungeDone += stepSize;
                hitDone = TryHit(targetHealth, hitDone, Knockback.EnemyMeleePush * 1.4f);
                yield return null;
            }
            yield return new WaitForSeconds(0.3f);
        }
        FinishMove();
    }

    IEnumerator SwordWave(Health targetHealth)
    {
        BeginMove();
        float sideDirection = SideTo(targetHealth);
        yield return WindUp(0.6f, sideDirection);
        if (!Interrupted())
        {
            if (myLooks != null)
            {
                myLooks.PlayAttack();
            }
            Bounds myBox = chaseBrain.BodyBox();
            Vector3 startSpot = new Vector3(myBox.center.x + sideDirection * (myBox.extents.x + 0.1f), myBox.min.y + myBox.size.y * 0.4f, 0f);
            int sortingLayer = mySprite != null ? mySprite.sortingLayerID : 0;
            int sortingOrder = mySprite != null ? mySprite.sortingOrder + 6 : 6;
            int waveDamage = meleeAttack != null ? meleeAttack.damage : 2;
            WandBolt.Shoot(startSpot, sideDirection, 6.5f, 8f, waveDamage, DamageType.Physical, myHealth.team, new Color(0.75f, 0.9f, 1f, 1f), sortingLayer, sortingOrder, myBox.min.y + 0.1f, startSpot.x);
            PlayerMana.PlaySound("EnemyWindup", 0.5f);
            yield return new WaitForSeconds(0.5f);
        }
        FinishMove();
    }

    IEnumerator Charge(Health targetHealth)
    {
        BeginMove();
        float sideDirection = SideTo(targetHealth);
        yield return WindUp(0.7f, sideDirection);
        if (myLooks != null)
        {
            myLooks.SetMoving(true);
        }
        float runDone = 0f;
        bool hitDone = false;
        while (runDone < 4f && !hitDone && !Interrupted() && PathClear(sideDirection))
        {
            float stepSize = 4.2f * Time.deltaTime;
            transform.position += new Vector3(sideDirection * stepSize, 0f, 0f);
            runDone += stepSize;
            hitDone = TryHit(targetHealth, hitDone, Knockback.EnemyMeleePush * 1.6f);
            yield return null;
        }
        if (myLooks != null)
        {
            myLooks.SetMoving(false);
        }
        yield return new WaitForSeconds(1.1f);   // out of breath: the time to hit it back
        FinishMove();
    }

    // Jumps up onto (or down from) a ledge to where the mage is standing and slams down next to him.
    IEnumerator LeapSlam(Health targetHealth)
    {
        Bounds myBox = chaseBrain.BodyBox();
        Bounds targetBox = targetHealth.BodyBounds();
        float sideDirection = SideTo(targetHealth);
        // a landing spot next to the mage, on his floor, that it can jump to without going through anything
        // (from up on a wide ledge it may have to land a few steps from him, past the end of the ledge)
        float bestX = targetBox.center.x - sideDirection * (targetBox.extents.x + myBox.extents.x + 0.15f);
        float landX = bestX;
        float landFloor = 0f;
        bool foundLanding = false;
        float[] tryOffsets = { 0f, -0.8f, 0.8f, -1.6f, 1.6f, -2.4f, 2.4f, -3.2f, 3.2f };
        foreach (float tryOffset in tryOffsets)
        {
            float tryX = bestX + tryOffset * sideDirection;
            float tryFloor;
            if (FloorFinder.FindFloor(new Vector2(tryX, targetBox.min.y + 1f), 2f, out tryFloor) && Mathf.Abs(tryFloor - targetBox.min.y) < 0.6f && ArcClear(myBox, tryX, tryFloor))
            {
                landX = tryX;
                landFloor = tryFloor;
                foundLanding = true;
                break;
            }
        }
        if (!foundLanding)
        {
            nextMoveTime = Time.time + 0.8f;   // no safe place to land: try something else soon
            yield break;
        }
        BeginMove();
        yield return WindUp(0.55f, sideDirection);
        if (!Interrupted())
        {
            float rootAboveFeet = transform.position.y - chaseBrain.BodyBox().min.y;
            if (floorKeeper != null)
            {
                rootAboveFeet = floorKeeper.RootAboveFloor;
            }
            Vector3 startSpot = transform.position;
            Vector3 endSpot = new Vector3(landX + (transform.position.x - myBox.center.x), landFloor + rootAboveFeet, startSpot.z);
            float arcTop = Mathf.Max(startSpot.y, endSpot.y) + 1.4f;
            float leapSeconds = 0.75f;
            float leapTimer = 0f;
            while (leapTimer < leapSeconds && !myHealth.IsDefeated)
            {
                leapTimer += Time.deltaTime;
                float leapShare = Mathf.Clamp01(leapTimer / leapSeconds);
                float lineHeight = Mathf.Lerp(startSpot.y, endSpot.y, leapShare);
                float bumpHeight = (arcTop - Mathf.Max(startSpot.y, endSpot.y)) * Mathf.Sin(leapShare * Mathf.PI);
                transform.position = new Vector3(Mathf.Lerp(startSpot.x, endSpot.x, leapShare), lineHeight + bumpHeight, startSpot.z);
                yield return null;
            }
            transform.position = endSpot;
            // the slam: hurts the mage if he is still close, and shakes the floor
            CameraShake.Shake(0.25f, 0.15f);
            PlayerMana.PlaySound("EnemyDeath", 0.35f);
            Bounds slamBox = chaseBrain.BodyBox();
            SparkEffects.Burst(new Vector3(slamBox.center.x, slamBox.min.y, 0f), new Color(0.8f, 0.85f, 1f), new Color(0.4f, 0.4f, 0.5f), 14, 3f, 0.9f, mySprite);
            slamBox.Expand(new Vector3(1.4f, 0.3f, 0f));
            if (!targetHealth.IsDefeated && slamBox.Intersects(targetHealth.BodyBounds()))
            {
                int slamDamage = meleeAttack != null ? meleeAttack.damage : 2;
                Knockback.NextHit(transform.position, targetHealth, Knockback.EnemyMeleePush * 1.8f);
                targetHealth.TakeDamage(slamDamage, DamageType.Physical, myHealth.team);
            }
            yield return new WaitForSeconds(0.9f);   // getting up after the landing: hit it now
        }
        FinishMove();
    }

    // ---------------- helpers ----------------

    void BeginMove()
    {
        moveRunning = true;
        chaseBrain.enabled = false;
        baseScale = transform.localScale;
    }

    void FinishMove()
    {
        moveRunning = false;
        transform.localScale = baseScale;
        if (mySprite != null)
        {
            mySprite.color = baseColor;
        }
        if (myHealth != null && !myHealth.IsDefeated && chaseBrain != null)
        {
            chaseBrain.enabled = true;
        }
        float restScale = EnemyBehavior.Current.enemySpecialMoveRestScale;
        nextMoveTime = Time.time + Random.Range(shortestRest, longestRest) * restScale;
    }

    bool Interrupted()
    {
        return myHealth == null || myHealth.IsDefeated || myHealth.IsHeld || myHealth.IsStunned;
    }

    float SideTo(Health targetHealth)
    {
        float sideDirection = Mathf.Sign(targetHealth.BodyBounds().center.x - chaseBrain.BodyBox().center.x);
        if (myLooks != null)
        {
            myLooks.Face(sideDirection > 0f);
        }
        return sideDirection;
    }

    float FacingSide()
    {
        if (mySprite == null)
        {
            return 1f;
        }
        float scaleSide = Mathf.Sign(transform.lossyScale.x);
        return mySprite.flipX ? -scaleSide : scaleSide;
    }

    // The warning: it crouches, shakes and flashes red before the move.
    IEnumerator WindUp(float windSeconds, float sideDirection)
    {
        PlayerMana.PlaySound("EnemyWindup", 0.5f);
        Vector3 startSpot = transform.position;
        float windTimer = 0f;
        while (windTimer < windSeconds && !Interrupted())
        {
            windTimer += Time.deltaTime;
            float windShare = Mathf.Clamp01(windTimer / windSeconds);
            transform.localScale = Vector3.Scale(baseScale, Vector3.Lerp(Vector3.one, new Vector3(1.06f, 0.92f, 1f), windShare));
            float shakeAmount = 0.03f * windShare;
            transform.position = startSpot + new Vector3(Random.Range(-shakeAmount, shakeAmount), 0f, 0f);
            if (mySprite != null)
            {
                bool flashOn = Mathf.Repeat(windTimer * 8f, 1f) < 0.5f;
                mySprite.color = flashOn ? new Color(1f, 0.45f, 0.4f, baseColor.a) : baseColor;
            }
            yield return null;
        }
        transform.position = startSpot;
        transform.localScale = baseScale;
        if (mySprite != null)
        {
            mySprite.color = baseColor;
        }
    }

    // hurts the mage once if the two bodies touch
    bool TryHit(Health targetHealth, bool alreadyHit, float pushAmount)
    {
        if (alreadyHit || targetHealth == null || targetHealth.IsDefeated)
        {
            return alreadyHit;
        }
        Bounds myBox = chaseBrain.BodyBox();
        myBox.Expand(new Vector3(0.25f, 0.1f, 0f));
        if (!myBox.Intersects(targetHealth.BodyBounds()))
        {
            return false;
        }
        int hitDamage = meleeAttack != null ? meleeAttack.damage : 2;
        Knockback.NextHit(transform.position, targetHealth, pushAmount);
        targetHealth.TakeDamage(hitDamage, DamageType.Physical, myHealth.team);
        return true;
    }

    // no wall ahead and floor under the next step (it never runs off a ledge)
    bool PathClear(float sideDirection)
    {
        Bounds myBox = chaseBrain.BodyBox();
        float aheadX = myBox.center.x + sideDirection * (myBox.extents.x + 0.12f);
        if (FloorFinder.IsSolidAt(new Vector2(aheadX, myBox.min.y + 0.25f)) || FloorFinder.IsSolidAt(new Vector2(aheadX, myBox.center.y)))
        {
            return false;
        }
        float aheadFloor;
        return FloorFinder.FindFloor(new Vector2(aheadX, myBox.min.y + 0.2f), 0.5f, out aheadFloor);
    }

    // nothing solid along the jump, so it never leaps through a wall or a ceiling
    bool ArcClear(Bounds myBox, float landX, float landFloor)
    {
        float startFeet = myBox.min.y;
        float topFeet = Mathf.Max(startFeet, landFloor) + 1.4f;
        for (int checkNumber = 1; checkNumber < 10; checkNumber++)
        {
            float checkShare = checkNumber / 10f;
            float checkX = Mathf.Lerp(myBox.center.x, landX, checkShare);
            float lineFeet = Mathf.Lerp(startFeet, landFloor, checkShare);
            float checkFeet = lineFeet + (topFeet - Mathf.Max(startFeet, landFloor)) * Mathf.Sin(checkShare * Mathf.PI);
            if (FloorFinder.IsSolidAt(new Vector2(checkX, checkFeet + 0.15f)) || FloorFinder.IsSolidAt(new Vector2(checkX, checkFeet + myBox.size.y * 0.5f)) || FloorFinder.IsSolidAt(new Vector2(checkX, checkFeet + myBox.size.y)))
            {
                return false;
            }
        }
        return !FloorFinder.IsSolidAt(new Vector2(landX, landFloor + myBox.size.y * 0.5f));
    }
}
