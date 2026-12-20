using UnityEngine;

// A piece of castle furniture that comes alive when the player walks close (Level 4 playtest feedback).
// Chairs, tables, the throne and the silver statues (suits of armor) hop over and hit the player.
// Bookshelves stay where they are and throw books (each book comes out of the shelf, waits a second, then flies).
// They can't be killed: knocked down to 1 health, one gives 25 mana, slides back to its spot and stays plain furniture for good.
// If the player runs far away, it goes back to its spot and falls asleep again (it can wake up again).
// Needs a Health on the same object. While asleep the Health is switched off, so spells, gates
// and enemy counts all ignore it.
[RequireComponent(typeof(Health))]
public class LivingDecoration : MonoBehaviour
{
    public enum AttackStyle { Charge, Throw }

    [Header("Waking up")]
    public AttackStyle attackStyle = AttackStyle.Charge;
    [Tooltip("It wakes up when the player is closer than this (sideways, in units).")]
    public float wakeRange = 3.5f;
    [Tooltip("The player has to be closer than this up or down to wake it.")]
    public float wakeHeight = 2.5f;
    [Tooltip("Seconds it shakes before it starts attacking.")]
    public float wakeTime = 0.7f;
    [Tooltip("If the player gets this far away, it goes home and falls asleep again.")]
    public float sleepRange = 12f;
    public string wakeMessage = "";

    [Header("Charging (chairs, tables, statues)")]
    public float moveSpeed = 1.6f;
    [Tooltip("Never goes further than this from its spot.")]
    public float stayNearHome = 7f;
    [Tooltip("Gap between the two bodies at which it stops and attacks.")]
    public float attackRange = 0.3f;
    public int hitDamage = 1;
    [Tooltip("Set from Enemy Settings when the level loads: health one thrown book takes from the mage. -1 = the book's own damage.")]
    [HideInInspector] public int thrownDamage = -1;
    [Tooltip("Seconds between attacks.")]
    public float attackEvery = 1.6f;
    [Tooltip("How high it hops while it moves (0 for a statue that walks).")]
    public float hopHeight = 0.12f;

    [Header("Throwing (bookshelves)")]
    [Tooltip("Things it can throw. One is picked at random each time.")]
    public EnemyProjectile[] thrownThings = new EnemyProjectile[0];
    public float throwRange = 8f;
    public float throwEvery = 2.4f;
    public float throwSpeed = 6f;

    [Header("Warning and looks")]
    [Tooltip("Seconds it flashes red before every attack or throw.")]
    public float warningTime = 1f;
    public Color aliveColor = new Color(1f, 0.8f, 0.8f);
    public Color warningColor = new Color(1f, 0.25f, 0.2f);
    public Color hurtColor = Color.white;

    public bool IsAwake
    {
        get
        {
            return currentState == DecorState.Waking || currentState == DecorState.Awake;
        }
    }
    public bool IsBeaten
    {
        get
        {
            return stayAsleep;
        }
    }

    enum DecorState { Asleep, Waking, Awake, GoingHome }

    DecorState currentState = DecorState.Asleep;
    Health myHealth;
    Health playerHealth;
    SpriteRenderer myRenderer;
    Vector3 homeSpot;
    Color restColor;
    bool restFlip;
    bool stayAsleep;
    float stateTimer;
    float nextAttackTime;
    float warningUntil = -1f;
    float hurtFlashUntil = -1f;
    float hopTimer;
    bool attackWaiting;

    void Awake()
    {
        myHealth = GetComponent<Health>();
        myRenderer = GetComponent<SpriteRenderer>();
        homeSpot = transform.position;
        if (myRenderer != null)
        {
            restColor = myRenderer.color;
            restFlip = myRenderer.flipX;
        }
        myHealth.WasHurt += WhenHurt;
        // the same calmer Enemy Behavior numbers as the regular enemies
        EnemyBehavior enemyBehavior = EnemyBehavior.Current;
        moveSpeed = moveSpeed * enemyBehavior.enemySpeedScale;
        wakeRange = wakeRange * enemyBehavior.enemyNoticeScale;
        attackEvery = attackEvery * enemyBehavior.enemyAttackRestScale;
        throwEvery = throwEvery * enemyBehavior.enemyAttackRestScale;
    }

    void Start()
    {
        FallAsleep();
    }

    void OnDestroy()
    {
        if (myHealth != null)
        {
            myHealth.WasHurt -= WhenHurt;
        }
    }

    void WhenHurt()
    {
        hurtFlashUntil = Time.time + 0.12f;
    }

