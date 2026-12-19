using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Makes every boss and mini boss (anything with "Boss" in its name, and the dragon) fight back hard:
//   Guard    raises its guard toward the mage and blocks every hit from the front. Five blocked hits
//            (four for a mini boss) break the guard and stun it. Hits from behind (jump over it) still land.
//            A blocked hit is often answered at once with a counter strike, and if the guard holds,
//            it lunges back when it lowers it.
//            Two quick hits in a row make it snap its guard up straight away.
//   Dodge    sometimes hops out of the way of a hit (not while stunned, frozen or in the middle of a move).
//   Lunge    leans back, then dashes at the mage.
//   Leap     crouches, jumps and slams down where the mage stands; the shockwave hurts anyone on the ground
//            close by (jump to avoid it). A red mark shows where it will land.
//   Volley   hops back, then throws three at once (bosses that throw).
//   Blink    the Fire Imps vanish and come back behind the mage, then strike.
//   Feint    starts a move, then steps back instead, to bait the mage into swinging.
//   Shield   a boss with a shield slams it back up early after taking a few hits while it is down.
//   Enraged  at half health it gets faster, rests less and throws more often.
// Every attack is shown first (a crouch, a lean or a mark), and no move goes through a stump or wall or
// off a ledge. The dragon keeps its own attacks but blocks some hits with its wings.
// It puts itself on every boss, so nothing is added by hand.
public class BossTactics : MonoBehaviour
{
    [Header("Avoiding hits")]
    [Tooltip("Chance to dodge a hit when the guard is not up.")]
    public float dodgeChance = 0.45f;
    [Tooltip("Seconds before it can dodge again.")]
    public float dodgeCooldown = 1f;
    [Tooltip("Blocked hits that break the guard (and stun it).")]
    public int guardBreakHits = 5;
    public float guardSeconds = 2f;
    public float guardBrokenStun = 1.2f;
    [Tooltip("Chance that a blocked hit is answered at once with a counter strike, if the mage is close.")]
    public float counterChance = 0.5f;

    [Header("Moves")]
    public float shortestRest = 1.4f;
    public float longestRest = 2.6f;
    [Tooltip("Hits taken while its shield is down before it slams the shield back up.")]
    public int shieldBackAfterHits = 5;

    Health myHealth;
    ChaseAI chaseBrain;
    MeleeAttack meleeAttack;
    CharacterLooks myLooks;
    EnemyThrower myThrower;
    SpriteRenderer mySprite;
    bool isDragon;
    bool isMiniBoss;
    bool canBlink;
    string shownName;

    bool moveRunning;
    float nextMoveTime;
    float nextDodgeTime;
    float nextCounterTime;
    float lastAttackedTime = -100f;
    string lastMove = "";
    float lastHurtTime = -100f;
    float nextSnapGuardTime;
    bool guardRaised;
    float guardSide;
    int guardBlocks;
    bool enraged;
    int hitsWhileShieldDown;
    bool shieldWasUp = true;
    Vector3 baseScale;
    Health playerHealth;

