using UnityEngine;

// The Frost Shatter spell. Attach to the Player, next to FireballCaster.
// SpellInput calls Cast() when Frost Shatter is the spell picked.
// An ice shard flies forward. Whatever it hits takes Frost damage, freezes solid for a moment,
// then the ice shatters. Frost is the only thing that cracks a Stone Golem's stone shield.
public class FrostCaster : MonoBehaviour
{
    [Header("Pictures")]
    public Sprite shardSprite;
    [Tooltip("The ice that covers an enemy while it is frozen.")]
    public Sprite crustSprite;
    [Tooltip("The ice breaking apart when the freeze ends.")]
    public Sprite[] shatterFrames = new Sprite[0];

    [Header("Casting")]
    public float cooldown = 1.2f;
    [Tooltip("Seconds after casting before the player can attack with the staff or cast again.")]
    public float castLockTime = 0.5f;
    [Tooltip("Seconds after pressing cast before the shard leaves the staff.")]
    public float spawnDelay = 0.4f;
    public Vector2 spawnOffset = new Vector2(0.35f, -0.2f);

    [Header("The shard")]
    public float shardSpeed = 7f;
    [Tooltip("Seconds before a shard that hits nothing melts away.")]
    public float shardLifetime = 1.5f;
    [Tooltip("Health taken per hit. 0.5 is half a point, so two hits take one whole point.")]
    public float frostDamage = 0.5f;
    [Tooltip("Seconds the enemy stays frozen.")]
    public float freezeSeconds = 1.2f;

    [Header("Spell Audio")]
    [SerializeField] private AudioSource spellAudioSource;
    [SerializeField] private AudioClip castClip;
    [Tooltip("Optional sound when the ice shatters off a frozen enemy.")]
    [SerializeField] private AudioClip shatterClip;
    [SerializeField, Range(0f, 1f)] private float castVolume = 1f;
    [Tooltip("Checked: plays when the ice shard fires. Unchecked: plays immediately when you press cast.")]
    [SerializeField] private bool playSoundOnSpawn = false;

    [Tooltip("Mana each cast takes from the player's mana (see PlayerMana).")]
    public float manaCost = 20f;
    float nextCastTime;
    float castDirection = 1f;
    Health casterHealth;
    CharacterLooks casterLooks;

    void Awake()
    {
        casterHealth = GetComponent<Health>();
        casterLooks = GetComponent<CharacterLooks>();
        if (spellAudioSource == null)
        {
            spellAudioSource = GetComponent<AudioSource>();
        }
    }

    public void Cast()
    {
        if (Time.time < nextCastTime || shardSprite == null)
        {
            return;
        }
        if (casterHealth != null && casterHealth.IsDefeated)
        {
            return;
        }
        // no casting in the middle of a staff attack (stops switching between the two to attack faster)
        MeleeAttack staffAttack = GetComponent<MeleeAttack>();
        if (staffAttack != null && !staffAttack.FreeToAct())
        {
            return;
        }
        if (!PlayerMana.For(gameObject).TrySpend(manaCost, "Frost Shatter"))
        {
            return;
        }
        nextCastTime = Time.time + cooldown;
        if (staffAttack != null)
        {
            staffAttack.BusyFor(castLockTime);
        }
        castDirection = 1f;
        if (casterLooks != null)
        {
            castDirection = casterLooks.FacingDirection();
            casterLooks.PlayCast();
        }
        if (!playSoundOnSpawn)
        {
            PlayCastSound();
        }
        Invoke(nameof(SpawnShard), spawnDelay);
    }

    void SpawnShard()
    {
        Vector3 spawnPoint = transform.position + new Vector3(spawnOffset.x * castDirection, spawnOffset.y, 0f);
        Transform wandTip = WandBolt.FindWandTip(transform);
        if (wandTip != null)
        {
            spawnPoint = new Vector3(wandTip.position.x, wandTip.position.y, 0f);   // out of the wand, as his arm pushes forward
        }
        GameObject shardObject = new GameObject("Ice Shard");
        shardObject.transform.position = spawnPoint;
        SpriteRenderer shardRenderer = shardObject.AddComponent<SpriteRenderer>();
        shardRenderer.sprite = shardSprite;
        SparkTrail iceTrail = shardObject.AddComponent<SparkTrail>();   // a trail of icy glints
        iceTrail.firstColor = new Color(0.85f, 0.97f, 1f);
        iceTrail.secondColor = new Color(0.4f, 0.75f, 1f);
        iceTrail.riseSpeed = -0.4f;
        shardRenderer.flipX = castDirection < 0f;
        SpriteRenderer casterSprite = GetComponent<SpriteRenderer>();
        if (casterSprite != null)
        {
            shardRenderer.sortingLayerID = casterSprite.sortingLayerID;
            shardRenderer.sortingOrder = casterSprite.sortingOrder + 1;
        }
        Rigidbody2D shardBody = shardObject.AddComponent<Rigidbody2D>();
        shardBody.gravityScale = 0f;
        shardBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        shardBody.linearVelocity = new Vector2(castDirection * shardSpeed, 0f);
        SpellAim.SettleAt(shardObject, SpellAim.ShotHeight(gameObject));   // levels out where it hits enemies
        CircleCollider2D shardCollider = shardObject.AddComponent<CircleCollider2D>();
        shardCollider.isTrigger = true;
        shardCollider.radius = 0.12f;
        IceShard shardScript = shardObject.AddComponent<IceShard>();
        shardScript.fromCaster = this;
        Destroy(shardObject, shardLifetime);

        if (playSoundOnSpawn)
        {
            PlayCastSound();
        }
    }