    void Update()
    {
        Health targetPlayer = FindPlayer();
        stateTimer += Time.deltaTime;
        if (currentState == DecorState.Asleep)
        {
            if (!stayAsleep && targetPlayer != null && !targetPlayer.IsDefeated && PlayerIsNear(targetPlayer, wakeRange))
            {
                WakeUp();
            }
            return;
        }
        if (currentState == DecorState.GoingHome)
        {
            SlideHome();
            return;
        }
        // knocked down to 1 health (or past it): it can't be killed. It gives 25 mana, goes back to its spot
        // and turns back into plain furniture for good.
        if (myHealth.IsDefeated || myHealth.CurrentHealth <= 1)
        {
            GiveUp();
            return;
        }
        if (targetPlayer == null || targetPlayer.IsDefeated || !PlayerIsNear(targetPlayer, sleepRange))
        {
            GoHome();
            return;
        }
        if (currentState == DecorState.Waking)
        {
            Shake(0.06f);
            if (stateTimer >= wakeTime)
            {
                currentState = DecorState.Awake;
                stateTimer = 0f;
                nextAttackTime = Time.time + 0.5f;
            }
            UpdateColor();
            return;
        }
        if (myHealth.IsStunned)
        {
            UpdateColor();
            return;
        }
        if (attackStyle == AttackStyle.Throw)
        {
            ThrowAtPlayer(targetPlayer);
        }
        else
        {
            ChargePlayer(targetPlayer);
        }
        UpdateColor();
    }

    // ---------------- charging ----------------

