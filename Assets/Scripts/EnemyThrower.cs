using UnityEngine;

// Lets an enemy throw things at the player (a Fire Imp throwing fireballs, a skeleton throwing bones).
// Add it to the enemy and drag a prefab that has an EnemyProjectile on it into Projectile.
public class EnemyThrower : MonoBehaviour
{
    public EnemyProjectile projectile;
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
        if (projectile == null || Time.time < nextThrowTime)
        {
            return;
        }
        if (myHealth != null && (myHealth.IsDefeated || myHealth.IsHeld || myHealth.IsStunned))
        {
            return;
        }
        Health targetPlayer = FindPlayer();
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
        nextThrowTime = Time.time + throwEvery;
        ThrowAt(targetSpot, playerGap);
    }

    void ThrowAt(Vector3 targetSpot, float playerGap)
    {
        float sideDirection = Mathf.Sign(targetSpot.x - transform.position.x);
        if (myLooks != null)
        {
            myLooks.Face(sideDirection > 0f);
            myLooks.PlayAttack();
        }
        // starts at the enemy's front edge, high up its body
        Vector3 startSpot = transform.position;
        if (myHealth != null)
        {
            Bounds bodyBox = myHealth.BodyBounds();
            startSpot = new Vector3(bodyBox.center.x + bodyBox.extents.x * sideDirection, Mathf.Lerp(bodyBox.min.y, bodyBox.max.y, throwHeight), 0f);
        }
        EnemyProjectile thrownThing = Instantiate(projectile, startSpot, Quaternion.identity);
        thrownThing.gameObject.SetActive(true);
        if (throwSpeed > 0f)
        {
            thrownThing.flySpeed = throwSpeed;
        }
        Vector2 aimGap = (Vector2)(targetSpot - startSpot);
        if (thrownThing.arcGravity <= 0f)
        {
            thrownThing.Launch(aimGap);
            return;
        }
        // a lobbed throw: work out the upward speed so the arc lands on the player
        float flyTime = Mathf.Max(0.2f, Mathf.Abs(aimGap.x) / thrownThing.flySpeed);
        float fallSpeed = thrownThing.arcGravity * 9.81f;
        float upSpeed = aimGap.y / flyTime + 0.5f * fallSpeed * flyTime;
        thrownThing.LaunchWithVelocity(new Vector2(thrownThing.flySpeed * sideDirection, upSpeed));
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