    // Called by the shard when it hits something with Health.
    public void HitTarget(Health targetHealth)
    {
        Team casterTeam = Team.Player;
        if (casterHealth != null)
        {
            casterTeam = casterHealth.team;
        }
        if (!PlayerHits.HitListedEnemy(targetHealth, PlayerAttack.FrostShatter, DamageType.Frost, casterTeam, 1f))
        {
            targetHealth.TakePartDamage(frostDamage, DamageType.Frost, casterTeam);
        }
        if (targetHealth.IsDefeated)
        {
            return;
        }
        targetHealth.Stun(freezeSeconds);
        GameObject iceObject = new GameObject("Frozen Ice");
        IceCrust crustScript = iceObject.AddComponent<IceCrust>();
        crustScript.Begin(this, targetHealth);
    }

    private void PlayCastSound()
    {
        if (spellAudioSource != null && castClip != null)
        {
            spellAudioSource.pitch = 1f;
            spellAudioSource.PlayOneShot(castClip, castVolume);
        }
    }

    public void PlayShatterSound()
    {
        if (spellAudioSource != null && shatterClip != null)
        {
            spellAudioSource.pitch = 1f;
            spellAudioSource.PlayOneShot(shatterClip, castVolume);
        }
    }
}

// The flying ice shard (made by FrostCaster, never placed by hand).
public class IceShard : MonoBehaviour
{
    public FrostCaster fromCaster;
    bool isUsed;

    void OnTriggerEnter2D(Collider2D otherCollider)
    {
        if (isUsed || otherCollider.GetComponentInParent<FrostCaster>() != null)
        {
            return;   // ignore the player who cast it
        }
        Health hitHealth = otherCollider.GetComponentInParent<Health>();
        if (hitHealth != null)
        {
            if (hitHealth.IsDefeated || !hitHealth.CanBeHurtBy(Team.Player))
            {
                return;
            }
            isUsed = true;
            fromCaster.HitTarget(hitHealth);
            Destroy(gameObject);
            return;
        }
        if (otherCollider.isTrigger)
        {
            return;   // ignore pickups and zones
        }
        Destroy(gameObject);   // melts on walls and the ground
    }
}

// The ice covering a frozen enemy. When the freeze ends it shatters into pieces.
public class IceCrust : MonoBehaviour
{
    FrostCaster myCaster;
    Health frozenHealth;
    SpriteRenderer iceRenderer;
    float endTime;
    float frameTimer;
    int frameNumber;
    bool isShattering;

    public void Begin(FrostCaster fromCaster, Health targetHealth)
    {
        myCaster = fromCaster;
        frozenHealth = targetHealth;
        endTime = Time.time + fromCaster.freezeSeconds;
        iceRenderer = gameObject.AddComponent<SpriteRenderer>();
        iceRenderer.sprite = fromCaster.crustSprite;
        iceRenderer.color = new Color(1f, 1f, 1f, 0.85f);
        SpriteRenderer casterSprite = fromCaster.GetComponent<SpriteRenderer>();
        if (casterSprite != null)
        {
            iceRenderer.sortingLayerID = casterSprite.sortingLayerID;
        }
        iceRenderer.sortingOrder = 7;
        FitToBody();
    }

    // covers the frozen body, whatever its size
    void FitToBody()
    {
        Bounds bodyBox = frozenHealth.BodyBounds();
        transform.position = new Vector3(bodyBox.center.x, bodyBox.center.y, -0.5f);
        if (iceRenderer.sprite == null)
        {
            return;
        }
        Vector2 pictureSize = iceRenderer.sprite.bounds.size;
        transform.localScale = new Vector3(bodyBox.size.x * 1.2f / pictureSize.x, bodyBox.size.y * 1.1f / pictureSize.y, 1f);
    }

    void Update()
    {
        if (frozenHealth == null)
        {
            Destroy(gameObject);
            return;
        }
        if (!isShattering)
        {
            FitToBody();
            if (Time.time >= endTime || frozenHealth.IsDefeated)
            {
                isShattering = true;
                frameNumber = 0;
                frameTimer = 0f;
                if (myCaster != null)
                {
                    myCaster.PlayShatterSound();
                }
                if (myCaster == null || myCaster.shatterFrames == null || myCaster.shatterFrames.Length == 0)
                {
                    Destroy(gameObject);
                    return;
                }
                iceRenderer.sprite = myCaster.shatterFrames[0];
                float burstSize = Mathf.Max(frozenHealth.BodyBounds().size.x, frozenHealth.BodyBounds().size.y) * 1.4f;
                float pictureWidth = myCaster.shatterFrames[0].bounds.size.x;
                transform.localScale = Vector3.one * (burstSize / pictureWidth);
            }
            return;
        }
        frameTimer += Time.deltaTime;
        if (frameTimer < 0.07f)
        {
            return;
        }
        frameTimer = 0f;
        frameNumber = frameNumber + 1;
        if (frameNumber >= myCaster.shatterFrames.Length)
        {
            Destroy(gameObject);
            return;
        }
        iceRenderer.sprite = myCaster.shatterFrames[frameNumber];
    }
}