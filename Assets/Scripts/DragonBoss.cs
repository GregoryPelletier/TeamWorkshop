using UnityEngine;

// The dragon in front of the castle: the last and biggest fight of the game.
// It sits on the ground facing the player and takes turns between attacks:
//   Fire Breath:  it rears back (a warning), then pours a sweeping stream of fire at the player
//   Fireballs:    it spits a spread of three big fireballs
//   Fire Rain:    below half health it rises into the air and fire falls all over the field
// When its Health runs out, every castle light turns bright (CastleLight.BrightenAll) and the game is won.
// Needs a Health on the same object. The model (3D or 2D) can be a child; Mouth is where fire comes out.
public class DragonBoss : MonoBehaviour
{
    [Header("Parts")]
    public Transform mouthSpot;
    [Tooltip("The model to turn toward the player (leave empty to turn this object).")]
    public Transform modelRoot;
    public float faceLeftAngle = -90f;
    public float faceRightAngle = 90f;
    public Animator modelAnimator;
    public string breathAnimation = "";
    public string flyAnimation = "";
    public string idleAnimation = "";
    public string roarAnimation = "";
    public string spitAnimation = "";
    public string beatenAnimation = "";
    [Tooltip("Seconds after the death animation starts to freeze the model on its last pose (0 = never).")]
    public float beatenFreezeAfter = 0f;
    [Tooltip("For models with no death animation: the dragon sinks and droops its head when beaten.")]
    public bool slumpWhenBeaten = false;

    [HideInInspector] public float lastSpitTime = -10f;

    [Header("Fire")]
    public EnemyProjectile breathFlame;
    public EnemyProjectile bigFireball;
    public EnemyProjectile fallingFire;

    [Header("Timing")]
    public float noticeRange = 16f;
    public float restBetweenAttacks = 2.2f;
    public float breathWarning = 1f;
    public float breathSeconds = 2.4f;
    public float flamesPerSecond = 14f;
    public float breathSweep = 25f;

    [Tooltip("Seconds of the bite before the fireballs fly out (so they leave the open mouth).")]
    public float biteSeconds = 0.3f;
    [Tooltip("Seconds the dragon roars when it first sees the mage.")]
    public float roarSeconds = 1.8f;

    [Header("Flying (below half health)")]
    public float flyHeight = 3.2f;
    public float flySeconds = 6f;
    public float fireRainEvery = 0.35f;
    public float fieldHalfWidth = 9f;

    [Header("Boss Audio")]
    [SerializeField] private AudioSource bossAudioSource;
    [Tooltip("Played when the dragon first notices the player and roars.")]
    [SerializeField] private AudioClip roarClip;
    [Tooltip("Optional inhale/growl played during the 1s breath warning.")]
    [SerializeField] private AudioClip breathWarningClip;
    [Tooltip("Played when the sweeping fire breath starts.")]
    [SerializeField] private AudioClip fireBreathClip;
    [Tooltip("Played when the dragon bites/spits the three big fireballs.")]
    [SerializeField] private AudioClip spitFireballsClip;
    [Tooltip("Played when taking off into the air and periodically while flying.")]
    [SerializeField] private AudioClip wingFlapClip;
    [Tooltip("Optional sound for each falling fire rain drop.")]
    [SerializeField] private AudioClip fireRainClip;
    [Tooltip("Played when the dragon takes damage.")]
    [SerializeField] private AudioClip hurtClip;
    [Tooltip("Played when the dragon is defeated.")]
    [SerializeField] private AudioClip deathClip;
    [SerializeField, Range(0f, 1f)] private float bossVolume = 1f;
    [Tooltip("Seconds between wing flap sounds while airborne.")]
    [SerializeField] private float flapInterval = 0.75f;

    [Header("When beaten")]
    public string winMessage = "The dragon falls! Light returns to the castle!";
    [Tooltip("Scene to load after the win (leave empty to stay).")]
    public string nextSceneName = "";
    public float nextSceneDelay = 8f;

    enum DragonStep { Waiting, Resting, BreathWarning, Breathing, SpitWarning, Spitting, Flying, Beaten }

    DragonStep dragonStep = DragonStep.Waiting;

