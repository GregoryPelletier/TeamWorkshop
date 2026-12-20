using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// A close up attack (a staff, a sword, claws, a bite) for any character.
// The player uses the keys or gamepad; an enemy's ChaseAI calls TryAttack when it is close enough.
// It hurts everything on the other side inside a box just in front of the character.
public class MeleeAttack : MonoBehaviour
{
    [Header("The hit")]
    public int damage = 1;
    public DamageType damageType = DamageType.Physical;
    [Tooltip("How far in front of the body the attack reaches.")]
    public float reach = 0.45f;
    [Tooltip("Seconds between attacks.")]
    public float cooldown = 0.45f;
    [Tooltip("Seconds into the swing when the hit lands.")]
    public float hitDelay = 0.15f;
    [Tooltip("Seconds the character stands still after the hit lands.")]
    public float pauseAfterHit = 0f;

    [Header("Player only")]
    [Tooltip("Attack with V, the left mouse button, or Gamepad X / Square.")]
    public bool useKeyboard = false;

    [Tooltip("Hit low, along the ground in front of the feet (the player sets this while crouching).")]
    public bool attackLow = false;

    [Header("Wand (the mage)")]
    [Tooltip("Instead of hitting close up, shoot a magic bolt from the wand tip (the WandTip bone).")]
    public bool shootBolt = false;
    public float boltSpeed = 9f;
    [Tooltip("How far the bolt flies before it fizzles out.")]
    public float boltRange = 4.5f;
    public Color boltColor = new Color(0.8f, 0.5f, 1f, 1f);

    [Header("Melee Audio")]
    [SerializeField] private AudioSource attackAudioSource;
    [Tooltip("Sound played when the swing starts.")]
    [SerializeField] private AudioClip swingClip;
    [Tooltip("Optional impact sound played when the swing hits a target.")]
    [SerializeField] private AudioClip hitClip;
    [SerializeField, Range(0f, 1f)] private float attackVolume = 1f;

    public bool IsAttacking { get; private set; }

    // The player cannot start a staff attack or a spell before this time.
    // Spells use it too, so switching between the staff and a spell is no faster than one of them.
    public float BusyUntil { get; private set; }

    Health myHealth;
    CharacterLooks myLooks;
    float nextAttackTime;

    void Awake()
    {
        myHealth = GetComponent<Health>();
        myLooks = GetComponent<CharacterLooks>();
        if (attackAudioSource == null)
        {
            attackAudioSource = GetComponent<AudioSource>();
        }
    }

    void Update()
    {
        if (!useKeyboard || (myHealth != null && myHealth.IsDefeated))
        {
            return;
        }
        Keyboard keyboardInput = Keyboard.current;
        Mouse mouseInput = Mouse.current;
        Gamepad gamepadInput = Gamepad.current;
        bool attackPressed = (keyboardInput != null && keyboardInput.vKey.wasPressedThisFrame) ||
                             (mouseInput != null && mouseInput.leftButton.wasPressedThisFrame) ||
                             (gamepadInput != null && gamepadInput.buttonWest.wasPressedThisFrame);
        if (attackPressed)
        {
            TryAttack();
        }
    }

    // Starts an attack if the cooldown is over. Returns true if it started.
    public bool TryAttack()
    {
        if (Time.time < nextAttackTime || IsAttacking || !FreeToAct())
        {
            return false;
        }
        if (myHealth != null && (myHealth.IsDefeated || myHealth.IsHeld || myHealth.IsStunned))
        {
            return false;
        }
        nextAttackTime = Time.time + cooldown;
        BusyFor(cooldown);
        if (myLooks != null)
        {
            myLooks.PlayAttack();
        }
        PlaySound(swingClip);
        StartCoroutine(SwingLands());
        return true;
    }

    // True when no staff attack or spell is still going.
    public bool FreeToAct()
    {
        return Time.time >= BusyUntil;
    }

    // Blocks new staff attacks and spells for a number of seconds (spells call this when cast).
    public void BusyFor(float busySeconds)
    {
        BusyUntil = Mathf.Max(BusyUntil, Time.time + busySeconds);
    }

    float FacingDirection()
    {
        if (myLooks != null)
        {
            return myLooks.FacingDirection();
        }
        return transform.localScale.x < 0f ? -1f : 1f;
    }

