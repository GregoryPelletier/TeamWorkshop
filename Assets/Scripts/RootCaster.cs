using UnityEngine;
using UnityEngine.Tilemaps;

// The Root Crush spell. Attach to the Player, next to FireballCaster.
// SpellInput calls Cast() when Root Crush is the spell picked.
// Vines burst out of the ground under the nearest enemy in front of the player,
// and hold it still so it cannot attack. Root Crush does no damage at all. Roots only reach things
// standing on the ground, not flyers up in the air. They hold even a shielded Stone Golem still.
public class RootCaster : MonoBehaviour
{
    [Header("Pictures")]
    [Tooltip("The vines growing, first frame small, last frame wrapped around.")]
    public Sprite[] vineFrames = new Sprite[0];

    [Header("Casting")]
    public float cooldown = 5f;
    [Tooltip("Seconds after casting before the player can attack with the staff or cast again.")]
    public float castLockTime = 0.6f;
    [Tooltip("How far in front of the player the roots can reach.")]
    public float reachDistance = 3.5f;
    [Tooltip("How far above the player's feet an enemy's feet can be and still be grabbed.")]
    public float reachHeight = 0.9f;

    [Header("The grab")]
    [Tooltip("Seconds the vines hold the enemy still. It cannot move or attack while held.")]
    public float holdSeconds = 2f;
    [Tooltip("Seconds between squeezes (each squeeze keeps the enemy held a little longer).")]
    public float squeezeEvery = 0.5f;

    [Header("Spell Audio")]
    [SerializeField] private AudioSource spellAudioSource;
    [SerializeField] private AudioClip castClip;
    [SerializeField, Range(0f, 1f)] private float castVolume = 1f;

    [Tooltip("Mana each cast takes from the player's mana (see PlayerMana).")]
    public float manaCost = 40f;
    float nextCastTime;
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
        if (Time.time < nextCastTime || vineFrames == null || vineFrames.Length == 0)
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
        if (!PlayerMana.For(gameObject).TrySpend(manaCost, "Root Crush"))
        {
            return;
        }
        nextCastTime = Time.time + cooldown;
        if (staffAttack != null)
        {
            staffAttack.BusyFor(castLockTime);
        }
        PlayCastSound();

        float facingDirection = 1f;
        if (casterLooks != null)
        {
            facingDirection = casterLooks.FacingDirection();
            casterLooks.PlayCast();
        }

        Bounds casterBox = new Bounds(transform.position, Vector3.one * 0.5f);
        if (casterHealth != null)
        {
            casterBox = casterHealth.BodyBounds();
        }
        Health targetHealth = FindTarget(casterBox, facingDirection);

        GameObject vineObject = new GameObject("Root Crush Vines");
        RootGrab grabScript = vineObject.AddComponent<RootGrab>();
        if (targetHealth != null)
        {
            grabScript.Begin(this, targetHealth, Vector3.zero);
            return;
        }
        // nothing to grab: the vines still burst out of the ground in front of the player
        Vector3 missPoint = new Vector3(casterBox.center.x + facingDirection * 1.5f, casterBox.min.y, 0f);
        foreach (RaycastHit2D downHit in Physics2D.RaycastAll(missPoint + Vector3.up * 1f, Vector2.down, 3f))
        {
            if (downHit.collider.GetComponentInParent<Tilemap>() != null)
            {
                missPoint.y = downHit.point.y;
                break;
            }
        }
        grabScript.Begin(this, null, missPoint);
    }

    // The nearest enemy in front of the player whose feet are on (or near) the ground.
    Health FindTarget(Bounds casterBox, float facingDirection)
    {
        Team casterTeam = Team.Player;
        if (casterHealth != null)
        {
            casterTeam = casterHealth.team;
        }
        Health bestTarget = null;
        float bestDistance = reachDistance;
        foreach (Health oneHealth in Health.All)
        {
            if (oneHealth == null || oneHealth.IsDefeated || oneHealth.team == Team.Neutral || !oneHealth.CanBeHurtBy(casterTeam))
            {
                continue;
            }
            Bounds targetBox = oneHealth.BodyBounds();
            float sideDistance = (targetBox.center.x - casterBox.center.x) * facingDirection;
            if (sideDistance < -0.2f || sideDistance > bestDistance)
            {
                continue;
            }
            ChaseAI targetBrain = oneHealth.GetComponent<ChaseAI>();
            if (targetBrain != null && targetBrain.moveStyle == ChaseAI.MoveStyle.Fly)
            {
                continue;   // roots cannot reach flyers, even when they swoop down low
            }
            if (Mathf.Abs(targetBox.min.y - casterBox.min.y) > reachHeight)
            {
                continue;   // something up on a high stump
            }
            bestDistance = sideDistance;
            bestTarget = oneHealth;
        }
        return bestTarget;
    }

    // Called by the vines each squeeze. Holds the enemy still, no damage.
    public void Squeeze(Health targetHealth)
    {
        targetHealth.Stun(squeezeEvery + 0.15f);
    }

    private void PlayCastSound()
    {
        if (spellAudioSource != null && castClip != null)
        {
            spellAudioSource.pitch = 1f;
            spellAudioSource.PlayOneShot(castClip, castVolume);
        }
    }
}