    // read by DragonSprite to pick the right picture
    public bool IsBreathing
    {
        get
        {
            return dragonStep == DragonStep.BreathWarning || dragonStep == DragonStep.Breathing;
        }
    }
    // rearing back before the fire (the warning)
    public bool IsBreathWarning
    {
        get
        {
            return dragonStep == DragonStep.BreathWarning;
        }
    }
    // fire is coming out right now
    public bool IsBreathingFire
    {
        get
        {
            return dragonStep == DragonStep.Breathing;
        }
    }
    public bool IsSpitting
    {
        get
        {
            return dragonStep == DragonStep.Spitting;
        }
    }
    public bool IsRoaring
    {
        get
        {
            return Time.time < roarUntil;
        }
    }
    // the last part of a flight, coming back down
    public bool IsLanding
    {
        get
        {
            return dragonStep == DragonStep.Flying && stepUntil - Time.time <= landingSeconds;
        }
    }
    public float BreathWarningSeconds
    {
        get
        {
            return breathWarning;
        }
    }
    public bool IsFlying
    {
        get
        {
            return dragonStep == DragonStep.Flying;
        }
    }
    public bool IsBeaten
    {
        get
        {
            return dragonStep == DragonStep.Beaten;
        }
    }
    Health dragonHealth;
    Transform playerTransform;
    Vector3 groundSpot;
    float stepUntil;
    float nextFlameTime;
    float breathStartAngle;
    int attackCount;
    bool hasFlown;
    float idleAt = -1f;
    Vector3 slumpSpot;
    float winTime;
    float roarUntil = -1f;
    int lastKnownHealth;
    float nextFlapTime;
    const float landingSeconds = 0.6f;

    void OnEnable()
    {
        // Sync this newly enabled boss AudioSource with the player's saved SFX volume
        SFXVolumeManager.ApplyVolumeToSceneSFX();
    }