    SpriteRenderer guardRenderer;
    string popText = "";
    float popUntil;
    Vector3 popSpot;
    Color popColor = Color.white;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Setup()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
        SceneManager.sceneLoaded += WhenSceneLoaded;
        AddToEveryBoss();
    }

    static void WhenSceneLoaded(Scene loadedScene, LoadSceneMode loadMode)
    {
        AddToEveryBoss();
    }

    static void AddToEveryBoss()
    {
        foreach (Health oneHealth in FindObjectsByType<Health>(FindObjectsInactive.Include))
        {
            if (IsBoss(oneHealth) && oneHealth.GetComponent<BossTactics>() == null)
            {
                oneHealth.gameObject.AddComponent<BossTactics>();
            }
        }
    }

    public static bool IsBoss(Health oneHealth)
    {
        if (oneHealth == null || oneHealth.team != Team.Enemy)
        {
            return false;
        }
        if (oneHealth.GetComponent<DragonBoss>() != null)
        {
            return true;
        }
        string lowerName = oneHealth.name.ToLower();
        if (!lowerName.Contains("boss"))
        {
            return false;
        }
        return !lowerName.Contains("cage") && !lowerName.Contains("key") && !lowerName.Contains("crown") && !lowerName.Contains("gate");
    }

    void Awake()
    {
        myHealth = GetComponent<Health>();
        chaseBrain = GetComponent<ChaseAI>();
        meleeAttack = GetComponent<MeleeAttack>();
        myLooks = GetComponent<CharacterLooks>();
        myThrower = GetComponent<EnemyThrower>();
        mySprite = GetComponentInChildren<SpriteRenderer>();
        isDragon = GetComponent<DragonBoss>() != null;
        string lowerName = name.ToLower();
        isMiniBoss = lowerName.Contains("mini");
        canBlink = lowerName.Contains("imp");
        shownName = isDragon ? "The dragon" : "The " + name.Replace(" BOSS", "").Replace("FireImp", "Fire Imp").Replace("StoneGolem", "Stone Golem");
        if (isMiniBoss)
        {
            dodgeChance = 0.4f;
            dodgeCooldown = 1.1f;
            shortestRest = 1.6f;
            longestRest = 2.8f;
            guardBreakHits = 4;
            counterChance = 0.45f;
            guardSeconds = 1.6f;
            shieldBackAfterHits = 4;
        }
        if (isDragon)
        {
            dodgeChance = 0.25f;
            dodgeCooldown = 2.2f;
        }
        // the numbers set in Assets/Resources/Settings/Boss Settings
        BossSettings bossSettings = BossSettings.Current;
        if (isDragon)
        {
            dodgeChance = bossSettings.dragonWingBlockChance;
        }
        else if (isMiniBoss)
        {
            dodgeChance = bossSettings.miniBossDodgeChance;
            guardBreakHits = bossSettings.miniBossGuardBreakHits;
            counterChance = bossSettings.miniBossCounterChance;
        }
        else
        {
            dodgeChance = bossSettings.bossDodgeChance;
            guardBreakHits = bossSettings.bossGuardBreakHits;
            counterChance = bossSettings.bossCounterChance;
        }
        // each level's bosses fight a little harder than the level before
        if (lowerName.Contains("skeleton"))
        {
            dodgeChance = bossSettings.skeletonDodgeChance;
            guardBreakHits = bossSettings.skeletonGuardBreakHits;
            counterChance = bossSettings.skeletonCounterChance;
            shieldBackAfterHits = bossSettings.skeletonShieldBackAfterHits;
            guardSeconds = 1.4f;
        }
        else if (lowerName.Contains("imp"))
        {
            dodgeChance = bossSettings.fireImpDodgeChance;
            guardBreakHits = bossSettings.fireImpGuardBreakHits;
            counterChance = bossSettings.fireImpCounterChance;
        }
        else if (lowerName.Contains("golem"))
        {
            dodgeChance = bossSettings.stoneGolemDodgeChance;
            guardBreakHits = bossSettings.stoneGolemGuardBreakHits;
            counterChance = bossSettings.stoneGolemCounterChance;
            guardSeconds = 2.4f;
        }
        nextMoveTime = Time.time + 1.5f;
    }

    void OnEnable()
    {
        if (myHealth == null)
        {
            myHealth = GetComponent<Health>();
        }
        if (myHealth != null)
        {
            myHealth.AvoidHit = AvoidHit;
            myHealth.WasHurt += WhenHurt;
            myHealth.WasBlocked += WhenAttacked;
        }
    }

    void OnDisable()
    {
        if (myHealth != null)
        {
            myHealth.AvoidHit = null;
            myHealth.WasHurt -= WhenHurt;
            myHealth.WasBlocked -= WhenAttacked;
        }
        StopAllCoroutines();
        LowerGuard();
        if (moveRunning)
        {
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

    // ---------------- blocking and dodging ----------------

    void WhenAttacked()
    {
        lastAttackedTime = Time.time;
    }

    bool AvoidHit(DamageType hitType)
    {
        lastAttackedTime = Time.time;
        if (!CanReact())
        {
            return false;
        }
        if (guardRaised && PlayerOnSide(guardSide))
        {
            guardBlocks = guardBlocks + 1;
            PlayerMana.PlaySound("SpellHit", 0.5f);
            Bounds myBox = myHealth.BodyBounds();
            SparkEffects.Burst(new Vector3(myBox.center.x + guardSide * myBox.extents.x, myBox.center.y, 0f), Color.white, new Color(0.6f, 0.8f, 1f), 10, 2.5f, 0.8f, mySprite);
            if (guardBlocks >= guardBreakHits)
            {
                BreakGuard();
            }
            else
            {
                Pop("Blocked!", new Color(0.75f, 0.85f, 1f));
                TryCounter();
            }
            return true;
        }
        if (Time.time < nextDodgeTime || moveRunning)
        {
            return false;   // in the middle of an attack it can't get out of the way: the time to hit it
        }
        float chanceNow = enraged ? dodgeChance * 1.3f : dodgeChance;
        if (Random.value > chanceNow)
        {
            return false;
        }
        nextDodgeTime = Time.time + dodgeCooldown;
        if (isDragon)
        {
            Pop("Wing block!", new Color(1f, 0.75f, 0.4f));
            SparkEffects.Burst(myHealth.BodyBounds().center, new Color(1f, 0.7f, 0.3f), new Color(0.6f, 0.2f, 0.05f), 10, 2.5f, 0.9f, mySprite);
            PlayerMana.PlaySound("SpellHit", 0.5f);
            return true;
        }
        if (chaseBrain == null || !chaseBrain.enabled)
        {
            return false;
        }
        StartCoroutine(DodgeAway());
        return true;
    }

    // a blocked hit can be answered straight away: a quick strike at a mage standing close
    void TryCounter()
    {
        Health targetHealth = FindPlayer();
        if (targetHealth == null || Time.time < nextCounterTime || Random.value > counterChance)
        {
            return;
        }
        Bounds myBox = myHealth.BodyBounds();
        Bounds playerBox = targetHealth.BodyBounds();
        float reachGap = Mathf.Abs(playerBox.center.x - myBox.center.x) - myBox.extents.x - playerBox.extents.x;
        if (reachGap > 0.9f)
        {
            return;
        }
        nextCounterTime = Time.time + 0.9f;
        if (myLooks != null)
        {
            myLooks.PlayAttack();
        }
        Knockback.NextHit(transform.position, targetHealth, Knockback.BossMeleePush);
        targetHealth.TakeDamage(Mathf.Max(1, MeleeDamage()), DamageType.Physical, myHealth.team);
        Pop("Counter!", new Color(1f, 0.5f, 0.4f));
        SparkEffects.Burst(playerBox.center, Color.white, new Color(1f, 0.4f, 0.3f), 8, 2f, 0.7f, mySprite);
    }

    bool CanReact()
    {
        if (myHealth == null || myHealth.IsDefeated || myHealth.IsHeld || myHealth.IsStunned)
        {
            return false;   // frozen by Frost Shatter, held by roots or locked in its cage: no blocking or dodging
        }
        Health targetHealth = FindPlayer();
        if (targetHealth == null)
        {
            return false;
        }
        return Mathf.Abs(targetHealth.BodyBounds().center.x - myHealth.BodyBounds().center.x) < 10f;
    }

    bool PlayerOnSide(float sideDirection)
    {
        Health targetHealth = FindPlayer();
        if (targetHealth == null)
        {
            return false;
        }
        float playerSide = targetHealth.BodyBounds().center.x - myHealth.BodyBounds().center.x;
        return Mathf.Abs(playerSide) < 0.15f || Mathf.Sign(playerSide) == sideDirection;
    }

    void BreakGuard()
    {
        LowerGuard();
        myHealth.Stun(guardBrokenStun);
        Pop("Guard broken!", new Color(1f, 0.85f, 0.3f));
        GameMessage.Show(shownName + "'s guard is broken! Hit it now!", 2f);
        PlayerMana.PlaySound("EnemyDeath", 0.4f);
        SparkEffects.Burst(myHealth.BodyBounds().center, new Color(1f, 0.9f, 0.4f), new Color(0.7f, 0.5f, 0.1f), 16, 3f, 1f, mySprite);
    }

    void WhenHurt()
    {
        lastAttackedTime = Time.time;
        // two quick hits in a row: it snaps its guard up at once, so mashing the attack button stops working
        bool quickSecondHit = Time.time - lastHurtTime < 1f;
        lastHurtTime = Time.time;
        if (quickSecondHit && !moveRunning && !isDragon && Time.time >= nextSnapGuardTime && FreeToMove() && myHealth.CurrentHealth > 0)
        {
            nextSnapGuardTime = Time.time + 3f;
            lastMove = "Guard";
            StartCoroutine(GuardUp());
        }
        if (myHealth.hasShield && !myHealth.ShieldUp())
        {
            hitsWhileShieldDown = hitsWhileShieldDown + 1;
            int hitsAllowed = enraged ? shieldBackAfterHits - 1 : shieldBackAfterHits;
            if (hitsWhileShieldDown >= hitsAllowed && !myHealth.IsDefeated && !myHealth.IsStunned)
            {
                myHealth.RaiseShieldNow();
                hitsWhileShieldDown = 0;
                Pop("Shield up!", new Color(1f, 0.6f, 0.3f));
                GameMessage.Show(shownName + " slams its shield back up! Break it again.", 2.5f);
                PlayerMana.PlaySound("EnemyWindup", 0.6f);
                SparkEffects.Burst(myHealth.BodyBounds().center, new Color(1f, 0.8f, 0.4f), new Color(0.8f, 0.3f, 0.1f), 14, 2.5f, 1f, mySprite);
            }
        }
        if (!enraged && !myHealth.IsDefeated && myHealth.CurrentHealth <= myHealth.maxHealth / 2)
        {
            Enrage();
        }
    }

    void Enrage()
    {
        enraged = true;
        shortestRest = shortestRest * 0.65f;
        longestRest = longestRest * 0.65f;
        dodgeCooldown = dodgeCooldown * 0.8f;
        if (chaseBrain != null)
        {
            chaseBrain.moveSpeed = chaseBrain.moveSpeed * 1.25f;
        }
        if (myThrower != null)
        {
            myThrower.throwEvery = myThrower.throwEvery * 0.7f;
        }
        Pop("Enraged!", new Color(1f, 0.35f, 0.3f));
        GameMessage.Show(shownName + " is enraged!", 2.5f);
        PlayerMana.PlaySound("EnemyWindup", 0.8f);
        SparkEffects.Burst(myHealth.BodyBounds().center, new Color(1f, 0.3f, 0.2f), new Color(0.5f, 0.05f, 0.05f), 24, 3.5f, 1.2f, mySprite);
    }

    // ---------------- choosing a move ----------------

    void Update()
    {
        if (myHealth == null || myHealth.IsDefeated)
        {
            LowerGuard();
            return;
        }
        if (myHealth.hasShield)
        {
            bool shieldNow = myHealth.ShieldUp();
            if (shieldNow && !shieldWasUp)
            {
                hitsWhileShieldDown = 0;
            }
            shieldWasUp = shieldNow;
        }
        if (guardRaised)
        {
            UpdateGuardLook();
        }
        if (isDragon || moveRunning || !FreeToMove() || Time.time < nextMoveTime)
        {
            return;
        }
        Health targetHealth = chaseBrain.Target;
        float sideGap = Mathf.Abs(targetHealth.BodyBounds().center.x - chaseBrain.BodyBox().center.x);
        bool canWalk = chaseBrain.moveStyle == ChaseAI.MoveStyle.Walk;
        bool canFly = chaseBrain.moveStyle == ChaseAI.MoveStyle.Fly;
        bool shieldIsDown = !myHealth.hasShield || !myHealth.ShieldUp();

        // a list of the moves that make sense from here, then one picked at random
        string[] pickList = new string[8];
        int pickCount = 0;
        // it only guards when the mage is close and has just been hitting at it, and never twice in a row
        bool beingAttacked = Time.time - lastAttackedTime < 2.5f;
        if (sideGap < 2.5f && beingAttacked && lastMove != "Guard")
        {
            pickList[pickCount] = "Guard";
            pickCount = pickCount + 1;
            if (shieldIsDown)
            {
                pickList[pickCount] = "Guard";   // with its shield down it guards much more
                pickCount = pickCount + 1;
            }
        }
        if ((canWalk || canFly) && sideGap > 1.1f && sideGap < 4.5f)
        {
            pickList[pickCount] = "Lunge";
            pickCount = pickCount + 1;
        }
        if (canWalk && sideGap > 1.4f && sideGap < 5.5f)
        {
            pickList[pickCount] = "Leap";
            pickCount = pickCount + 1;
        }
        if (myThrower != null && myThrower.projectile != null && sideGap > 1.5f)
        {
            pickList[pickCount] = "Volley";
            pickCount = pickCount + 1;
        }
        if (canBlink && sideGap > 0.8f && sideGap < 6f)
        {
            pickList[pickCount] = "Blink";
            pickCount = pickCount + 1;
        }
        if ((canWalk || canFly) && sideGap < 3f)
        {
            pickList[pickCount] = "Feint";
            pickCount = pickCount + 1;
        }
        if (pickCount == 0)
        {
            nextMoveTime = Time.time + 0.5f;
            return;
        }
        string chosenMove = pickList[Random.Range(0, pickCount)];
        lastMove = chosenMove;
        if (chosenMove == "Guard")
        {
            StartCoroutine(GuardUp());
        }
        else if (chosenMove == "Lunge")
        {
            StartCoroutine(LungeAt(true));
        }
        else if (chosenMove == "Leap")
        {
            StartCoroutine(LeapSlam());
        }
        else if (chosenMove == "Volley")
        {
            StartCoroutine(BackAndVolley());
        }
        else if (chosenMove == "Blink")
        {
            StartCoroutine(BlinkBehind());
        }
        else
        {
            StartCoroutine(Feint());
        }
    }

    bool FreeToMove()
    {
        if (chaseBrain == null || myHealth.IsHeld || myHealth.IsStunned)
        {
            return false;
        }
        if (!chaseBrain.enabled)
        {
            return false;   // something else (going home after the mage fell back) is moving it
        }
        if (meleeAttack != null && meleeAttack.IsAttacking)
        {
            return false;
        }
        return chaseBrain.IsChasing && chaseBrain.Target != null && !chaseBrain.Target.IsDefeated;
    }

    void BeginMove()
    {
        moveRunning = true;
        baseScale = transform.localScale;
        chaseBrain.enabled = false;
    }

    void EndMove(float restScale)
    {
        transform.localScale = baseScale;
        moveRunning = false;
        if (!myHealth.IsDefeated)
        {
            chaseBrain.enabled = true;
        }
        nextMoveTime = Time.time + Random.Range(shortestRest, longestRest) * restScale;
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

    float SideTo(Health targetHealth)
    {
        float sideGap = targetHealth.BodyBounds().center.x - chaseBrain.BodyBox().center.x;
        return sideGap >= 0f ? 1f : -1f;
    }

    // ---------------- the moves ----------------

    IEnumerator GuardUp()
    {
        BeginMove();
        Health targetHealth = chaseBrain.Target;
        guardSide = SideTo(targetHealth);
        Face(guardSide);
        baseScale = transform.localScale;
        guardRaised = true;
        guardBlocks = 0;
        ShowGuard(true);
        PlayerMana.PlaySound("MenuClick", 0.5f);
        float guardTimer = 0f;
        float guardLength = guardSeconds * Random.Range(0.8f, 1.2f);
        while (guardTimer < guardLength && guardRaised && !Interrupted())
        {
            guardTimer += Time.deltaTime;
            yield return null;
        }
        bool guardHeld = guardRaised && !Interrupted();
        LowerGuard();
        if (guardHeld && guardBlocks > 0)
        {
            // it blocked and the guard held: strike back straight away
            moveRunning = false;
            yield return LungeAt(false);
            yield break;
        }
        EndMove(0.6f);
    }

    void LowerGuard()
    {
        guardRaised = false;
        ShowGuard(false);
    }

    IEnumerator LungeAt(bool fullWindUp)
    {
        BeginMove();
        Health targetHealth = chaseBrain.Target;
        if (targetHealth == null)
        {
            EndMove(1f);
            yield break;
        }
        float sideDirection = SideTo(targetHealth);
        yield return WindUp(fullWindUp ? 0.45f : 0.25f, new Vector3(0.88f, 1.1f, 1f), sideDirection);
        if (!Interrupted())
        {
            if (myLooks != null)
            {
                myLooks.SetMoving(true);
                myLooks.PlayAttack();
            }
            float dashSpeed = enraged ? 9f : 7.5f;
            float dashDone = 0f;
            bool hitDone = false;
            bool flyDash = chaseBrain.moveStyle == ChaseAI.MoveStyle.Fly;
            Vector3 dashDirection = new Vector3(sideDirection, 0f, 0f);
            if (flyDash)
            {
                dashDirection = (targetHealth.BodyBounds().center - chaseBrain.BodyBox().center).normalized;
            }
            while (dashDone < 4f && !hitDone && !Interrupted())
            {
                float stepSize = dashSpeed * Time.deltaTime;
                Bounds dashBox = chaseBrain.BodyBox();
                if (flyDash)
                {
                    if (SolidHit(dashBox.center, dashDirection, dashBox.extents.x + stepSize + 0.05f))
                    {
                        break;
                    }
                }
                else if (!PathClear(sideDirection, dashBox.min.y))
                {
                    break;
                }
                if (!WithinHome(transform.position.x + dashDirection.x * stepSize))
                {
                    break;
                }
                transform.position += dashDirection * stepSize;
                dashDone += stepSize;
                if (Random.value < 0.4f)
                {
                    SparkEffects.MakeSpark(dashBox.center, new Vector3(-sideDirection, 0.3f, 0f), new Color(1f, 1f, 1f, 0.6f), 0.25f, 0.6f, 0f, mySprite);
                }
                hitDone = TryHit(targetHealth, 1);
                yield return null;
            }
            if (myLooks != null)
            {
                myLooks.SetMoving(false);
            }
            yield return new WaitForSeconds(enraged ? 0.4f : 0.6f);   // a short moment to hit back
        }
        EndMove(1f);
    }

    IEnumerator LeapSlam()
    {
        BeginMove();
        Health targetHealth = chaseBrain.Target;
        float sideDirection = SideTo(targetHealth);
        float startFeet = chaseBrain.BodyBox().min.y;
        float landX = Mathf.Clamp(targetHealth.BodyBounds().center.x, HomeX() - HomeReach(), HomeX() + HomeReach());
        float bodyToCenter = chaseBrain.BodyBox().center.x - transform.position.x;
        StartCoroutine(LandingMark(new Vector3(landX, startFeet + 0.05f, 0f), 0.6f));
        yield return WindUp(0.6f, new Vector3(1.15f, 0.8f, 1f), sideDirection);
        if (!Interrupted())
        {
            float startHeight = transform.position.y;
            float leapSeconds = 0.7f;
            float leapTimer = 0f;
            float leapDistance = Mathf.Abs(landX - (transform.position.x + bodyToCenter));
            while (leapTimer < leapSeconds && !Interrupted())
            {
                leapTimer += Time.deltaTime;
                float leapShare = Mathf.Clamp01(leapTimer / leapSeconds);
                Vector3 leapSpot = transform.position;
                if (PathClear(sideDirection, startFeet))
                {
                    leapSpot.x += sideDirection * (leapDistance / leapSeconds) * Time.deltaTime;
                }
                leapSpot.y = startHeight + Mathf.Sin(leapShare * Mathf.PI) * 1.5f;
                transform.position = leapSpot;
                yield return null;
            }
            transform.position = new Vector3(transform.position.x, startHeight, transform.position.z);
            if (!myHealth.IsDefeated)
            {
                // the shockwave along the ground
                Bounds landBox = chaseBrain.BodyBox();
                Vector3 groundSpot = new Vector3(landBox.center.x, landBox.min.y + 0.05f, 0f);
                SparkEffects.Burst(groundSpot, new Color(0.9f, 0.8f, 0.6f), new Color(0.45f, 0.35f, 0.25f), 20, 3.5f, 1f, mySprite);
                PlayerMana.PlaySound("ThrowWhoosh", 0.7f);
                CameraShake.Shake(0.35f, 0.22f);   // the ground shakes when it lands
                Bounds playerBox = targetHealth.BodyBounds();
                bool playerOnGround = playerBox.min.y < landBox.min.y + 0.35f;
                if (playerOnGround && Mathf.Abs(playerBox.center.x - landBox.center.x) < 1.5f)
                {
                    Knockback.NextHit(landBox.center, targetHealth, Knockback.BossStompPush);
                    targetHealth.TakeDamage(Mathf.Max(1, MeleeDamage()), DamageType.Physical, myHealth.team);
                }
            }
            yield return new WaitForSeconds(0.7f);   // it takes a moment to get up after a slam
        }
        EndMove(1f);
    }

    IEnumerator BackAndVolley()
    {
        BeginMove();
        Health targetHealth = chaseBrain.Target;
        float awayDirection = -SideTo(targetHealth);
        yield return HopTo(awayDirection, 1.4f, 0.35f, 0.5f);
        if (!Interrupted() && targetHealth != null && !targetHealth.IsDefeated)
        {
            Face(-awayDirection);
            if (myLooks != null)
            {
                myLooks.PlayAttack();
            }
            float throwSpeed = myThrower.throwSpeed > 0f ? myThrower.throwSpeed : 0f;
            float fromX = transform.position.x;
            myThrower.SetDamageOn(EnemyProjectile.ThrowFromScreenEdge(myThrower.projectile, fromX, targetHealth, throwSpeed, -12f));
            myThrower.SetDamageOn(EnemyProjectile.ThrowFromScreenEdge(myThrower.projectile, fromX, targetHealth, throwSpeed, 0f));
            myThrower.SetDamageOn(EnemyProjectile.ThrowFromScreenEdge(myThrower.projectile, fromX, targetHealth, throwSpeed, 12f));
            PlayerMana.PlaySound("ThrowWhoosh", 0.6f);
            yield return new WaitForSeconds(0.5f);
        }
        EndMove(1f);
    }

    IEnumerator BlinkBehind()
    {
        BeginMove();
        Health targetHealth = chaseBrain.Target;
        float sideDirection = SideTo(targetHealth);
        Bounds playerBox = targetHealth.BodyBounds();
        float bodyToCenter = chaseBrain.BodyBox().center.x - transform.position.x;
        float behindX = playerBox.center.x + sideDirection * (chaseBrain.BodyBox().extents.x + playerBox.extents.x + 0.5f);
        float myFeet = chaseBrain.BodyBox().min.y;
        float groundHeight;
        if (!WithinHome(behindX - bodyToCenter) || !FindGround(behindX, playerBox.min.y, out groundHeight) || Mathf.Abs(groundHeight - myFeet) > 0.3f)
        {
            moveRunning = false;
            yield return LungeAt(true);   // no room behind the mage: a plain lunge instead
            yield break;
        }
        // vanish
        PlayerMana.PlaySound("EnemyWindup", 0.6f);
        Bounds goneBox = chaseBrain.BodyBox();
        SparkEffects.Burst(goneBox.center, new Color(1f, 0.55f, 0.2f), new Color(0.4f, 0.1f, 0.4f), 16, 2.5f, 1f, mySprite);
        float fadeTimer = 0f;
        while (fadeTimer < 0.25f && !Interrupted())
        {
            fadeTimer += Time.deltaTime;
            transform.localScale = baseScale * Mathf.Lerp(1f, 0.05f, fadeTimer / 0.25f);
            yield return null;
        }
        if (Interrupted())
        {
            EndMove(1f);
            yield break;
        }
        transform.position = new Vector3(behindX - bodyToCenter, transform.position.y, transform.position.z);
        Face(-sideDirection);
        yield return new WaitForSeconds(0.2f);
        // come back behind the mage
        SparkEffects.Burst(chaseBrain.BodyBox().center, new Color(1f, 0.55f, 0.2f), new Color(0.4f, 0.1f, 0.4f), 16, 2.5f, 1f, mySprite);
        float growTimer = 0f;
        while (growTimer < 0.2f)
        {
            growTimer += Time.deltaTime;
            transform.localScale = baseScale * Mathf.Lerp(0.05f, 1f, growTimer / 0.2f);
            yield return null;
        }
        transform.localScale = baseScale;
        yield return new WaitForSeconds(enraged ? 0.3f : 0.4f);   // the moment to turn around and hit it
        moveRunning = false;
        chaseBrain.enabled = true;
        yield return LungeAt(false);
    }

    IEnumerator Feint()
    {
        BeginMove();
        Health targetHealth = chaseBrain.Target;
        float sideDirection = SideTo(targetHealth);
        yield return WindUp(0.4f, new Vector3(0.88f, 1.1f, 1f), sideDirection);
        if (!Interrupted())
        {
            yield return HopTo(-sideDirection, 1f, 0.25f, 0.3f);
            Face(sideDirection);
        }
        EndMove(0.4f);   // ready again quickly, to catch a mage who swung at nothing
    }

    IEnumerator DodgeAway()
    {
        bool wasRunning = moveRunning;
        BeginMove();
        Health targetHealth = FindPlayer();
        float awayDirection = targetHealth != null ? -SideTo(targetHealth) : 1f;
        Pop("Dodged!", new Color(0.7f, 1f, 0.7f));
        PlayerMana.PlaySound("ThrowWhoosh", 0.4f);
        float feetHeight = chaseBrain.BodyBox().min.y;
        if (!PathClear(awayDirection, feetHeight) || !WithinHome(transform.position.x + awayDirection * 0.3f))
        {
            awayDirection = -awayDirection;   // a wall behind it: it rolls past the mage instead
        }
        yield return HopTo(awayDirection, 1.3f, 0.3f, 0.35f);
        if (targetHealth != null)
        {
            Face(SideTo(targetHealth));
        }
        moveRunning = wasRunning;
        EndMove(0.5f);
    }

    // ---------------- small pieces ----------------

    // a quick hop sideways that stops at stumps, walls and ledges
    IEnumerator HopTo(float sideDirection, float hopDistance, float hopSeconds, float hopHeight)
    {
        float startHeight = transform.position.y;
        float startFeet = chaseBrain.BodyBox().min.y;
        float hopTimer = 0f;
        while (hopTimer < hopSeconds && !Interrupted())
        {
            hopTimer += Time.deltaTime;
            float hopShare = Mathf.Clamp01(hopTimer / hopSeconds);
            Vector3 hopSpot = transform.position;
            float stepSize = (hopDistance / hopSeconds) * Time.deltaTime;
            bool flyer = chaseBrain.moveStyle == ChaseAI.MoveStyle.Fly;
            if ((flyer || PathClear(sideDirection, startFeet)) && WithinHome(hopSpot.x + sideDirection * stepSize))
            {
                hopSpot.x += sideDirection * stepSize;
            }
            hopSpot.y = startHeight + Mathf.Sin(hopShare * Mathf.PI) * hopHeight;
            transform.position = hopSpot;
            yield return null;
        }
        transform.position = new Vector3(transform.position.x, startHeight, transform.position.z);
    }

    // the warning before an attack: squash or stretch, shake a little and growl
    IEnumerator WindUp(float windSeconds, Vector3 squashShape, float sideDirection)
    {
        Face(sideDirection);
        baseScale = transform.localScale;
        PlayerMana.PlaySound("EnemyWindup", 0.55f);
        Vector3 startSpot = transform.position;
        float windTimer = 0f;
        while (windTimer < windSeconds)
        {
            if (Interrupted())
            {
                break;
            }
            windTimer += Time.deltaTime;
            float windShare = Mathf.Clamp01(windTimer / windSeconds);
            transform.localScale = Vector3.Scale(baseScale, Vector3.Lerp(Vector3.one, squashShape, windShare));
            float shakeAmount = 0.03f * windShare;
            transform.position = startSpot + new Vector3(Random.Range(-shakeAmount, shakeAmount), 0f, 0f);
            yield return null;
        }
        transform.position = startSpot;
        transform.localScale = baseScale;
    }

    // a red mark on the ground where a leap will land
    IEnumerator LandingMark(Vector3 markSpot, float markSeconds)
    {
        float markTimer = 0f;
        while (markTimer < markSeconds + 0.6f)
        {
            markTimer += 0.08f;
            Vector3 sparkSpot = markSpot + new Vector3(Random.Range(-0.7f, 0.7f), 0f, 0f);
            SparkEffects.MakeSpark(sparkSpot, new Vector3(0f, 0.6f, 0f), new Color(1f, 0.2f, 0.15f, 0.9f), 0.3f, 0.7f, 0f, mySprite);
            yield return new WaitForSeconds(0.08f);
        }
    }

    bool TryHit(Health targetHealth, int extraReach)
    {
        if (targetHealth == null || targetHealth.IsDefeated)
        {
            return false;
        }
        Bounds myBox = chaseBrain.BodyBox();
        myBox.Expand(0.1f * extraReach);
        if (!myBox.Intersects(targetHealth.BodyBounds()))
        {
            return false;
        }
        DamageType hitType = meleeAttack != null ? meleeAttack.damageType : DamageType.Physical;
        Knockback.NextHit(transform.position, targetHealth, Knockback.BossMeleePush);
        targetHealth.TakeDamage(Mathf.Max(1, MeleeDamage()), hitType, myHealth.team);
        return true;
    }

    int MeleeDamage()
    {
        return meleeAttack != null ? meleeAttack.damage : 1;
    }

    float HomeX()
    {
        return chaseBrain.HomePosition.x;
    }

    float HomeReach()
    {
        return chaseBrain.stayNearHome + 0.5f;   // the same area it chases in, so it never ends up stuck outside it
    }

    bool WithinHome(float spotX)
    {
        return Mathf.Abs(spotX - HomeX()) <= HomeReach();
    }

    Health FindPlayer()
    {
        if (playerHealth != null)
        {
            return playerHealth;
        }
        foreach (Health oneHealth in Health.All)
        {
            if (oneHealth != null && oneHealth.team == Team.Player)
            {
                playerHealth = oneHealth;
            }
        }
        return playerHealth;
    }

    // ground under a spot, found by looking down from a little above the given height
    bool FindGround(float spotX, float nearHeight, out float groundHeight)
    {
        groundHeight = nearHeight;
        Vector2 rayStart = new Vector2(spotX, nearHeight + 0.5f);
        RaycastHit2D[] rayHits = Physics2D.RaycastAll(rayStart, Vector2.down, 1.5f);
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
            groundHeight = rayHit.point.y;
            return true;
        }
        return false;
    }

    // True if it can move this way at this feet height: nothing solid (a stump, a wall, a gate)
    // in front of its body, and ground under its front foot.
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

    // ---------------- what the player sees ----------------

    // a real shield held up in front of the boss while its guard is up (bone for the skeleton,
    // dark iron for the fire imp, stone for the golem), drawn in code so no picture file is needed
    static readonly System.Collections.Generic.Dictionary<string, Sprite> shieldPictures = new System.Collections.Generic.Dictionary<string, Sprite>();

    static Sprite ShieldPicture(string shieldStyle)
    {
        Sprite madePicture;
        if (shieldPictures.TryGetValue(shieldStyle, out madePicture) && madePicture != null)
        {
            return madePicture;
        }
        Color faceColor = new Color(0.62f, 0.65f, 0.7f);
        Color rimColor = new Color(0.25f, 0.26f, 0.3f);
        Color studColor = new Color(0.85f, 0.75f, 0.35f);
        if (shieldStyle == "round")
        {
            faceColor = new Color(0.62f, 0.63f, 0.66f);
            rimColor = new Color(0.3f, 0.31f, 0.34f);
            studColor = new Color(0.85f, 0.86f, 0.9f);
        }
        else if (shieldStyle == "bone")
        {
            faceColor = new Color(0.88f, 0.84f, 0.72f);
            rimColor = new Color(0.42f, 0.33f, 0.24f);
            studColor = new Color(0.55f, 0.5f, 0.42f);
        }
        else if (shieldStyle == "fire")
        {
            faceColor = new Color(0.3f, 0.22f, 0.2f);
            rimColor = new Color(1f, 0.5f, 0.15f);
            studColor = new Color(1f, 0.8f, 0.3f);
        }
        else if (shieldStyle == "stone")
        {
            faceColor = new Color(0.5f, 0.48f, 0.45f);
            rimColor = new Color(0.28f, 0.26f, 0.24f);
            studColor = new Color(0.35f, 0.6f, 0.75f);
        }
        const int pictureWidth = 48;
        const int pictureHeight = 64;
        Texture2D shieldTexture = new Texture2D(pictureWidth, pictureHeight, TextureFormat.RGBA32, false);
        shieldTexture.filterMode = FilterMode.Point;
        shieldTexture.wrapMode = TextureWrapMode.Clamp;
        for (int pixelY = 0; pixelY < pictureHeight; pixelY++)
        {
            for (int pixelX = 0; pixelX < pictureWidth; pixelX++)
            {
                // a heater shield: straight sides at the top, curving to a point at the bottom
                float sideShare = Mathf.Abs(pixelX - (pictureWidth - 1) * 0.5f) / (pictureWidth * 0.5f);
                float heightShare = pixelY / (float)(pictureHeight - 1);
                float halfWidthHere = heightShare > 0.45f ? 1f : Mathf.Sqrt(Mathf.Clamp01(heightShare / 0.45f));
                bool insideShield = sideShare <= halfWidthHere && heightShare < 0.97f;
                bool onRim = insideShield && (sideShare > halfWidthHere - 0.16f || heightShare > 0.9f || heightShare < 0.06f);
                if (shieldStyle == "round")
                {
                    // the skeleton's own round iron shield, seen from the front: an eight-sided plate with a dark rim
                    Vector2 fromMiddle = new Vector2((pixelX - (pictureWidth - 1) * 0.5f) / (pictureWidth * 0.5f), (pixelY - (pictureHeight - 1) * 0.5f) / (pictureWidth * 0.5f));
                    float octagonSize = Mathf.Max(Mathf.Max(Mathf.Abs(fromMiddle.x), Mathf.Abs(fromMiddle.y)), (Mathf.Abs(fromMiddle.x) + Mathf.Abs(fromMiddle.y)) * 0.75f);
                    insideShield = octagonSize <= 0.98f;
                    onRim = insideShield && octagonSize > 0.82f;
                }
                float studGap = Vector2.Distance(new Vector2(pixelX, pixelY), new Vector2((pictureWidth - 1) * 0.5f, shieldStyle == "round" ? (pictureHeight - 1) * 0.5f : pictureHeight * 0.58f));
                Color pixelColor = Color.clear;
                if (insideShield)
                {
                    float shade = 0.85f + 0.3f * (1f - sideShare) * heightShare;
                    pixelColor = onRim ? rimColor : faceColor * shade;
                    if (studGap < 5f)
                    {
                        pixelColor = studColor;
                    }
                    pixelColor.a = 1f;
                }
                shieldTexture.SetPixel(pixelX, pixelY, pixelColor);
            }
        }
        shieldTexture.Apply();
        madePicture = Sprite.Create(shieldTexture, new Rect(0, 0, pictureWidth, pictureHeight), new Vector2(0.5f, 0.5f), pictureHeight);
        shieldPictures[shieldStyle] = madePicture;
        return madePicture;
    }

    string ShieldStyleName()
    {
        string lowerName = name.ToLower();
        if (lowerName.Contains("skeleton"))
        {
            return OwnShieldParts().Length > 0 ? "round" : "bone";
        }
        if (lowerName.Contains("imp"))
        {
            return "fire";
        }
        if (lowerName.Contains("golem"))
        {
            return "stone";
        }
        return "iron";
    }

    // The boss's own shield model (the skeleton carries a round shield at its side).
    Renderer[] ownShieldParts;

    Renderer[] OwnShieldParts()
    {
        if (ownShieldParts == null)
        {
            System.Collections.Generic.List<Renderer> foundParts = new System.Collections.Generic.List<Renderer>();
            foreach (Renderer onePart in GetComponentsInChildren<Renderer>(true))
            {
                string partName = onePart.name.ToLower();
                if (partName.Contains("shield") && !partName.Contains("bubble") && !partName.Contains("ring") && onePart.name != "Boss Guard")
                {
                    foundParts.Add(onePart);
                }
            }
            ownShieldParts = foundParts.ToArray();
        }
        return ownShieldParts;
    }

    void ShowGuard(bool showIt)
    {
        // while the guard is up its own shield moves from its side to in front of it (the drawn one shows there)
        foreach (Renderer onePart in OwnShieldParts())
        {
            if (onePart != null)
            {
                onePart.enabled = !showIt;
            }
        }
        if (!showIt)
        {
            if (guardRenderer != null)
            {
                guardRenderer.enabled = false;
            }
            return;
        }
        if (guardRenderer == null)
        {
            GameObject guardObject = new GameObject("Boss Guard");
            guardObject.transform.SetParent(transform, true);
            guardRenderer = guardObject.AddComponent<SpriteRenderer>();
            guardRenderer.sprite = ShieldPicture(ShieldStyleName());
            if (mySprite != null)
            {
                guardRenderer.sharedMaterial = mySprite.sharedMaterial;   // lit the same way as the boss
            }
            EnemyProjectile.DrawInFront(guardRenderer);
        }
        guardRenderer.enabled = true;
        UpdateGuardLook();
    }

    void UpdateGuardLook()
    {
        if (guardRenderer == null || myHealth == null)
        {
            return;
        }
        Bounds myBox = myHealth.BodyBounds();
        Transform guardTransform = guardRenderer.transform;
        // held up at chest height on the side the mage is on, a little in front of the body
        bool roundShield = ShieldStyleName() == "round";
        float wantHeight = Mathf.Clamp(myBox.size.y * (roundShield ? 0.38f : 0.55f), 0.45f, 1.6f);
        float wantWidth = wantHeight * 0.75f;   // the picture is 3 wide by 4 tall (the round shield sits in its middle)
        if (roundShield)
        {
            wantHeight = wantHeight * 4f / 3f;
            wantWidth = wantHeight * 0.75f;
        }
        guardTransform.position = new Vector3(myBox.center.x + guardSide * (myBox.extents.x * 0.75f), myBox.center.y + myBox.size.y * (roundShield ? -0.02f : 0.08f), transform.position.z - 0.1f);
        guardTransform.rotation = Quaternion.Euler(0f, 0f, -6f * guardSide);
        Vector3 parentScale = transform.lossyScale;
        Vector2 spriteSize = guardRenderer.sprite != null ? (Vector2)guardRenderer.sprite.bounds.size : Vector2.one;
        guardTransform.localScale = new Vector3(
            wantWidth / Mathf.Max(0.001f, spriteSize.x * Mathf.Abs(parentScale.x)),
            wantHeight / Mathf.Max(0.001f, spriteSize.y * Mathf.Abs(parentScale.y)),
            1f);
        guardRenderer.color = Color.white;
    }

    void Pop(string shownText, Color textColor)
    {
        popText = shownText;
        popColor = textColor;
        popUntil = Time.time + 0.9f;
        Bounds myBox = myHealth.BodyBounds();
        popSpot = new Vector3(myBox.center.x, myBox.max.y + 0.2f, 0f);
    }

    void OnGUI()
    {
        if (Time.time >= popUntil || string.IsNullOrEmpty(popText) || Camera.main == null)
        {
            return;
        }
        float timeLeft = popUntil - Time.time;
        Vector3 floatSpot = popSpot + Vector3.up * (0.9f - timeLeft) * 0.6f;
        Vector3 screenSpot = Camera.main.WorldToScreenPoint(floatSpot);
        if (screenSpot.z < 0f)
        {
            return;
        }
        float boxWidth = Screen.width * 0.3f;
        float boxHeight = Screen.height * 0.06f;
        Rect textArea = new Rect(screenSpot.x - boxWidth * 0.5f, Screen.height - screenSpot.y - boxHeight, boxWidth, boxHeight);
        Color fadeColor = new Color(popColor.r, popColor.g, popColor.b, Mathf.Clamp01(timeLeft / 0.3f));
        ScreenText.Draw(textArea, popText, ScreenText.SizeFor(0.035f), TextAnchor.MiddleCenter, fadeColor, false);
    }
}
