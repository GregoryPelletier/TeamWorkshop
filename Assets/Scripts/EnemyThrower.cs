using UnityEngine;

// Lets an enemy throw things at the player (a Fire Imp throwing fireballs, a skeleton throwing bones).
// Add it to the enemy and drag a prefab that has an EnemyProjectile on it into Projectile.
// Every throw appears at the edge of the screen on the enemy's side, waits there for a second (the player's
// chance to get ready), then flies straight at the player (see EnemyProjectile.ThrowFromScreenEdge).
public class EnemyThrower : MonoBehaviour
{
    public EnemyProjectile projectile;
    [Tooltip("Set from Enemy Settings when the level loads: health one thrown thing takes from the mage. -1 = the projectile's own damage.")]
    [HideInInspector] public int thrownDamage = -1;
    [Tooltip("It only throws when the player is closer than this.")]
    public float throwRange = 7f;
    [Tooltip("It does not throw when the player is closer than this (it swings or bites instead).")]
    public float closestRange = 1.5f;
    [Tooltip("Seconds between throws.")]
    public float throwEvery = 2.5f;
    [Tooltip("How far up the enemy's body the throw starts: 0 at the feet, 1 at the top of the head.")]
    public float throwHeight = 0.7f;
    [Tooltip("How fast the thrown thing flies. 0 uses the projectile's own Fly Speed (bosses throw faster).")]
    public float throwSpeed = 0f;

    float nextThrowTime;
    Health myHealth;
    Health playerHealth;
    CharacterLooks myLooks;

    void Awake()
    {
        myHealth = GetComponent<Health>();
        myLooks = GetComponent<CharacterLooks>();
        nextThrowTime = Time.time + throwEvery * Random.Range(0.5f, 1f);
    }

    void Update()
    {
        if (projectile == null)
        {
            return;
        }
        bool cannotThrow = myHealth != null && (myHealth.IsDefeated || myHealth.IsHeld || myHealth.IsStunned);
        Health targetPlayer = FindPlayer();
        if (Time.time < nextThrowTime || cannotThrow)
        {
            return;
        }
        if (targetPlayer == null || targetPlayer.IsDefeated)
        {
            return;
        }
        Vector3 targetSpot = targetPlayer.BodyBounds().center;
        float playerGap = Vector2.Distance(transform.position, targetSpot);
        if (playerGap > throwRange || playerGap < closestRange)
        {
            return;
        }
        nextThrowTime = Time.time + EnemyProjectile.WaitSeconds + throwEvery;
        if (myLooks != null)
        {
            myLooks.Face(targetSpot.x > transform.position.x);
            myLooks.PlayAttack();
        }
        EnemyProjectile thrownThing = EnemyProjectile.ThrowFromScreenEdge(projectile, transform.position.x, targetPlayer, throwSpeed, 0f);
        SetDamageOn(thrownThing);
    }

    // Gives a thrown thing this enemy's throw damage from Enemy Settings (bosses call this for their volleys too).
    public void SetDamageOn(EnemyProjectile thrownThing)
    {
        if (thrownThing != null && thrownDamage >= 0)
        {
            thrownThing.damage = thrownDamage;
        }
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