    void ChargePlayer(Health targetPlayer)
    {
        Bounds myBox = myHealth.BodyBounds();
        Bounds playerBox = targetPlayer.BodyBounds();
        float sideGap = playerBox.center.x - myBox.center.x;
        float bodyGap = Mathf.Abs(sideGap) - myBox.extents.x - playerBox.extents.x;
        FacePlayer(sideGap > 0f);

        if (attackWaiting)
        {
            Shake(0.04f);
            if (Time.time >= warningUntil)
            {
                attackWaiting = false;
                nextAttackTime = Time.time + attackEvery;
                // the hit only lands if the player is still close after the warning
                if (bodyGap <= attackRange + 0.25f && Mathf.Abs(playerBox.center.y - myBox.center.y) < myBox.extents.y + playerBox.extents.y)
                {
                    Knockback.NextHit(transform.position, targetPlayer, Knockback.FurniturePush);
                    targetPlayer.TakeDamage(hitDamage, DamageType.Physical, Team.Enemy);
                }
                Lunge(sideGap > 0f ? 1f : -1f);
            }
            return;
        }
        if (bodyGap <= attackRange)
        {
            SettleOnFloor(0f);
            if (Time.time >= nextAttackTime)
            {
                attackWaiting = true;
                warningUntil = Time.time + warningTime;
            }
            return;
        }
        float stepSize = moveSpeed * Time.deltaTime * Mathf.Sign(sideGap);
        float nextX = Mathf.Clamp(transform.position.x + stepSize, homeSpot.x - stayNearHome, homeSpot.x + stayNearHome);
        transform.position = new Vector3(nextX, transform.position.y, transform.position.z);
        hopTimer += Time.deltaTime * 8f;
        SettleOnFloor(Mathf.Abs(Mathf.Sin(hopTimer)) * hopHeight);
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(hopTimer) * 6f);
    }

    void Lunge(float lungeDirection)
    {
        float lungeX = Mathf.Clamp(transform.position.x + lungeDirection * 0.25f, homeSpot.x - stayNearHome, homeSpot.x + stayNearHome);
        transform.position = new Vector3(lungeX, transform.position.y, transform.position.z);
        transform.rotation = Quaternion.Euler(0f, 0f, -12f * lungeDirection);
    }

    // ---------------- throwing ----------------

    // The book comes out of the shelf, waits there a second, then flies at the player.
    void ThrowAtPlayer(Health targetPlayer)
    {
        Bounds myBox = myHealth.BodyBounds();
        Vector3 targetSpot = targetPlayer.BodyBounds().center;
        float playerGap = Mathf.Abs(targetSpot.x - myBox.center.x);
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(stateTimer * 3f) * 2f);
        if (playerGap <= throwRange && Time.time >= nextAttackTime && thrownThings != null && thrownThings.Length > 0)
        {
            nextAttackTime = Time.time + EnemyProjectile.WaitSeconds + throwEvery;
            EnemyProjectile chosenThing = thrownThings[Random.Range(0, thrownThings.Length)];
            if (chosenThing != null)
            {
                // the book comes off the shelf on the side facing the mage, a little above the middle
                float facingSide = targetSpot.x >= myBox.center.x ? 1f : -1f;
                Vector3 shelfSpot = new Vector3(myBox.center.x + facingSide * myBox.extents.x * 0.6f, myBox.center.y + myBox.extents.y * 0.25f, 0f);
                EnemyProjectile thrownBook = Instantiate(chosenThing, shelfSpot, Quaternion.identity);
                thrownBook.gameObject.SetActive(true);
                EnemyProjectile.DrawInFront(thrownBook.GetComponent<SpriteRenderer>());   // seen in front of the shelf
                thrownBook.flySpeed = throwSpeed;
                thrownBook.arcGravity = 0f;   // straight at the mage, no lob
                if (thrownDamage >= 0)
                {
                    thrownBook.damage = thrownDamage;   // set from Enemy Settings
                }
                thrownBook.WaitThenFlyAt(targetPlayer, 0f);
            }
        }
    }

    // ---------------- waking, sleeping and going home ----------------

    // Drops a mana crystal worth 25 (whatever the player's mana is), then slides home and stays still for good.
    void GiveUp()
    {
        stayAsleep = true;
        attackWaiting = false;
        Vector3 dropSpot = myRenderer != null ? myRenderer.bounds.center : transform.position;
        PowerPickup manaCrystal = PowerPickup.Drop(PowerPickup.PickupKind.Mana, dropSpot);
        manaCrystal.giveAmount = ManaWhenBeaten;
        manaCrystal.growsWithNeed = false;
        GoHome();
    }

    // set in Assets/Resources/Settings/Mana Pickup Settings
    static float ManaWhenBeaten
    {
        get
        {
            return ManaPickupSettings.Current.furnitureMana;
        }
    }

    void WakeUp()
    {
        currentState = DecorState.Waking;
        stateTimer = 0f;
        attackWaiting = false;
        myHealth.team = Team.Enemy;
        myHealth.enabled = true;
        if (myHealth.Body != null)
        {
            myHealth.Body.enabled = true;
        }
        GameMessage.Show(wakeMessage, 2.5f);
    }

    void GoHome()
    {
        currentState = DecorState.GoingHome;
        stateTimer = 0f;
        attackWaiting = false;
        TurnOffHealth();
        if (myRenderer != null)
        {
            myRenderer.color = Color.Lerp(restColor, aliveColor, 0.5f);
        }
    }

    void SlideHome()
    {
        float homeGap = homeSpot.x - transform.position.x;
        float slideStep = Mathf.Max(moveSpeed, 2f) * 1.5f * Time.deltaTime;
        if (Mathf.Abs(homeGap) <= slideStep)
        {
            FallAsleep();
            return;
        }
        transform.position = new Vector3(transform.position.x + slideStep * Mathf.Sign(homeGap), transform.position.y, transform.position.z);
        SettleOnFloor(0f);
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(stateTimer * 12f) * 3f);
    }

    void FallAsleep()
    {
        currentState = DecorState.Asleep;
        stateTimer = 0f;
        attackWaiting = false;
        transform.position = homeSpot;
        transform.rotation = Quaternion.identity;
        TurnOffHealth();
        if (myRenderer != null)
        {
            myRenderer.color = restColor;
            myRenderer.flipX = restFlip;
        }
    }

    // While asleep it is only furniture: nothing can hurt it, target it or count it.
    void TurnOffHealth()
    {
        if (myHealth.Body != null)
        {
            myHealth.Body.enabled = false;
        }
        myHealth.team = Team.Neutral;
        myHealth.enabled = false;
    }

    // ---------------- helpers ----------------

    bool PlayerIsNear(Health targetPlayer, float sideRange)
    {
        Vector3 playerSpot = targetPlayer.BodyBounds().center;
        Vector3 mySpot = transform.position;
        return Mathf.Abs(playerSpot.x - mySpot.x) <= sideRange && Mathf.Abs(playerSpot.y - mySpot.y) <= wakeHeight + sideRange * 0.25f;
    }

    void FacePlayer(bool playerOnRight)
    {
        if (myRenderer == null)
        {
            return;
        }
        // furniture pictures face right; a chair set facing left keeps that look until it turns around
        myRenderer.flipX = !playerOnRight;
    }

    // Keeps it standing on the floor under it, lifted a little while it hops.
    void SettleOnFloor(float liftHeight)
    {
        float floorY = homeSpot.y;
        Vector2 lookFrom = new Vector2(transform.position.x, transform.position.y + 1.5f);
        foreach (RaycastHit2D oneHit in Physics2D.RaycastAll(lookFrom, Vector2.down, 4f))
        {
            if (oneHit.collider == null || oneHit.collider.isTrigger)
            {
                continue;
            }
            if (oneHit.collider.GetComponentInParent<Health>() != null)
            {
                continue;
            }
            floorY = oneHit.point.y;
            break;
        }
        transform.position = new Vector3(transform.position.x, floorY + liftHeight, transform.position.z);
    }

    void Shake(float shakeAmount)
    {
        transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-1f, 1f) * shakeAmount * 60f);
    }

    void UpdateColor()
    {
        if (myRenderer == null)
        {
            return;
        }
        if (Time.time < hurtFlashUntil)
        {
            myRenderer.color = hurtColor;
            return;
        }
        if (attackWaiting || currentState == DecorState.Waking)
        {
            // pulses red during the warning so the player knows to get out of the way
            float pulseAmount = 0.5f + 0.5f * Mathf.Sin(Time.time * 25f);
            myRenderer.color = Color.Lerp(aliveColor, warningColor, pulseAmount);
            return;
        }
        myRenderer.color = aliveColor;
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
}