// The vines once they are cast (made by RootCaster, never placed by hand).
// They grow, hold and squeeze for Hold Seconds, then sink back into the ground.
public class RootGrab : MonoBehaviour
{
    RootCaster myCaster;
    Health heldHealth;
    SpriteRenderer vineRenderer;
    float startTime;
    float squeezeTimer;
    float frameTimer;
    int frameNumber;
    bool isSinking;

    public void Begin(RootCaster fromCaster, Health targetHealth, Vector3 groundPoint)
    {
        myCaster = fromCaster;
        heldHealth = targetHealth;
        startTime = Time.time;
        vineRenderer = gameObject.AddComponent<SpriteRenderer>();
        vineRenderer.sprite = fromCaster.vineFrames[0];
        SpriteRenderer casterSprite = fromCaster.GetComponent<SpriteRenderer>();
        if (casterSprite != null)
        {
            vineRenderer.sortingLayerID = casterSprite.sortingLayerID;
        }
        vineRenderer.sortingOrder = 7;
        float vineWidth = 0.7f;
        float vineHeight = 0.6f;
        if (heldHealth != null)
        {
            Bounds bodyBox = heldHealth.BodyBounds();
            vineWidth = Mathf.Max(0.5f, bodyBox.size.x * 1.3f);
            // the vines wrap the lower two thirds of the body, so its head still shows
            vineHeight = Mathf.Max(0.45f, bodyBox.size.y * 0.65f);
            groundPoint = new Vector3(bodyBox.center.x, bodyBox.min.y, 0f);
            myCaster.Squeeze(heldHealth);
        }
        transform.position = new Vector3(groundPoint.x, groundPoint.y, -0.5f);
        Vector2 pictureSize = fromCaster.vineFrames[0].bounds.size;
        transform.localScale = new Vector3(vineWidth / pictureSize.x, vineHeight / pictureSize.y, 1f);
    }

    void Update()
    {
        // follow the held enemy (a frozen one does not move, but a pushed one might)
        if (heldHealth != null && !heldHealth.IsDefeated)
        {
            Bounds bodyBox = heldHealth.BodyBounds();
            transform.position = new Vector3(bodyBox.center.x, bodyBox.min.y, -0.5f);
        }

        float frameSeconds = 0.08f;
        frameTimer += Time.deltaTime;
        if (frameTimer >= frameSeconds)
        {
            frameTimer = 0f;
            int lastFrame = myCaster.vineFrames.Length - 1;
            if (isSinking)
            {
                frameNumber = frameNumber - 1;
                if (frameNumber < 0)
                {
                    Destroy(gameObject);
                    return;
                }
            }
            else if (frameNumber < lastFrame)
            {
                frameNumber = frameNumber + 1;
            }
            vineRenderer.sprite = myCaster.vineFrames[frameNumber];
        }

        if (isSinking)
        {
            return;
        }
        bool holdOver = Time.time - startTime >= myCaster.holdSeconds;
        // with nothing to grab, the vines grow all the way, then sink straight back down
        bool missedDone = heldHealth == null && frameNumber >= myCaster.vineFrames.Length - 1;
        bool targetGone = heldHealth != null && heldHealth.IsDefeated;
        if (missedDone || targetGone || holdOver)
        {
            isSinking = true;
            return;
        }
        if (heldHealth == null)
        {
            return;   // still growing out of the ground
        }
        squeezeTimer += Time.deltaTime;
        if (squeezeTimer >= myCaster.squeezeEvery)
        {
            squeezeTimer = 0f;
            myCaster.Squeeze(heldHealth);
        }
    }
}