    void Start()
    {
        dragonHealth = GetComponent<Health>();
        if (bossAudioSource == null)
        {
            bossAudioSource = GetComponentInChildren<AudioSource>();
        }
        groundSpot = transform.position;
        if (modelRoot == null)
        {
            modelRoot = transform;
        }
        if (dragonHealth != null)
        {
            lastKnownHealth = dragonHealth.CurrentHealth;
            dragonHealth.WasDefeated += WhenBeaten;
        }
        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement != null)
        {
            playerTransform = playerMovement.transform;
        }
    }

    void Update()
    {
        if (dragonStep == DragonStep.Beaten)
        {
            // beaten in the air: it drops to the ground instead of jumping there
            if (transform.position.y > groundSpot.y)
            {
                float fallY = Mathf.MoveTowards(transform.position.y, groundSpot.y, Time.deltaTime * 6f);
                transform.position = new Vector3(transform.position.x, fallY, transform.position.z);
            }
            if (slumpWhenBeaten && modelRoot != null && modelRoot != transform)
            {
                modelRoot.localPosition = Vector3.MoveTowards(modelRoot.localPosition, slumpSpot, Time.deltaTime * 1.2f);
                Quaternion slumpTurn = Quaternion.Euler(0f, 0f, playerTransform != null && playerTransform.position.x > transform.position.x ? -24f : 24f) * Quaternion.Euler(0f, modelRoot.localEulerAngles.y, 0f);
                modelRoot.localRotation = Quaternion.RotateTowards(modelRoot.localRotation, slumpTurn, Time.deltaTime * 30f);
            }
            if (!string.IsNullOrEmpty(nextSceneName) && Time.time >= winTime + nextSceneDelay)
            {
                ScreenFader.FadeAndLoad(nextSceneName, 1.5f);
                nextSceneName = "";
            }
            return;
        }
        if (playerTransform == null || dragonHealth == null || dragonHealth.IsDefeated)
        {
            return;
        }

        // Play hurt sound whenever health drops (while still alive)
        if (dragonHealth.CurrentHealth < lastKnownHealth)
        {
            PlayBossSound(hurtClip, 0.94f, 1.06f);
        }
        lastKnownHealth = dragonHealth.CurrentHealth;

        FacePlayer();
        float playerGap = Mathf.Abs(playerTransform.position.x - transform.position.x);
        if (dragonStep == DragonStep.Waiting)
        {
            if (playerGap < noticeRange)
            {
                GameMessage.Show("The dragon roars! This is the fight of your life!", 4f);
                CameraShake.Shake(roarSeconds, 0.12f);   // the whole roar rumbles the screen
                PlayAnimation(roarAnimation);
                PlayBossSound(roarClip, 0.98f, 1.02f);
                roarUntil = Time.time + roarSeconds;
                StartResting(roarSeconds + 0.4f);
                idleAt = Time.time + roarSeconds + 0.5f;
            }
            return;
        }
        if (dragonStep == DragonStep.Resting && idleAt > 0f && Time.time >= idleAt)
        {
            idleAt = -1f;
            PlayAnimation(idleAnimation);
        }
        if (dragonStep == DragonStep.Resting && Time.time >= stepUntil)
        {
            ChooseAttack();
        }
        else if (dragonStep == DragonStep.BreathWarning && Time.time >= stepUntil)
        {
            dragonStep = DragonStep.Breathing;
            stepUntil = Time.time + breathSeconds;
            breathStartAngle = Random.value < 0.5f ? -breathSweep : breathSweep;
            PlayBossSound(fireBreathClip, 0.95f, 1.05f);
        }
        else if (dragonStep == DragonStep.Breathing)
        {
            BreatheFire();
            if (Time.time >= stepUntil)
            {
                StartResting(restBetweenAttacks);
            }
        }
        else if (dragonStep == DragonStep.SpitWarning && Time.time >= stepUntil)
        {
            // the warning is over: the bite starts, and the fireballs come out when its mouth is open
            dragonStep = DragonStep.Spitting;
            stepUntil = Time.time + biteSeconds;
            lastSpitTime = Time.time;
            PlayAnimation(spitAnimation);
        }
        else if (dragonStep == DragonStep.Spitting && Time.time >= stepUntil)
        {
            // the mouth is open now: out come the fireballs
            SpitFireballs();
            PlayBossSound(spitFireballsClip, 0.95f, 1.05f);
            StartResting(restBetweenAttacks);
            idleAt = Time.time + 1.2f;
        }
        else if (dragonStep == DragonStep.Flying)
        {
            FlyAndRainFire();
        }
    }

    void ChooseAttack()
    {
        attackCount++;
        bool hurtBadly = dragonHealth.maxHealth > 0 && dragonHealth.CurrentHealth <= dragonHealth.maxHealth / 2;
        if (hurtBadly && (!hasFlown || attackCount % 4 == 0))
        {
            hasFlown = true;
            dragonStep = DragonStep.Flying;
            stepUntil = Time.time + flySeconds;
            nextFlameTime = Time.time + 0.8f;
            nextFlapTime = Time.time + flapInterval;
            PlayAnimation(flyAnimation);
            PlayBossSound(wingFlapClip, 0.95f, 1.05f);
            GameMessage.Show("The dragon takes to the sky! Fire is falling!", 3f);
            return;
        }
        if (attackCount % 3 == 0 && bigFireball != null)
        {
            // the bite, then the fireballs (they appear at the screen edge, wait a second, then fly)
            dragonStep = DragonStep.Spitting;
            stepUntil = Time.time + biteSeconds;
            lastSpitTime = Time.time;
            PlayAnimation(spitAnimation);
            return;
        }
        dragonStep = DragonStep.BreathWarning;
        stepUntil = Time.time + breathWarning;
        PlayAnimation(breathAnimation);
        PlayBossSound(breathWarningClip, 0.95f, 1.05f);
        GameMessage.Show("The dragon draws a deep breath...", breathWarning + 0.5f);
    }

    void StartResting(float restSeconds)
    {
        dragonStep = DragonStep.Resting;
        stepUntil = Time.time + restSeconds;
        idleAt = Time.time;
    }

    // A stream of flames from the mouth that sweeps across the player's side.
    void BreatheFire()
    {
        if (breathFlame == null || Time.time < nextFlameTime)
        {
            return;
        }
        nextFlameTime = Time.time + 1f / flamesPerSecond;
        Vector3 fireStart = mouthSpot != null ? mouthSpot.position : transform.position;
        Vector2 toPlayer = (playerTransform.position + Vector3.up * 0.4f) - fireStart;
        float breathShare = 1f - (stepUntil - Time.time) / breathSeconds;
        float sweepAngle = Mathf.Lerp(breathStartAngle, -breathStartAngle, breathShare);
        Vector2 aimDirection = Quaternion.Euler(0f, 0f, sweepAngle) * toPlayer.normalized;
        EnemyProjectile oneFlame = Instantiate(breathFlame, fireStart, Quaternion.identity);
        oneFlame.damage = BossSettings.Current.dragonBreathDamage;   // set in Boss Settings
        oneFlame.Launch(aimDirection);
    }

    // three fireballs, each appearing at the edge of the screen on the dragon's side, waiting a second, then flying at the mage
    void SpitFireballs()
    {
        Health targetPlayer = playerTransform != null ? playerTransform.GetComponent<Health>() : null;
        if (targetPlayer == null || bigFireball == null)
        {
            return;
        }
        for (int ballIndex = -1; ballIndex <= 1; ballIndex++)
        {
            EnemyProjectile oneBall = EnemyProjectile.ThrowFromScreenEdge(bigFireball, transform.position.x, targetPlayer, 0f, ballIndex * 12f);
            oneBall.damage = BossSettings.Current.dragonFireballDamage;   // set in Boss Settings
            oneBall.transform.position += Vector3.up * (ballIndex * 0.45f);
        }
    }

    // Up in the air the dragon drifts over the player while fire falls from the sky.
    void FlyAndRainFire()
    {
        if (Time.time >= nextFlapTime && !IsLanding)
        {
            PlayBossSound(wingFlapClip, 0.92f, 1.08f);
            nextFlapTime = Time.time + flapInterval;
        }
        float flightLeft = stepUntil - Time.time;
        float flightShare = 1f - flightLeft / flySeconds;
        float liftShare = Mathf.Clamp01(Mathf.Min(flightShare, 1f - flightShare) * 4f);
        float driftX = Mathf.Lerp(transform.position.x, playerTransform.position.x, Time.deltaTime * 0.6f);
        if (flightLeft <= 1f)
        {
            driftX = Mathf.Lerp(transform.position.x, groundSpot.x, Time.deltaTime * 3f);
        }
        transform.position = new Vector3(driftX, groundSpot.y + flyHeight * liftShare, groundSpot.z);
        if (fallingFire != null && Time.time >= nextFlameTime)
        {
            nextFlameTime = Time.time + fireRainEvery;
            float dropX = playerTransform.position.x + Random.Range(-fieldHalfWidth * 0.5f, fieldHalfWidth * 0.5f);
            // the fire appears at the top of the screen, waits a second, then falls
            EnemyProjectile fallingFlame = EnemyProjectile.DropFromScreenTop(fallingFire, dropX);
            if (fallingFlame != null)
            {
                fallingFlame.damage = BossSettings.Current.dragonFallingFireDamage;   // set in Boss Settings
            }
            PlayBossSound(fireRainClip, 0.9f, 1.1f);
        }
        if (flightLeft <= 0f)
        {
            transform.position = groundSpot;
            StartResting(restBetweenAttacks);
        }
    }

    void FacePlayer()
    {
        bool playerOnRight = playerTransform.position.x > transform.position.x;
        float wantAngle = playerOnRight ? faceRightAngle : faceLeftAngle;
        Quaternion wantTurn = Quaternion.Euler(0f, wantAngle, 0f);
        modelRoot.localRotation = Quaternion.Slerp(modelRoot.localRotation, wantTurn, Time.deltaTime * 3f);
    }

    void PlayAnimation(string animationName)
    {
        if (modelAnimator != null && !string.IsNullOrEmpty(animationName))
        {
            modelAnimator.CrossFade(animationName, 0.15f);
        }
    }

    void PlayBossSound(AudioClip clip, float minPitch, float maxPitch)
    {
        if (bossAudioSource == null || clip == null)
        {
            return;
        }
        bossAudioSource.pitch = Random.Range(minPitch, maxPitch);
        bossAudioSource.PlayOneShot(clip, bossVolume);
    }

    void WhenBeaten()
    {
        dragonStep = DragonStep.Beaten;
        winTime = Time.time;
        PlayBossSound(deathClip, 1f, 1f);
        CastleLight.BrightenAll();
        GameMessage.Show(winMessage, 8f);
        PlayAnimation(beatenAnimation);
        if (modelRoot != null)
        {
            slumpSpot = modelRoot.localPosition + new Vector3(0f, -1.1f, 0f);
        }
        if (beatenFreezeAfter > 0f)
        {
            Invoke(nameof(FreezeModel), beatenFreezeAfter);
        }
    }

    void FreezeModel()
    {
        if (modelAnimator != null)
        {
            modelAnimator.speed = 0f;
        }
    }
}