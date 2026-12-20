using UnityEngine;
using UnityEngine.SceneManagement;

// Deals contact damage to the player when overlapping any living enemy.
// Falls back to Renderer bounds / distance if an enemy has no valid BodyBounds collider.
public class ContactDamageManager : MonoBehaviour
{
    static ContactDamageManager instance;

    [Header("Contact Damage Settings")]
    public int contactDamage = 1;
    public DamageType damageType = DamageType.Physical;
    [Tooltip("Seconds of invulnerability after taking contact damage.")]
    public float hurtCooldown = 1.0f;
    [Tooltip("Shrinks the overlap box slightly so grazing the edge feels fair.")]
    public float padding = 0.08f;
    [Tooltip("Fallback overlap radius if an enemy has no Collider2D/Body assigned.")]
    public float fallbackRadius = 0.45f;

    [Header("Debug")]
    public bool logDebug = false;

    float nextDamageTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (instance != null)
        {
            return;
        }
        GameObject manager = new GameObject("Contact Damage Manager");
        DontDestroyOnLoad(manager);
        instance = manager.AddComponent<ContactDamageManager>();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Reset cooldown cleanly whenever a level loads or restarts
        nextDamageTime = 0f;
    }

    void Update()
    {
        if (Time.timeScale <= 0f || Time.time < nextDamageTime)
        {
            return;
        }

        // Find the active player in Health.All
        Health player = null;
        foreach (Health h in Health.All)
        {
            if (h != null && h.team == Team.Player && !h.IsDefeated)
            {
                player = h;
                break;
            }
        }

        if (player == null)
        {
            return;
        }

        // invincible (Manager menu) still takes the hits on the health bar; Health stops it at 0 without a defeat

        Bounds playerBounds = GetSafeBounds(player);
        ShrinkBounds(ref playerBounds, padding);

        // Check overlap against every living enemy
        foreach (Health other in Health.All)
        {
            if (other == null || other == player || other.IsDefeated || other.team == Team.Neutral || other.team == player.team)
            {
                continue;
            }
            if (HurtsWithWeapon(other))
            {
                // QA: a skeleton's sword swing often did nothing. Touching it hurt the mage first and pushed him
                // away (and the short safe time after a hit ate the swing), so the sword missed. Creatures with
                // a weapon now hurt the mage only with the weapon itself.
                continue;
            }

            Bounds enemyBounds = GetSafeBounds(other);
            ShrinkBounds(ref enemyBounds, padding);

            if (playerBounds.Intersects(enemyBounds))
            {
                if (logDebug)
                {
                    Debug.Log($"[ContactDamage] Player hit by {other.name} (team: {other.team}).");
                }
                Knockback.NextHit(other.transform.position, player, Knockback.ContactPush);
                player.TakeDamage(contactDamage, damageType, other.team);
                nextDamageTime = Time.time + hurtCooldown;
                return;
            }
        }
    }

    // A creature that swings a weapon (a sword, claws, a bite) at the mage.
    static bool HurtsWithWeapon(Health creature)
    {
        MeleeAttack weaponAttack = creature.GetComponent<MeleeAttack>();
        return weaponAttack != null && weaponAttack.enabled && !weaponAttack.shootBolt && weaponAttack.damage > 0;
    }

    // Uses Health.BodyBounds() when valid; otherwise falls back to a Renderer bounds or simple circle around transform.position
    Bounds GetSafeBounds(Health h)
    {
        Bounds b = h.BodyBounds();
        if (b.size.x > 0.05f && b.size.y > 0.05f)
        {
            return b;
        }

        Renderer r = h.GetComponentInChildren<Renderer>();
        if (r != null && r.bounds.size.x > 0.05f && r.bounds.size.y > 0.05f)
        {
            return r.bounds;
        }

        return new Bounds(h.transform.position, new Vector3(fallbackRadius * 2f, fallbackRadius * 2f, 1f));
    }

    static void ShrinkBounds(ref Bounds b, float amount)
    {
        if (amount <= 0f) return;
        Vector3 size = b.size;
        size.x = Mathf.Max(0.05f, size.x - amount * 2f);
        size.y = Mathf.Max(0.05f, size.y - amount * 2f);
        b.size = size;
    }
}