    IEnumerator SwingLands()
    {
        IsAttacking = pauseAfterHit > 0f;
        yield return new WaitForSeconds(hitDelay);
        if (shootBolt && (myHealth == null || !myHealth.IsDefeated))
        {
            ShootWandBolt();
        }
        else if (myHealth == null || !myHealth.IsDefeated)
        {
            Team myTeam = myHealth != null ? myHealth.team : Team.Neutral;
            Bounds myBox = myHealth != null ? myHealth.BodyBounds() : new Bounds(transform.position, Vector3.one * 0.5f);
            float facingDirection = FacingDirection();
            Vector2 hitCenter = new Vector2(myBox.center.x + facingDirection * (myBox.extents.x + reach / 2f), myBox.center.y);
            Vector2 hitSize = new Vector2(reach, myBox.size.y);
            if (myTeam == Team.Player || !attackLow)
            {
                // the swing starts at the middle of the body, so a target pressed right up against
                // (or half inside) the attacker still gets hit, and it is a little taller than the body
                // (QA: the skeleton's sword swing often missed a mage standing right in front of it)
                float swingLength = myBox.extents.x + Mathf.Max(reach, myTeam == Team.Player ? reach : 0.6f);
                hitCenter = new Vector2(myBox.center.x + facingDirection * swingLength / 2f, myBox.center.y);
                hitSize = new Vector2(swingLength, myBox.size.y * 1.2f);
            }
            if (attackLow)
            {
                // a low sweep: from just below the feet to a little above them, reaching a bit further
                float sweepReach = reach * 1.3f;
                hitCenter = new Vector2(myBox.center.x + facingDirection * (myBox.extents.x + sweepReach / 2f), myBox.min.y + 0.1f);
                hitSize = new Vector2(sweepReach, 0.35f);
            }
            HashSet<Health> alreadyHit = new HashSet<Health>();
            bool landedHit = false;
            foreach (Collider2D touchedCollider in Physics2D.OverlapBoxAll(hitCenter, hitSize, 0f))
            {
                Health touchedHealth = touchedCollider.GetComponentInParent<Health>();
                if (touchedHealth != null && touchedHealth != myHealth && alreadyHit.Add(touchedHealth))
                {
                    // an enemy on Enemy Settings takes its own staff damage, anything else takes this attack's damage
                    Knockback.NextHit(transform.position, touchedHealth, myTeam == Team.Player ? Knockback.StaffPush : Knockback.EnemyMeleePush);
                    if (!PlayerHits.HitListedEnemy(touchedHealth, PlayerAttack.Staff, damageType, myTeam, 1f))
                    {
                        touchedHealth.TakeDamage(damage, damageType, myTeam);
                    }
                    landedHit = true;
                }
            }
            if (landedHit)
            {
                PlaySound(hitClip);
            }
        }
        if (pauseAfterHit > 0f)
        {
            yield return new WaitForSeconds(pauseAfterHit);
        }
        IsAttacking = false;
    }

    // The wand shot: a bolt leaves the wand tip (or the front of the body if there is no wand).
    void ShootWandBolt()
    {
        Team myTeam = myHealth != null ? myHealth.team : Team.Neutral;
        float facingDirection = FacingDirection();
        Transform wandTip = WandBolt.FindWandTip(transform);
        Vector3 startSpot = transform.position + new Vector3(0.3f * facingDirection, 0.1f, 0f);
        if (wandTip != null)
        {
            startSpot = wandTip.position;
        }
        SpriteRenderer mySprite = GetComponent<SpriteRenderer>();
        int sortingLayer = mySprite != null ? mySprite.sortingLayerID : 0;
        int sortingOrder = mySprite != null ? mySprite.sortingOrder + 6 : 6;
        // the bolt only hits what is at its own height: standing, it passes over only the tiny creatures,
        // so he crouches to hit those (see SpellAim)
        float flyHeight = startSpot.y;
        if (GetComponent<PlayerMovement>() != null)
        {
            flyHeight = SpellAim.ShotHeight(gameObject);
        }
        WandBolt shotBolt = WandBolt.Shoot(startSpot, facingDirection, boltSpeed, boltRange, damage, damageType, myTeam, boltColor, sortingLayer, sortingOrder, Mathf.Min(startSpot.y, flyHeight), startSpot.x);
        // it leaves the wand, then levels out at the shot height
        SpellAim.SettleAt(shotBolt.gameObject, flyHeight);
    }

    private void PlaySound(AudioClip clip)
    {
        if (attackAudioSource != null && clip != null)
        {
            attackAudioSource.pitch = 1f;
            attackAudioSource.PlayOneShot(clip, attackVolume);
        }
    }
}